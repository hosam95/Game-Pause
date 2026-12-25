using GamePause.SalahEvents.PrayerTimes.Enums;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if GAMEPAUSE_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace GamePause.SalahEvents.UI
{
    /// <summary>
    /// The full screen: today's prayer times, where they come from, and everything the player can change.
    /// Put the prefab in a scene and it works: it finds the location, saves the player's changes and never interrupts.
    /// </summary>
    public sealed class PrayerTimesScreen : PrayerView
    {
        private const float WideWidth = 700; // from here on there are two columns
        private const float MaxWidth = 900;
        private const float Margin = 24; // around the panel when it does not fill the screen
        private const float Overflow = 32; // hides the panel's corners and border outside a phone's screen
        private const float ToastSeconds = 6;

        [SerializeField] [Tooltip("Off: call Show from your own button, or open it from the small list")] private bool _openOnStart = true;

        [Header("Built into the prefab")]
        [SerializeField] [Tooltip("Shown and hidden with the screen")] private GameObject _window;
        [SerializeField] [Tooltip("Everything but the ground, clear of a phone's notch")] private RectTransform _panel;
        [SerializeField] [Tooltip("The panel's image")] private RectTransform _ground;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private Button _back;
        [SerializeField] private RectTransform _backIcon;
        [SerializeField] private Button _close;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private RectTransform _single;
        [SerializeField] private RectTransform _columns;
        [SerializeField] private RectTransform _left;
        [SerializeField] private RectTransform _right;
        [SerializeField] private GameObject _toast;
        [SerializeField] private TMP_Text _toastText;
        [SerializeField] private Button _toastUndo;
        [SerializeField] private TMP_Text _toastUndoText;

        private PartList _singleList;
        private PartList _leftList;
        private PartList _rightList;
        private MainPage _main;
        private ScreenPage _page;
        private bool _started;
        private bool _keepToast;
        private float _toastEnd;
        private Rect _lastSafeArea;
        private Vector2 _lastSize;

        public bool IsOpen => _window.activeSelf;

        private float _lastFrame;

        internal bool IsWide { get; private set; }
        internal ScrollRect Scroll => _scroll;

        #region Opening

        /// <summary>Opens on the first page.</summary>
        public void Show()
        {
            _started = true; // whoever opens it decides, not _openOnStart
            EnsureEventSystem();
            _window.SetActive(true);
            Go(_main ??= new MainPage(this));
        }

        public void Hide() => _window.SetActive(false);

        public void Toggle()
        {
            if (IsOpen) Hide();
            else Show();
        }

        private protected override void OnEnable()
        {
            if (_singleList == null)
            {
                _singleList = new PartList(_single, this);
                _leftList = new PartList(_left, this);
                _rightList = new PartList(_right, this);
                _back.onClick.AddListener(() => Go(_main));
                _close.onClick.AddListener(Hide);
                _toastUndo.onClick.AddListener(UndoLastEdit);
                _backIcon.localScale = new Vector3(TextsAsset.RightToLeft ? -1 : 1, 1, 1);
                _toast.SetActive(false);
                if (!_started) _window.SetActive(false);
            }
            base.OnEnable();
        }

        private void Start()
        {
            if (!_started && _openOnStart) Show();
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            var system = new GameObject("EventSystem", typeof(EventSystem));
#if GAMEPAUSE_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            system.AddComponent<InputSystemUIInputModule>();
#else
            system.AddComponent<StandaloneInputModule>();
#endif
        }

        #endregion

        #region Pages

        internal void GoToMain() => Go(_main);
        internal void GoToMethods() => Go(new MethodPage(this));
        internal void GoToSettings() => Go(new SettingsPage(this));
        internal void GoToLocation() => Go(new LocationPage(this));

        private void Go(ScreenPage page)
        {
            bool moved = _page != page;
            _page = page;
            Draw();
            if (!moved) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
            _scroll.verticalNormalizedPosition = 1;
        }

        internal override void Draw()
        {
            if (!IsOpen || _page == null) return;
            if (!_keepToast) _toast.SetActive(false); // its undo would take back a newer edit
            Fit();
            _title.text = _page.Title;
            _back.gameObject.SetActive(_page != _main);

            bool columns = IsWide && _page == _main && Model.Place != null;
            _single.gameObject.SetActive(!columns);
            _columns.gameObject.SetActive(columns);
            if (columns)
            {
                _leftList.Begin();
                _rightList.Begin();
                _main.Draw(_rightList, _leftList);
                _leftList.End();
                _rightList.End();
            }
            else
            {
                _singleList.Begin();
                _page.Draw(_singleList);
                _singleList.End();
            }
        }

        #endregion

        #region Toast

        /// <summary>Makes an edit, says so for a few seconds, and offers to take it back.</summary>
        /// <param name="text">Asked for after the edit.</param>
        internal void EditWithToast(System.Action edit, System.Func<string> text)
        {
            string before = Model.Settings.ToJson();
            _keepToast = true;
            edit();
            _keepToast = false;
            if (Model.Settings.ToJson() == before) return;
            _toastText.text = text();
            _toastUndoText.text = Texts.Undo;
            _toastEnd = Time.unscaledTime + ToastSeconds;
            _toast.SetActive(true);
        }

        private void UndoLastEdit()
        {
            _toast.SetActive(false);
            Model.UndoLastEdit();
        }

        #endregion

        private void Update()
        {
            if (!IsOpen) return;
            if (_toast.activeSelf && Time.unscaledTime > _toastEnd) _toast.SetActive(false); // also while the game is paused
            Vector2 size = ((RectTransform)_window.transform).rect.size;
            if (size == _lastSize && Screen.safeArea == _lastSafeArea && Theme.PanelFrame == _lastFrame) return;
            bool wasWide = IsWide;
            Fit();
            if (IsWide != wasWide) Draw();
        }

        /// <summary>Fills a phone, keeps clear of its notch, and stays a panel in the middle of a bigger screen.</summary>
        private void Fit()
        {
            Vector2 size = ((RectTransform)_window.transform).rect.size;
            _lastSize = size;
            _lastSafeArea = Screen.safeArea;
            _lastFrame = Theme.PanelFrame;
            if (size.x <= 0 || Screen.width <= 0) return;

            float unit = size.x / Screen.width;
            Rect safe = _lastSafeArea;
            float left = safe.xMin * unit, right = (Screen.width - safe.xMax) * unit;
            float bottom = safe.yMin * unit, top = (Screen.height - safe.yMax) * unit;
            float width = size.x - left - right;
            IsWide = width >= WideWidth;
            if (IsWide)
            {
                float extra = Mathf.Max(Margin, (width - MaxWidth) / 2);
                left += extra;
                right += extra;
                top += Margin;
                bottom += Margin;
            }
            _panel.anchorMin = Vector2.zero;
            _panel.anchorMax = Vector2.one;
            _panel.offsetMin = new Vector2(left, bottom);
            _panel.offsetMax = new Vector2(-right, -top);
            _ground.offsetMin = IsWide ? -Vector2.one * _lastFrame : new Vector2(-left - Overflow, -bottom - Overflow);
            _ground.offsetMax = IsWide ? Vector2.one * _lastFrame : new Vector2(right + Overflow, top + Overflow);
        }
    }
}
