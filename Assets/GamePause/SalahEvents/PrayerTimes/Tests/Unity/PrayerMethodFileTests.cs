using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Unity;
using NUnit.Framework;

namespace GamePause.SalahEvents.PrayerTimes.Tests
{
    [TestFixture]
    public class PrayerMethodFileTests
    {
        [Test]
        public void Load_BundledFile_IsFound()
        {
            PrayerMethodDatabase database = PrayerMethodFile.Load();

            Assert.AreEqual(1537, database.Cities.Count);
        }
    }
}
