using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SWeetJelly.Editor.Attributes;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace SWeetJelly.Editor.Tests
{
    public sealed class ToolkitFixture : ScriptableObject
    {
        [Serializable] public sealed class Row
        {
            public string title = "";
            public int count = 3;
        }

        [LineSpacer("Timing"), Indent(8), LabelWidth(84), Slider(0, 10)] public int speed;
        [OnOff] public bool active;
        [MinMaxSlider(0, 10)] public Vector2 range = new Vector2(2, 8);
        [ShowAssetPreview(46, 42)] public Texture2D image;
        [DrawReference] public ToolkitFixture link;
        public List<Row> rows = new List<Row>
        {
            new Row { title = "One", count = 8 },
            new Row { title = "Two", count = 9 }
        };
        public ToolkitFixture[] references = Array.Empty<ToolkitFixture>();
        public int ignored;
    }

    [CustomEditor(typeof(ToolkitFixture)), CanEditMultipleObjects]
    public sealed class ToolkitFixtureEditor : BaseInspector
    {
        protected override void BuildInspector(VisualElement root)
        {
            root.Add(CreateDefaultInspector("ignored", "m_Script"));
        }

        protected override VisualElement CreateField(SerializedProperty property)
        {
            if (property.name == "references") return new SearchableListElement(property);
            if (property.name != "rows") return null;
            return new SearchableListElement(property, item => item.FindPropertyRelative("title").stringValue,
                item => item.FindPropertyRelative("title").stringValue == "" ? "Missing title" : null);
        }
    }

    public sealed class ToolkitInspectorTests
    {
        private ToolkitFixture target, other;
        private UnityEditor.Editor editor;
        private InspectorTestWindow window;
        private VisualElement root;
        private SearchableListElement list;

        [SetUp] public void SetUp()
        {
            target = ScriptableObject.CreateInstance<ToolkitFixture>();
            other = ScriptableObject.CreateInstance<ToolkitFixture>();
            target.references = new[] { other };
            editor = UnityEditor.Editor.CreateEditor(target);
            root = editor.CreateInspectorGUI();
            list = root.Q("field-rows").Q<SearchableListElement>();
        }

        [TearDown] public void TearDown()
        {
            if (window) window.Close();
            Object.DestroyImmediate(editor);
            Undo.ClearUndo(target);
            Undo.ClearUndo(other);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(other);
        }

        private IEnumerator Show()
        {
            window = ScriptableObject.CreateInstance<InspectorTestWindow>();
            window.rootVisualElement.Add(root);
            root.Bind(editor.serializedObject);
            window.Show();
            for (int i = 0; i < 5; i++) yield return null;
        }

        private static void Submit(Button button)
        {
            Assert.That(button.enabledInHierarchy, Is.True, button.name);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        private static IEnumerator Press(Button button)
        {
            Submit(button);
            for (int i = 0; i < 8; i++) yield return null;
        }

        private static IEnumerator WaitFor(Func<bool> ready, string failure)
        {
            double deadline = EditorApplication.timeSinceStartup + 2;
            while (!ready())
            {
                if (EditorApplication.timeSinceStartup >= deadline) Assert.Fail(failure);
                yield return null;
            }
        }

        private static bool HasFocus(VisualElement field) =>
            field.panel?.focusController.focusedElement is VisualElement focus &&
            (focus == field || field.Contains(focus));

        [Test] public void SpecificInspectorUsesNativeControlsAndKeepsOverrides()
        {
            Assert.That(editor, Is.TypeOf<ToolkitFixtureEditor>());
            Assert.That(root.Q("field-ignored"), Is.Null);
            Assert.That(root.Q<IMGUIContainer>(), Is.Null);
            var slider = root.Q<SliderInt>();
            Assert.That(slider.style.marginLeft.value.value, Is.EqualTo(8));
            Assert.That(slider.labelElement.style.width.value.value, Is.EqualTo(84));
            var preview = root.Q("field-image").Q<Image>("asset-preview");
            Assert.That(preview.style.width.value.value, Is.EqualTo(46));
            Assert.That(preview.style.height.value.value, Is.EqualTo(42));
            Assert.That(root.Q("field-active").Query<Button>().ToList().Count, Is.EqualTo(2));
            Assert.That(root.Q("field-link").Q<InlineEditorElement>(), Is.Not.Null);
            Assert.That(root.Query<Label>().ToList().Exists(x => x.text == "Timing"), Is.True);
        }

        [Test] public void MultiSelectionProtectsListsButRetainsScalarFields()
        {
            var multiple = UnityEditor.Editor.CreateEditor(new Object[] { target, other });
            try
            {
                var ui = multiple.CreateInspectorGUI();
                Assert.That(ui.Q<SliderInt>(), Is.Not.Null);
                Assert.That(ui.Q<SearchableListElement>().Q<HelpBox>(), Is.Not.Null);
                Assert.That(ui.Q<Button>("add-button"), Is.Null);
            }
            finally { Object.DestroyImmediate(multiple); }
        }

        [UnityTest] public IEnumerator FilterEditsTheOriginalRowAndDisablesReordering()
        {
            yield return Show();
            var search = list.Q<ToolbarSearchField>();
            search.value = "TWO";
            Assert.That(list.Q<Foldout>("row-0").style.display.value, Is.EqualTo(DisplayStyle.None));
            var second = list.Q<Foldout>("row-1");
            second.value = true;
            yield return null;
            Assert.That(second.Q<Button>("up").enabledSelf, Is.False);
            var field = second.Q<IntegerField>();
            field.value = 17;
            yield return null;
            Assert.That(target.rows[1].count, Is.EqualTo(17));
            Assert.That(target.rows[0].count, Is.EqualTo(8));
            search.value = "";
            yield return Press(second.Q<Button>("up"));
            Assert.That(target.rows[0].title, Is.EqualTo("Two"));
            Undo.PerformUndo();
            yield return null;
            Assert.That(target.rows[1].title, Is.EqualTo("Two"));
        }

        [UnityTest] public IEnumerator NativeButtonsAndRangeWriteSerializedValues()
        {
            yield return Show();
            var buttons = root.Q("field-active").Query<Button>().ToList();
            yield return Press(buttons[0]);
            Assert.That(target.active, Is.True);
            yield return Press(buttons[1]);
            Assert.That(target.active, Is.False);
            var field = root.Q("field-range");
            field.Q<FloatField>("minimum").value = 4;
            yield return null;
            Assert.That(target.range, Is.EqualTo(new Vector2(4, 8)));
            field.Q<FloatField>("maximum").value = 3;
            yield return null;
            Assert.That(target.range, Is.EqualTo(new Vector2(4, 4)));
            field.Q<MinMaxSlider>().value = new Vector2(1, 7);
            yield return null;
            Assert.That(target.range, Is.EqualTo(new Vector2(1, 7)));
            Assert.That(field.Q<FloatField>("maximum").value, Is.EqualTo(7));
        }

        [UnityTest] public IEnumerator ListChangesArePrefabOverridesAndCanBeUndone()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/InspectorListTest.prefab");
            var source = new GameObject("Test", typeof(MeshRenderer));
            GameObject instance = null;
            try
            {
                var prefab = PrefabUtility.SaveAsPrefabAsset(source, path);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var renderer = instance.GetComponent<MeshRenderer>();
                int before = renderer.sharedMaterials.Length;
                using var serialized = new SerializedObject(renderer);
                var materials = new SearchableListElement(serialized.FindProperty("m_Materials"));
                window = ScriptableObject.CreateInstance<InspectorTestWindow>();
                window.rootVisualElement.Add(materials);
                window.Show();
                yield return null;
                yield return Press(materials.Q<Button>("add-button"));
                Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(before + 1));
                Assert.That(PrefabUtility.HasPrefabInstanceAnyOverrides(instance, false), Is.True);
                Assert.That(prefab.GetComponent<MeshRenderer>().sharedMaterials.Length, Is.EqualTo(before));
                Undo.PerformUndo();
                yield return null;
                Assert.That(renderer.sharedMaterials.Length, Is.EqualTo(before));
            }
            finally
            {
                if (window) window.Close();
                if (instance) Object.DestroyImmediate(instance);
                Object.DestroyImmediate(source);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [UnityTest] public IEnumerator AppendStartsFreshAndRevealsAnInvalidFilteredRow()
        {
            yield return Show();
            yield return Press(list.Q<Button>("add-button"));
            Assert.That(target.rows.Count, Is.EqualTo(3));
            Assert.That(target.rows[2].count, Is.EqualTo(3));
            Assert.That(target.rows[2].title, Is.Empty);
            var search = list.Q<ToolbarSearchField>();
            search.value = "One";
            var status = list.Q<ValidationElement>();
            Assert.That(status.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            yield return Press(status.Q<Button>());
            Assert.That(search.value, Is.Empty);
            Assert.That(list.Q<Foldout>("row-2").value, Is.True);
            Undo.PerformUndo();
            yield return null;
            Assert.That(target.rows.Count, Is.EqualTo(2));
            Undo.PerformRedo();
            yield return null;
            Assert.That(target.rows.Count, Is.EqualTo(3));
        }

        [UnityTest] public IEnumerator RenamingAFilteredRowKeepsTheEditorUntilFocusLeaves()
        {
            yield return Show();
            var search = list.Q<ToolbarSearchField>();
            search.value = "One";
            var row = list.Q<Foldout>("row-0");
            row.value = true;
            yield return WaitFor(() => row.Q<TextField>() != null, "Row title was not created.");
            var title = row.Q<TextField>();
            title.Focus();
            yield return WaitFor(() => HasFocus(title), "Row title did not receive focus.");
            title.value = "Changed";
            yield return WaitFor(() => target.rows[0].title == "Changed", "Title edit was not applied.");
            list.Refresh();
            Assert.That(row.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            search.Q<TextField>().Focus();
            yield return WaitFor(() => HasFocus(search), "Search field did not receive focus.");
            yield return WaitFor(() => row.style.display.value == DisplayStyle.None,
                "The renamed row stayed visible after focus left it.");
            Assert.That(target.rows[0].title, Is.EqualTo("Changed"));
        }

        [UnityTest] public IEnumerator SelfReferenceCannotRecursivelyExpand()
        {
            target.link = target;
            editor.serializedObject.Update();
            yield return Show();
            var inline = root.Q("field-link").Q<InlineEditorElement>();
            Assert.That(inline.Q<Foldout>().style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(inline.Q<ObjectField>().value, Is.SameAs(target));
        }

        [UnityTest] public IEnumerator ReferenceRemovalOnlyUnlinksAndUndoRestores()
        {
            yield return Show();
            var references = root.Q("field-references").Q<SearchableListElement>();
            references.Q<Foldout>("row-0").value = true;
            yield return Press(references.Q<Button>("remove-button"));
            Assert.That(target.references, Is.Empty);
            Assert.That(other != null, Is.True);
            Undo.PerformUndo();
            Assert.That(target.references[0], Is.SameAs(other));
            // Submit before the next binding update can rebuild the restored row.
            Submit(references.Q<Button>("add-button"));
            Assert.That(target.references.Length, Is.EqualTo(2));
            Assert.That(target.references[0], Is.SameAs(other));
            Assert.That(target.references[1], Is.Null);
            Assert.That(references.Q<Foldout>("row-1").value, Is.True);
        }

        [UnityTest] public IEnumerator StaleRemoveDoesNotDeleteTheReplacementRow()
        {
            yield return Show();
            var row = list.Q<Foldout>("row-0");
            row.value = true;
            var remove = row.Q<Button>("remove-button");
            using (var external = new SerializedObject(target))
            {
                external.FindProperty("rows").DeleteArrayElementAtIndex(0);
                external.ApplyModifiedProperties();
            }
            Submit(remove);
            Assert.That(target.rows.Count, Is.EqualTo(1));
            Assert.That(target.rows[0].title, Is.EqualTo("Two"));
            Assert.That(list.Q<Foldout>("row-1"), Is.Null);
        }

        [UnityTest] public IEnumerator InlineEditorBindsOriginalAndReleasesOnUnlink()
        {
            target.link = other;
            editor.serializedObject.Update();
            yield return Show();
            var inline = root.Q("field-link").Q<InlineEditorElement>();
            var details = inline.Q<Foldout>();
            details.value = true;
            for (int i = 0; i < 5; i++) yield return null;
            var nested = details.Q<SliderInt>();
            Assert.That(nested, Is.Not.Null);
            nested.value = 7;
            yield return null;
            Assert.That(other.speed, Is.EqualTo(7));
            Assert.That(target.speed, Is.Zero);
            inline.Q<ObjectField>().value = null;
            for (int i = 0; i < 12; i++) yield return null;
            Assert.That(target.link, Is.Null);
            Assert.That(details.Q<SliderInt>(), Is.Null);
        }
    }
}
