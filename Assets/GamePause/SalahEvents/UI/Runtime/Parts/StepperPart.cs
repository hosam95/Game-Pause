using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GamePause.SalahEvents.UI
{
    /// <summary>A value between a minus and a plus button. Not mirrored: less stays on the left.</summary>
    public sealed class StepperPart : ScreenPart
    {
        [SerializeField] private Button _less;
        [SerializeField] private Button _more;
        [SerializeField] private TMP_Text _value;

        public void Set(string value, Action<int> onStep, bool canLess = true, bool canMore = true)
        {
            _value.text = value;
            _less.interactable = canLess;
            _more.interactable = canMore;
            OnClick(_less, () => onStep(-1));
            OnClick(_more, () => onStep(1));
        }
    }
}
