using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using SWeetJelly.Editor.Attributes;

namespace SWeetJelly.Editor
{
    [CustomPropertyDrawer(typeof(LineSpacerAttribute))]
    public class LineSpacerDrawer : DecoratorDrawer
    {
        public override VisualElement CreatePropertyGUI() => Create((LineSpacerAttribute)attribute);

        internal static VisualElement Create(LineSpacerAttribute spacer)
        {
            var line = new VisualElement();
            line.style.minHeight = spacer.Height;
            line.style.borderBottomWidth = 1;
            line.style.borderBottomColor = Color.gray;
            if (!string.IsNullOrEmpty(spacer.Title))
                line.Add(new Label(spacer.Title) { style = { unityFontStyleAndWeight = FontStyle.Bold } });
            return line;
        }

        public override void OnGUI(Rect position)
        {
            LineSpacerAttribute lineSpacer = (LineSpacerAttribute)attribute;

            if(!string.IsNullOrEmpty(lineSpacer.Title))
            {
                EditorGUI.LabelField(new Rect(position.x, position.y + lineSpacer.Height - 12, position.width, 18), lineSpacer.Title, EditorStyles.boldLabel);
                EditorGUI.LabelField(new Rect(position.x, position.y + lineSpacer.Height, position.width, lineSpacer.Height), "", GUI.skin.horizontalSlider);
            }
            else
            {
                EditorGUI.LabelField(new Rect(position.x, position.y, position.width, lineSpacer.Height), "", GUI.skin.horizontalSlider);
            }
        }

        public override float GetHeight()
        {
            LineSpacerAttribute lineSpacer = (LineSpacerAttribute)attribute;

            float height = base.GetHeight();
            if (!string.IsNullOrEmpty(lineSpacer.Title))
            {
                height += lineSpacer.Height;
            }

            return height;
        }
    }
}
