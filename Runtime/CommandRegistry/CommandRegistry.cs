using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ChocoNegi.UnityTerminal
{
    public class CommandRegistry
    {
        private readonly TerminalCommandTrie _trie;
        private readonly Dictionary<string, Texture2D> _mapCategoryToIcon;



        public CommandRegistry(TerminalCommandTrie trie)
        {
            _trie = trie;
            _mapCategoryToIcon = new();
        }

        public async Task FullRefresh(bool exportDebug = false)
        {
#if UNITY_EDITOR
            _trie.Clear();

            string[] guids = AssetDatabase.FindAssets($"t:{nameof(FetchCommandBaseHandler)}");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var handler = AssetDatabase.LoadAssetAtPath<FetchCommandBaseHandler>(path);

                if (handler == null || handler.ExcludeFromAutocomplete)
                    continue;

                if (handler.CategoryIcon != null
                && !_mapCategoryToIcon.ContainsKey(handler.CommandCategory))
                    _mapCategoryToIcon[handler.CommandCategory] = handler.CategoryIcon;

                IList<CommandSuggestion> commands = await handler.Fetch();
                if (commands == null)
                    continue;

                foreach (var cmd in commands)
                {
                    if (cmd.IsAlias)
                    {
                        _trie.AddAliasCommand(cmd.Command,
                                              cmd.AliasExpansion,
                                              cmd.Category,
                                              cmd.Description);
                        continue;
                    }

                    string[] parts = cmd.Command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                    if (parts.Length > 1)
                    {
                        // 1. Ensure the root node (e.g., "git") exists in the Trie
                        // This prevents AddDeepSubCommand from returning null on GetNode(path[0])
                        _trie.Insert(parts[0], cmd.Category, cmd.Description);

                        // 2. Add the full chain (e.g., "git" -> "remote" -> "add")
                        _trie.AddDeepSubCommand(new List<string>(parts), cmd.Category, cmd.Description);
                    }
                    else
                    {
                        // Standard single-word command
                        _trie.Insert(cmd.Command, cmd.Category, cmd.Description);
                    }
                }

                if (exportDebug)
                    Debug.Log($"<color=green>Fetched {commands.Count} commands from {handler.name}</color>");
            }

            if (exportDebug)
                _trie.ExportCommandMapToFile();
#endif
        }

        public Texture2D GetCategoryIcon(string category)
        {
            return _mapCategoryToIcon.TryGetValue(category, out var icon) ? icon : null;
        }
    }
}