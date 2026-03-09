using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UIElements;

namespace ChocoNegi.UnityTerminal
{
    public static class TerminalUtils
    {
        private static readonly Dictionary<string, string> AnsiColorMap = new Dictionary<string, string>
        {
            { "30", "000000" }, // Black
            { "31", "f48888" }, // Red
            { "32", "49e356" }, // Green
            { "33", "f2f277" }, // Yellow
            { "34", "5c5cff" }, // Blue
            { "35", "ff5cff" }, // Magenta
            { "36", "5cffff" }, // Cyan
            { "37", "ffffff" }  // White
        };

        private static readonly Regex _tagRegex = new(
            @"<[/]?(color|b|i|u)(=[^>]*)?>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);



        public static EventModifiers ControlActionKey =>
            (Application.platform == RuntimePlatform.OSXEditor ||
            Application.platform == RuntimePlatform.OSXPlayer)
            ? EventModifiers.Command
            : EventModifiers.Control;

        public static ParsedANSILog ParseAnsiToRichText(string input, string defaultHexColor)
        {
            if (string.IsNullOrEmpty(input))
                return default;

            // Pattern for ANSI: ESC [ <numbers> m
            // \x1b is the hex for the Escape character
            string pattern = @"\x1b\[([\d;]*)m";
            // Tracking state
            bool hasBold = false;
            bool hasUnderline = false;

            string outputHex = null;
            string converted = Regex.Replace(input, pattern, m =>
            {
                string rawCode = m.Groups[1].Value;

                // If the code is empty (like in [m), treat it as Reset ("0")
                string[] codes = string.IsNullOrEmpty(rawCode) ? new[] { "0" } : rawCode.Split(';');

                StringBuilder sb = GenericPool<StringBuilder>.Get();
                sb.Clear();
                foreach (var code in codes)
                {
                    if (code == "0" || string.IsNullOrEmpty(code)) // RESET
                    {
                        if (hasUnderline) { sb.Append("</u>"); hasUnderline = false; }
                        if (hasBold) { sb.Append("</b>"); hasBold = false; }
                    }
                    else if (code == "1") // BOLD
                    {
                        if (!hasBold) { sb.Append("<b>"); hasBold = true; }
                    }
                    else if (code == "4") // UNDERLINE
                    {
                        if (!hasUnderline) { sb.Append("<u>"); hasUnderline = true; }
                    }
                    else if (AnsiColorMap.TryGetValue(code, out outputHex)) // COLORS
                    {
                        // Do nothing, the "outputHex" will be used later
                    }
                }
                return FinalizeAndReleaseStringBuilder(sb);
            });

            // Cleanup dangling tags at the end of the line
            StringBuilder sb = GenericPool<StringBuilder>.Get();
            sb.Clear();
            sb.Append(converted);
            if (hasUnderline) sb.Append("</u>");
            if (hasBold) sb.Append("</b>");
            string finalString = sb.ToString();
            GenericPool<StringBuilder>.Release(sb);

            return new ParsedANSILog
            {
                Text = finalString,
                HexColor = outputHex ?? defaultHexColor
            };
        }

        public static Color HexToColor(string hex)
        {
            if (!hex.StartsWith("#"))
                hex = "#" + hex;
            ColorUtility.TryParseHtmlString(hex, out Color col);
            return col;
        }

        public static string ColorToHex(Color color)
        {
            return ColorUtility.ToHtmlStringRGB(color);
        }

        /// <summary>
        /// WARNING: the rich text parser of <see cref="Label"/> only support a maximum of 255 tags (255 open tags + 255 close tags)<br/>
        /// If you try to add more, it will throw an IndexOutOfRangeException.
        /// 1 way to bypass this limitation is to only use opening tag, without closing tag.
        /// For example, this will still give the expected result: 
        /// <color=red> Red <color=blue> Blue <color=green> Green <color=red> Red again
        /// </summary>
        public static string HighlightFirstOccurrence(string input, string filter, string baseHex, string highlightHex)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            StringBuilder sb = GenericPool<StringBuilder>.Get();
            sb.Clear();

            string baseTag = $"<color=#{baseHex}>";
            string highlightTag = $"<color=#{highlightHex}>";

            // If no filter, just defuse the whole string and return
            if (string.IsNullOrEmpty(filter))
            {
                sb.Append(baseTag);
                AppendDefused(sb, input, 0, input.Length);
                return FinalizeAndReleaseStringBuilder(sb);
            }

            int matchIdx = input.IndexOf(filter, StringComparison.OrdinalIgnoreCase);
            if (matchIdx != -1)
            {
                // Segment 1: Before Match
                sb.Append(baseTag);
                AppendDefused(sb, input, 0, matchIdx);

                // Segment 2: The Match (First occurrence)
                sb.Append(highlightTag);
                AppendDefused(sb, input, matchIdx, filter.Length);

                // Segment 3: After Match
                int afterIdx = matchIdx + filter.Length;
                int afterLen = input.Length - afterIdx;
                if (afterLen > 0)
                {
                    sb.Append(baseTag);
                    AppendDefused(sb, input, afterIdx, afterLen);
                }

                return FinalizeAndReleaseStringBuilder(sb);
            }

            // No match found: Defuse the raw input
            sb.Append(baseTag);
            AppendDefused(sb, input, 0, input.Length);
            return FinalizeAndReleaseStringBuilder(sb);
        }

