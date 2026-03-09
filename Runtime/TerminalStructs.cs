using System;

namespace ChocoNegi.UnityTerminal
{
    // Serializable to preserve the data across domain reloads
    [Serializable]
    public struct LogEntry
    {
        public string Text;
        public string HexColor;
        public long TimeTicks;
        public DateTime Time
        {
            get => new(TimeTicks);
            set => TimeTicks = value.Ticks;
        }

        public int GroupId;
    }

    public struct LogGroup
    {
        public int GroupId;
        public string FullText;
        public string BgColorHex;
    }

    public struct ParsedANSILog
    {
        public string Text;
        public string HexColor;
    }

    public struct CommandSuggestion
    {
        public string Category;
        /// <summary>
        /// Can be either a command or an alias<br/>
        /// If the command is an alias, this will be the shortcut.<br/>
        /// e.g. For typing "g" can show this as "git", which is a command.
        /// For typing "gc-" can show this as "git commit -", which is an alias.
        /// </summary>
        public string Command;
        /// <summary>If the command is an alias, this will be the full command</summary>
        public string AliasExpansion;
        public string Description;

        public readonly bool IsAlias => !string.IsNullOrEmpty(AliasExpansion);

#if UNITY_EDITOR
        public override string ToString() => $"[{Category}] {Command} {AliasExpansion}";
#endif
    }
}