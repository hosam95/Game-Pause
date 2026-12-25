using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GamePause.SalahEvents.UI
{
    public sealed class ButtonPart : ScreenPart
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _text;

        public void Set(string text, Action onClick)
        {
            _text.text = text;
            OnClick(_button, onClick);
        }
    }
}
