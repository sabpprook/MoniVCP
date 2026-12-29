using System.Diagnostics;

namespace MoniVCP
{
    /// <summary>
    /// Delta-time driven animation scheduler targeting ~125-140 FPS (7ms tick with winmm 1ms timer resolution)
    /// while animations are active, dropping to 0% CPU and releasing OS timer resolution when idle.
    /// </summary>
    internal sealed class HighFpsAnimator : IDisposable
    {
        private const int FrameIntervalMs = 7; // ~140 Hz max cadence (>90 FPS)
        private readonly Control _host;
        private readonly object _sync = new();
        private readonly List<Func<double, bool>> _active = new();
        private CancellationTokenSource? _cts;
        private Task? _loopTask;
        private int _uiFrameQueued;
        private long _lastTimestamp;
        private bool _timerPeriodActive;
        private bool _disposed;

        public HighFpsAnimator(Control host)
        {
            _host = host;
        }

        public void Run(Func<double, bool> stepCallback)
        {
            if (_disposed)
                return;

            lock (_sync)
            {
                if (_disposed)
                    return;

                _active.Add(stepCallback);
                EnsureRunningLocked();
            }
        }

        private void EnsureRunningLocked()
        {
            if (_loopTask != null && !_loopTask.IsCompleted)
                return;

            _lastTimestamp = Stopwatch.GetTimestamp();
            if (!_timerPeriodActive)
            {
                DDCNative.timeBeginPeriod(1);
                _timerPeriodActive = true;
            }

            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            _loopTask = Task.Run(() => LoopAsync(token), token);
        }

        private async Task LoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(FrameIntervalMs, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (_disposed || _host.IsDisposed || !_host.IsHandleCreated)
                    break;

                if (Interlocked.CompareExchange(ref _uiFrameQueued, 1, 0) != 0)
                    continue;

                try
                {
                    _host.BeginInvoke(new Action(ProcessFrameOnUiThread));
                }
                catch
                {
                    Interlocked.Exchange(ref _uiFrameQueued, 0);
                    break;
                }
            }
        }

        private void ProcessFrameOnUiThread()
        {
            try
            {
                if (_disposed || _host.IsDisposed)
                    return;

                long now = Stopwatch.GetTimestamp();
                double dt = (now - _lastTimestamp) / (double)Stopwatch.Frequency;
                _lastTimestamp = now;

                // Clamp dt to avoid jumps if thread paused briefly.
                if (dt < 0.0) dt = 0.0;
                if (dt > 0.05) dt = 0.05;

                List<Func<double, bool>> snapshot;
                lock (_sync)
                {
                    if (_active.Count == 0)
                    {
                        StopLocked();
                        return;
                    }
                    snapshot = new List<Func<double, bool>>(_active);
                }

                var finished = new List<Func<double, bool>>();
                foreach (var cb in snapshot)
                {
                    try
                    {
                        bool keepRunning = cb(dt);
                        if (!keepRunning)
                            finished.Add(cb);
                    }
                    catch
                    {
                        finished.Add(cb);
                    }
                }

                lock (_sync)
                {
                    foreach (var done in finished)
                    {
                        _active.Remove(done);
                    }

                    if (_active.Count == 0)
                    {
                        StopLocked();
                    }
                }
            }
            finally
            {
                Interlocked.Exchange(ref _uiFrameQueued, 0);
            }
        }

        private void StopLocked()
        {
            try
            {
                _cts?.Cancel();
            }
            catch
            {
                // Ignore cancel errors.
            }

            if (_timerPeriodActive)
            {
                DDCNative.timeEndPeriod(1);
                _timerPeriodActive = false;
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            lock (_sync)
            {
                _active.Clear();
                StopLocked();
                _cts?.Dispose();
                _cts = null;
            }
        }
    }
}
