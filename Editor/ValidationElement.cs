using System;
using UnityEngine.UIElements;

namespace SWeetJelly.Editor
{
    /// <summary>Displays a consumer-supplied issue with an optional navigation action.</summary>
    public sealed class ValidationElement : VisualElement
    {
        private readonly HelpBox message = new HelpBox("", HelpBoxMessageType.None);
        private readonly Button show = new Button { text = "Show" };
        private Action navigate;

        public ValidationElement()
        {
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            message.style.flexGrow = 1;
            message.style.flexShrink = 1;
            Add(message);
            Add(show);
            show.clicked += () => navigate?.Invoke();
            SetMessage(null);
        }

        public void SetMessage(string text, HelpBoxMessageType type = HelpBoxMessageType.Error, Action onShow = null)
        {
            navigate = onShow;
            message.text = text ?? string.Empty;
            message.messageType = type;
            show.style.display = onShow == null ? DisplayStyle.None : DisplayStyle.Flex;
            style.display = string.IsNullOrWhiteSpace(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
