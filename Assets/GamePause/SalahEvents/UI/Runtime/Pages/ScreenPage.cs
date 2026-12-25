using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.UI
{
    /// <summary>One page of the full screen. It names its parts at every drawing; the model holds the state.</summary>
    internal abstract class ScreenPage
    {
        protected PrayerTimesScreen Screen { get; }
        protected PrayerTexts Texts => Screen.Texts;
        protected PrayerScreenParts Parts => Screen.Parts;
        protected PrayerTimesModel Model => Screen.Model;

        protected ScreenPage(PrayerTimesScreen screen)
        {
            Screen = screen;
        }

        public abstract string Title { get; }

        public abstract void Draw(PartList list);

        protected string Time(PrayerType prayer) => Texts.Time(Model.GetTime(prayer));
    }
}
