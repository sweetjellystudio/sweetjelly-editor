using System;
using System.Reflection;
using SWeetJelly.Editor.Attributes;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace SWeetJelly.Editor
{
    internal static class NativePropertyControls
    {
        internal static VisualElement Create(SerializedProperty property, string label, FieldInfo field, bool drawer = false)
        {
            var result = Control(property, label, field);
            bool custom = result != null;
            // Creating another PropertyField from its own drawer would recurse.
            if (result == null && drawer)
                return new HelpBox($"Unsupported field type for {label}.", HelpBoxMessageType.Warning);
            result ??= new PropertyField(property, label);
            var indent = field?.GetCustomAttribute<IndentAttribute>();
            if (indent != null) result.style.marginLeft = indent.Space;
            var width = field?.GetCustomAttribute<LabelWidthAttribute>();
            if (width != null)
            {
                void SizeLabel()
                {
                    var caption = result.Q<Label>(className: "unity-base-field__label");
                    if (caption == null) return;
                    caption.style.minWidth = caption.style.width = width.Width;
                    caption.style.flexGrow = 0;
                }
                SizeLabel();
                result.RegisterCallback<AttachToPanelEvent>(_ => result.schedule.Execute(SizeLabel));
            }
            if (custom && !drawer && field?.GetCustomAttribute<LineSpacerAttribute>() is LineSpacerAttribute spacer)
            {
                var group = new VisualElement();
                group.Add(LineSpacerDrawer.Create(spacer));
                group.Add(result);
                return group;
            }
            return result;
        }

        private static VisualElement Control(SerializedProperty property, string label, FieldInfo field)
        {
            var slider = field?.GetCustomAttribute<SliderAttribute>();
            if (slider != null && property.propertyType == SerializedPropertyType.Float)
                return Bind(new UnityEngine.UIElements.Slider(label, slider.MinValue, slider.MaxValue) { showInputField = true }, property);
            if (slider != null && property.propertyType == SerializedPropertyType.Integer)
                return Bind(new SliderInt(label, (int)slider.MinValue, (int)slider.MaxValue) { showInputField = true }, property);
            if (property.propertyType == SerializedPropertyType.Boolean)
            {
                var onOff = field?.GetCustomAttribute<OnOffAttribute>();
                if (onOff != null) return Bind(new OnOffField(label, onOff.IsWide), property);
                if (field?.GetCustomAttribute<ToggleAttribute>() != null) return Bind(new Toggle(label), property);
            }
            if (property.propertyType == SerializedPropertyType.Enum && field?.GetCustomAttribute<EnumFlagsAttribute>() != null)
                return Bind(new EnumFlagsField(label, (Enum)Enum.ToObject(ElementType(field.FieldType), property.intValue)), property);

            var range = field?.GetCustomAttribute<MinMaxSliderAttribute>();
            if (range != null)
            {
                if (property.propertyType == SerializedPropertyType.Vector2)
                {
                    var value = property.vector2Value;
                    var sliderControl = new MinMaxSlider(label, value.x, value.y, range.MinValue, range.MaxValue);
                    Bind(sliderControl, property);
                    return RangeFields(sliderControl, property);
                }
                if (property.type == "DuoFloat")
                    return DuoRange(property, label, range);
            }

            if (property.propertyType != SerializedPropertyType.ObjectReference) return null;
            var preview = field?.GetCustomAttribute<ShowAssetPreviewAttribute>();
            var inline = field?.GetCustomAttribute<DrawReferenceAttribute>() != null;
            if (!inline && preview == null) return null;
            var type = ElementType(field.FieldType);
            VisualElement control = inline
                ? new InlineEditorElement(property, type, label)
                : Bind(new ObjectField(label) { objectType = type, allowSceneObjects = !EditorUtility.IsPersistent(property.serializedObject.targetObject) }, property);
            if (preview == null) return control;
            var root = new VisualElement();
            root.Add(control);
            var image = new Image { name = "asset-preview", scaleMode = ScaleMode.ScaleToFit };
            image.style.width = preview.Width;
            image.style.height = preview.Height;
            root.Add(image);
            IVisualElementScheduledItem pending = null;
            void Refresh(SerializedProperty current)
            {
                pending?.Pause();
                var asset = current.hasMultipleDifferentValues ? null : current.objectReferenceValue;
                image.style.display = asset ? DisplayStyle.Flex : DisplayStyle.None;
                image.image = asset ? AssetPreview.GetAssetPreview(asset) ?? AssetPreview.GetMiniThumbnail(asset) : null;
                if (!asset) return;
                int attempts = 0;
                pending = image.schedule.Execute(() =>
                {
                    var texture = asset ? AssetPreview.GetAssetPreview(asset) : null;
                    if (texture) image.image = texture;
                    if (texture || !asset || ++attempts >= 20) pending.Pause();
                }).Every(100);
            }
            image.TrackPropertyValue(property, Refresh);
            Refresh(property);
            return root;
        }

        private static VisualElement DuoRange(SerializedProperty property, string label, MinMaxSliderAttribute range)
        {
            var first = property.FindPropertyRelative("firstValue");
            var second = property.FindPropertyRelative("secondValue");
            var input = new MinMaxSlider(label, first.floatValue, second.floatValue, range.MinValue, range.MaxValue);
            void Refresh(SerializedProperty _)
            {
                input.showMixedValue = first.hasMultipleDifferentValues || second.hasMultipleDifferentValues;
                input.SetValueWithoutNotify(new Vector2(first.floatValue, second.floatValue));
            }
            input.RegisterValueChangedCallback(evt =>
            {
                first.floatValue = evt.newValue.x;
                second.floatValue = evt.newValue.y;
                property.serializedObject.ApplyModifiedProperties();
            });
            input.TrackPropertyValue(property, Refresh);
            Refresh(property);
            return RangeFields(input, property);
        }

        private static VisualElement RangeFields(MinMaxSlider slider, SerializedProperty property)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            var lower = new FloatField { name = "minimum", tooltip = "Minimum", isDelayed = true };
            var upper = new FloatField { name = "maximum", tooltip = "Maximum", isDelayed = true };
            lower.style.width = upper.style.width = 48;
            slider.style.flexGrow = 1;
            slider.style.minWidth = 0;
            row.Add(slider);
            row.Add(lower);
            row.Add(upper);
            void Refresh()
            {
                lower.showMixedValue = upper.showMixedValue = slider.showMixedValue;
                lower.SetValueWithoutNotify(slider.value.x);
                upper.SetValueWithoutNotify(slider.value.y);
            }
            lower.RegisterValueChangedCallback(evt =>
            {
                slider.value = new Vector2(Mathf.Clamp(evt.newValue, slider.lowLimit, slider.value.y), slider.value.y);
                Refresh();
            });
            upper.RegisterValueChangedCallback(evt =>
            {
                slider.value = new Vector2(slider.value.x, Mathf.Clamp(evt.newValue, slider.value.x, slider.highLimit));
                Refresh();
            });
            slider.RegisterValueChangedCallback(_ => Refresh());
            row.TrackPropertyValue(property, _ => row.schedule.Execute(Refresh));
            Refresh();
            return row;
        }

        internal static Type ElementType(Type type) => type.IsArray ? type.GetElementType() :
            type.IsGenericType && type.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>)
                ? type.GetGenericArguments()[0] : type;

        private static VisualElement Bind(VisualElement control, SerializedProperty property)
        {
            ((IBindable)control).BindProperty(property);
            return control;
        }

        private sealed class OnOffField : BaseField<bool>
        {
            private readonly Button on;
            private readonly Button off;

            internal OnOffField(string label, bool wide) : base(label, new VisualElement())
            {
                var buttons = this.Q(className: inputUssClassName);
                buttons.style.flexDirection = FlexDirection.Row;
                if (!wide) buttons.style.maxWidth = 100;
                on = new Button(() => value = true) { text = "On" };
                off = new Button(() => value = false) { text = "Off" };
                on.style.flexGrow = off.style.flexGrow = 1;
                buttons.Add(on);
                buttons.Add(off);
                UpdateMixedValueContent();
            }

            public override void SetValueWithoutNotify(bool newValue)
            {
                base.SetValueWithoutNotify(newValue);
                UpdateMixedValueContent();
            }

            protected override void UpdateMixedValueContent()
            {
                if (on == null) return;
                on.style.unityFontStyleAndWeight = !showMixedValue && value ? FontStyle.Bold : FontStyle.Normal;
                off.style.unityFontStyleAndWeight = !showMixedValue && !value ? FontStyle.Bold : FontStyle.Normal;
            }
        }
    }
}
