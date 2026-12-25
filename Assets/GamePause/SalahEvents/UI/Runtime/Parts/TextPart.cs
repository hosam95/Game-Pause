using TMPro;
using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    public sealed class TextPart : ScreenPart
    {
        [SerializeField] private TMP_Text _text;

        public void Set(string text) => _text.text = text;
    }
}
