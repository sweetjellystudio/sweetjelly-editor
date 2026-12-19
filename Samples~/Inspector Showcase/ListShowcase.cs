using System;
using System.Collections.Generic;
using SWeetJelly.Editor.Attributes;
using UnityEngine;

namespace SWeetJelly.Editor.Samples
{
    [CreateAssetMenu(menuName = "SWeetJelly/Editor/List Showcase")]
    public sealed class ListShowcase : ScriptableObject
    {
        [OnOff, LabelWidth(110)] public bool enabledForDemo = true;
        [ShowAssetPreview] public Texture2D icon;
        public List<Entry> entries = new List<Entry>
        {
            new Entry { title = "Morning" },
            new Entry { title = "Evening" }
        };
        public List<InspectorShowcase> shared = new List<InspectorShowcase>();

        [Serializable]
        public sealed class Entry
        {
            public string title = "";
            [Range(0, 1)] public float strength = 1;
        }
    }
}
