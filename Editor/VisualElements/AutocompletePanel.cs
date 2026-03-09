using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChocoNegi.UnityTerminal.Editor
{
    public class AutocompletePanel : VisualElement
    {
        private ListView _listView;
        private List<CommandSuggestion> _currentSuggestions = new();
        private int _selectedIndex = -1;
        private int _suggestionDisplayItemCount = 5;

        private TextField _boundTextField;
        private VisualElement _cachedBoundTextChildInputElement;
        private TextElement _cachedBoundTextChildTextElement;
        private DescriptionPanel _descriptionPanel;
        private CommandRegistry _commandRegistry;

        private const float ITEM_HEIGHT = 24f;

        public event Action<CommandSuggestion> OnItemSelectionChanged;
        public event Action<CommandSuggestion> OnSuggestionAccepted;

        public bool IsShowing => style.visibility == Visibility.Visible;
        public int SuggestionDisplayItemCount
        {
            get { return _suggestionDisplayItemCount; }
            set
            {
                _suggestionDisplayItemCount = value;
                style.maxHeight = value * ITEM_HEIGHT + 4;
            }
        }



        public AutocompletePanel(CommandRegistry commandRegistry)
        {
            _commandRegistry = commandRegistry;

            AddToClassList("ave-container");
            style.maxHeight = SuggestionDisplayItemCount * ITEM_HEIGHT + 4;

            InitListView();
            Add(_listView);

            InitDescriptionPanel();
            Add(_descriptionPanel);
        }

        private void InitListView()
        {
            _listView = new ListView();
            _listView.fixedItemHeight = ITEM_HEIGHT;
            _listView.selectionType = SelectionType.Single;
            _listView.itemsSource = _currentSuggestions;

            _listView.makeItem = () =>
            {
                var row = new VisualElement();
                row.AddToClassList("ave-row");

                var icon = new VisualElement() { name = "category-icon" };
                icon.AddToClassList("ave-col-category");

                var aliasBadgeIcon = new VisualElement() { name = "alias-icon" };
                aliasBadgeIcon.AddToClassList("ave-col-category__badge");
                icon.Add(aliasBadgeIcon);

                var primaryLabel = new Label() { name = "primary-label" };
                primaryLabel.AddToClassList("ave-col-primary");
                primaryLabel.style.unityFontDefinition = TerminalSettings.Font;

                var expansionLabel = new Label() { name = "expansion-label" };
                expansionLabel.AddToClassList("ave-col-expansion");
                expansionLabel.style.unityFontDefinition = TerminalSettings.Font;

                row.Add(icon);
                row.Add(primaryLabel);
                row.Add(expansionLabel);

                return row;
            };

            _listView.bindItem = (element, i) =>
            {
                var row = element;
                var suggestion = _currentSuggestions[i];

                var icon = row.Q<VisualElement>("category-icon");
                var aliasBadgeIcon = row.Q<VisualElement>("alias-icon");
                var primaryLabel = row.Q<Label>("primary-label");
                var expansionLabel = row.Q<Label>("expansion-label");

                // Set Category Icon
                icon.style.backgroundImage = _commandRegistry.GetCategoryIcon(suggestion.Category);

                // This shows the shortcut/alias (e.g., "gc") or the command if no alias exists
                primaryLabel.text = suggestion.Command;

                // Expansion Text & Alias Icon
                if (suggestion.IsAlias)
                {
                    expansionLabel.text = $"→ {suggestion.AliasExpansion}"; // e.g. "git commit"
                    expansionLabel.style.display = DisplayStyle.Flex;
                    aliasBadgeIcon.style.backgroundImage = _commandRegistry.GetCategoryIcon(TerminalConstants.CATEGORY_ALIAS);
                    aliasBadgeIcon.style.display = DisplayStyle.Flex;
                }
                else
                {
                    expansionLabel.text = "";
                    expansionLabel.style.display = DisplayStyle.None;
                    aliasBadgeIcon.style.display = DisplayStyle.None;
                }

                // Selection State
                if (i == _selectedIndex)
                    row.AddToClassList("ave-row--selected");
                else
                    row.RemoveFromClassList("ave-row--selected");

                // Unregister the old callback due to the ListView will recycle the element
                row.UnregisterCallback<PointerDownEvent>(HandleClick);
                row.RegisterCallback<PointerDownEvent>(HandleClick);

                // Helper local function
                void HandleClick(PointerDownEvent evt)
                {
                    OnListView_ClickSuggestedItem(evt, i);
                }
            };
        }

        private void OnListView_ClickSuggestedItem(PointerDownEvent evt, int index)
        {
            var label = evt.currentTarget as Label;
            OnSuggestionAccepted?.Invoke(_currentSuggestions[index]);
            Hide();
        }

        private void InitDescriptionPanel()
        {
            _descriptionPanel = new DescriptionPanel();
        }

        public void BindTo(TextField textField)
        {
            _boundTextField = textField;
            // The list needs to know when keys are pressed in the text field
            _boundTextField.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);

            _cachedBoundTextChildInputElement = _boundTextField.Q("unity-text-input");
            _cachedBoundTextChildTextElement = _cachedBoundTextChildInputElement.ElementAt(0) as TextElement;
        }

        public void ShowWithSuggestions(List<CommandSuggestion> suggestions)
        {
            _currentSuggestions.Clear();
            _currentSuggestions.AddRange(suggestions);

            if (_currentSuggestions.Count > 0)
            {
                _selectedIndex = 0;
                style.visibility = Visibility.Visible;
                _listView.Rebuild();

                Select_Scroll_ShowDescOfSelectedItem();
                UpdateLayoutHeight(suggestions);
                UpdatePosition();
            }
            else
            {
                Hide();
            }
        }

        private void UpdateLayoutHeight(List<CommandSuggestion> suggestions)
        {
            int displayCount = Mathf.Min(suggestions.Count, SuggestionDisplayItemCount);
            float calculatedHeight = displayCount * ITEM_HEIGHT + 1;    // +1 to avoid jittering when selecting the bottom item of the list

            _listView.style.height = calculatedHeight;
            this.style.height = calculatedHeight;
        }

        public void Hide()
        {
            if (!IsShowing)
                return;

            style.visibility = Visibility.Hidden;
            _selectedIndex = -1;
            _descriptionPanel.Hide();
        }

        public void UpdatePosition()
        {
            if (_boundTextField == null || !IsShowing)
                return;

            // Vertical position logic based on Command Input position
            if (TerminalSettings.IsInputAtTop)
            {
                style.top = _boundTextField.layout.height * 2 + 4;
                style.bottom = StyleKeyword.Auto;
            }
            else
            {
                style.bottom = _boundTextField.layout.height + 4;
                style.top = StyleKeyword.Auto;
            }

            // Horizontal position logic based on the caret position in the text field
            string fullText = _boundTextField.value ?? string.Empty;
            int cursorIndex = _boundTextField.cursorIndex;
            float textWidth = _cachedBoundTextChildTextElement.MeasureTextSize(fullText,
                                                        0, MeasureMode.Undefined,
                                                        0, MeasureMode.Undefined
                                                        ).x;
            float labelOffset = _cachedBoundTextChildInputElement.layout.x;
            float textPadding = _cachedBoundTextChildInputElement.resolvedStyle.paddingLeft
                                + _cachedBoundTextChildInputElement.resolvedStyle.paddingRight
                                + _cachedBoundTextChildInputElement.resolvedStyle.marginLeft
                                + _cachedBoundTextChildInputElement.resolvedStyle.marginRight
                                + _cachedBoundTextChildInputElement.resolvedStyle.borderLeftWidth
                                + _cachedBoundTextChildInputElement.resolvedStyle.borderRightWidth
                                + _cachedBoundTextChildTextElement.resolvedStyle.paddingLeft
                                + _cachedBoundTextChildTextElement.resolvedStyle.paddingRight;
            style.left = labelOffset + textPadding + textWidth / fullText.Length * cursorIndex;
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (!IsShowing)
                return;

            switch (evt.keyCode)
            {
                case KeyCode.DownArrow:
                    _selectedIndex = Mathf.Min(_selectedIndex + 1, _currentSuggestions.Count - 1);
                    Select_Scroll_ShowDescOfSelectedItem();
                    _listView.Rebuild();
                    ConsumeEvent(evt);
                    break;

                case KeyCode.UpArrow:
                    _selectedIndex = Mathf.Max(_selectedIndex - 1, 0);
                    Select_Scroll_ShowDescOfSelectedItem();
                    _listView.Rebuild();
                    ConsumeEvent(evt);
                    break;

                case KeyCode.PageDown:
                    _selectedIndex = Mathf.Min(_selectedIndex + SuggestionDisplayItemCount - 1, _currentSuggestions.Count - 1);
                    Select_Scroll_ShowDescOfSelectedItem();
                    _listView.Rebuild();
                    ConsumeEvent(evt);
                    break;

                case KeyCode.PageUp:
                    _selectedIndex = Mathf.Max(_selectedIndex - SuggestionDisplayItemCount + 1, 0);
                    Select_Scroll_ShowDescOfSelectedItem();
                    _listView.Rebuild();
                    ConsumeEvent(evt);
                    break;

                case KeyCode.LeftArrow:
                case KeyCode.RightArrow:
                case KeyCode.Home:
                case KeyCode.End:
                    // We use delayCall because the cursorIndex updates AFTER the KeyDownEvent is processed by the TextField
                    EditorApplication.delayCall += UpdatePosition;
                    break;

                case KeyCode.Tab:
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (_selectedIndex >= 0)
                    {
                        OnSuggestionAccepted?.Invoke(_currentSuggestions[_selectedIndex]);
                        Hide();
                        ConsumeEvent(evt);
                    }
                    break;

                case KeyCode.Escape:
                    Hide();
                    ConsumeEvent(evt);
                    break;
            }
        }

        private void Select_Scroll_ShowDescOfSelectedItem()
        {
            _listView.SetSelection(_selectedIndex);
            _listView.ScrollToItem(_selectedIndex);

            _descriptionPanel.Show(_currentSuggestions[_selectedIndex]);
            _descriptionPanel.UpdatePosition();

            OnItemSelectionChanged?.Invoke(_currentSuggestions[_selectedIndex]);
        }

        private void ConsumeEvent(KeyDownEvent e)
        {
            e.StopImmediatePropagation();
            e.StopPropagation();
        }
    }
}