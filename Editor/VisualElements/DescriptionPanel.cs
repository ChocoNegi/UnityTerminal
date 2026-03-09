using UnityEngine.UIElements;

namespace ChocoNegi.UnityTerminal.Editor
{
    public class DescriptionPanel : VisualElement
    {
        private Label _titleLabel;
        private Label _bodyLabel;

        public DescriptionPanel()
        {
            // 1. Apply Styles
            AddToClassList("ave-description-panel");

            // 2. Build Hierarchy
            _titleLabel = new Label();
            _titleLabel.AddToClassList("ave-description-title");

            _bodyLabel = new Label();
            _bodyLabel.AddToClassList("ave-description-body");
            _bodyLabel.style.whiteSpace = WhiteSpace.Normal; // Ensure text wrapping

            Add(_titleLabel);
            Add(_bodyLabel);

            // Hide by default until content is pushed
            style.display = DisplayStyle.None;
        }

        public void Show(CommandSuggestion suggestion)
        {
            if (string.IsNullOrEmpty(suggestion.Description))
            {
                style.display = DisplayStyle.None;
                return;
            }

            style.display = DisplayStyle.Flex;

            _titleLabel.text = suggestion.IsAlias
                ? $"Alias of \"{suggestion.AliasExpansion}\""
                : $"{suggestion.Command}";

            _bodyLabel.text = suggestion.Description;
        }

        public void Hide()
        {
            style.display = DisplayStyle.None;
        }

        /// <summary>Update position of the description panel to avoid it going out of the viewport</summary>
        public void UpdatePosition()
        {
            schedule.Execute(() =>
            {
                float parentHeight = parent?.layout.height ?? 0;
                float thisHeight = layout.height;

                if (!TerminalSettings.IsInputAtTop
                && thisHeight > parentHeight)
                {
                    style.top = StyleKeyword.Auto;
                    style.bottom = 0;
                }
                else
                {
                    style.top = 0;
                    style.bottom = StyleKeyword.Auto;
                }

                MarkDirtyRepaint();
            }).ExecuteLater(10);
        }
    }
}