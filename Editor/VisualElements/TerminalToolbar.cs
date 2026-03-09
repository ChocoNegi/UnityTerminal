using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChocoNegi.UnityTerminal.Editor
{
    public class TerminalToolbar : Toolbar
    {
        private Label _searchMatchedCountLabel;
        private ToolbarSearchField _searchField;
        private ToolbarToggle _toggleSearchFindAll;

        public event Action<ETerminalSettings> OnSettingsChanged;
        public event Action<ETerminalToolbarCommands> OnToolbarCommandSelected;



        public TerminalToolbar()
        {
            this.AddClasses("toolbar");

            var btnSettings = new ToolbarButton(ShowSettings) { text = "Settings" };
            btnSettings.style.alignSelf = Align.Center;
            var btnHelp = new ToolbarButton(ShowHelp) { text = "Help" };
            btnHelp.style.alignSelf = Align.Center;

            _toggleSearchFindAll = new ToolbarToggle
            {
                text = "Find All Occurrences",
                tooltip = "Toggle between finding the first match or every match.",
                value = TerminalSettings.IsSearchOptionFindAll
            };
            _toggleSearchFindAll.style.alignSelf = Align.Center;
            _toggleSearchFindAll.RegisterValueChangedCallback(OnSearchOption_Changed);
            _toggleSearchFindAll.AddToClassList("hidden");

            _searchField = new ToolbarSearchField();
            _searchField.AddToClassList("toolbar-search");
            _searchField.AddToClassList("hidden");
            _searchField.viewDataKey = "ToolbarSearchField";

            _searchMatchedCountLabel = new Label { text = string.Empty };
            _searchMatchedCountLabel.style.paddingTop = 4;
            _searchMatchedCountLabel.AddToClassList("hidden");

            Add(btnSettings);
            Add(btnHelp);
            Add(_toggleSearchFindAll);
            Add(_searchField);
            Add(_searchMatchedCountLabel);
        }

        private void OnSearchOption_Changed(ChangeEvent<bool> evt)
        {
            TerminalSettings.IsSearchOptionFindAll = evt.newValue;
            OnSettingsChanged?.Invoke(ETerminalSettings.SearchOptionFindAll);
        }

        private void ShowSettings()
        {
            GenericMenu menu = new();
            menu.AddItem(new GUIContent("Show Timestamps"), TerminalSettings.ShowTimestamps, () =>
            {
                TerminalSettings.ShowTimestamps = !TerminalSettings.ShowTimestamps;
                OnSettingsChanged?.Invoke(ETerminalSettings.ShowTimestamps);
            });
            menu.AddItem(new GUIContent("Input Position/Top"), TerminalSettings.IsInputAtTop, () =>
            {
                TerminalSettings.IsInputAtTop = true;
                OnSettingsChanged?.Invoke(ETerminalSettings.CommandInputAtTop);
            });
            menu.AddItem(new GUIContent("Input Position/Bottom"), !TerminalSettings.IsInputAtTop, () =>
            {
                TerminalSettings.IsInputAtTop = false;
                OnSettingsChanged?.Invoke(ETerminalSettings.CommandInputAtTop);
            });
            menu.AddItem(new GUIContent("Clear Command History"), false, () =>
            {
                OnToolbarCommandSelected?.Invoke(ETerminalToolbarCommands.ClearCommandHistory);
            });
            menu.ShowAsContext();
        }

        private void ShowHelp()
        {
            EditorUtility.DisplayDialog("Help", "Tab/Enter: Auto-complete\nCtrl+F: Toggle Search\nCtrl+L: Clear Log\nCtrl+C: Cancel Running Command\nCtrl+Shift+C: Copy selection\nUp/Down Arrow: History\nCtrl+Up/Down Arrow/Home/End/PgUp/PgDown: Scroll\nCtrl+Q: Quit", "Got it");
        }

        public bool RegisterValueChangedCallback(EventCallback<ChangeEvent<string>> callback)
        {
            return _searchField.RegisterValueChangedCallback(callback);
        }

        public void ToggleSearchField()
        {
            if (IsSearchFieldVisible()
            && _searchField.focusController.focusedElement != _searchField)
            {
                FocusSearchField();
                return;
            }

            _toggleSearchFindAll.ToggleInClassList("hidden");
            _searchField.ToggleInClassList("hidden");
            _searchMatchedCountLabel.ToggleInClassList("hidden");
            if (!IsSearchFieldVisible())
            {
                _searchField.value = string.Empty;
                _searchMatchedCountLabel.text = string.Empty;
            }
        }

        public bool IsSearchFieldVisible() => !_searchField.ClassListContains("hidden");

        public void FocusSearchField() => _searchField.Focus();

        public void ShowMatchedCountLabel(string filter, int count)
        {
            _searchMatchedCountLabel.text = string.IsNullOrEmpty(filter)
                                          ? string.Empty
                                          : $"Found {count} matching groups";
        }
    }
}