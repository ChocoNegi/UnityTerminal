using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace ChocoNegi.UnityTerminal.Editor.Demo
{
    [CreateAssetMenu(fileName = "GitCommonAliasCommandHandler", menuName = "Unity Terminal/Fetch Command Handlers/Git Alias Command")]
    public class FetchGitAliasCommandHandler : FetchCommandBaseHandler
    {
        public override Task<IList<CommandSuggestion>> Fetch()
        {
            List<CommandSuggestion> _commonAliases = new()
            {
                new() { Command = "gs", AliasExpansion = "git status", Category = "Git" },
                new() { Command = "gc", AliasExpansion = "git commit", Category = "Git" },
                new() { Command = "gc-m", AliasExpansion = "git commit -m", Category = "Git" },
                new() { Command = "gl", AliasExpansion = "git log", Category = "Git" },
                new() { Command = "gl-1l", AliasExpansion = "git log --oneline", Category = "Git" },
                new() { Command = "gd", AliasExpansion = "git diff", Category = "Git" },
                new() { Command = "gds", AliasExpansion = "git diff --staged", Category = "Git" },
                new() { Command = "gb", AliasExpansion = "git branch", Category = "Git" },
                new() { Command = "gco", AliasExpansion = "git checkout", Category = "Git" },
                new() { Command = "gf", AliasExpansion = "git fetch", Category = "Git" },
                new() { Command = "gp", AliasExpansion = "git push", Category = "Git" },
                new() { Command = "gpl", AliasExpansion = "git pull", Category = "Git" },
                new() { Command = "gcl", AliasExpansion = "git clone", Category = "Git" },
                new() { Command = "gr", AliasExpansion = "git remote", Category = "Git" },
                new() { Command = "grs", AliasExpansion = "git reset", Category = "Git" },
            };

            return Task.FromResult<IList<CommandSuggestion>>(_commonAliases);
        }
    }
}