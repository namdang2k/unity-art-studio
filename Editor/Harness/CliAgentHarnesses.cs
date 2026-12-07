using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ArtStudio.Editor.Harness
{
    public static class UIHarnessDiagnostics
    {
        static readonly Regex ResetAfterRegex = new(
            @"reset\s+(?:after|in)\s+([0-9a-zA-Z\s:\.]+?)(?:\.|,|$|\r|\n)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static bool TryDetectQuotaError(string stdout, string stderr, out string friendlyMessage)
        {
            string combined = $"{stdout}\n{stderr}";
            if (string.IsNullOrWhiteSpace(combined))
            {
                friendlyMessage = null;
                return false;
            }

            bool isQuota = combined.IndexOf("quota exceeded", StringComparison.OrdinalIgnoreCase) >= 0
                || combined.IndexOf("RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase) >= 0
                || combined.IndexOf("HTTP 429", StringComparison.OrdinalIgnoreCase) >= 0
                || combined.IndexOf("exhausted your capacity", StringComparison.OrdinalIgnoreCase) >= 0
                || combined.IndexOf("rate limit", StringComparison.OrdinalIgnoreCase) >= 0;

            if (!isQuota)
            {
                friendlyMessage = null;
                return false;
            }

            var m = ResetAfterRegex.Match(combined);
            string resetInfo = m.Success ? $" (resets in {m.Groups[1].Value.Trim()})" : string.Empty;
            friendlyMessage = $"Quota / rate limit reached{resetInfo}. Wait for reset or use 'Render Native RGBA (0 BG)'.";
            return true;
        }
    }

    /// <summary>Claude Code CLI harness (claude -p --output-format text).</summary>
    public sealed class ClaudeCliHarness : IAgentHarness
    {
        static readonly string[] KnownPaths =
        {
            "%USERPROFILE%\\.local\\bin\\claude.exe",
            "%LOCALAPPDATA%\\Programs\\claude\\claude.exe",
            "%APPDATA%\\npm\\claude.cmd",
        };

        public HarnessProvider Provider => HarnessProvider.ClaudeCli;
        public string DisplayName => "Claude CLI (claude)";

        public bool IsAvailable(string executableOverride, out string resolvedPath)
            => CliProcessRunner.TryResolveExecutable(executableOverride, "claude", KnownPaths, out resolvedPath);

        public static string BuildArguments(HarnessRunRequest request)
        {
            var sb = new StringBuilder("-p --output-format text");
            if (request.LightweightMode)
            {
                sb.Append(" --disable-slash-commands");
                if (string.IsNullOrWhiteSpace(request.TargetOutputPath))
                    sb.Append(" --tools \"\"");
            }
            if (!string.IsNullOrWhiteSpace(request.ModelOverride))
                sb.Append(" --model ").Append(CliProcessRunner.QuoteArg(request.ModelOverride.Trim()));
            if (request.AutoApproveTools)
                sb.Append(" --dangerously-skip-permissions");
            return sb.ToString();
        }

        public async Task<HarnessRunResult> RunAsync(HarnessRunRequest request, Action<string> onLogLine, CancellationToken ct)
        {
            if (!IsAvailable(request.ExecutableOverride, out var exe))
                return new HarnessRunResult { Success = false, ErrorMessage = "Claude CLI ('claude') not found on PATH." };

            string args = BuildArguments(request);
            string stdin = string.IsNullOrWhiteSpace(request.SystemInstruction)
                ? request.Prompt
                : $"{request.SystemInstruction}\n\n{request.Prompt}";

            var res = await CliProcessRunner.RunProcessAsync(exe, args, request.WorkingDirectory, stdin, request.TimeoutSeconds, onLogLine, ct).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(request.TargetOutputPath))
                res.ResolvedImagePath = UIPromptTemplates.ExtractImagePathFromOutput(res.Stdout, request.TargetOutputPath);
            return res;
        }
    }

    /// <summary>Antigravity CLI harness (agy -p --output-format text --mode auto).</summary>
    public sealed class AntigravityCliHarness : IAgentHarness
    {
        static readonly string[] KnownPaths =
        {
            "%LOCALAPPDATA%\\agy\\bin\\agy.exe",
            "%USERPROFILE%\\.local\\bin\\agy.exe",
        };

        public HarnessProvider Provider => HarnessProvider.AntigravityCli;
        public string DisplayName => "Antigravity CLI (agy)";

        public bool IsAvailable(string executableOverride, out string resolvedPath)
            => CliProcessRunner.TryResolveExecutable(executableOverride, "agy", KnownPaths, out resolvedPath);

        public static string BuildArguments(HarnessRunRequest request)
        {
            var sb = new StringBuilder("--output-format text");
            if (request.LightweightMode)
                sb.Append(" --effort low --disable-slash-commands");
            if (request.AutoApproveTools)
                sb.Append(" --dangerously-skip-permissions");
            if (!string.IsNullOrWhiteSpace(request.ModelOverride))
                sb.Append(" --model ").Append(CliProcessRunner.QuoteArg(request.ModelOverride.Trim()));

            string fullPrompt = string.IsNullOrWhiteSpace(request.SystemInstruction)
                ? (request.Prompt ?? string.Empty)
                : $"{request.SystemInstruction}\n\n{request.Prompt}";
            // Flatten newlines for reliable Windows CLI argument passing to agy -p
            string singleLinePrompt = fullPrompt.Replace("\r\n", " ").Replace("\n", " ").Trim();
            sb.Append(" -p ").Append(CliProcessRunner.QuoteArg(singleLinePrompt));
            return sb.ToString();
        }

        public async Task<HarnessRunResult> RunAsync(HarnessRunRequest request, Action<string> onLogLine, CancellationToken ct)
        {
            if (!IsAvailable(request.ExecutableOverride, out var exe))
                return new HarnessRunResult { Success = false, ErrorMessage = "Antigravity CLI ('agy') not found on PATH." };

            string args = BuildArguments(request);

            var res = await CliProcessRunner.RunProcessAsync(exe, args, request.WorkingDirectory, null, request.TimeoutSeconds, onLogLine, ct).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(request.TargetOutputPath))
                res.ResolvedImagePath = UIPromptTemplates.ExtractImagePathFromOutput(res.Stdout, request.TargetOutputPath);

            if (string.IsNullOrEmpty(res.ResolvedImagePath) && UIHarnessDiagnostics.TryDetectQuotaError(res.Stdout, res.Stderr, out var quotaMsg))
            {
                res.Success = false;
                res.ErrorMessage = quotaMsg;
            }
            return res;
        }
    }

    /// <summary>OpenAI Codex CLI harness (codex exec).</summary>
    public sealed class CodexCliHarness : IAgentHarness
    {
        static readonly string[] KnownPaths =
        {
            "%APPDATA%\\npm\\codex.cmd",
            "%USERPROFILE%\\.local\\bin\\codex.exe",
        };

        public HarnessProvider Provider => HarnessProvider.CodexCli;
        public string DisplayName => "Codex CLI (codex)";

        public bool IsAvailable(string executableOverride, out string resolvedPath)
            => CliProcessRunner.TryResolveExecutable(executableOverride, "codex", KnownPaths, out resolvedPath);

        public async Task<HarnessRunResult> RunAsync(HarnessRunRequest request, Action<string> onLogLine, CancellationToken ct)
        {
            if (!IsAvailable(request.ExecutableOverride, out var exe))
                return new HarnessRunResult { Success = false, ErrorMessage = "Codex CLI ('codex') not found on PATH." };

            var sb = new StringBuilder("exec");
            if (!string.IsNullOrWhiteSpace(request.ModelOverride))
                sb.Append(" --model ").Append(CliProcessRunner.QuoteArg(request.ModelOverride.Trim()));

            string stdin = string.IsNullOrWhiteSpace(request.SystemInstruction)
                ? request.Prompt
                : $"{request.SystemInstruction}\n\n{request.Prompt}";

            var res = await CliProcessRunner.RunProcessAsync(exe, sb.ToString(), request.WorkingDirectory, stdin, request.TimeoutSeconds, onLogLine, ct).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(request.TargetOutputPath))
                res.ResolvedImagePath = UIPromptTemplates.ExtractImagePathFromOutput(res.Stdout, request.TargetOutputPath);
            return res;
        }
    }

    /// <summary>Pass-through harness when user wants to skip prompt enhancement.</summary>
    public sealed class NoneHarness : IAgentHarness
    {
        public HarnessProvider Provider => HarnessProvider.None;
        public string DisplayName => "None (Direct Prompt)";

        public bool IsAvailable(string executableOverride, out string resolvedPath)
        {
            resolvedPath = "Direct";
            return true;
        }

        public Task<HarnessRunResult> RunAsync(HarnessRunRequest request, Action<string> onLogLine, CancellationToken ct)
        {
            return Task.FromResult(new HarnessRunResult
            {
                Success = true,
                Stdout = request.Prompt ?? string.Empty,
                ExitCode = 0,
            });
        }
    }

    /// <summary>User-defined custom CLI harness supporting {prompt} and {output} placeholders.</summary>
    public sealed class CustomCliHarness : IAgentHarness
    {
        public HarnessProvider Provider => HarnessProvider.CustomCli;
        public string DisplayName => "Custom CLI";

        public bool IsAvailable(string executableOverride, out string resolvedPath)
        {
            if (!string.IsNullOrWhiteSpace(executableOverride) && System.IO.File.Exists(executableOverride.Trim()))
            {
                resolvedPath = executableOverride.Trim();
                return true;
            }
            resolvedPath = null;
            return false;
        }

        public async Task<HarnessRunResult> RunAsync(HarnessRunRequest request, Action<string> onLogLine, CancellationToken ct)
        {
            if (!IsAvailable(request.ExecutableOverride, out var exe))
                return new HarnessRunResult { Success = false, ErrorMessage = "Set a valid executable path in Advanced Settings for Custom CLI." };

            string template = string.IsNullOrWhiteSpace(request.CustomArgsTemplate) ? "{prompt}" : request.CustomArgsTemplate;
            bool usesPromptPlaceholder = template.Contains("{prompt}");
            string args = template
                .Replace("{prompt}", CliProcessRunner.QuoteArg(request.Prompt ?? string.Empty))
                .Replace("{output}", CliProcessRunner.QuoteArg(request.TargetOutputPath ?? string.Empty));

            string stdin = usesPromptPlaceholder ? null : request.Prompt;
            var res = await CliProcessRunner.RunProcessAsync(exe, args, request.WorkingDirectory, stdin, request.TimeoutSeconds, onLogLine, ct).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(request.TargetOutputPath))
                res.ResolvedImagePath = UIPromptTemplates.ExtractImagePathFromOutput(res.Stdout, request.TargetOutputPath);
            return res;
        }
    }

    public static class UIHarnessRegistry
    {
        static readonly Dictionary<HarnessProvider, IAgentHarness> Harnesses = new()
        {
            [HarnessProvider.ClaudeCli] = new ClaudeCliHarness(),
            [HarnessProvider.AntigravityCli] = new AntigravityCliHarness(),
            [HarnessProvider.CodexCli] = new CodexCliHarness(),
            [HarnessProvider.None] = new NoneHarness(),
            [HarnessProvider.CustomCli] = new CustomCliHarness(),
        };

        public static IAgentHarness Get(HarnessProvider provider) => Harnesses[provider];
    }
}
