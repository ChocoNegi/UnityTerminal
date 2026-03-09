using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace ChocoNegi.UnityTerminal.Editor
{
    [CreateAssetMenu(fileName = "SystemPathHandler", menuName = "Unity Terminal/Fetch Command Handlers/System Path")]
    public class SystemPathHandler : FetchCommandBaseHandler
    {
        private static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    { ".exe", ".bat", ".cmd", ".com", ".ps1" };



        void OnEnable()
        {
            this.CommandCategory = "System";
        }

        public override Task<IList<CommandSuggestion>> Fetch()
        {
            var results = new List<CommandSuggestion>();
            string pathVar = Environment.GetEnvironmentVariable("PATH");
            if (string.IsNullOrEmpty(pathVar))
                return Task.FromResult<IList<CommandSuggestion>>(results);

            bool isWindows = Application.platform == RuntimePlatform.WindowsEditor;

            foreach (var dir in pathVar.Split(Path.PathSeparator))
            {
                if (!Directory.Exists(dir))
                    continue;
                try
                {
                    foreach (var file in Directory.GetFiles(dir))
                    {
                        if (IsFileExecutable(file, isWindows))
                        {
                            results.Add(new CommandSuggestion
                            {
                                Category = this.CommandCategory,
                                Command = Path.GetFileNameWithoutExtension(file),
                                Description = $"System command located in {dir}"
                            });
                        }
                    }
                }
                catch { /* Skip folders with restricted access */ }
            }
            return Task.FromResult<IList<CommandSuggestion>>(results);
        }

        private bool IsFileExecutable(string filePath, bool isWindows)
        {
            if (isWindows)
                return ExecutableExtensions.Contains(Path.GetExtension(filePath));
            // Simple Unix check: skip hidden files, assume others in PATH are exec
            return !Path.GetFileName(filePath).StartsWith(".");
        }
    }
}