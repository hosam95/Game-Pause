using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    /// <summary>What the full screen and the small list share: the look, the words, the parts and the times.</summary>
    public abstract class PrayerView : MonoBehaviour
    {
        [SerializeField] [Tooltip("The look: colours, images and font")] private PrayerScreenTheme _theme;
        [SerializeField] [Tooltip("The words")] private PrayerScreenTexts _texts;
        [SerializeField] [Tooltip("The prefabs that the screen is made of")] private PrayerScreenParts _parts;

        private bool _dressed;

        /// <summary>Can be changed while the game runs.</summary>
        public PrayerScreenTheme Theme
        {
            get => _theme;
            set
            {
                _theme = value;
                if (!_dressed) return;
                Dress(gameObject, false);
                if (isActiveAndEnabled) Draw();
            }
        }

        /// <summary>Set it before the screen first opens.</summary>
        public PrayerScreenTexts TextsAsset
        {
            get => _texts;
            set => _texts = value;
        }

        internal PrayerScreenParts Parts => _parts;
        internal PrayerTexts Texts => _texts.Texts;
        internal PrayerTimesSource Source { get; private set; }
        internal PrayerTimesModel Model => Source.Model;

        /// <summary>Shows the current state. Called again after every change.</summary>
        internal abstract void Draw();

        private protected virtual void OnEnable()
        {
            if (!_dressed)
            {
                Dress(gameObject, true);
                _dressed = true;
            }
            Source = PrayerTimesSource.FindOrCreate();
            Model.Changed += Draw;
            Source.SearchChanged += Draw;
            Draw();
        }

        private protected virtual void OnDisable()
        {
            if (Source == null) return;
            Model.Changed -= Draw;
            Source.SearchChanged -= Draw;
        }

        /// <param name="isNew">Not seen before, so it is not mirrored yet.</param>
        internal void Dress(GameObject root, bool isNew)
        {
            _theme.Apply(root);
            foreach (ScreenPart part in root.GetComponentsInChildren<ScreenPart>(true)) part.OnThemed(_theme);
            if (isNew && _texts.RightToLeft) PartList.Mirror(root);
        }

        /// <summary>The badge of a changed prayer. Null when the time is automatic.</summary>
        internal string Badge(PrayerTimes.Enums.PrayerType prayer)
        {
            int minutes = Model.GetDifference(prayer);
            return minutes == 0 ? null : string.Format(Texts.MovedBadge, Texts.Signed(minutes));
        }
    }
}
