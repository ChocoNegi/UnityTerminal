using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChocoNegi.UnityTerminal.Editor
{
    public class ConsolePanel : ListView
    {
        private List<LogGroup> _processedLogGroups;
        private Texture2D _copyIcon;
        private Texture2D _copySuccessIcon;



        public ConsolePanel(List<LogGroup> processedLogGroups) : base()
        {
            makeItem = MakeItem;
            bindItem = BindItem;

            _processedLogGroups = processedLogGroups;
            itemsSource = processedLogGroups;
            showBoundCollectionSize = true;
            reorderable = false;

            // Enable dynamic height for terminal lines
            virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;

            // Setting a fixed item height won't affect the dynamic height of log's block
            // But it will also help reduce the number of items created to display
            fixedItemHeight = 50;

            // Set viewDataKey so it will preserve the scroll position on domain reload
            viewDataKey = "ListViewScrollOffset";

            LoadIcons();
        }

        private void LoadIcons()
        {
            _copyIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(PathUtils.ResolveAssetRelativePath("Editor/StyleSheets/Icons/copy.png"));
            _copySuccessIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(PathUtils.ResolveAssetRelativePath("Editor/StyleSheets/Icons/check.png"));
        }

        private VisualElement MakeItem()
        {
            var container = new VisualElement();
            container.style.paddingTop = 4;
            container.style.paddingBottom = 4;

            var label = new Label();
            label.AddClasses("log-text");
            label.focusable = false;
            label.selection.isSelectable = true;
            label.style.unityFontDefinition = TerminalSettings.Font;
            container.Add(label);

            var copyButton = new Button
            {
                name = "copy-button",
                tooltip = "Copy to clipboard"
            };
            var icon = new Image
            {
                image = _copyIcon,
                pickingMode = PickingMode.Ignore
            };
            icon.AddClasses("button-icon");
            copyButton.Add(icon);

            container.Add(copyButton);
            container.RegisterCallback<ContextualMenuPopulateEvent>(evt =>
            {
                int index = IndexOf(container);
                if (index < 0 || index >= _processedLogGroups.Count)
                    return;

                var block = _processedLogGroups[index];

                evt.menu.AppendAction("Copy Block", (action) =>
                {
                    GUIUtility.systemCopyBuffer = TerminalUtils.StripHtmlTags(block.FullText);
                });
            });

            return container;
        }

        private void BindItem(VisualElement element, int i)
        {
            var block = _processedLogGroups[i];
            var label = element.Q<Label>();

            label.text = block.FullText;
            element.style.backgroundColor = TerminalUtils.HexToColor(block.BgColorHex);

            var copyButton = element.Q<Button>("copy-button");
            var icon = copyButton.Q<Image>();
            copyButton.clicked += () =>
            {
                GUIUtility.systemCopyBuffer = TerminalUtils.StripHtmlTags(block.FullText);

                // Change icon briefly to 'Checkmark' to show success
                icon.image = _copySuccessIcon;
                copyButton.schedule.Execute(() => icon.image = _copyIcon).StartingIn(1000);
            };
        }
    }
}