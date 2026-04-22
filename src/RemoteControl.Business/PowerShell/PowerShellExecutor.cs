using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RemoteControl.Common;
using RemoteControl.Common.Dtos;
using RemoteControl.Common.Exceptions;
using RemoteControl.DataAccess;

namespace RemoteControl.Business.PowerShell
{
    public sealed class PowerShellExecutor : IPowerShellExecutor, IDisposable
    {
        private static readonly string[] BlacklistedCommands = new[]
        {
            "Invoke-Expression",
            "Invoke-Command",
            "Add-Type",
            "Start-Process",
            "New-Service",
            "Register-ScheduledTask",
            "Set-ExecutionPolicy",
            "Import-Module"
        };

        private readonly IConfigurationProvider _config;
        private readonly RunspacePool _pool;
        private int _disposed;

        public PowerShellExecutor(IConfigurationProvider config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _config = config;

            InitialSessionState iss = InitialSessionState.CreateDefault2();
            iss.LanguageMode = PSLanguageMode.ConstrainedLanguage;
            iss.ThrowOnRunspaceOpenError = true;
            iss.ThreadOptions = PSThreadOptions.UseNewThread;

            HashSet<string> banned = new HashSet<string>(BlacklistedCommands,
                StringComparer.OrdinalIgnoreCase);
            foreach (SessionStateCommandEntry entry in iss.Commands)
            {
                if (banned.Contains(entry.Name))
                {
                    entry.Visibility = SessionStateEntryVisibility.Private;
                }
            }

            _pool = RunspaceFactory.CreateRunspacePool(1, 4, iss, host: null);
            _pool.Open();
        }

        public Task<ExecuteCommandResult> ExecuteAsync(ExecuteCommandRequest request, CancellationToken ct)
        {
            if (request == null) throw new ArgumentNullException("request");
            if (string.IsNullOrWhiteSpace(request.Script))
            {
                throw new ValidationException("Script is required.");
            }

            RejectBlacklistedTokens(request.Script);

            int timeoutSeconds = request.TimeoutSeconds ??
                _config.Current.PowerShellTimeoutSeconds;
            if (timeoutSeconds <= 0) timeoutSeconds = Constants.DefaultPowerShellTimeoutSeconds;

            int outputLimit = _config.Current.PowerShellOutputLimitBytes;
            if (outputLimit <= 0) outputLimit = Constants.DefaultPowerShellOutputLimitBytes;

            return Task.Run(() => RunInternal(request.Script, timeoutSeconds, outputLimit, ct), ct);
        }

        private ExecuteCommandResult RunInternal(string script, int timeoutSeconds, int outputLimit,
            CancellationToken ct)
        {
            Stopwatch sw = Stopwatch.StartNew();
            StringBuilder stdout = new StringBuilder();
            StringBuilder stderr = new StringBuilder();
            bool truncated = false;

            using (System.Management.Automation.PowerShell ps =
                System.Management.Automation.PowerShell.Create())
            {
                ps.RunspacePool = _pool;
                ps.AddScript(script, useLocalScope: true);

                IAsyncResult async = ps.BeginInvoke();
                using (CancellationTokenSource timeoutCts = new CancellationTokenSource(
                           TimeSpan.FromSeconds(timeoutSeconds)))
                using (CancellationTokenSource linked = CancellationTokenSource
                           .CreateLinkedTokenSource(ct, timeoutCts.Token))
                {
                    WaitHandle[] handles = { async.AsyncWaitHandle, linked.Token.WaitHandle };
                    int index = WaitHandle.WaitAny(handles);
                    if (index != 0)
                    {
                        try { ps.Stop(); }
                        catch (Exception) { /* ignore */ }

                        sw.Stop();
                        return new ExecuteCommandResult
                        {
                            Completed = false,
                            ExitCode = -1,
                            StandardOutput = Truncate(stdout, outputLimit, ref truncated),
                            StandardError = "Execution timed out or was cancelled.",
                            ElapsedMilliseconds = sw.ElapsedMilliseconds,
                            TruncatedOutput = truncated
                        };
                    }

                    Collection<PSObject> results;
                    try
                    {
                        results = ps.EndInvoke(async);
                    }
                    catch (RuntimeException rex)
                    {
                        AppendCapped(stderr, rex.Message, outputLimit, ref truncated);
                        results = new Collection<PSObject>();
                    }

                    foreach (PSObject obj in results)
                    {
                        if (obj == null) continue;
                        AppendCapped(stdout, obj.ToString(), outputLimit, ref truncated);
                        AppendCapped(stdout, Environment.NewLine, outputLimit, ref truncated);
                    }

                    foreach (ErrorRecord err in ps.Streams.Error)
                    {
                        AppendCapped(stderr, err.ToString(), outputLimit, ref truncated);
                        AppendCapped(stderr, Environment.NewLine, outputLimit, ref truncated);
                    }
                }

                sw.Stop();
                return new ExecuteCommandResult
                {
                    Completed = true,
                    ExitCode = ps.HadErrors ? 1 : 0,
                    StandardOutput = stdout.ToString(),
                    StandardError = stderr.ToString(),
                    ElapsedMilliseconds = sw.ElapsedMilliseconds,
                    TruncatedOutput = truncated
                };
            }
        }

        private static void RejectBlacklistedTokens(string script)
        {
            HashSet<string> banned = new HashSet<string>(BlacklistedCommands,
                StringComparer.OrdinalIgnoreCase);
            string[] tokens = script.Split(new[] { ' ', '\t', '\r', '\n', '(', ')', ';', '|', '&' },
                StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens)
            {
                if (banned.Contains(token))
                {
                    throw new ValidationException("Script contains disallowed command: " + token);
                }
            }
        }

        private static void AppendCapped(StringBuilder sb, string value, int limit, ref bool truncated)
        {
            if (string.IsNullOrEmpty(value)) return;
            if (sb.Length >= limit)
            {
                truncated = true;
                return;
            }
            int remaining = limit - sb.Length;
            if (value.Length <= remaining)
            {
                sb.Append(value);
            }
            else
            {
                sb.Append(value, 0, remaining);
                truncated = true;
            }
        }

        private static string Truncate(StringBuilder sb, int limit, ref bool truncated)
        {
            if (sb.Length <= limit) return sb.ToString();
            truncated = true;
            return sb.ToString(0, limit);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            try { _pool.Close(); }
            catch (Exception) { /* ignore */ }
            _pool.Dispose();
        }
    }
}
