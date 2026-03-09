using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChocoNegi.UnityTerminal.Editor
{
    public static class TerminalSettings
    {
        private const string PREFIX = "UnityTerminal_";

        public static string GetKeyOfSetting(ETerminalSettings setting) => PREFIX + setting.ToString();

        private static bool _isInputAtTop;
        private static string _normalColorHex;
        private static string _errorColorHex;
        private static string _enteredCommandColorHex;
        private static string _fontPath;
        private static int _fontSize;
        private static FontDefinition? _cachedFontDefinition;
        private static bool _showTimestamps;
        private static string _timestampsColorHex;
        private static string _blockColorDarkHex;
        private static string _blockColorLightHex;
        private static string _highlightColorHex;
        private static int _suggestionDisplayItemCount;
        private static bool _isSearchOptionFindAll;



        // Static constructor to load values once on domain load
        static TerminalSettings()
        {
            _isInputAtTop = EditorPrefs.GetBool(GetKeyOfSetting(ETerminalSettings.CommandInputAtTop), false);
            _normalColorHex = EditorPrefs.GetString(GetKeyOfSetting(ETerminalSettings.NormalColorHex), "FFFFFF");
            _errorColorHex = EditorPrefs.GetString(GetKeyOfSetting(ETerminalSettings.ErrorColorHex), "FF6969");
            _enteredCommandColorHex = EditorPrefs.GetString(GetKeyOfSetting(ETerminalSettings.EnteredCommandColorHex), "00FFFF");
            _fontPath = EditorPrefs.GetString(GetKeyOfSetting(ETerminalSettings.FontPath), PathUtils.ResolveAssetRelativePath("Editor/StyleSheets/Fonts/RobotoMono-Regular.ttf"));
            _fontSize = EditorPrefs.GetInt(GetKeyOfSetting(ETerminalSettings.FontSize), 14);
            _showTimestamps = EditorPrefs.GetBool(GetKeyOfSetting(ETerminalSettings.ShowTimestamps), true);
            _timestampsColorHex = EditorPrefs.GetString(GetKeyOfSetting(ETerminalSettings.TimestampsColorHex), "666666");
            _blockColorDarkHex = EditorPrefs.GetString(GetKeyOfSetting(ETerminalSettings.BlockColorDark), "383838");
            _blockColorLightHex = EditorPrefs.GetString(GetKeyOfSetting(ETerminalSettings.BlockColorLight), "3F3F3F");
            _highlightColorHex = EditorPrefs.GetString(GetKeyOfSetting(ETerminalSettings.HighlightColorHex), "FF0000");
            _suggestionDisplayItemCount = EditorPrefs.GetInt(GetKeyOfSetting(ETerminalSettings.SuggestionDisplayItemCount), 6);
        }

        public static bool IsInputAtTop
        {
            get => _isInputAtTop;
            set { _isInputAtTop = value; EditorPrefs.SetBool(GetKeyOfSetting(ETerminalSettings.CommandInputAtTop), value); }
        }

        public static string NormalColorHex
        {
            get => _normalColorHex;
            set { _normalColorHex = value.Replace("#", ""); EditorPrefs.SetString(GetKeyOfSetting(ETerminalSettings.NormalColorHex), _normalColorHex); }
        }

        public static Color NormalColor
        {
            get => ColorUtility.TryParseHtmlString("#" + NormalColorHex, out Color col) ? col : Color.white;
            set => NormalColorHex = ColorUtility.ToHtmlStringRGB(value);
        }

        public static string ErrorColorHex
        {
            get => _errorColorHex;
            set { _errorColorHex = value.Replace("#", ""); EditorPrefs.SetString(GetKeyOfSetting(ETerminalSettings.ErrorColorHex), _errorColorHex); }
        }

        public static Color ErrorColor
        {
            get => ColorUtility.TryParseHtmlString("#" + ErrorColorHex, out Color col) ? col : Color.red;
            set => ErrorColorHex = ColorUtility.ToHtmlStringRGB(value);
        }

        public static string EnteredCommandColorHex
        {
            get => _enteredCommandColorHex;
            set { _enteredCommandColorHex = value.Replace("#", ""); EditorPrefs.SetString(GetKeyOfSetting(ETerminalSettings.EnteredCommandColorHex), _enteredCommandColorHex); }
        }

        public static Color EnteredCommandColor
        {
            get => ColorUtility.TryParseHtmlString("#" + EnteredCommandColorHex, out Color col) ? col : Color.cyan;
            set => EnteredCommandColorHex = ColorUtility.ToHtmlStringRGB(value);
        }

        public static string FontPath
        {
            get => EditorPrefs.GetString(GetKeyOfSetting(ETerminalSettings.FontPath), _fontPath);
            set
            {
                _fontPath = value;
                EditorPrefs.SetString(GetKeyOfSetting(ETerminalSettings.FontPath), value);
                _cachedFontDefinition = null;
            }
        }

        public static StyleFontDefinition Font
        {
            get
            {
                if (_cachedFontDefinition.HasValue)
                    return _cachedFontDefinition.Value;

                var fontAsset = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
                _cachedFontDefinition = fontAsset != null ? FontDefinition.FromFont(fontAsset) : default;
                return _cachedFontDefinition.Value;
            }
        }

        public static int FontSize
        {
            get => _fontSize;
            set { _fontSize = value; EditorPrefs.SetInt(GetKeyOfSetting(ETerminalSettings.FontSize), value); }
        }

        public static bool ShowTimestamps
        {
            get => _showTimestamps;
            set { _showTimestamps = value; EditorPrefs.SetBool(GetKeyOfSetting(ETerminalSettings.ShowTimestamps), value); }
        }

        public static string TimestampsColorHex
        {
            get => _timestampsColorHex;
            set { _timestampsColorHex = value.Replace("#", ""); EditorPrefs.SetString(GetKeyOfSetting(ETerminalSettings.TimestampsColorHex), _timestampsColorHex); }
        }

        public static Color TimestampsColor
        {
            get => ColorUtility.TryParseHtmlString("#" + TimestampsColorHex, out Color col) ? col : Color.gray;
            set => TimestampsColorHex = ColorUtility.ToHtmlStringRGB(value);
        }

        public static string BlockColorDarkHex
        {
            get => _blockColorDarkHex;
            set { _blockColorDarkHex = value.Replace("#", ""); EditorPrefs.SetString(GetKeyOfSetting(ETerminalSettings.BlockColorDark), _blockColorDarkHex); }
        }

        public static string BlockColorLightHex
        {
            get => _blockColorLightHex;
            set { _blockColorLightHex = value.Replace("#", ""); EditorPrefs.SetString(GetKeyOfSetting(ETerminalSettings.BlockColorLight), _blockColorLightHex); }
        }

        public static Color BlockColorDark
        {
            get => ColorUtility.TryParseHtmlString("#" + BlockColorDarkHex, out Color col) ? col : Color.black;
            set => BlockColorDarkHex = ColorUtility.ToHtmlStringRGB(value);
        }

        public static Color BlockColorLight
        {
            get => ColorUtility.TryParseHtmlString("#" + BlockColorLightHex, out Color col) ? col : Color.gray;
            set => BlockColorLightHex = ColorUtility.ToHtmlStringRGB(value);
        }

        public static string HighlightColorHex
        {
            get => _highlightColorHex;
            set { _highlightColorHex = value.Replace("#", ""); EditorPrefs.SetString(GetKeyOfSetting(ETerminalSettings.HighlightColorHex), _highlightColorHex); }
        }

        public static Color HighlightColor
        {
            get => ColorUtility.TryParseHtmlString("#" + HighlightColorHex, out Color col) ? col : Color.yellow;
            set => HighlightColorHex = ColorUtility.ToHtmlStringRGB(value);
        }

        public static int SuggestionDisplayItemCount
        {
            get => _suggestionDisplayItemCount;
            set { _suggestionDisplayItemCount = value; EditorPrefs.SetInt(GetKeyOfSetting(ETerminalSettings.SuggestionDisplayItemCount), value); }
        }

        public static bool IsSearchOptionFindAll
        {
            get => _isSearchOptionFindAll;
            set { _isSearchOptionFindAll = value; EditorPrefs.SetBool(GetKeyOfSetting(ETerminalSettings.SearchOptionFindAll), value); }
        }
    }
}