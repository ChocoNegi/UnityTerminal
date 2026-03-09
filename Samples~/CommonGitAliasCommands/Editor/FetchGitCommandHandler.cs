using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;

namespace ChocoNegi.UnityTerminal.Editor.Demo
{
    [CreateAssetMenu(fileName = "GitCommandHandler", menuName = "Unity Terminal/Fetch Command Handlers/Git Command")]
    public class FetchGitCommandHandler : FetchCommandBaseHandler
    {
        // Common commands worth probing for flags/subcommands
        private readonly string[] _priorityCommands =
        {
            "commit",
            "push",
            "pull",
            "checkout",
            "rebase",
            "reset",
            "status",
            "cherry-pick",
            "remote",
            "stash",
            "submodule",
            "branch",
            "log",
        };

        private readonly Dictionary<string, List<CommandSuggestion>> _manualOverrides = new()
        {
            { "remote", new List<CommandSuggestion> {
                new() { Command = "add", Description = "Add a new remote database", Category = "Git" },
                new() { Command = "rename", Description = "Rename a remote", Category = "Git" },
                new() { Command = "remove", Description = "Remove a remote", Category = "Git" },
                new() { Command = "set-url", Description = "Edit the URL of a remote", Category = "Git" },
                new() { Command = "-v", Description = "Show remote URLs", Category = "Git" }
            }},
            { "stash", new List<CommandSuggestion> {
                new() { Command = "push", Description = "Stash the current changes", Category = "Git" },
                new() { Command = "pop", Description = "Remove and apply the latest stash", Category = "Git" },
                new() { Command = "apply", Description = "Apply the latest stash (keep it in list)", Category = "Git" },
                new() { Command = "list", Description = "List all stashed changes", Category = "Git" },
                new() { Command = "drop", Description = "Remove a specific stash from the list", Category = "Git" },
                new() { Command = "clear", Description = "Remove all stashed changes", Category = "Git" }
            }},
            { "submodule", new List<CommandSuggestion> {
                new() { Command = "add", Description = "Add a new submodule to the project", Category = "Git" },
                new() { Command = "status", Description = "Show the status of submodules", Category = "Git" },
                new() { Command = "init", Description = "Initialize submodules", Category = "Git" },
                new() { Command = "update", Description = "Update submodules to latest commit", Category = "Git" },
                new() { Command = "foreach", Description = "Run a command in every submodule", Category = "Git" }
            }},
            { "branch", new List<CommandSuggestion> {
                new() { Command = "-a", Description = "List both remote-tracking and local branches", Category = "Git" },
                new() { Command = "-d", Description = "Delete a fully merged branch", Category = "Git" },
                new() { Command = "-D", Description = "Force delete a branch", Category = "Git" },
                new() { Command = "-m", Description = "Move/rename a branch", Category = "Git" },
                new() { Command = "-v", Description = "Show branch commit messages", Category = "Git" },
                new() { Command = "-r", Description = "Show remote branches", Category = "Git" },
                new() { Command = "-q", Description = "Suppress informational messages", Category = "Git" },
            }},
            { "log", new List<CommandSuggestion> {
                new() { Command = "--oneline", Description = "Show log with one line per commit", Category = "Git" },
                new() { Command = "--graph", Description = "Show history graph", Category = "Git" },
                new() { Command = "--all", Description = "Show history for all branches", Category = "Git" },
            }}
        };



        void OnEnable()
        {
            this.CommandCategory = "Git";
        }

        public override async Task<IList<CommandSuggestion>> Fetch()
        {
            var suggestions = new List<CommandSuggestion>();
            // 0. Add the "git" command itself
            suggestions.Add(new CommandSuggestion
            {
                Command = "git",
                Description = "Git is a fast, scalable, distributed revision control system with an unusually rich command set that provides both high-level operations and full access to internals.",
                Category = this.CommandCategory
            });

            // 1. Get the main command list
            string mainOutput = await RunGitCommandAsync("help -a");
            var commandRegex = new Regex(@"^\s{3,}([a-z0-9-]+)\s+(.*)$", RegexOptions.Multiline);
            var mainMatches = commandRegex.Matches(mainOutput);

            foreach (Match match in mainMatches)
            {
                string cmdName = match.Groups[1].Value.Trim();
                string desc = match.Groups[2].Value.Trim();

                // Add the base command
                suggestions.Add(new CommandSuggestion
                {
                    Command = $"git {cmdName}",
                    Description = desc,
                    Category = this.CommandCategory
                });
            }

            // 2. Deep Probe priority commands for flags/subcommands
            foreach (var cmd in _priorityCommands)
            {
                await ProbeForSubDetails(cmd, suggestions);
            }

            return suggestions;
        }

