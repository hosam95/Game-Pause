using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace GamePause.SalahEvents.UI
{
    /// <summary>
    /// Fills a layout group with parts. Every drawing names all parts again; those with the same key stay the same object,
    /// so the scroll position, the selected button and a field that is being typed in survive.
    /// </summary>
    internal sealed class PartList
    {
        private readonly Transform _parent;
        private readonly PrayerView _view;
        private readonly Dictionary<string, ScreenPart> _all = new Dictionary<string, ScreenPart>();
        private readonly HashSet<string> _used = new HashSet<string>();

        public PartList(Transform parent, PrayerView view)
        {
            _parent = parent;
            _view = view;
        }

        public PartList(Transform parent, PartList owner) : this(parent, owner._view) { }

        private PrayerScreenParts Parts => _view.Parts;

        public PartList Begin()
        {
            _used.Clear();
            return this;
        }

        /// <summary>Hides what was not named since <see cref="Begin"/>.</summary>
        public void End()
        {
            foreach (KeyValuePair<string, ScreenPart> pair in _all)
            {
                if (!_used.Contains(pair.Key)) pair.Value.gameObject.SetActive(false);
            }
        }

        public T Add<T>(T prefab, string key) where T : ScreenPart
        {
            if (!_all.TryGetValue(key, out ScreenPart part))
            {
                part = Object.Instantiate(prefab, _parent, false);
                part.name = key;
                _all.Add(key, part);
                _view.Dress(part.gameObject, true);
            }
            part.transform.SetSiblingIndex(_used.Count);
            part.gameObject.SetActive(true);
            _used.Add(key);
            return (T)part;
        }

        public void Text(TextPart prefab, string key, string text) => Add(prefab, key).Set(text);
        public void Heading(string key, string text) => Text(Parts.Heading, key, text);
        public void Body(string key, string text) => Text(Parts.Body, key, text);
        public void Note(string key, string text) => Text(Parts.Note, key, text);
        public void Button(ButtonPart prefab, string key, string text, System.Action onClick) => Add(prefab, key).Set(text, onClick);

        /// <summary>Call <see cref="End"/> on the result.</summary>
        public PartList Group(GroupPart prefab, string key) => Add(prefab, key).Open(this);

        public void Segments(string key, params SegmentsPart.Segment[] segments)
        {
            SegmentsPart part = Add(Parts.Segments, key);
            if (part.Set(segments)) _view.Dress(part.gameObject, false); // the copies are mirrored already
        }

        /// <summary>Mirrors layout groups and texts for languages written from right to left.</summary>
        internal static void Mirror(GameObject root)
        {
            foreach (HorizontalOrVerticalLayoutGroup group in root.GetComponentsInChildren<HorizontalOrVerticalLayoutGroup>(true))
            {
                if (group.GetComponent<StepperPart>() != null) continue;
                RectOffset p = group.padding;
                group.padding = new RectOffset(p.right, p.left, p.top, p.bottom);
                if (group is HorizontalLayoutGroup) group.reverseArrangement = !group.reverseArrangement;
                group.childAlignment = MirrorAnchor(group.childAlignment);
            }
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.horizontalAlignment == HorizontalAlignmentOptions.Left) text.horizontalAlignment = HorizontalAlignmentOptions.Right;
                else if (text.horizontalAlignment == HorizontalAlignmentOptions.Right) text.horizontalAlignment = HorizontalAlignmentOptions.Left;
            }
        }

        private static TextAnchor MirrorAnchor(TextAnchor anchor)
        {
            int column = (int)anchor % 3;
            return (TextAnchor)((int)anchor - column + 2 - column);
        }
    }
}
