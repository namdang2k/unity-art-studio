using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ArtStudio.Editor.Harness
{
    /// <summary>
    /// Cross-platform async CLI process runner with UTF-8 stdin/stdout, timeout,
    /// CancellationToken kill, and smart executable discovery on Windows/macOS/Linux.
    /// </summary>
    public static class CliProcessRunner
    {
        public static bool TryResolveExecutable(string overridePath, string commandName, string[] knownCandidatePaths, out string resolvedPath)
        {
            if (!string.IsNullOrWhiteSpace(overridePath) && File.Exists(overridePath.Trim()))
            {
                resolvedPath = overridePath.Trim();
                return true;
            }

            if (knownCandidatePaths != null)
            {
                foreach (var candidate in knownCandidatePaths)
                {
                    if (string.IsNullOrWhiteSpace(candidate)) continue;
                    string expanded = Environment.ExpandEnvironmentVariables(candidate);
                    if (File.Exists(expanded))
                    {
                        resolvedPath = expanded;
                        return true;
                    }
                }
            }

            // Search PATH manually without spawning a shell
            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            string[] dirs = pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
            bool isWin = Environment.OSVersion.Platform == PlatformID.Win32NT;
            string[] exts = isWin ? new[] { "", ".exe", ".cmd", ".bat" } : new[] { "" };

            foreach (var dir in dirs)
            {
                string trimmed = dir.Trim().Trim('"');
                if (string.IsNullOrEmpty(trimmed)) continue;
                foreach (var ext in exts)
                {
                    string full = Path.Combine(trimmed, commandName + ext);
                    if (File.Exists(full))
                    {
                        resolvedPath = full;
                        return true;
                    }
                }
            }

            resolvedPath = null;
            return false;
        }

        public static string QuoteArg(string value)
        {
            if (string.IsNullOrEmpty(value)) return "\"\"";
            // Escape embedded quotes and trailing backslashes for Windows argv parsing
            string escaped = value.Replace("\\", "\\\\").Replace("\"", "\\\"");
            return $"\"{escaped}\"";
        }

        public static async Task<HarnessRunResult> RunProcessAsync(
            string executablePath,
            string arguments,
            string workingDirectory,
            string stdinPayload,
            int timeoutSeconds,
            Action<string> onLogLine,
            CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            var stdout = new StringBuilder();
            var stderr = new StringBuilder();

            var psi = new ProcessStartInfo
            {
                FileName = executablePath,
                Arguments = arguments ?? string.Empty,
                WorkingDirectory = string.IsNullOrWhiteSpace(workingDirectory) ? Environment.CurrentDirectory : workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };

            using var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            var exitTcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data == null) return;
                lock (stdout) stdout.AppendLine(e.Data);
                onLogLine?.Invoke(e.Data);
            };

            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data == null) return;
                lock (stderr) stderr.AppendLine(e.Data);
                onLogLine?.Invoke($"[stderr] {e.Data}");
            };

            process.Exited += (_, _) =>
            {
                try { exitTcs.TrySetResult(process.ExitCode); }
                catch { exitTcs.TrySetResult(-1); }
            };

            try
            {
                onLogLine?.Invoke($"> {Path.GetFileName(executablePath)} {arguments}");
                if (!process.Start())
                {
                    return new HarnessRunResult
                    {
                        Success = false,
                        ExitCode = -1,
                        ElapsedSeconds = sw.Elapsed.TotalSeconds,
                        ErrorMessage = $"Failed to start process '{executablePath}'."
                    };
                }

                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                if (!string.IsNullOrEmpty(stdinPayload))
                {
                    using var writer = new StreamWriter(process.StandardInput.BaseStream, new UTF8Encoding(false));
                    await writer.WriteAsync(stdinPayload).ConfigureAwait(false);
                    await writer.FlushAsync().ConfigureAwait(false);
                }
                else
                {
                    process.StandardInput.Close();
                }

                using var timeoutCts = timeoutSeconds > 0
                    ? new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds))
                    : new CancellationTokenSource();
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);

                using (linkedCts.Token.Register(() =>
                {
                    TryKill(process);
                    exitTcs.TrySetCanceled(linkedCts.Token);
                }))
                {
                    int exitCode = await exitTcs.Task.ConfigureAwait(false);
                    // Wait briefly for async output readers to flush remaining buffered lines
                    try { process.WaitForExit(1000); } catch { }

                    string outStr;
                    string errStr;
                    lock (stdout) outStr = stdout.ToString().Trim();
                    lock (stderr) errStr = stderr.ToString().Trim();

                    return new HarnessRunResult
                    {
                        Success = exitCode == 0,
                        Stdout = outStr,
                        Stderr = errStr,
                        ExitCode = exitCode,
                        ElapsedSeconds = sw.Elapsed.TotalSeconds,
                        ErrorMessage = exitCode == 0 ? null : (!string.IsNullOrEmpty(errStr) ? errStr : $"Process exited with code {exitCode}."),
                    };
                }
            }
            catch (OperationCanceledException)
            {
                TryKill(process);
                bool userCancelled = ct.IsCancellationRequested;
                return new HarnessRunResult
                {
                    Success = false,
                    ExitCode = -1,
                    Stdout = stdout.ToString().Trim(),
                    Stderr = stderr.ToString().Trim(),
                    ElapsedSeconds = sw.Elapsed.TotalSeconds,
                    ErrorMessage = userCancelled ? "Cancelled by user." : $"Timed out after {timeoutSeconds}s.",
                };
            }
            catch (Exception ex)
            {
                TryKill(process);
                return new HarnessRunResult
                {
                    Success = false,
                    ExitCode = -1,
                    Stdout = stdout.ToString().Trim(),
                    Stderr = stderr.ToString().Trim(),
                    ElapsedSeconds = sw.Elapsed.TotalSeconds,
                    ErrorMessage = ex.Message,
                };
            }
        }

        static void TryKill(Process process)
        {
            try
            {
                if (!process.HasExited)
                    process.Kill();
            }
            catch { }
        }
    }
}
