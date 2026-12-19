namespace SWeetJelly.Editor
{
    using SWeetJelly.Editor.Attributes;
    /// <summary>Legacy IMGUI renderer. Compose VisualElements in BaseInspector instead.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public abstract class GUIRenderer
    {
        public const int ORDER_NON_SERIALIZED = InspectorOrder.NonSerialized;
        public const int ORDER_METHOD = InspectorOrder.Method;
        public const int ORDER_HELP_BUTTON = 11000;

        public int Order {get; protected set;}
        public bool IsVisible {get; protected set;} = true;

        public TabAttribute TabAttribute {get; protected set;}
        public GroupAttribute GroupAttribute {get; protected set;}

        public abstract void OnGUI();

        public virtual void OnGUIChanged() {}
    }
}
