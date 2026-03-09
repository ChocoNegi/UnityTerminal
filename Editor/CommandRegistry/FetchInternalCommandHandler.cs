using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;

namespace ChocoNegi.UnityTerminal.Editor
{
    [CreateAssetMenu(fileName = "InternalCommandHandler", menuName = "Unity Terminal/Fetch Command Handlers/Internal Commands")]
    public class FetchInternalCommandHandler : FetchCommandBaseHandler
    {
        public override async Task<IList<CommandSuggestion>> Fetch()
        {
            var suggestions = new List<CommandSuggestion>();

            // On Windows, 'help' returns the internal CMD commands.
            // On Mac/Linux, we'd typically use 'compgen -b' or 'man builtins'.
            string cmd = Application.platform == RuntimePlatform.WindowsEditor ? "cmd.exe" : "/bin/bash";
            string args = Application.platform == RuntimePlatform.WindowsEditor ? "/c help" : "-c \"help\"";

            string output = await RunShellCommandAsync(cmd, args);

            if (string.IsNullOrEmpty(output))
                return suggestions;

            // Regex for Windows 'help' output: Starts with uppercase word, followed by description
            // Example: "CD             Displays the name of or changes the current directory."
            var helpRegex = new Regex(@"^([A-Z0-9-]+)\s+(.*)$", RegexOptions.Multiline);
            var matches = helpRegex.Matches(output);

            foreach (Match m in matches)
            {
                string name = m.Groups[1].Value.Trim().ToLower();
                string desc = m.Groups[2].Value.Trim();

                // Filter out noise like "For more information..."
                if (name.Length < 2 || name == "for")
                    continue;

                suggestions.Add(new CommandSuggestion
                {
                    Command = name,
                    Description = desc,
                    Category = this.CommandCategory
                });
            }

            return suggestions;
        }

        private async Task<string> RunShellCommandAsync(string fileName, string args)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var startInfo = new ProcessStartInfo
                    {
                        FileName = fileName,
                        Arguments = args,
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    };
                    using var process = Process.Start(startInfo);
                    return process?.StandardOutput.ReadToEnd();
                }
                catch { return null; }
            });
        }
    }
}