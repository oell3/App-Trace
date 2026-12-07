using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace AppTrace
{
    internal sealed class ProcessWatcher : IAsyncDisposable
    {
        private readonly Dictionary<string, string> _processNamesByExecutable;
        private readonly HashSet<string> _processNames;
        private readonly TimeSpan _interval;
        private readonly CancellationTokenSource _cts = new();
        private Task? _loopTask;

        public event Action<string, bool>? StatusChanged;

        public ProcessWatcher(IEnumerable<string> executablePaths, TimeSpan interval)
        {
            ArgumentNullException.ThrowIfNull(executablePaths);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(interval, TimeSpan.Zero);

            _interval = interval;
            _processNamesByExecutable = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var executablePath in executablePaths)
            {
                if (string.IsNullOrWhiteSpace(executablePath))
                    throw new ArgumentException("Executable paths cannot be null or whitespace.", nameof(executablePaths));

                var path = executablePath.Trim();
                _processNamesByExecutable.TryAdd(path, Path.GetFileNameWithoutExtension(path));
            }

            _processNames = new HashSet<string>(_processNamesByExecutable.Values, StringComparer.OrdinalIgnoreCase);
        }

        public void Start()
        {
            if (_loopTask is not null)
                return;

            _loopTask = Task.Run(() => RunAsync(_cts.Token));
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            var previousStatuses = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var runningProcessNames = GetRunningProcessNames();

                foreach (var (executablePath, processName) in _processNamesByExecutable)
                {
                    var isRunning = runningProcessNames.Contains(processName);
                    if (!previousStatuses.TryGetValue(executablePath, out var previousStatus) || previousStatus != isRunning)
                    {
                        previousStatuses[executablePath] = isRunning;
                        StatusChanged?.Invoke(executablePath, isRunning);
                    }
                }

                await Task.Delay(_interval, cancellationToken);
            }
        }

        private HashSet<string> GetRunningProcessNames()
        {
            var runningProcessNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (_processNames.Count == 0)
                return runningProcessNames;

            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    var processName = process.ProcessName;
                    if (_processNames.Contains(processName))
                        runningProcessNames.Add(processName);
                }
                catch (InvalidOperationException)
                {
                    // The process exited while the snapshot was being collected.
                }
                catch (Win32Exception exception)
                {
                    Trace.TraceWarning("Could not read a process name: {0}", exception.Message);
                }
                finally
                {
                    process.Dispose();
                }
            }

            return runningProcessNames;
        }

        public async ValueTask DisposeAsync()
        {
            _cts.Cancel();
            if (_loopTask is not null)
            {
                try
                {
                    await _loopTask;
                }
                catch (OperationCanceledException) when (_cts.IsCancellationRequested)
                {
                }
            }

            _cts.Dispose();
        }
    }
}
