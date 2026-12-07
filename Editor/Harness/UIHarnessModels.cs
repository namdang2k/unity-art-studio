using System;
using System.Threading;
using System.Threading.Tasks;

namespace ArtStudio.Editor.Harness
{
    public enum HarnessProvider
    {
        ClaudeCli = 0,
        AntigravityCli = 1,
        CodexCli = 2,
        None = 3,
        CustomCli = 4,
    }

    public enum UIAssetPreset
    {
        Button9Slice = 0,
        PanelFrame9Slice = 1,
        IconBadge = 2,
        HeroBanner = 3,
        Custom = 4,
    }

    public struct HarnessRunRequest
    {
        public string Prompt;
        public string SystemInstruction;
        public string WorkingDirectory;
        public string TargetOutputPath;
        public int TimeoutSeconds;
        public string ModelOverride;
        public bool AutoApproveTools;
        public bool LightweightMode;
        public string ExecutableOverride;
        public string CustomArgsTemplate;
    }

    public struct HarnessRunResult
    {
        public bool Success;
        public string Stdout;
        public string Stderr;
        public int ExitCode;
        public string ResolvedImagePath;
        public double ElapsedSeconds;
        public string ErrorMessage;
    }

    /// <summary>Pluggable agent/CLI harness interface for prompt enhancement or image generation.</summary>
    public interface IAgentHarness
    {
        HarnessProvider Provider { get; }
        string DisplayName { get; }
        bool IsAvailable(string executableOverride, out string resolvedPath);
        Task<HarnessRunResult> RunAsync(HarnessRunRequest request, Action<string> onLogLine, CancellationToken ct);
    }
}
