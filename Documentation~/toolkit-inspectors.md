#   Build a custom Inspector

Reference `SWeetJelly.Editor` from an Editor-only assembly. Runtime data can use `SWeetJelly.Editor.Attributes` independently. Import **Inspector Showcase** for the [working example](../Samples~/Inspector%20Showcase/Editor/ListShowcaseEditor.cs).

##  Extend the existing form

Derive your specific `[CustomEditor]` from `BaseInspector`. Override `CreateField` to replace an individual input and return null for the other fields. The standard body retains labels, groups, conditions, actions and callbacks. Use `BuildInspector` to control layout. The example assumes a consumer-defined `RecipeBook` with a serialized list named `recipes`.

```csharp
using SWeetJelly.Editor;
using UnityEditor;
using UnityEngine.UIElements;

[CustomEditor(typeof(RecipeBook)), CanEditMultipleObjects]
public sealed class RecipeBookEditor : BaseInspector
{
    protected override void BuildInspector(VisualElement root)
    {
        root.Add(CreateDefaultInspector("m_Script"));
    }

    protected override VisualElement CreateField(SerializedProperty property)
    {
        if (property.propertyPath != "recipes") return null;
        return new SearchableListElement(property,
            label: row => row.FindPropertyRelative("title").stringValue,
            validate: row => string.IsNullOrWhiteSpace(row.FindPropertyRelative("title").stringValue)
                ? "Enter a title." : null);
    }
}
```

Unity binds the returned tree. Use one default body per Inspector. Exclusions refer to top-level property paths. A consumer with special ordering can exclude a field and add its own bound control above or below the body. For a fully custom layout, omit the default body and supply the controls and conditions directly.

##  Work with lists

*   `SearchableListElement` accepts a serialized list or array. Search filters the displayed titles using case-insensitive matching. The row callbacks receive the original serialized element. Treat their properties as temporary. Keep labels and validators read-only and inexpensive. Call `Refresh()` if a label or issue depends on a different asset.
*   Expand a row to edit its fields. **Up** and **Down** work with an empty filter. **Remove** deletes a slot and keeps referenced assets. **+** appends a new default value or an empty reference, clears the filter and opens the new row. Supply `initialize` for a custom default or a class without a public parameterless constructor. Set every required field explicitly in that case.
*   The validator returns a message for an invalid row and null for a valid row. The total includes hidden rows. **Show** clears the filter and opens the first issue. Supply feature-specific keys and uniqueness checks in the consumer.
*   Multi-selection retains ordinary field editing. Select one owner to change the list. Edits use serialized properties, with Undo and prefab overrides. The control draws one title per item and builds details only for the expanded row.
*   `InlineEditorElement(reference, typeof(MyAsset))` binds an object picker and an **Edit original** foldout. The foldout edits the referenced object's serialized fields. Other consumers see those changes. It closes the binding on detach, collapse or reference replacement. Mixed, empty and cyclic references suppress the details. Use the asset's own Inspector for specialized authoring tools.
*   Use `ValidationElement.SetMessage(text, type, onShow)` for a message and an optional **Show** action. Pass null for the text to hide it.

##  Migrate legacy extensions

| Current use | UI Toolkit path |
| --- | --- |
| SweetJellyEditor.OnInspectorGUI, script visibility | BaseInspector.BuildInspector and CreateDefaultInspector with optional exclusions |
| GUIRenderer.OnGUI, EditorGUILayoutCustom.ShowList | A returned VisualElement, PropertyField or SearchableListElement |
| DrawReference, preview, label width and indentation | Keep the existing attributes. Reference details, Image previews and field sizing are native. |
| Boolean, On/Off, sliders, enum flags, MinMax and LineSpacer | The existing drawers now provide UI Toolkit creation methods. Range endpoints accept delayed numeric edits. |
| Tabs, groups, conditions, action buttons and callbacks | Use the built-in annotations in the default body. Use custom elements for consumer-specific rules. |

SweetJellyEditor and GUIRenderer are deprecated for new extensions. Existing subclasses keep their IMGUI entry points. The fallback Inspector still routes third-party group, condition or metadata annotations to the compatibility renderer. Audit such annotations before opting into BaseInspector. Port custom visibility and grouping logic explicitly. IMGUI-only helpers such as file and type pickers, GUISkin styles and consumer-defined drawers retain their existing API. Removal has no scheduled version.

For each migrated Inspector exercise mixed selection, Undo/Redo, prefab overrides, edit callbacks and rendering after reopening. Check reference replacement and accidental cycles. Reuse the same serialized property names and keep consumer-specific validation out of the generic UI.
