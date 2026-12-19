using UnityEditor;
using UnityEngine.UIElements;

namespace SWeetJelly.Editor.Samples
{
    [CustomEditor(typeof(ListShowcase)), CanEditMultipleObjects]
    public sealed class ListShowcaseEditor : BaseInspector
    {
        protected override VisualElement CreateField(SerializedProperty property)
        {
            switch (property.propertyPath)
            {
                case nameof(ListShowcase.entries):
                    return new SearchableListElement(property, Title, ValidateTitle);
                case nameof(ListShowcase.shared):
                    return new SearchableListElement(property, validate: item =>
                        item.objectReferenceValue ? null : "Choose an Inspector Showcase asset.");
                default:
                    return null;
            }
        }

        private static string Title(SerializedProperty item) =>
            item.FindPropertyRelative(nameof(ListShowcase.Entry.title)).stringValue;

        private static string ValidateTitle(SerializedProperty item)
        {
            string title = Title(item);
            if (string.IsNullOrWhiteSpace(title)) return "Enter a title.";
            using var entries = item.serializedObject.FindProperty(nameof(ListShowcase.entries));
            for (int i = 0; i < entries.arraySize; i++)
            {
                using var other = entries.GetArrayElementAtIndex(i);
                if (other.propertyPath != item.propertyPath && Title(other) == title)
                    return "Each title must be unique.";
            }
            return null;
        }
    }
}
