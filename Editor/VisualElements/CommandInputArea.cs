using UnityEngine.UIElements;

namespace ChocoNegi.UnityTerminal.Editor
{
    public class CommandInputArea : VisualElement
    {
        private Label _commandCategoryLabel;
        private VisualElement _iconProcessRunning;
        private TextField _commandInputField;

        /// <summary>Rotation task, used to animate the icon to indicate the process is still running.</summary>
        private IVisualElementScheduledItem _rotationTask;
        private float _rotationAngle = 0f;

        public TextField InputField => _commandInputField;
        public Label LabelCategory => _commandCategoryLabel;
        public string value
        {
            get => _commandInputField.value;
            set => _commandInputField.value = value;
        }



        public CommandInputArea()
        {
            AddToClassList("input-container");

            _iconProcessRunning = new VisualElement();
            _iconProcessRunning.AddClasses("icon-process",
                                           "hidden");

            _commandCategoryLabel = new Label("");
            _commandCategoryLabel.AddClasses("category-label",
                                             "hidden");

            _commandInputField = new TextField { label = ">" };
            _commandInputField.AddClasses("input-field");
            _commandInputField.style.unityFontDefinition = TerminalSettings.Font;

            Add(_commandCategoryLabel);
            Add(_iconProcessRunning);
            Add(_commandInputField);
        }

        public void RegisterInputFieldCallback<TEventType>(EventCallback<TEventType> callback, TrickleDown useTrickleDown = TrickleDown.NoTrickleDown) where TEventType : EventBase<TEventType>, new()
        {
            _commandInputField.RegisterCallback(callback, useTrickleDown);
        }

        public void RegisterValueChangedCallback(EventCallback<ChangeEvent<string>> callback)
        {
            _commandInputField.RegisterValueChangedCallback(callback);
        }

        public void SelectRange(int start, int end)
        {
            _commandInputField.SelectRange(start, end);
        }

        public void AnimateIconProcessRunning(bool isRunning)
        {
            if (isRunning)
            {
                _iconProcessRunning.RemoveFromClassList("hidden");
                _rotationTask ??= _iconProcessRunning.schedule.Execute(() =>
                {
                    _rotationAngle += 10f;
                    if (_rotationAngle >= 360f)
                        _rotationAngle = 0f;
                    _iconProcessRunning.style.rotate = new Rotate(Angle.Degrees(_rotationAngle));
                }).Every(16);
                _rotationTask.Resume();
            }
            else
            {
                _rotationTask.Pause();
                _rotationAngle = 0f;
                _iconProcessRunning.style.rotate = new Rotate(Angle.Degrees(0));
                _iconProcessRunning.AddToClassList("hidden");
            }
        }

        // Overrides VisualElement.Focus
        public new void Focus()
        {
            _commandInputField.Focus();
        }

        // Overrides VisualElement.SetEnabled
        public new void SetEnabled(bool enabled)
        {
            _commandInputField.SetEnabled(enabled);
        }
    }
}