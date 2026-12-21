
using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using TimeCapsuleLab.Models;

namespace TimeCapsuleLab.Services
{
    public sealed class SolverController : IDisposable
    {
        private readonly object _sync = new();

        private readonly ManualResetEventSlim _resumeEvent =
            new(true);

        private readonly Stopwatch _stopwatch = new();

        private readonly SolverState _state = new();

        private TaskCompletionSource<bool>? _pauseConfirmation;

        private bool _pauseRequested;
        private bool _running;
        private bool _disposed;

        public bool IsPaused
        {
            get
            {
                lock (_sync)
                    return _pauseRequested;
            }
        }

        public double ElapsedMilliseconds
        {
            get
            {
                lock (_sync)
                    return _stopwatch.Elapsed.TotalMilliseconds;
            }
        }

        public void Initialize(
            BigInteger initialY,
            int completedSteps,
            int totalSteps)
        {
            lock (_sync)
            {
                if (_running)
                    throw new InvalidOperationException(
                        "Solver is already running.");

                _state.CurrentY = initialY;
                _state.CompletedSteps = completedSteps;
                _state.TotalSteps = totalSteps;
                _state.IsPaused = false;

                _pauseRequested = false;
                _pauseConfirmation = null;

                _resumeEvent.Set();
                _stopwatch.Reset();
                _running = true;
            }
        }

        public void Start()
        {
            lock (_sync)
                _stopwatch.Start();
        }

        public Task PauseAsync()
        {
            lock (_sync)
            {
                if (!_running)
                    throw new InvalidOperationException(
                        "Solver is not running.");

                if (_pauseRequested)
                    return _pauseConfirmation?.Task
                        ?? Task.CompletedTask;

                _pauseRequested = true;
                _resumeEvent.Reset();

                _pauseConfirmation =
                    new TaskCompletionSource<bool>(
                        TaskCreationOptions.RunContinuationsAsynchronously);

                return _pauseConfirmation.Task;
            }
        }

        public void WaitIfPaused()
        {
            TaskCompletionSource<bool>? confirmation;

            lock (_sync)
            {
                if (!_pauseRequested)
                    return;

                _stopwatch.Stop();
                _state.IsPaused = true;

                confirmation = _pauseConfirmation;
                confirmation?.TrySetResult(true);
            }

            _resumeEvent.Wait();

            lock (_sync)
            {
                _state.IsPaused = false;

                if (_running)
                    _stopwatch.Start();
            }
        }

        public void Resume()
        {
            lock (_sync)
            {
                _pauseRequested = false;
                _resumeEvent.Set();
            }
        }

        public void UpdateState(
            BigInteger currentY,
            int completedSteps)
        {
            lock (_sync)
            {
                _state.CurrentY = currentY;
                _state.CompletedSteps = completedSteps;
            }
        }

        public SolverState GetStateSnapshot()
        {
            lock (_sync)
            {
                return new SolverState
                {
                    CurrentY = _state.CurrentY,
                    CompletedSteps = _state.CompletedSteps,
                    TotalSteps = _state.TotalSteps,
                    IsPaused = _state.IsPaused
                };
            }
        }

        public void Stop()
        {
            lock (_sync)
            {
                _running = false;
                _stopwatch.Stop();
                _pauseRequested = false;
                _resumeEvent.Set();
                _pauseConfirmation?.TrySetResult(false);
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            Stop();
            _resumeEvent.Dispose();
            _disposed = true;
        }
    }
}
