using System;
using System.Collections.Generic;
using System.Linq;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;

namespace GamePause.SalahEvents.UI
{
    /// <summary>The method of another city or of an organisation, each with what it would change today.</summary>
    internal sealed class MethodPage : ScreenPage
    {
        private const int MaxCities = 20; // each one shown is calculated

        private string _search = "";

        public MethodPage(PrayerTimesScreen screen) : base(screen) { }

        public override string Title => Texts.MethodTitle;

        public override void Draw(PartList list)
        {
            if (Model.Place == null)
            {
                Screen.GoToMain();
                return;
            }
            PrayerSettings settings = Model.Settings;
            PrayerCity here = Model.Place.City;
            PartList page = list.Group(Parts.Section, "Methods");
            page.Body("Help", Texts.MethodHelp);
            page.Add(Parts.Choice, "Automatic").Set(Texts.Automatic, Texts.AutomaticMethodDetail, null,
                !settings.Preset.HasValue && settings.MethodCityId == null, () => Choose(Model.ChooseAutomaticMethod));
            page.Add(Parts.Search, "Search").Set(Texts.SearchMethod, _search, x =>
            {
                _search = x;
                Screen.Draw();
            }, null);

            page.Heading("Cities", Texts.AsInCity);
            List<PrayerCity> cities = PrayerTexts.FindCities(Model.Database, _search, here.CountryCode).Where(x => x != here).ToList();
            foreach (PrayerCity city in cities.Take(MaxCities))
            {
                PrayerCity one = city;
                page.Add(Parts.Choice, city.Id).Set(PrayerTexts.CityName(city), city.Country, Texts.Differences(Model.CompareMethod(city.Id, null)),
                    !settings.Preset.HasValue && settings.MethodCityId == city.Id, () => Choose(() => Model.ChooseCityMethod(one.Id)));
            }
            if (cities.Count == 0) page.Note("No city", Texts.NothingFound);
            if (cities.Count > MaxCities) page.Note("More", string.Format(Texts.MoreFound, cities.Count - MaxCities));
            page.Note("Fixed", Texts.NoFixedTimes);

            page.Heading("Organisations", Texts.AsOrganisation);
            bool any = false;
            foreach (CalculationMethod preset in Texts.FindOrganisations(_search))
            {
                CalculationMethod one = preset;
                any = true;
                PrayerTexts.Choice text = Texts.Organisations[(int)preset];
                page.Add(Parts.Choice, preset.ToString()).Set(text.Name, text.Detail, Texts.Differences(Model.CompareMethod(null, preset)),
                    settings.Preset == preset, () => Choose(() => Model.ChoosePreset(one)));
            }
            if (!any) page.Note("No organisation", Texts.NothingFound);
            page.End();
        }

        private void Choose(Action choose)
        {
            Screen.GoToMain();
            Screen.EditWithToast(choose, () => string.Format(Texts.ChangedMethod, Texts.Method(Model)));
        }
    }
}
