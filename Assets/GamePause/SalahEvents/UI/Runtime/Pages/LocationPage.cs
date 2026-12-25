using System.Collections.Generic;
using System.Linq;
using GamePause.SalahEvents.PrayerTimes.Data;

namespace GamePause.SalahEvents.UI
{
    /// <summary>The player says where they are.</summary>
    internal sealed class LocationPage : ScreenPage
    {
        private const int MaxCities = 40;

        private string _search = "";

        public LocationPage(PrayerTimesScreen screen) : base(screen) { }

        public override string Title => Texts.LocationTitle;

        public override void Draw(PartList list)
        {
            PrayerCity here = Model.Place?.City;
            PartList page = list.Group(Parts.Section, "Location");
            page.Body("Help", Texts.LocationHelp);
            if (Screen.Source.IsSearching) page.Note("Searching", Texts.Searching);
            else
            {
                if (Screen.Source.SearchFailed) page.Add(Parts.Notice, "Failed").Set(Texts.LocationFailed, false);
                page.Button(Parts.SecondButton, "Find", Texts.UseMyLocation, Screen.Source.FindLocation);
            }
            page.Add(Parts.Search, "Search").Set(Texts.SearchCity, _search, x =>
            {
                _search = x;
                Screen.Draw();
            }, null);

            List<PrayerCity> cities = PrayerTexts.FindCities(Model.Database, _search, here?.CountryCode);
            foreach (PrayerCity city in cities.Take(MaxCities))
            {
                PrayerCity one = city;
                page.Add(Parts.Choice, city.Id).Set(PrayerTexts.CityName(city), city.Country, null, city == here, () =>
                {
                    Screen.Source.ChooseCity(one);
                    Screen.GoToMain();
                });
            }
            if (cities.Count == 0) page.Note("None", Texts.NothingFound);
            if (cities.Count > MaxCities) page.Note("More", string.Format(Texts.MoreFound, cities.Count - MaxCities));
            page.End();
        }
    }
}
