using TMPro;
using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    /// <summary>A line that says whether something is sure.</summary>
    public sealed class NoticePart : ScreenPart
    {
        [SerializeField] private TMP_Text _text;
        [SerializeField] private GameObject _goodIcon;
        [SerializeField] private GameObject _warningIcon;

        public void Set(string text, bool good)
        {
            _text.text = text;
            _goodIcon.SetActive(good);
            _warningIcon.SetActive(!good);
        }
    }
}
