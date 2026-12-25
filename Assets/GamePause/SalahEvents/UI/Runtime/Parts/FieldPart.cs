using System;
using TMPro;
using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    /// <summary>A text field: the search, or a number with a label.</summary>
    public sealed class FieldPart : ScreenPart
    {
        [SerializeField] private TMP_InputField _field;
        [SerializeField] [Tooltip("May be none")] private TMP_Text _label;

        /// <param name="value">Replaces what is in the field, unless the player is typing there.</param>
        /// <param name="onChanged">On every letter. May be null.</param>
        /// <param name="onDone">When the player leaves the field. May be null.</param>
        public void Set(string label, string value, Action<string> onChanged, Action<string> onDone)
        {
            if (_label != null) _label.text = label;
            if (_field.placeholder is TMP_Text placeholder) placeholder.text = _label == null ? label : "";
            if (!_field.isFocused) _field.SetTextWithoutNotify(value);
            _field.onValueChanged.RemoveAllListeners();
            _field.onEndEdit.RemoveAllListeners();
            if (onChanged != null) _field.onValueChanged.AddListener(x => onChanged(x));
            if (onDone != null) _field.onEndEdit.AddListener(x => onDone(x));
        }
    }
}
