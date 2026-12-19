using UnityEditor;
using UnityEngine.UIElements;

namespace SWeetJelly.Editor
{
    /// <summary>UI Toolkit entry point for a consumer's specific CustomEditor.</summary>
    public abstract class BaseInspector : UnityEditor.Editor
    {
        public sealed override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement { name = "sweetJellyInspector" };
            ApplyStyles(root);
            BuildInspector(root);
            return root;
        }

        /// <summary>Compose controls around the default body or supply the entire layout.</summary>
        protected virtual void BuildInspector(VisualElement root)
        {
            root.Add(CreateDefaultInspector());
        }

        /// <summary>Omit fields rendered separately, including m_Script if desired.</summary>
        protected VisualElement CreateDefaultInspector(params string[] excludedProperties)
        {
            return new NativeInspector(this).Build(excludedProperties, CreateField);
        }

        /// <summary>Return null to keep the standard control, conditions and field attributes.</summary>
        protected virtual VisualElement CreateField(SerializedProperty property) => null;

        internal static void ApplyStyles(VisualElement root)
        {
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.sweetjelly.editor/Editor/NativeInspector.uss");
            if (sheet != null) root.styleSheets.Add(sheet);
        }
    }
}
