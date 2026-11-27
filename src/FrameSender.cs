using System;
using System.IO;
using System.Threading;

namespace Visionright
{
    // Sends frames on its own thread so the USB transfer of one frame overlaps the capture of the next.
    // Only the newest frame is kept: a frame still waiting when a newer one arrives is dropped, so the panel
    // never falls behind the desktop. The last frame is repeated as a keep-alive when nothing new arrives.
    internal sealed class FrameSender : IDisposable
    {
        private readonly Action<byte[]> write;
        private readonly int keepAlive;
        private readonly object gate = new object();
        private readonly Thread thread;
        private byte[] pending, last;
        private bool stopping;
        private Exception failure;
        private long frames, bytes, dropped;

        internal FrameSender(Action<byte[]> write, int keepAliveMilliseconds)
        {
            if (write == null) throw new ArgumentNullException("write");
            if (keepAliveMilliseconds <= 0) throw new ArgumentOutOfRangeException("keepAliveMilliseconds");
            this.write = write;
            keepAlive = keepAliveMilliseconds;
            thread = new Thread(Run) { IsBackground = true, Name = "Visionright USB sender" };
            thread.Start();
        }

        internal long Frames { get { return Interlocked.Read(ref frames); } }
        internal long Bytes { get { return Interlocked.Read(ref bytes); } }
        internal long Dropped { get { return Interlocked.Read(ref dropped); } }

        internal void Post(byte[] packet)
        {
            if (packet == null) throw new ArgumentNullException("packet");
            lock (gate)
            {
                ThrowIfFailedLocked();
                if (pending != null) Interlocked.Increment(ref dropped);
                pending = packet;
                Monitor.Pulse(gate);
            }
        }

        internal void ThrowIfFailed()
        {
            lock (gate) ThrowIfFailedLocked();
        }

        private void ThrowIfFailedLocked()
        {
            if (failure != null) throw new IOException(failure.Message, failure);
        }

        private void Run()
        {
            try
            {
                while (true)
                {
                    byte[] packet;
                    lock (gate)
                    {
                        if (pending == null && !stopping) Monitor.Wait(gate, last == null ? Timeout.Infinite : keepAlive);
                        if (stopping) return;
                        packet = pending ?? last;
                        pending = null;
                        last = packet;
                    }
                    if (packet == null) continue;
                    write(packet);
                    Interlocked.Increment(ref frames);
                    Interlocked.Add(ref bytes, packet.Length);
                }
            }
            catch (Exception error)
            {
                lock (gate) failure = error;
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                stopping = true;
                Monitor.Pulse(gate);
            }
            thread.Join();
        }
    }
}
