using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArtStudio.Editor.Harness
{
    /// <summary>
    /// Locates the bundled ui-art-sprite-gen skill inside this UPM package (Skills~/ui-art-sprite-gen)
    /// and installs it to Global (~/.gemini/config/skills & ~/.agents/skills) or the current project (.agents/skills).
    /// </summary>
    public static class UISkillInstaller
    {
        public const string SkillFolderName = "ui-art-sprite-gen";

        public static string FindBundledSkillDirectory()
        {
            var pkgInfo = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(UISkillInstaller).Assembly);
            if (pkgInfo != null && !string.IsNullOrEmpty(pkgInfo.resolvedPath))
            {
                string candidate = Path.Combine(pkgInfo.resolvedPath, "Skills~", SkillFolderName);
                if (Directory.Exists(candidate))
                    return candidate;
            }

            // Fallback: check global installed skill if package is embedded without Skills~
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string globalCandidate = Path.Combine(home, ".gemini", "config", "skills", SkillFolderName);
            if (Directory.Exists(globalCandidate))
                return globalCandidate;

            return null;
        }

        public static string FindPostProcessScriptPath()
        {
            string skillDir = FindBundledSkillDirectory();
            if (string.IsNullOrEmpty(skillDir)) return null;
            string scriptPath = Path.Combine(skillDir, "scripts", "process_ui_sprite.py");
            return File.Exists(scriptPath) ? scriptPath : null;
        }

        public static string FindRenderChromeScriptPath()
        {
            string skillDir = FindBundledSkillDirectory();
            if (string.IsNullOrEmpty(skillDir)) return null;
            string scriptPath = Path.Combine(skillDir, "scripts", "render_ui_chrome.py");
            return File.Exists(scriptPath) ? scriptPath : null;
        }

        [MenuItem("Tools/Unity Art Studio/Install UI Art Skill (Global)", priority = 30)]
        public static void InstallGlobalMenu()
        {
            if (InstallGlobal(out string report))
                Debug.Log($"[UnityArtStudio] {report}");
            else
                Debug.LogWarning($"[UnityArtStudio] {report}");
        }

        [MenuItem("Tools/Unity Art Studio/Install UI Art Skill (This Project)", priority = 31)]
        public static void InstallProjectMenu()
        {
            if (InstallToCurrentProject(out string report))
                Debug.Log($"[UnityArtStudio] {report}");
            else
                Debug.LogWarning($"[UnityArtStudio] {report}");
        }

        public static bool InstallGlobal(out string report)
        {
            string source = FindBundledSkillDirectory();
            if (string.IsNullOrEmpty(source))
            {
                report = "Could not locate bundled Skills~/ui-art-sprite-gen directory.";
                return false;
            }

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string agyDest = Path.Combine(home, ".gemini", "config", "skills", SkillFolderName);
            string agentsDest = Path.Combine(home, ".agents", "skills", SkillFolderName);

            CopyDirectory(source, agyDest);
            CopyDirectory(source, agentsDest);
            report = $"Installed '{SkillFolderName}' skill globally to:\n- {agyDest}\n- {agentsDest}";
            return true;
        }

        public static bool InstallToCurrentProject(out string report)
        {
            string source = FindBundledSkillDirectory();
            if (string.IsNullOrEmpty(source))
            {
                report = "Could not locate bundled Skills~/ui-art-sprite-gen directory.";
                return false;
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string dest = Path.Combine(projectRoot, ".agents", "skills", SkillFolderName);
            CopyDirectory(source, dest);
            report = $"Installed '{SkillFolderName}' skill to project: {dest}";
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
