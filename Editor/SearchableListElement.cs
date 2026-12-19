using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace SWeetJelly.Editor
{
    /// <summary>Search and edit serialized arrays or lists without reordering the underlying data when filtering.</summary>
    public sealed class SearchableListElement : VisualElement
    {
        private readonly SerializedObject owner;
        private readonly string path;
        private readonly Type elementType;
        private readonly Func<SerializedProperty, string> label;
        private readonly Func<SerializedProperty, string> validate;
        private readonly Action<SerializedProperty> initialize;
        private readonly ToolbarSearchField search = new ToolbarSearchField { name = "search" };
        private readonly Label count = new Label();
        private readonly Label empty = new Label();
        private readonly VisualElement rows = new VisualElement();
        private readonly ValidationElement status = new ValidationElement();
        private readonly List<Foldout> entries = new List<Foldout>();
        private int expanded = -1;

        public SearchableListElement(SerializedProperty collection,
            Func<SerializedProperty, string> label = null,
            Func<SerializedProperty, string> validate = null,
            Action<SerializedProperty> initialize = null)
        {
            if (!collection.isArray || collection.propertyType == SerializedPropertyType.String)
                throw new ArgumentException("Expected a serialized array or list.", nameof(collection));
            owner = collection.serializedObject;
            path = collection.propertyPath;
            var field = InspectorReflection.ResolveField(owner.targetObject.GetType(), path);
            elementType = field == null ? null : NativePropertyControls.ElementType(field.FieldType);
            this.label = label;
            this.validate = validate;
            this.initialize = initialize;

            BaseInspector.ApplyStyles(this);
            AddToClassList("sj-list");
            var header = new VisualElement();
            header.AddToClassList("sj-list-bar");
            var title = new Label(collection.displayName) { style = { unityFontStyleAndWeight = UnityEngine.FontStyle.Bold } };
            title.AddToClassList("sj-list-title");
            header.Add(title);
            header.Add(count);
            Add(header);
            if (owner.isEditingMultipleObjects)
            {
                Add(new HelpBox("Select one object to edit this list.", HelpBoxMessageType.Info));
                return;
            }

            header.Add(new Button(Append) { name = "add-button", text = "+", tooltip = "Add item" });
            search.RegisterValueChangedCallback(_ => Refresh());
            Add(search);
            Add(status);
            Add(rows);
            Add(empty);
            this.TrackSerializedObjectValue(owner, _ => Refresh());
            RegisterCallback<AttachToPanelEvent>(_ => Refresh());
            Refresh();
        }

        /// <summary>Re-evaluate labels and issues, including rules that depend on other assets.</summary>
        public void Refresh()
        {
            if (owner.isEditingMultipleObjects || !owner.targetObject) return;
            owner.UpdateIfRequiredOrScript();
            using var collection = owner.FindProperty(path);
            if (collection == null) return;
            int size = collection.arraySize;
            if (entries.Count != size) Rebuild(size);
            string query = search.value?.Trim() ?? "";
            int visible = 0, problems = 0, first = -1;
            for (int i = 0; i < size; i++)
            {
                using var item = collection.GetArrayElementAtIndex(i);
                string title = label?.Invoke(item);
                if (string.IsNullOrWhiteSpace(title) && item.propertyType == SerializedPropertyType.ObjectReference && item.objectReferenceValue)
                    title = item.objectReferenceValue.name;
                if (string.IsNullOrWhiteSpace(title) && item.propertyType == SerializedPropertyType.String)
                    title = item.stringValue;
                if (string.IsNullOrWhiteSpace(title)) title = $"Item {i + 1}";
                string issue = validate?.Invoke(item);
                var row = entries[i];
                bool invalid = !string.IsNullOrWhiteSpace(issue);
                if (invalid) { if (first < 0) first = i; problems++; }
                row.text = invalid ? "!  " + title : title;
                row.tooltip = invalid ? issue : title;
                row.EnableInClassList("sj-invalid", invalid);
                // Renaming a matching item must not hide the input midway through typing.
                bool editing = row.value && panel?.focusController.focusedElement is VisualElement focus && row.Contains(focus);
                bool match = editing || title.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                if (match) visible++;
                row.style.display = match ? DisplayStyle.Flex : DisplayStyle.None;
                if (row.value)
                {
                    row.Q<ValidationElement>("issue")?.SetMessage(issue);
                    row.Q<Button>("up")?.SetEnabled(query.Length == 0 && i > 0);
                    row.Q<Button>("down")?.SetEnabled(query.Length == 0 && i + 1 < size);
                }
            }
            count.text = query.Length == 0 ? size.ToString() : $"{visible} / {size}";
            empty.text = size == 0 ? "No items yet." : "No matches.";
            empty.style.display = visible == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            status.SetMessage(problems == 0 ? null : problems == 1 ? "1 invalid item" : $"{problems} invalid items", HelpBoxMessageType.Error,
                first < 0 ? null : () => Reveal(first));
        }

        private void Rebuild(int size)
        {
            rows.Unbind();
            rows.Clear();
            entries.Clear();
            if (expanded >= size) expanded = -1;
            for (int i = 0; i < size; i++)
            {
                int index = i;
                var row = new Foldout { name = $"row-{index}", value = false };
                row.RegisterCallback<FocusOutEvent>(_ =>
                {
                    if (!string.IsNullOrWhiteSpace(search.value)) schedule.Execute(Refresh);
                });
                row.RegisterValueChangedCallback(evt =>
                {
                    if (evt.target != row) return;
                    if (evt.newValue) Open(index);
                    else Close(index);
                });
                entries.Add(row);
                rows.Add(row);
            }
            if (expanded >= 0) entries[expanded].value = true;
        }

        private void Close(int index)
        {
            var row = entries[index];
            row.contentContainer.Unbind();
            row.Clear();
            if (expanded == index) expanded = -1;
        }

        private void Open(int index)
        {
            if (expanded >= 0 && expanded != index) entries[expanded].value = false;
            expanded = index;
            var row = entries[index];
            using var collection = owner.FindProperty(path);
            var item = collection.GetArrayElementAtIndex(index);
            var issue = new ValidationElement { name = "issue" };
            issue.SetMessage(validate?.Invoke(item));
            row.Add(issue);
            var editor = new VisualElement();
            row.Add(editor);
            if (item.propertyType == SerializedPropertyType.ObjectReference && elementType != null)
                editor.Add(new InlineEditorElement(item, elementType, "Reference"));
            else if (item.propertyType == SerializedPropertyType.Generic && item.hasVisibleChildren)
            {
                using var child = item.Copy();
                using var end = item.GetEndProperty();
                if (child.NextVisible(true))
                    do
                    {
                        if (SerializedProperty.EqualContents(child, end)) break;
                        editor.Add(new PropertyField(child.Copy()));
                    } while (child.NextVisible(false));
            }
            else editor.Add(new PropertyField(item, "Value"));
            editor.Bind(owner);

            var actions = new VisualElement();
            actions.AddToClassList("sj-list-bar");
            var up = new Button(() => Move(index, -1)) { name = "up", text = "Up" };
            var down = new Button(() => Move(index, 1)) { name = "down", text = "Down" };
            up.SetEnabled(index > 0 && string.IsNullOrWhiteSpace(search.value));
            down.SetEnabled(index + 1 < collection.arraySize && string.IsNullOrWhiteSpace(search.value));
            actions.Add(up);
            actions.Add(down);
            actions.Add(new Button(() => Remove(index)) { name = "remove-button", text = "Remove", tooltip = "Remove this entry only" });
            row.Add(actions);
        }

        private void Reveal(int index)
        {
            search.value = "";
            if (index < 0 || index >= entries.Count) return;
            var row = entries[index];
            row.value = true;
            row.schedule.Execute(() => row.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(row));
        }

        private void Append()
        {
            Edit(collection =>
            {
                int index = collection.arraySize++;
                using var item = collection.GetArrayElementAtIndex(index);
                // Unity can duplicate the last serialized entry when growing the array.
                if (item.propertyType == SerializedPropertyType.ObjectReference) item.objectReferenceValue = null;
                else if (item.propertyType == SerializedPropertyType.ManagedReference) item.managedReferenceValue = null;
                else if (item.propertyType == SerializedPropertyType.String) item.stringValue = "";
                else if (elementType != null && (elementType.IsValueType || elementType.GetConstructor(Type.EmptyTypes) != null))
                    item.boxedValue = Activator.CreateInstance(elementType);
                else if (initialize == null) throw new InvalidOperationException("Provide an initializer for " + path);
                initialize?.Invoke(item);
                return index;
            }, usesRowIndex: false);
        }

        private void Move(int index, int delta)
        {
            if (!string.IsNullOrWhiteSpace(search.value)) return;
            Edit(collection =>
            {
                int destination = index + delta;
                collection.MoveArrayElement(index, destination);
                return destination;
            });
        }

        private void Remove(int index)
        {
            Edit(collection =>
            {
                int oldSize = collection.arraySize;
                collection.DeleteArrayElementAtIndex(index);
                // An object reference may be cleared before its slot can be deleted.
                if (oldSize == collection.arraySize) collection.DeleteArrayElementAtIndex(index);
                return -1;
            });
        }

        private void Edit(Func<SerializedProperty, int> change, bool usesRowIndex = true)
        {
            if (!owner.targetObject) return;
            using var edit = new SerializedObject(owner.targetObject);
            using var collection = edit.FindProperty(path);
            // After Undo the view can lag behind. Only append can safely ignore stale row indices.
            if (collection == null || (usesRowIndex && collection.arraySize != entries.Count))
            {
                Refresh();
                return;
            }
            int selected = change(collection);
            if (expanded >= 0) entries[expanded].value = false;
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Edit " + collection.displayName);
            edit.ApplyModifiedProperties();
            owner.UpdateIfRequiredOrScript();
            Refresh();
            if (selected >= 0) Reveal(selected);
        }
    }
}
