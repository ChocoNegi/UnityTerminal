using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace ChocoNegi.UnityTerminal
{
    public abstract class FetchCommandBaseHandler : ScriptableObject
    {
        public string CommandCategory;
        public Texture2D CategoryIcon;
        public bool ExcludeFromAutocomplete;

        public abstract Task<IList<CommandSuggestion>> Fetch();
    }
}