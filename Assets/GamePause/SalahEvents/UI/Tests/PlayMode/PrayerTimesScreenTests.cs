#if UNITY_EDITOR // the prefabs are loaded from the project
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using GamePause.Location;
using GamePause.SalahEvents.PrayerTimes.Data;
using GamePause.SalahEvents.PrayerTimes.Enums;
using GamePause.SalahEvents.PrayerTimes.Unity;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GamePause.SalahEvents.UI.PlayModeTests
{
    /// <summary>The prefabs in an empty scene, used through their buttons.</summary>
    public class PrayerTimesScreenTests
    {
        private const string Folder = "Assets/GamePause/SalahEvents/UI/";
        private static readonly string[] SavedKeys = { "GamePause_PrayerSettings", "GamePause_LocationData" };

        private string[] _saved;
        private GameObject _location;
        private LocationManager _manager;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _saved = SavedKeys.Select(x => PlayerPrefs.HasKey(x) ? PlayerPrefs.GetString(x) : null).ToArray(); // the developer's own
            foreach (string key in SavedKeys) PlayerPrefs.DeleteKey(key);
            PrayerTimesSource.UtcNow = () => new DateTime(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);

            _location = new GameObject("Location"); // one that asks nobody where it is
            _location.SetActive(false);
            _manager = _location.AddComponent<LocationManager>();
            typeof(LocationManager).GetField("_fetchOnStart", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_manager, false);
            _location.SetActive(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (PrayerView view in Object.FindObjectsByType<PrayerView>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(view.gameObject);
            foreach (EventSystem system in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(system.gameObject);
            Object.Destroy(_location);
            PrayerTimesSource.UtcNow = () => DateTime.UtcNow;
            for (int i = 0; i < SavedKeys.Length; i++)
            {
                if (_saved[i] == null) PlayerPrefs.DeleteKey(SavedKeys[i]);
                else PlayerPrefs.SetString(SavedKeys[i], _saved[i]);
            }
            PlayerPrefs.Save();
            yield return null;
        }

        [UnityTest]
        public IEnumerator PrefabAlone_OpensAndAsksForThePlace_ThenShowsTheChosenCity()
        {
            PrayerTimesScreen screen = AddScreen();
            yield return null;

            Assert.IsTrue(screen.IsOpen);
            Assert.IsNotNull(Object.FindFirstObjectByType<EventSystem>(), "Without it no button works.");
            Assert.IsNull(Find(screen, "Fajr/Header"), "No made-up times without a place.");

            Click(screen, "Choose");
            screen.GetComponentInChildren<TMP_InputField>().text = "cairo";
            Click(screen, "EG/al-qahirah-cairo");
            yield return null;

            Assert.AreEqual("5:16", TimeOf(screen, PrayerType.Fajr));
            Assert.AreEqual("18:25", TimeOf(screen, PrayerType.Isha));
        }

        [UnityTest]
        public IEnumerator MovingFajr_ChangesOnlyFajr_IsSaved_AndCanBeUndone()
        {
            SetPlace("EG/al-qahirah-cairo");
            PrayerTimesScreen screen = AddScreen();
            yield return null;

            Click(screen, "Fajr/Header");
            for (int i = 0; i < 3; i++) Click(screen, "Fajr/More");

            Assert.AreEqual("5:19", TimeOf(screen, PrayerType.Fajr));
            Assert.AreEqual("6:49", TimeOf(screen, PrayerType.Sunrise));
            Assert.AreEqual(3, PrayerSettingsStore.Load().Minutes.Fajr);

            Click(screen, "Changes/Minutes Fajr/Undo");
            Assert.AreEqual("5:16", TimeOf(screen, PrayerType.Fajr));
            Assert.AreEqual("{}", PrayerSettingsStore.Load().ToJson());

            Click(screen, "Toast/Undo");
            Assert.AreEqual("5:19", TimeOf(screen, PrayerType.Fajr));
        }

        [UnityTest]
        public IEnumerator SavedChanges_AreThereInTheNextSession_AndStayAfterAJourney()
        {
            PrayerSettingsStore.Save(new PrayerSettings { Minutes = new PrayerTimeAdjustments(fajr: 3) });
            SetPlace("EG/al-qahirah-cairo");
            PrayerTimesScreen screen = AddScreen();
            yield return null;
            Assert.AreEqual("5:19", TimeOf(screen, PrayerType.Fajr));

            SetPlace("GB/london");
            yield return null;
            Assert.AreEqual("GB/london", screen.Model.Place.City.Id);
            Assert.AreEqual(3, screen.Model.GetDifference(PrayerType.Fajr));
            Assert.AreEqual(1, screen.Model.Changes.Count);
        }

        [UnityTest]
        public IEnumerator ChoosingAMethod_ReturnsToTheTimes_AndOffersUndo()
        {
            SetPlace("EG/al-qahirah-cairo");
            PrayerTimesScreen screen = AddScreen();
            yield return null;

            Click(screen, "Foot/Methods");
            Click(screen, "MuslimWorldLeague");
            Assert.AreEqual(CalculationMethod.MuslimWorldLeague, screen.Model.Settings.Preset);
            Assert.IsNotNull(Find(screen, "Fajr"));

            Click(screen, "Toast/Undo");
            Assert.IsFalse(screen.Model.HasChanges);
        }

        [UnityTest]
        public IEnumerator PolarRules_AppearOnlyInTheFarNorth([Values("EG/al-qahirah-cairo", "RU/murmansk")] string city)
        {
            SetPlace(city);
            PrayerTimesScreen screen = AddScreen();
            yield return null;
            Assert.AreEqual(city == "RU/murmansk", Find(screen, "Head/No sun") != null);

            Click(screen, "Foot/Settings");
            Assert.AreEqual(city == "RU/murmansk", Find(screen, "Polar") != null);
            Assert.IsNotNull(Find(screen, "About/Credit"), "The licence asks for the credit.");
            StringAssert.Contains("CC BY 4.0", Find(screen, "About/Credit").GetComponent<TMP_Text>().text);
        }

        [UnityTest]
        public IEnumerator OwnPolarNumbers_AreRefusedWhenTheyMakeNoSense()
        {
            SetPlace("RU/murmansk");
            PrayerTimesScreen screen = AddScreen();
            yield return null;
            Click(screen, "Foot/Settings");
            Click(screen, "Polar/Own");
            Field(screen, "Longest").onEndEdit.Invoke("20");
            Assert.AreEqual(20, screen.Model.Settings.CustomPolarRule.MaxDayHours);

            Field(screen, "Longest").onEndEdit.Invoke("2");
            Assert.AreEqual(20, screen.Model.Settings.CustomPolarRule.MaxDayHours);
            Assert.IsNotNull(Find(screen, "Numbers/Wrong"));
        }

        [UnityTest]
        public IEnumerator SmallList_ShowsTheTimesAndOpensTheScreen()
        {
            SetPlace("EG/al-qahirah-cairo");
            var canvas = new GameObject("Menu", typeof(Canvas));
            PrayerTimesList list = Object.Instantiate(Load<PrayerTimesList>("Prefabs/Prayer Times List.prefab"), canvas.transform);
            list.Theme = Load<PrayerScreenTheme>("Themes/Pixel Game.asset");
            Assert.AreEqual(4, list.GetComponent<LayoutGroup>().padding.left, "The rows keep clear of the theme's frame.");
            list.Theme = Load<PrayerScreenTheme>("Themes/Plain Dark.asset");
            Assert.AreEqual(0, list.GetComponent<LayoutGroup>().padding.left);
            yield return null;
            Assert.AreEqual("17:01", TimeOf(list, PrayerType.Maghrib));

            Click(list, "Open");
            yield return null;
            var screen = Object.FindFirstObjectByType<PrayerTimesScreen>();
            Assert.IsTrue(screen.IsOpen);
            Assert.AreSame(list.Theme, screen.Theme);

            Click(screen, "Fajr/Header");
            Click(screen, "Fajr/More");
            Assert.AreEqual("5:17", TimeOf(list, PrayerType.Fajr), "Both show the same times.");
            Click(screen, "Header/Close");
            Assert.IsFalse(screen.IsOpen);
            Object.Destroy(canvas);
        }

        [UnityTest]
        public IEnumerator EveryThemeAndMirroring_DrawsEveryPage()
        {
            SetPlace("RU/murmansk");
            foreach (string guid in AssetDatabase.FindAssets("t:PrayerScreenTheme", new[] { Folder + "Themes" }))
            {
                PrayerTimesScreen screen = AddScreen();
                screen.TextsAsset = Object.Instantiate(screen.TextsAsset);
                screen.TextsAsset.RightToLeft = true;
                yield return null;
                var theme = AssetDatabase.LoadAssetAtPath<PrayerScreenTheme>(AssetDatabase.GUIDToAssetPath(guid));
                screen.Theme = theme;
                Click(screen, "Asr/Header");
                Assert.AreEqual(theme.Panel, Find(screen, "Ground").GetComponent<Image>().color, theme.name);
                Click(screen, "Foot/Methods");
                Click(screen, "Header/Back");
                Click(screen, "Foot/Settings");
                foreach (TMP_Text text in screen.GetComponentsInChildren<TMP_Text>()) StringAssert.DoesNotContain("{", text.text);
                Object.Destroy(screen.gameObject);
                yield return null;
            }
        }

        private void SetPlace(string cityId)
        {
            PrayerCity city = PrayerTimesSource.FindOrCreate().Model.Database.FindCity(cityId);
            if (!_manager.IsLocationAvailable && _manager.Status == LocationFetchStatus.NotStarted && _manager.LocationDatabase == null) _manager.Initialize();
            PrayerTimesSource.FindOrCreate().ChooseCity(city);
        }

        private static PrayerTimesScreen AddScreen() => Object.Instantiate(Load<PrayerTimesScreen>("Prefabs/Prayer Times Screen.prefab"));

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Folder + path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        /// <summary>A visible object whose path ends with these names; names between them may be left out. Null when there is none.</summary>
        private static Transform Find(PrayerView view, string path)
        {
            string[] names = path.Split('/');
            foreach (Transform one in view.GetComponentsInChildren<Transform>())
            {
                if (one.name != names[names.Length - 1] && !(names.Length == 1 && one.name == path)) continue;
                int next = names.Length - 2;
                for (Transform up = one.parent; up != null && next >= 0; up = up.parent)
                {
                    if (up.name == names[next]) next--;
                }
                if (next < 0) return one;
            }
            return names.Length > 1 && path.Contains("/") ? FindId(view, path) : null;
        }

        /// <summary>City ids contain a slash themselves.</summary>
        private static Transform FindId(PrayerView view, string id) => view.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == id);

        private static void Click(PrayerView view, string path)
        {
            Transform target = Find(view, path);
            Assert.IsNotNull(target, $"\"{path}\" is not on the screen.");
            Button button = target.GetComponentInChildren<Button>();
            Assert.IsNotNull(button, path);
            Assert.IsTrue(button.IsInteractable(), path);
            button.onClick.Invoke();
        }

        private static TMP_InputField Field(PrayerView view, string path) => Find(view, path).GetComponentInChildren<TMP_InputField>();
        private static string TimeOf(PrayerView view, PrayerType prayer) => Find(view, $"{prayer}/Header/Time").GetComponent<TMP_Text>().text;
    }
}
#endif
