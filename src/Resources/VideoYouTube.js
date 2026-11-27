let player, initialized = false, lastSeek = -Infinity, knownDuration = 0;
document.body.className = 'youtube';
window.chrome.webview.addEventListener('message', event => {
    if (event.data && event.data.type === 'framing')
        document.body.style.setProperty('--embed-size', event.data.youtubeSize + '%');
});
function rewind() {
    if (failed) return;
    ready(false);
    lastSeek = performance.now();
    player.mute();
    player.seekTo(source.segment ? source.start : 0, true);
    player.playVideo();
}
function check() {
    if (failed || !player || !player.getPlayerState || player.getPlayerState() !== YT.PlayerState.PLAYING) return;
    const duration = player.getDuration(), t = player.getCurrentTime();
    if (!duration) return; // YouTube reports zero until metadata has arrived.
    if (!validDuration(duration)) return;
    if (!knownDuration) knownDuration = duration;
    if (duration > knownDuration + 2) return fail('Live or changing-duration YouTube streams cannot loop.');
    if (!initialized) {
        initialized = true;
        if (source.segment && source.start > 0) { rewind(); return; }
    }
    if (!player.isMuted()) player.mute();
    if (source.segment) {
        // YouTube seeks to keyframes. Let an early keyframe play forward, without
        // sending it to the panel or repeatedly seeking back to that same keyframe.
        if (t < source.start - 0.10 || t >= source.end) {
            ready(false);
            const ago = performance.now() - lastSeek;
            if (t >= source.end && ago > 500 || t < source.start - 0.10 && ago > 8000) rewind();
            return;
        }
    }
    ready(true);
}
function youtubeError(code) {
    const details = {
        2:'Invalid video ID.', 5:'YouTube could not play this video in HTML5.',
        100:'Video not found, private, or removed.',
        101:'The owner does not allow embedded playback.', 150:'The owner does not allow embedded playback.',
        153:'YouTube did not accept the application identification.'
    };
    fail('YouTube error ' + code + ': ' + (details[code] || 'Playback is unavailable in the embedded player.'));
}
window.onYouTubeIframeAPIReady = () => {
    player = new YT.Player('player', {
        videoId:source.id,
        playerVars:{ autoplay:0, controls:1, playsinline:1, fs:0, origin:location.origin },
        events:{
            onReady:event => { event.target.mute(); event.target.playVideo(); },
            onError:event => youtubeError(event.data),
            onAutoplayBlocked:() => notify('gesture'),
            onStateChange:event => {
                if (failed) return;
                if (event.data === YT.PlayerState.ENDED) rewind();
                else if (event.data === YT.PlayerState.PLAYING) check();
                else if (event.data === YT.PlayerState.BUFFERING) ready(false);
            }
        }
    });
};
const placeholder = document.createElement('div');
placeholder.id = 'player';
document.body.appendChild(placeholder);
const api = document.createElement('script');
api.src = 'https://www.youtube.com/iframe_api';
api.onerror = () => fail('Cannot reach the official YouTube player. Check the network or choose a local file.');
document.head.appendChild(api);
setInterval(check, 50);
