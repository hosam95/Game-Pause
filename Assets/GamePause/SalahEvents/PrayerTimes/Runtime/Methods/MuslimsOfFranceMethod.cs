using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.PrayerTimes.Methods
{
    /// <summary>
    /// Muslims of France (formerly UOIF) calculation method.
    /// </summary>
    public sealed class MuslimsOfFranceMethod : BaseCalculationMethod
    {
        public override CalculationMethod Method => CalculationMethod.MuslimsOfFrance;
        public override string Name => "Muslims of France (formerly UOIF)";
        
        public override MethodParameters Parameters { get; } = new MethodParameters(
            fajrAngle: 12.0,
            ishaAngle: 12.0
        );
    }
}