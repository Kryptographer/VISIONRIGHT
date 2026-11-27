const video = document.createElement('video');
video.id = 'player';
video.muted = video.defaultMuted = true;
video.playsInline = true;
video.loop = !source.segment;
video.preload = 'auto';
document.body.className = 'local';
document.body.appendChild(video);

const nativeWidth = 1280, nativeHeight = 480;
const output = document.createElement('canvas');
output.width = nativeWidth;
output.height = nativeHeight;
const ink = output.getContext('2d', {alpha:false});
let framing = {mode:0, zoom:100, x:50, y:50}, rect, drag;

function frameLayout() {
    if (!video.videoWidth || !video.videoHeight) return;
    const sx = nativeWidth / video.videoWidth, sy = nativeHeight / video.videoHeight;
    const k = framing.mode === 1 ? Math.max(sx, sy) : Math.min(sx, sy);
    const w = (framing.mode === 2 ? nativeWidth : video.videoWidth * k) * framing.zoom / 100;
    const h = (framing.mode === 2 ? nativeHeight : video.videoHeight * k) * framing.zoom / 100;
    const dx = nativeWidth - w, dy = nativeHeight - h;
    rect = {x:dx * framing.x / 100, y:dy * framing.y / 100, w, h, dx, dy};
    Object.assign(video.style, {left:100 * rect.x / nativeWidth + '%', top:100 * rect.y / nativeHeight + '%',
        width:100 * w / nativeWidth + '%', height:100 * h / nativeHeight + '%'});
    document.body.style.cursor = Math.abs(dx) > 1 || Math.abs(dy) > 1 ? (drag ? 'grabbing' : 'grab') : 'default';
}
video.addEventListener('resize', frameLayout);
window.panelFrame = () => {
    if (!rect || failed || video.readyState < 2 || video.seeking || video.paused ||
        (source.segment && (video.currentTime < source.start - 0.025 || video.currentTime >= source.end))) return null;
    ink.fillStyle = '#000';
    ink.fillRect(0, 0, nativeWidth, nativeHeight);
    ink.drawImage(video, rect.x, rect.y, rect.w, rect.h);
    return output.toDataURL('image/jpeg', 0.94);
};
document.body.addEventListener('pointerdown', e => {
    if (!rect || e.button !== 0 || drag || (Math.abs(rect.dx) <= 1 && Math.abs(rect.dy) <= 1)) return;
    drag = {id:e.pointerId, x:e.clientX, y:e.clientY, anchorX:framing.x, anchorY:framing.y};
    document.body.setPointerCapture(e.pointerId);
    document.body.style.cursor = 'grabbing';
});
document.body.addEventListener('pointermove', e => {
    if (!drag || drag.id !== e.pointerId || !rect) return;
    const clamp = v => Math.round(Math.max(0, Math.min(100, v)));
    if (Math.abs(rect.dx) > 1) framing.x = clamp(drag.anchorX + 100 * (e.clientX - drag.x) * nativeWidth / (innerWidth * rect.dx));
    if (Math.abs(rect.dy) > 1) framing.y = clamp(drag.anchorY + 100 * (e.clientY - drag.y) * nativeHeight / (innerHeight * rect.dy));
    frameLayout();
});
function endDrag(e) {
    if (!drag || drag.id !== e.pointerId) return;
    drag = null;
    frameLayout();
    notify('pan:' + framing.x + ':' + framing.y);
}
document.body.addEventListener('lostpointercapture', endDrag);
document.body.addEventListener('pointerup', endDrag);
document.body.addEventListener('pointercancel', endDrag);

function play() {
    video.play().catch(error => {
        if (error.name !== 'AbortError') fail('Windows could not play this video. Try an H.264 MP4 or WebM.');
    });
}
function rewind() {
    ready(false);
    video.currentTime = source.segment ? source.start : 0;
    play();
}
function check() {
    if (failed || video.readyState < 2 || video.seeking || video.paused || !video.videoWidth) return;
    if (source.segment && video.currentTime >= Math.min(video.duration, source.end)) rewind();
    else ready(!source.segment || video.currentTime >= source.start - 0.025);
}
video.addEventListener('loadedmetadata', () => {
    if (!video.videoWidth || !video.videoHeight) return fail('This file has no playable video track.');
    frameLayout();
    if (validDuration(video.duration)) rewind();
});
video.addEventListener('error', () => fail('Cannot decode this file. Try an H.264 MP4 or WebM supported by Edge.'));
video.addEventListener('volumechange', () => { if (!video.muted) video.muted = true; });
video.addEventListener('ended', rewind);
video.addEventListener('waiting', () => ready(false));
video.addEventListener('seeking', () => ready(false));
video.addEventListener('playing', check);
// Media timeupdate is often only 4 Hz. Check presented frames as well as the clock.
if (video.requestVideoFrameCallback) {
    const presented = () => { check(); if (!failed) video.requestVideoFrameCallback(presented); };
    video.requestVideoFrameCallback(presented);
}
setInterval(check, 30);

window.chrome.webview.addEventListener('message', async event => {
    if (event.data && event.data.type === 'framing') { framing = event.data; frameLayout(); return; }
    if (event.data !== 'file') return;
    try {
        const file = await event.additionalObjects[0].getFile();
        video.src = URL.createObjectURL(file);
    } catch (_) { fail('The player cannot read this file. Choose a readable copy in your Videos folder, not a protected or temporary location.'); }
});
notify('file');
