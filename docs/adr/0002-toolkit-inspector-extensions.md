#   Author new Inspector extensions with UI Toolkit

The default Inspector already uses UI Toolkit, but inheriting SweetJellyEditor still selects the IMGUI lifecycle. Consumer packages need reusable controls without imposing an Editor dependency on runtime settings.

Use BaseInspector and composable VisualElements for new work. Deprecate the SweetJellyEditor and GUIRenderer extension path in documentation and hide those entry points from completion. Keep the existing OnInspectorGUI and OnGUI contracts during migration. Preserve custom Inspector priority and the compatibility fallback described in [ADR 0001](0001-native-inspectors-and-imgui-compatibility.md).

Removal requires a review of remaining downstream subclasses and custom metadata, a replacement for each supported editing workflow, a published migration window and a breaking release. Runtime annotations, existing asset GUIDs and serialized keys remain independent of the Inspector technology.
