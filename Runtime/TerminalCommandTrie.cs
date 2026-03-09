using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace ChocoNegi.UnityTerminal
{
    public class TerminalCommandTrie
    {
        private class Node
        {
            public Dictionary<char, Node> Children;
            public bool IsEndOfWord;
            public string FullWord;
            public string Description;
            public string AliasExpansion; // "gc" -> "git commit"
            public string Category;

            // Recursive subcommands: e.g., 'git' -> 'remote' -> 'add'
            public Dictionary<string, Node> SubCommandNodes;

            public Node GetOrCreateChild(char c)
            {
                Children ??= new Dictionary<char, Node>();
                if (!Children.TryGetValue(c, out var child))
                {
                    child = new Node();
                    Children[c] = child;
                }
                return child;
            }
        }

        private readonly Node _root = new();
        private List<CommandSuggestion> results = new();
        private HashSet<string> _seenCommands = new();  // Prevents duplicate command suggestions



        public void Insert(string word, string category = "", string description = "")
        {
            if (string.IsNullOrEmpty(word))
                return;

            var current = _root;
            string lowered = word.ToLower();
            foreach (var c in lowered)
            {
                current = current.GetOrCreateChild(c);
            }

            // Avoid inserting duplicate words
            if (current.IsEndOfWord)
                return;

            current.IsEndOfWord = true;
            current.FullWord = word;
            current.Category = category;
            current.Description = description;
        }

        public void AddDeepSubCommand(List<string> path, string category = "", string description = "")
        {
            if (path == null || path.Count < 2)
            {
                Debug.Log("Invalid path. Must have at least 2 parts, including the root.");
                return;
            }

            Node current = GetNode(path[0]);
            if (current == null)
            {
                Debug.Log($"Could not find root node for {path[0]}");
                return;
            }

            for (int i = 1; i < path.Count; i++)
            {
                current.SubCommandNodes ??= new Dictionary<string, Node>();
                string subName = path[i];

                if (!current.SubCommandNodes.TryGetValue(subName, out var nextNode))
                {
                    nextNode = new Node { FullWord = subName };
                    current.SubCommandNodes[subName] = nextNode;
                }
                current = nextNode;
            }

            current.Category = category;
            current.Description = description;
        }

        private Node GetNode(string prefix)
        {
            var current = _root;
            string lowered = prefix.ToLower();
            foreach (var c in lowered)
            {
                if (current.Children == null || !current.Children.TryGetValue(c, out current))
                    return null;
            }
            return current;
        }

        public List<CommandSuggestion> GetSmartSuggestions(string input, string currentDirectory)
        {
            results.Clear();
            if (string.IsNullOrWhiteSpace(input))
                return results;

            string[] parts = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            bool endsWithSpace = input.EndsWith(" ");

            // 1. Internal Context Expansion (for deep navigation)
            // This allows typing "gc-m" to behave like "git commit -m"
            Node firstWordNode = GetNode(parts[0]);
            string effectiveInput = input;
            string[] effectiveParts = parts;

            if (firstWordNode != null && !string.IsNullOrEmpty(firstWordNode.AliasExpansion))
            {
                string remainder = (parts.Length > 1 || endsWithSpace) ? input.Substring(parts[0].Length) : "";
                effectiveInput = firstWordNode.AliasExpansion + remainder;
                effectiveParts = effectiveInput.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            }

            // 2. Handle Directory Search (cd)
            if (effectiveInput.StartsWith("cd ", StringComparison.OrdinalIgnoreCase))
                return GetDirectorySuggestionsManual(effectiveInput.Substring(3), currentDirectory);

            // 3. Zone: First Word Suggestions (Binaries & Aliases)
            // This is where your "g", "gc", and "gc-" logic lives.
            if (parts.Length == 1 && !endsWithSpace)
            {
                var matches = GetMatchesManual(parts[0]);
                _seenCommands.Clear();

                for (int i = 0; i < matches.Count; i++)
                {
                    Node mNode = GetNode(matches[i]);
                    if (mNode == null)
                        continue;

                    bool isAlias = !string.IsNullOrEmpty(mNode.AliasExpansion);
                    string suggestionText = isAlias ? matches[i] : mNode.FullWord;

                    // Only add unique expansion results to the list
                    if (_seenCommands.Add(suggestionText))
                    {
                        results.Add(new CommandSuggestion
                        {
                            Category = mNode.Category,
                            Command = suggestionText,
                            AliasExpansion = mNode.AliasExpansion,
                            Description = string.IsNullOrEmpty(mNode.Description)
                                          ? $"Alias ({mNode.FullWord})"
                                          : mNode.Description
                        });
                    }
                }
            }
            else
            {
                // 4. Zone: Subcommand Search
                // We walk the tree based on the effectiveParts (expanded aliases)
                Node currentNode = GetNode(effectiveParts[0]);
                if (currentNode == null)
                    return results;

                int depthLimit = endsWithSpace ? effectiveParts.Length : effectiveParts.Length - 1;

                for (int i = 1; i < depthLimit; i++)
                {
                    if (currentNode.SubCommandNodes != null && currentNode.SubCommandNodes.TryGetValue(effectiveParts[i], out var nextNode))
                        currentNode = nextNode;
                    else return results;
                }

                string query = endsWithSpace ? "" : effectiveParts[effectiveParts.Length - 1];
                if (currentNode.SubCommandNodes != null)
                {
                    // 1st pass: Exact Match (higher priority)
                    foreach (var kvp in currentNode.SubCommandNodes)
                    {
                        if (kvp.Key.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                        {
                            results.Add(new CommandSuggestion
                            {
                                Category = kvp.Value.Category,
                                Command = kvp.Key,
                                Description = kvp.Value.Description
                            });
                        }
                    }

                    // 2nd pass: Fuzzy Match
                    foreach (var kvp in currentNode.SubCommandNodes)
                    {
                        if (kvp.Key.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (IsFuzzyMatch(query, kvp.Key))
                        {
                            results.Add(new CommandSuggestion
                            {
                                Category = kvp.Value.Category,
                                Command = kvp.Key,
                                Description = kvp.Value.Description
                            });
                        }
                    }
                }
            }

            return results;
        }

        private List<string> GetMatchesManual(string prefix)
        {
            List<string> matches = new List<string>();
            var startNode = GetNode(prefix);
            if (startNode != null)
            {
                CollectAllWords(startNode, matches);
            }
            return matches;
        }

        private void CollectAllWords(Node node, List<string> results)
        {
            if (node.IsEndOfWord)
                results.Add(node.FullWord);
            if (node.Children == null)
                return;

            foreach (var child in node.Children.Values)
            {
                CollectAllWords(child, results);
            }
        }

        private List<CommandSuggestion> GetDirectorySuggestionsManual(string query, string currentDir)
        {
            results.Clear();
            try
            {
                // Tilde expansion
                if (query.StartsWith("~"))
                {
                    string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    query = home + query.Substring(1);
                }

                // Handle special "dots folder" ONLY if they match the query 
                // OR if the query is empty (user just typed 'cd ')
                if (string.IsNullOrEmpty(query) || ".".StartsWith(query))
                    results.Add(new CommandSuggestion
                    {
                        Category = TerminalConstants.CATEGORY_DIRECTORY,
                        Command = ".",
                        Description = "Current Directory"
                    });
                if (string.IsNullOrEmpty(query) || "..".StartsWith(query))
                    results.Add(new CommandSuggestion
                    {
                        Category = TerminalConstants.CATEGORY_DIRECTORY,
                        Command = "..",
                        Description = "Parent Directory"
                    });

                DirectoryInfo di = new DirectoryInfo(currentDir);
                DirectoryInfo[] dirs = di.GetDirectories();

                for (int i = 0; i < dirs.Length; i++)
                {
                    if (dirs[i].Name.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                    {
                        results.Add(new CommandSuggestion
                        {
                            Category = TerminalConstants.CATEGORY_DIRECTORY,
                            Command = dirs[i].Name,
                            Description = "Directory"
                        });
                    }
                }
            }
            catch { }
            return results;
        }

        private bool IsFuzzyMatch(string query, string target)
        {
            if (string.IsNullOrEmpty(query))
                return true;
            if (query.Length > target.Length)
                return false;

            int queryIdx = 0;
            int targetIdx = 0;

            string qLower = query.ToLower();
            string tLower = target.ToLower();

            while (queryIdx < qLower.Length && targetIdx < tLower.Length)
            {
                if (qLower[queryIdx] == tLower[targetIdx])
                {
                    queryIdx++;
                }
                targetIdx++;
            }

            return queryIdx == qLower.Length;
        }

        public void AddAliasCommand(string shortcut, string fullCommand, string category, string description)
        {
            Insert(shortcut,
                   category: category,
                   description: description);
            Node n = GetNode(shortcut);
            if (n != null)
            {
                n.AliasExpansion = fullCommand;
                n.Category = category;
            }
        }

        public void Clear() => _root.Children?.Clear();



        #region Export Pretty Trie to File
        public void ExportCommandMapToFile(string fileName = "CommandMap.txt")
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== Terminal Command Map ===");
            sb.AppendLine($"Generated: {DateTime.Now}");
            // Updated Legend to include Category
            sb.AppendLine("Legend: [B] = Binary, [+] = Subcommand, [A] = Alias, [Category: category]");
            sb.AppendLine("---------------------------------------");

            CollectAndPrintBinaries(_root, 0, sb);

            string path = Path.Combine(Application.dataPath, "..", fileName);
            File.WriteAllText(path, sb.ToString());

            Debug.Log($"<color=cyan>Command Map exported to: {path}</color>");
        }

        private void CollectAndPrintBinaries(Node node, int indent, StringBuilder sb)
        {
            if (node.IsEndOfWord)
            {
                for (int i = 0; i < indent; i++) sb.Append("    ");

                string typeTag = string.IsNullOrEmpty(node.AliasExpansion) ? "[B]" : "[A]";
                string aliasInfo = string.IsNullOrEmpty(node.AliasExpansion) ? "" : $" -> {node.AliasExpansion}";

                // Added Category formatting here: {Category}
                string categoryTag = string.IsNullOrEmpty(node.Category) ? "{None}" : $"{node.Category}";

                sb.AppendLine($"└── {typeTag} {node.FullWord}{aliasInfo} [Category: {categoryTag}] (Desc: {node.Description ?? ""})");

                if (node.SubCommandNodes != null)
                {
                    foreach (var sub in node.SubCommandNodes)
                    {
                        PrintCleanSubtree(sub.Value, indent + 1, sub.Key, sb);
                    }
                }
            }

            if (node.Children != null)
            {
                foreach (var child in node.Children.Values)
                {
                    CollectAndPrintBinaries(child, indent, sb);
                }
            }
        }

        private void PrintCleanSubtree(Node node, int indent, string commandName, StringBuilder sb)
        {
            for (int i = 0; i < indent; i++) sb.Append("    ");

            string aliasInfo = string.IsNullOrEmpty(node.AliasExpansion) ? "" : $" -> {node.AliasExpansion}";

            // Added Category formatting here as well for Subcommands
            string categoryTag = string.IsNullOrEmpty(node.Category) ? "{None}" : $"{node.Category}";

            sb.AppendLine($"└── [+] {commandName}{aliasInfo} [Category: {categoryTag}] (Desc: {node.Description ?? ""})");

            if (node.SubCommandNodes != null)
            {
                foreach (var sub in node.SubCommandNodes)
                {
                    PrintCleanSubtree(sub.Value, indent + 1, sub.Key, sb);
                }
            }
        }
        #endregion Export Pretty Trie to File
    }
}