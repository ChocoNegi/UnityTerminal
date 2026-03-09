using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace ChocoNegi.UnityTerminal
{
    [CreateAssetMenu(fileName = "FetchForCategoryOnlyHandler", menuName = "Unity Terminal/Fetch Command Handlers/Category Handler")]
    /// <summary>This handler is only used to set icon for category.</summary>
    public class FetchForCategoryOnlyHandler : FetchCommandBaseHandler
    {
        public override Task<IList<CommandSuggestion>> Fetch()
        {
            return Task.FromResult<IList<CommandSuggestion>>(null);
        }
    }
}