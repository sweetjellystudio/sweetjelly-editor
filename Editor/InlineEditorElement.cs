using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SWeetJelly.Editor
{
    /// <summary>Edits the referenced original. Never creates, copies or deletes assets.</summary>
    public sealed class InlineEditorElement : VisualElement
    {
        private readonly SerializedObject owner;
        private readonly string path;
        private readonly Foldout details = new Foldout { text = "Edit original", value = false };
        private readonly VisualElement fields = new VisualElement();
        private SerializedObject nested;

        public InlineEditorElement(SerializedProperty reference, Type objectType, string label = null)
        {
            if (reference.propertyType != SerializedPropertyType.ObjectReference)
                throw new ArgumentException("Expected an object reference.", nameof(reference));
            if (objectType == null || !typeof(Object).IsAssignableFrom(objectType))
                throw new ArgumentException("Expected a Unity object type.", nameof(objectType));

            owner = reference.serializedObject;
            path = reference.propertyPath;
            var picker = new ObjectField(label ?? reference.displayName)
            {
                objectType = objectType,
                allowSceneObjects = !EditorUtility.IsPersistent(owner.targetObject)
            };
            picker.BindProperty(reference);
            Add(picker);
            details.Add(fields);
            Add(details);
            details.RegisterValueChangedCallback(_ => Refresh());
            this.TrackPropertyValue(reference, _ => Refresh());
            RegisterCallback<AttachToPanelEvent>(_ => Refresh());
            RegisterCallback<DetachFromPanelEvent>(_ => Release());
            Refresh();
        }

        private void Refresh()
        {
            using var property = owner.FindProperty(path);
            var next = property == null || property.hasMultipleDifferentValues ? null : property.objectReferenceValue;
            if (next && Array.IndexOf(owner.targetObjects, next) >= 0) next = null;
            for (var ancestor = parent; next && ancestor != null; ancestor = ancestor.parent)
                if (ancestor is InlineEditorElement other && Array.IndexOf(other.owner.targetObjects, next) >= 0)
                    next = null;

            details.style.display = next ? DisplayStyle.Flex : DisplayStyle.None;
            if (!next || !details.value || panel == null) { Release(); return; }
            if (nested != null && nested.targetObject == next) return;
            Release();
            nested = new SerializedObject(next);
            InspectorElement.FillDefaultInspector(fields, nested, null);
            fields.Bind(nested);
        }

        private void Release()
        {
            if (nested == null) return;
            fields.Unbind();
            fields.Clear();
            nested.Dispose();
            nested = null;
        }
    }
}