        private async Task ProbeForSubDetails(string rootCommand, List<CommandSuggestion> list)
        {
            // 1. Check for Manual Overrides (The "Gold Standard")
            if (_manualOverrides.TryGetValue(rootCommand, out var manualList))
            {
                foreach (var suggestion in manualList)
                    AddSuggestion(list, rootCommand, suggestion.Command, suggestion.Description);
                return; // Don't scrape if we have a manual list
            }

            // 2. Fallback to Automated Scraping (The "Probe")
            string helpOutput = await RunGitCommandAsync($"{rootCommand} -h");
            if (string.IsNullOrEmpty(helpOutput)) return;

            string[] lines = helpOutput.Split(new[] { "\n", "\r\n" }, StringSplitOptions.None);

            // Pattern 1: Flags (-m, --message)
            var flagRegex = new Regex(@"^\s*(-\w|--[\w-]+)(?:,\s*(-\w|--[\w-]+))?(.*)$");
            // Pattern 2: Subcommands (add, rename, set-url)
            // We look for 2-4 spaces of indentation followed by a word and then its description
            var subCmdRegex = new Regex(@"^\s{2,4}([a-z0-9-]+)\s+(.*)$");

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                string cmdPart;
                string remainder;
                string secondaryFlag = null;

                Match flagMatch = flagRegex.Match(line);
                Match subMatch = subCmdRegex.Match(line);

                if (flagMatch.Success)
                {
                    cmdPart = flagMatch.Groups[1].Value.Trim();
                    secondaryFlag = flagMatch.Groups[2].Success ? flagMatch.Groups[2].Value.Trim() : null;
                    remainder = flagMatch.Groups[3].Value.Trim();
                }
                else if (subMatch.Success)
                {
                    cmdPart = subMatch.Groups[1].Value.Trim();
                    remainder = subMatch.Groups[2].Value.Trim();

                    // Filter noise
                    if (cmdPart == "usage" || cmdPart == "options" || cmdPart == "git")
                        continue;
                }
                else
                {
                    continue;
                }

                string cleanDesc = CleanAndPeek(lines, ref i, remainder);

                AddSuggestion(list, rootCommand, cmdPart, cleanDesc);
                if (secondaryFlag != null)
                    AddSuggestion(list, rootCommand, secondaryFlag, cleanDesc);
            }
        }

        private string CleanAndPeek(string[] lines, ref int currentIndex, string remainder)
        {
            string desc = Regex.Replace(remainder, @"<[^>]+>|\[=[^\]]+\]", "").Trim();

            if (string.IsNullOrEmpty(desc) && currentIndex + 1 < lines.Length)
            {
                string nextLine = lines[currentIndex + 1].Trim();
                if (!string.IsNullOrEmpty(nextLine) && !nextLine.StartsWith("-"))
                {
                    desc = nextLine;
                    currentIndex++;
                }
            }
            return string.IsNullOrEmpty(desc) ? "Git command option" : desc;
        }

        private void AddSuggestion(List<CommandSuggestion> list, string root, string flag, string desc)
        {
            list.Add(new CommandSuggestion
            {
                Command = $"git {root} {flag}",
                Description = desc,
                Category = "Git"
            });
        }

        private async Task<string> RunGitCommandAsync(string args)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var startInfo = new ProcessStartInfo
                    {
                        FileName = "git",
                        Arguments = args,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true, // Git -h often outputs to StandardError
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    };
                    using var process = Process.Start(startInfo);
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    return string.IsNullOrEmpty(output) ? error : output;
                }
                catch { return null; }
            });
        }
    }
}