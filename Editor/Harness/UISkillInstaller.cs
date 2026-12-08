using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ArtStudio.Editor.Harness
{
    /// <summary>
    /// Locates bundled skills inside this UPM package (Skills~/ui-art-sprite-gen, Skills~/ui-sprite-atlas, etc.)
    /// and installs them to Global (~/.gemini/config/skills &amp; ~/.agents/skills) or the current project (.agents/skills).
    /// </summary>
    public static class UISkillInstaller
    {
        public const string SkillFolderName = "ui-art-sprite-gen";
        public const string AtlasSkillFolderName = "ui-sprite-atlas";
        public const string PromptSkillFolderName = "ui-prompt-harness";

        public static string FindBundledSkillsRoot()
        {
            var pkgInfo = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(UISkillInstaller).Assembly);
            if (pkgInfo != null && !string.IsNullOrEmpty(pkgInfo.resolvedPath))
            {
                string candidate = Path.Combine(pkgInfo.resolvedPath, "Skills~");
                if (Directory.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        public static List<string> FindBundledSkillDirectories()
        {
            var result = new List<string>();
            string skillsRoot = FindBundledSkillsRoot();
            if (!string.IsNullOrEmpty(skillsRoot) && Directory.Exists(skillsRoot))
            {
                var dirs = Directory.GetDirectories(skillsRoot);
                Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                foreach (string dir in dirs)
                {
                    if (File.Exists(Path.Combine(dir, "SKILL.md")))
                        result.Add(dir);
                }
            }
            return result;
        }

        public static string FindBundledSkillDirectory()
        {
            return FindBundledSkillDirectory(SkillFolderName);
        }

        public static string FindBundledSkillDirectory(string skillFolderName)
        {
            if (string.IsNullOrEmpty(skillFolderName))
                return null;

            string skillsRoot = FindBundledSkillsRoot();
            if (!string.IsNullOrEmpty(skillsRoot))
            {
                string candidate = Path.Combine(skillsRoot, skillFolderName);
                if (Directory.Exists(candidate))
                    return candidate;
            }

            // Fallback: check global installed skill if package is embedded without Skills~
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string globalCandidate = Path.Combine(home, ".gemini", "config", "skills", skillFolderName);
            if (Directory.Exists(globalCandidate))
                return globalCandidate;

            return null;
        }

        public static string FindPostProcessScriptPath()
        {
            string skillDir = FindBundledSkillDirectory(SkillFolderName);
            if (string.IsNullOrEmpty(skillDir)) return null;
            string scriptPath = Path.Combine(skillDir, "scripts", "process_ui_sprite.py");
            return File.Exists(scriptPath) ? scriptPath : null;
        }

        public static string FindRenderChromeScriptPath()
        {
            string skillDir = FindBundledSkillDirectory(SkillFolderName);
            if (string.IsNullOrEmpty(skillDir)) return null;
            string scriptPath = Path.Combine(skillDir, "scripts", "render_ui_chrome.py");
            return File.Exists(scriptPath) ? scriptPath : null;
        }

        [MenuItem("Tools/Unity Art Studio/Install Bundled Skills (Global)", priority = 30)]
        public static void InstallGlobalMenu()
        {
            if (InstallGlobal(out string report))
                Debug.Log($"[UnityArtStudio] {report}");
            else
                Debug.LogWarning($"[UnityArtStudio] {report}");
        }

        [MenuItem("Tools/Unity Art Studio/Install Bundled Skills (This Project)", priority = 31)]
        public static void InstallProjectMenu()
        {
            if (InstallToCurrentProject(out string report))
                Debug.Log($"[UnityArtStudio] {report}");
            else
                Debug.LogWarning($"[UnityArtStudio] {report}");
        }

        public static bool InstallGlobal(out string report)
        {
            var sources = FindBundledSkillDirectories();
            if (sources.Count == 0)
            {
                string fallback = FindBundledSkillDirectory(SkillFolderName);
                if (!string.IsNullOrEmpty(fallback))
                    sources.Add(fallback);
            }

            if (sources.Count == 0)
            {
                report = "Could not locate bundled Skills~ directory.";
                return false;
            }

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string agyRoot = Path.Combine(home, ".gemini", "config", "skills");
            string agentsRoot = Path.Combine(home, ".agents", "skills");

            var names = new List<string>(sources.Count);
            foreach (string source in sources)
            {
                string skillName = Path.GetFileName(source);
                CopyDirectory(source, Path.Combine(agyRoot, skillName));
                CopyDirectory(source, Path.Combine(agentsRoot, skillName));
                names.Add(skillName);
            }

            var sb = new StringBuilder();
            sb.Append($"Installed {names.Count} skill(s) [{string.Join(", ", names)}] globally to:\n");
            sb.Append($"- {agyRoot}\n- {agentsRoot}");
            report = sb.ToString();
            return true;
        }

        public static bool InstallToCurrentProject(out string report)
        {
            var sources = FindBundledSkillDirectories();
            if (sources.Count == 0)
            {
                string fallback = FindBundledSkillDirectory(SkillFolderName);
                if (!string.IsNullOrEmpty(fallback))
                    sources.Add(fallback);
            }

            if (sources.Count == 0)
            {
                report = "Could not locate bundled Skills~ directory.";
                return false;
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string projectSkillsRoot = Path.Combine(projectRoot, ".agents", "skills");

            var names = new List<string>(sources.Count);
            foreach (string source in sources)
            {
                string skillName = Path.GetFileName(source);
                CopyDirectory(source, Path.Combine(projectSkillsRoot, skillName));
                names.Add(skillName);
            }

            report = $"Installed {names.Count} skill(s) [{string.Join(", ", names)}] to project: {projectSkillsRoot}";
            return true;
        }

        static void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string destFile = Path.Combine(destDir, Path.GetFileName(file));
                File.Copy(file, destFile, overwrite: true);
            }
            foreach (string subDir in Directory.GetDirectories(sourceDir))
            {
                string destSub = Path.Combine(destDir, Path.GetFileName(subDir));
                CopyDirectory(subDir, destSub);
            }
        }
    }
}
