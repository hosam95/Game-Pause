using System;
using System.Collections.Generic;
using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    /// <summary>Two or three choices side by side.</summary>
    public sealed class SegmentsPart : ScreenPart
    {
        [SerializeField] [Tooltip("Copied for each choice")] private ChoicePart _first;

        private readonly List<ChoicePart> _choices = new List<ChoicePart>();

        public readonly struct Segment
        {
            public readonly string Name;
            public readonly string Detail;
            public readonly bool Chosen;
            public readonly Action OnClick;

            public Segment(string name, bool chosen, Action onClick, string detail = null)
            {
                Name = name;
                Detail = detail;
                Chosen = chosen;
                OnClick = onClick;
            }
        }

        /// <returns>True when choices were added, which need the theme.</returns>
        public bool Set(params Segment[] segments)
        {
            if (_choices.Count == 0) _choices.Add(_first);
            bool added = false;
            while (_choices.Count < segments.Length)
            {
                _choices.Add(Instantiate(_first, _first.transform.parent));
                added = true;
            }
            for (int i = 0; i < _choices.Count; i++)
            {
                _choices[i].gameObject.SetActive(i < segments.Length);
                if (i < segments.Length) _choices[i].Set(segments[i].Name, segments[i].Detail, null, segments[i].Chosen, segments[i].OnClick);
            }
            return added;
        }
    }
}