        /// <summary>
        /// WARNING: the rich text parser of <see cref="Label"/> only support a maximum of 255 tags (255 open tags + 255 close tags)<br/>
        /// If you try to add more, it will throw an IndexOutOfRangeException.
        /// 1 way to bypass this limitation is to only use opening tag, without closing tag.
        /// For example, this will still give the expected result: 
        /// <color=red> Red <color=blue> Blue <color=green> Green <color=red> Red again
        /// </summary>
        public static string HighlightAllOccurrences(string input, string filter, string baseHex, string highlightHex)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            StringBuilder sb = GenericPool<StringBuilder>.Get();
            sb.Clear();

            int lastIdx = 0;
            int matchIdx;
            bool isCurrentlyHighlighted = false;
            string baseTag = $"<color=#{baseHex}>";
            string highlightTag = $"<color=#{highlightHex}>";

            sb.Append(baseTag);

            if (string.IsNullOrEmpty(filter))
            {
                AppendDefused(sb, input, 0, input.Length);
            }
            else
            {
                while ((matchIdx = input.IndexOf(filter, lastIdx, StringComparison.OrdinalIgnoreCase)) != -1)
                {
                    if (matchIdx > lastIdx)
                    {
                        if (isCurrentlyHighlighted)
                        {
                            sb.Append(baseTag);
                            isCurrentlyHighlighted = false;
                        }
                        AppendDefused(sb, input, lastIdx, matchIdx - lastIdx);
                    }

                    if (!isCurrentlyHighlighted)
                    {
                        sb.Append(highlightTag);
                        isCurrentlyHighlighted = true;
                    }

                    AppendDefused(sb, input, matchIdx, filter.Length);
                    lastIdx = matchIdx + filter.Length;
                }

                if (lastIdx < input.Length)
                {
                    if (isCurrentlyHighlighted) sb.Append(baseTag);
                    AppendDefused(sb, input, lastIdx, input.Length - lastIdx);
                }
            }

            return FinalizeAndReleaseStringBuilder(sb);
        }

        /// <summary>Use to avoid tag injection by the rich text parser</summary>
        private static void AppendDefused(StringBuilder sb, string text, int start, int count)
        {
            for (int i = start; i < start + count; i++)
            {
                char c = text[i];
                sb.Append(c);

                // If we just appended a '<', immediately follow it with a zero-width space.
                // This 'breaks' the parser's ability to read it as a tag (e.g., <\u200Ba...)
                if (c == '<')
                    sb.Append('\u200B');
            }
        }

        private static string FinalizeAndReleaseStringBuilder(StringBuilder sb)
        {
            string result = sb.ToString();
            GenericPool<StringBuilder>.Release(sb);
            return result;
        }

        /// <summary>This removes all tags like <color=#hex>, <b>, etc.</summary>
        public static string StripHtmlTags(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;
            return _tagRegex.Replace(input, string.Empty);
        }
    }
}