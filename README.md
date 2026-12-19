# SWeetJelly Editor

`SWeetJelly Editor` is a Unity editor utility package for SWeetJelly projects. It provides inspector attributes, custom drawer infrastructure, shared editor GUI helpers, editor style resources, and small Unity Editor convenience tools.

Version 2.1.0 requires Unity 6.3 LTS, Utils 2.0.0 and uGUI 2.0.0. Generic Inspectors use native UI Toolkit. Bundled styles work without an import, and existing project overrides take priority. See the [2.0 migration notes][migration] and [architecture][architecture].

## Git installation

Once the `v2.1.0` tag is published, include both Git packages in the project's `Packages/manifest.json`. Projects using Editor 2.0.0 can keep their existing Utils pin.

```json
{
  "dependencies": {
    "com.sweetjelly.editor": "https://github.com/sweetjellystudio/sweetjelly-editor.git#v2.1.0",
    "com.sweetjelly.utils": "https://github.com/sweetjellystudio/sweetjelly-utils.git#v2.0.0"
  }
}
```

## Custom Inspectors

Use [BaseInspector and the UI Toolkit controls](Documentation~/toolkit-inspectors.md) for new Editor-only extensions. The **Inspector Showcase** sample includes a searchable list with inline values, original asset editing and validation. Existing `SweetJellyEditor` and `GUIRenderer` extensions remain available during migration.

## Features

- Inspector attributes for grouping, conditions, labels, buttons, tabs, and read-only states
- Property drawers for sliders, toggles, enum flags, references, previews, and min/max values
- Metadata drawers such as info boxes and value-changed callbacks
- `BaseInspector`, searchable lists, inline references and validation messages for custom Inspectors
- Shared editor GUI/style helpers and custom editor skin resources
- TextMeshPro helper utilities and atlas generation helpers

## Assemblies

```text
Runtime/Attributes
  SWeetJelly.Editor.Attributes

Editor
  SWeetJelly.Editor
```

Use `SWeetJelly.Editor.Attributes` from runtime code when you need attributes on serialized fields. Editor-only helpers live in `SWeetJelly.Editor` and should only be referenced by editor assemblies.

## Basic Usage

```csharp
using SWeetJelly.Editor.Attributes;
using UnityEngine;

public sealed class SampleSettings : MonoBehaviour
{
    [BoxGroup("Timing")]
    [Slider(0f, 10f)]
    [SerializeField] private float duration = 1f;

    [ShowIf(nameof(useAdvanced))]
    [SerializeField] private int advancedValue;

    [SerializeField] private bool useAdvanced;

    [Button("Reset Values")]
    private void ResetValues()
    {
        duration = 1f;
        advancedValue = 0;
    }
}
```

## Common Attributes

- `Button`, `InlineButton`
- `ShowIf`, `HideIf`, `Hide`
- `EnableIf`, `DisableIf`, `ReadOnly`
- `Group`, `BoxGroup`, `Foldout`, `BoxFoldout`, `HorizontalGroup`
- `Tab`, `Label`, `LabelWidth`, `Indent`, `Order`
- `InfoBox`, `OnValueChanged`
- `Slider`, `MinMaxSlider`, `Toggle`, `OnOff`, `EnumFlags`
- `DrawReference`, `ShowAssetPreview`, `ShowNonSerializedField`

## Notes

This package is editor-focused. Runtime gameplay code should depend only on `SWeetJelly.Editor.Attributes` when serialized-field annotations are needed, and should avoid referencing editor-only APIs.

[migration]: Documentation~/migration-2.0.md
[architecture]: ARCHITECTURE.md
