using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChocoNegi.UnityTerminal.Editor
{
    public class UnityTerminal : EditorWindow
    {
        #region STATE
        private List<LogEntry> _fullLog = new();
        private List<LogGroup> _processedLogGroups = new();
        private List<string> _commandHistory = new();
        private TerminalCommandTrie _trie = new();
        private TerminalProcessHandler _processHandler = new();
        private CommandRegistry _commandRegistry;
        private StringBuilder _sb = new();

        private int _historyIndex = -1;
        private string _currentFilter = "";
        private int _currentLogGroupId = 0;
        private string _currentDirectory = Directory.GetCurrentDirectory();
        #endregion STATE

        #region UI
        private VisualElement _root;
        private VisualElement _logRootContainer;
        private CommandInputArea _commandInputArea;
        private AutocompletePanel _autocomplete;
        private TerminalToolbar _terminalToolbar;
        private ConsolePanel _consolePanel;
        private ScrollView _scrollView;
        #endregion UI



        [MenuItem("Window/Unity Terminal _F1")]
        public static void ShowWindow() => GetWindow<UnityTerminal>("Unity Terminal");

        void OnDisable()
        {
            _currentFilter = string.Empty;
            _processHandler.Dispose();
        }

        public void CreateGUI()
        {
            _root = rootVisualElement;
            _root.AddStyleSheet(
                "UnityTerminal.uss",
                "TerminalToolbar.uss",
                "AutocompletePanel.uss"
            );
            _root.focusable = true;
            // GLOBAL SHORTCUTS: TrickleDown ensures we catch this before focus-specific logic
            _root.RegisterCallback<KeyDownEvent>(OnGlobalHotkey_KeyDown, TrickleDown.TrickleDown);

            InitTerminalProcessHandler();
            FetchCommands();
            BuildLayout();
        }

        private void InitTerminalProcessHandler()
        {
            _processHandler.CurrentDirectory = _currentDirectory;
        }

        private void FetchCommands()
        {
            _commandRegistry ??= new(_trie);

            // We actually don't need to wait for this to finish
            // Cuz the command can still run even if the autocomplete is still loading
            _ = _commandRegistry.FullRefresh(exportDebug: false);
        }

        private void BuildLayout()
        {
            _root.Clear();

            AddToolbar();
            AddLogView();
            AddCommandInputArea();
            AddAutocompletePanel();
            AssembleUI();

            _root.schedule.Execute(() => _commandInputArea.Focus()).ExecuteLater(100);
            RefreshLogUI();


            void AddToolbar()
            {
                _terminalToolbar = new();
                _terminalToolbar.RegisterValueChangedCallback(OnSearchField_Changed);
                _terminalToolbar.OnSettingsChanged += OnSettings_Changed;
                _terminalToolbar.OnToolbarCommandSelected += OnToolbar_CommandSelected;
            }

            void AddLogView()
            {
                _consolePanel = new ConsolePanel(_processedLogGroups);
                _scrollView = _consolePanel.Q<ScrollView>();

                _logRootContainer = new VisualElement();
                _logRootContainer.AddClasses("log-container");
                _logRootContainer.Add(_consolePanel);
            }

            void AddCommandInputArea()
            {
                _commandInputArea = new CommandInputArea();
                _commandInputArea.AddClasses("input-container");
                // Registering on the input field with TrickleDown to stop default Tab/Enter behavior
                _commandInputArea.RegisterInputFieldCallback<KeyDownEvent>(OnCommandInputField_KeyDown, TrickleDown.TrickleDown);
                _commandInputArea.RegisterValueChangedCallback(OnCommandInputField_ValueChanged);
            }

            void AddAutocompletePanel()
            {
                _autocomplete = new AutocompletePanel(_commandRegistry);
                _autocomplete.BindTo(_commandInputArea.InputField);
                _autocomplete.SuggestionDisplayItemCount = TerminalSettings.SuggestionDisplayItemCount;
                _autocomplete.OnItemSelectionChanged += OnAutocomplete_ItemSelectionChanged;
                _autocomplete.OnSuggestionAccepted += OnAutocomplete_SuggestionAccepted;
            }

            void AssembleUI()
            {
                _root.Add(_terminalToolbar);
                if (TerminalSettings.IsInputAtTop)
                {
                    _root.Add(_commandInputArea);
                    _root.Add(_logRootContainer);
                }
                else
                {
                    _root.Add(_logRootContainer);
                    _root.Add(_commandInputArea);
                }
                _root.Add(_autocomplete);
            }
        }

        private void OnSettings_Changed(ETerminalSettings settings)
        {
            switch (settings)
            {
                case ETerminalSettings.CommandInputAtTop:
                    BuildLayout();
                    break;

                case ETerminalSettings.ShowTimestamps:
                    RefreshLogUI();
                    break;

                case ETerminalSettings.SearchOptionFindAll:
                    RefreshLogUI();
                    break;
            }
        }

        private void OnToolbar_CommandSelected(ETerminalToolbarCommands command)
        {
            switch (command)
            {
                case ETerminalToolbarCommands.ClearCommandHistory:
                    _commandHistory.Clear();
                    _historyIndex = -1;
                    break;
            }
        }

        private void OnSearchField_Changed(ChangeEvent<string> evt)
        {
            _currentFilter = evt.newValue;

            // Stop any pending refresh
            EditorApplication.delayCall -= RefreshLogUI;
            // Wait a few milliseconds before refreshing so it doesn't lag while typing
            EditorApplication.delayCall += RefreshLogUI;
        }

        private void OnGlobalHotkey_KeyDown(KeyDownEvent e)
        {
            // F1: Re-focus command input field
            if (e.keyCode == KeyCode.F1)
            {
                _commandInputArea.Focus();
                ConsumeEvent(e);
            }

            // e.modifiers is a bitmask
            if ((e.modifiers & TerminalUtils.ControlActionKey) != 0)
            {
                switch (e.keyCode)
                {
                    // Ctrl+F - Toggle Search
                    case KeyCode.F:
                        ToggleSearch(e);
                        break;

                    // Ctrl+L - Clear screen
                    case KeyCode.L:
                        ClearScreen(e);
                        break;

                    case KeyCode.C:
                        // Ctrl+C - Kill Process (No Shift)
                        if (!e.shiftKey)
                            KillRunningProcess(e);
                        // Ctrl + Shift + C: Copy selection
                        else
                            CopySelection(e);
                        break;

                    // Ctrl+Q: Close terminal
                    case KeyCode.Q:
                        Close();
                        ConsumeEvent(e);
                        break;
                }

                NavigateThroughConsole(e);
            }
        }

        private void ToggleSearch(KeyDownEvent e)
        {
            _terminalToolbar.ToggleSearchField();
            if (_terminalToolbar.IsSearchFieldVisible())
                _root.schedule.Execute(() => _terminalToolbar.FocusSearchField()).ExecuteLater(50);
            else
                _commandInputArea.Focus();

            ConsumeEvent(e);
        }

        private void ClearScreen(KeyDownEvent e)
        {
            _fullLog.Clear();
            RefreshLogUI();
            ConsumeEvent(e);
        }

        private void KillRunningProcess(KeyDownEvent e)
        {
            if (_processHandler.Kill())
            {
                AppendToLog("[SYSTEM] Process Terminated.", TerminalSettings.ErrorColor);
                ConsumeEvent(e);
            }
        }

        private void CopySelection(KeyDownEvent e)
        {
            var copyEvent = KeyDownEvent.GetPooled('c', KeyCode.C, TerminalUtils.ControlActionKey);
            _root.panel.focusController.focusedElement?.SendEvent(copyEvent);

            ConsumeEvent(e);
        }

        private void NavigateThroughConsole(KeyDownEvent e)
        {
            var scroller = _scrollView.verticalScroller;
            float scrollStep = TerminalSettings.FontSize; // Approximate height of one line

            switch (e.keyCode)
            {
                // Scroll up by one scrollStep
                case KeyCode.UpArrow:
                    scroller.value -= scrollStep;
                    ConsumeEvent(e);
                    break;

                // Scroll down by one scrollStep
                case KeyCode.DownArrow:
                    scroller.value += scrollStep;
                    ConsumeEvent(e);
                    break;

                // Scroll to top
                case KeyCode.Home:
                    scroller.value = scroller.lowValue;
                    ConsumeEvent(e);
                    break;

                // Scroll to bottom
                case KeyCode.End:
                    scroller.value = scroller.highValue;
                    ConsumeEvent(e);
                    break;

                case KeyCode.PageUp:
                    ScrollByPage(-1);
                    ConsumeEvent(e);
                    break;

                case KeyCode.PageDown:
                    ScrollByPage(1);
                    ConsumeEvent(e);
                    break;
            }

            void ScrollByPage(int direction)
            {
                float viewportHeight = _scrollView.contentViewport.layout.height;
                Vector2 newOffset = _scrollView.scrollOffset;
                newOffset.y += viewportHeight * direction;
                _scrollView.scrollOffset = newOffset;
            }
        }

        private void ConsumeEvent(KeyDownEvent e)
        {
            e.StopImmediatePropagation();
            e.StopPropagation();
        }

        private void OnCommandInputField_KeyDown(KeyDownEvent e)
        {
            if (_autocomplete.IsShowing)
                return;

            switch (e.keyCode)
            {
                // ENTER: Run Command
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    {
                        ScrollToBottom(true);

                        string cmd = _commandInputArea.value;
                        ExecuteCommand(cmd);
                        _commandInputArea.value = "";

                        // Stop propagation so we don't need a "double enter" and focus stays here
                        ConsumeEvent(e);
                        _root.schedule.Execute(() => _commandInputArea.Focus());
                        break;
                    }

                // UP/DOWN: History
                case KeyCode.UpArrow:
                case KeyCode.DownArrow:
                    HandleHistory(e.keyCode == KeyCode.UpArrow);
                    e.StopPropagation();
                    break;
            }
        }

        private void OnCommandInputField_ValueChanged(ChangeEvent<string> evt)
        {
            var matches = _trie.GetSmartSuggestions(evt.newValue, _currentDirectory);
            _autocomplete.ShowWithSuggestions(matches);

            if (matches.Count == 0)
                _commandInputArea.LabelCategory.text = string.Empty;
        }

        private void OnAutocomplete_ItemSelectionChanged(CommandSuggestion suggestion)
        {
            _commandInputArea.LabelCategory.text = string.IsNullOrEmpty(suggestion.Category)
                                                    ? TerminalConstants.CATEGORY_DEFAULT
                                                    : suggestion.Category;
        }

        private void OnAutocomplete_SuggestionAccepted(CommandSuggestion suggestion)
        {
            string currentText = _commandInputArea.value;
            string bestMatch = (suggestion.IsAlias ? suggestion.AliasExpansion : suggestion.Command) + " ";
            int lastSpace = currentText.LastIndexOf(' ');

            if (lastSpace != -1)
            {
                // Replace just the last part (e.g., "git rem" -> "git remote")
                _commandInputArea.value = currentText.Substring(0, lastSpace + 1) + bestMatch;
            }
            else
            {
                // Replace everything (e.g., "gi" -> "git")
                _commandInputArea.value = bestMatch;
            }

            _root.schedule.Execute(() =>
            {
                _commandInputArea.Focus();
                // Move cursor to end
                _commandInputArea.SelectRange(_commandInputArea.value.Length, _commandInputArea.value.Length);
            });
        }

        private async void ExecuteCommand(string cmd)
        {
            _currentLogGroupId++;

            if (string.IsNullOrEmpty(cmd))
            {
                AppendToLog(">", TerminalSettings.EnteredCommandColor);
                return;
            }

            if (_commandHistory.Count == 0 || _commandHistory[^1] != cmd)
                _commandHistory.Add(cmd);

            _historyIndex = -1;

            AppendToLog($"> {cmd}", TerminalSettings.EnteredCommandColor);

            SetInputEnabled(false);
            _commandInputArea.AnimateIconProcessRunning(true);

            await _processHandler.Execute(cmd, AppendToLog, TerminalSettings.NormalColor, TerminalSettings.ErrorColor);
            if (_currentDirectory != _processHandler.CurrentDirectory)
                _currentDirectory = _processHandler.CurrentDirectory;

            SetInputEnabled(true);
            _commandInputArea.AnimateIconProcessRunning(false);
        }

        private void SetInputEnabled(bool enabled)
        {
            _commandInputArea.SetEnabled(enabled);

            if (enabled)
                _commandInputArea.Focus();
        }

        private void AppendToLog(string text, Color color)
        {
            // Translate ANSI codes (like Git colors) to Unity Rich Text tags
            ParsedANSILog parsedLog = TerminalUtils.ParseAnsiToRichText(text, TerminalUtils.ColorToHex(color));

            lock (_fullLog)
            {
                _fullLog.Add(new LogEntry
                {
                    Text = parsedLog.Text,
                    HexColor = parsedLog.HexColor,
                    Time = DateTime.Now,
                    GroupId = _currentLogGroupId
                });
            }

            EditorApplication.delayCall += RefreshLogUI;
        }

        private void RefreshLogUI()
        {
            _processedLogGroups.Clear();

            lock (_fullLog)
            {
                var groups = _fullLog.GroupBy(e => e.GroupId);

                foreach (var group in groups)
                {
                    bool isAnyLineInGroupMatch = string.IsNullOrEmpty(_currentFilter) ||
                                                group.Any(e => e.Text?.IndexOf(_currentFilter, StringComparison.OrdinalIgnoreCase) >= 0);

                    if (!isAnyLineInGroupMatch)
                        continue;

                    _sb.Clear();
                    foreach (var entry in group)
                    {
                        _sb.Append(TerminalSettings.ShowTimestamps ? $"<color=#{TerminalSettings.TimestampsColorHex}>[{entry.Time:HH:mm:ss}] " : "")
                           .Append(TerminalSettings.IsSearchOptionFindAll
                                    ? TerminalUtils.HighlightAllOccurrences(entry.Text, _currentFilter, entry.HexColor, TerminalSettings.HighlightColorHex)
                                    : TerminalUtils.HighlightFirstOccurrence(entry.Text, _currentFilter, entry.HexColor, TerminalSettings.HighlightColorHex))
                           .AppendLine();
                    }

                    _processedLogGroups.Add(new LogGroup
                    {
                        GroupId = group.Key,
                        FullText = _sb.ToString(),
                        BgColorHex = (group.Key % 2 == 0) ? TerminalSettings.BlockColorDarkHex : TerminalSettings.BlockColorLightHex
                    });
                }
            }

            _consolePanel.Rebuild();
            _terminalToolbar.ShowMatchedCountLabel(_currentFilter, _processedLogGroups.Count);

            ScrollToBottom(false);
        }

        private void ScrollToBottom(bool forced)
        {
            if (forced)
            {
                if (_processedLogGroups.Count > 0)
                {
                    var scroller = _scrollView.verticalScroller;
                    scroller.value = scroller.highValue;
                }
                return;
            }

            // Check if we're at the bottom or near the bottom
            // If so, auto scroll to the bottom
            bool isAtBottom = _scrollView.verticalScroller.value >= _scrollView.verticalScroller.highValue - TerminalSettings.FontSize * 10;
            if (isAtBottom)
            {
                EditorApplication.delayCall += () =>
                {
                    if (_processedLogGroups.Count > 0)
                    {
                        var scroller = _scrollView.verticalScroller;
                        scroller.value = scroller.highValue;
                    }
                };
            }
        }

        private void HandleHistory(bool up)
        {
            if (_commandHistory.Count == 0)
                return;

            if (up)
                _historyIndex = Mathf.Clamp(_historyIndex + 1, 0, _commandHistory.Count - 1);
            else
                _historyIndex--;

            if (_historyIndex < 0)
            {
                _historyIndex = -1;
                _commandInputArea.value = "";
            }
            else
            {
                _commandInputArea.value = _commandHistory[_commandHistory.Count - 1 - _historyIndex];
            }

            _commandInputArea.SelectRange(_commandInputArea.value.Length, _commandInputArea.value.Length);
        }
    }
}