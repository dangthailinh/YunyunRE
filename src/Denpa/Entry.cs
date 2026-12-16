using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using App;
using App.Binding;
using App.UI;
using GameStateStructure;
using ILib.ServInject;
using ILib.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using UVMBinding;

namespace Denpa
{
    // Use the same state lifetime, back dispatch and UI transition as the game's other child screens.
    public sealed class DenpaScene : AppGameState, IBackable
    {
        private sealed class DesktopModel : ViewModel, IBindUIControl
        {
            public Action<AppUIControl> Mount;
            public void Bind(AppUIControl control) => Mount(control);
        }

        private Entry owner;
        public override HeaderMenuType DisableHeaderMenu => HeaderMenuType.All;
        public override bool DisableHelp => true;
        public bool BeforeUIBack => true;

        protected override void OnEnter()
        {
            owner = Entry.Instance;
            owner.Begin(this);
            Handle(async () =>
            {
                try
                {
                    var model = new DesktopModel { Mount = owner.Mount };
                    await PushUI("Common/AppUIControl", model);
                    owner.Ready(this);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    Pop();
                }
            });
        }

        public bool TryBack()
        {
            owner.Back();
            return true;
        }

        internal void Leave() => Pop();

        protected override Task OnPreExit()
        {
            owner.Unmount(this);
            return base.OnPreExit();
        }

        protected override Task OnExit()
        {
            owner.Returned();
            return base.OnExit();
        }
    }

    public sealed partial class Entry : MonoBehaviour
    {
        private enum Page { Web, Forum, Post, Live, Room, Case, Music }
        internal static Entry Instance { get; private set; }
        private DenpaScene host;
        private FieldInfo titleView;
        private ISound sound;
        private readonly InputActionMap shortcuts = new InputActionMap("DENPA");
        private int pressed;
        private const int ToggleKey = 16, BackKey = 32;
        private GameObject previousSelection;
        private RectTransform stage, launcher, screen, panel;
        private Font font;
        private Profile data;
        private Journal journal;
        private Page page;
        private bool qa, vi, opened, canSave, dirty, transitioning;
        private float pollAt;
        private int backFrame = -1;
        private string speech;
        private string L(string vn, string en) => vi ? vn : en;

        public static void Install()
        {
            if (Instance != null) return;
            var obj = new GameObject("Denpa");
            DontDestroyOnLoad(obj);
            obj.AddComponent<Entry>();
        }

        private void Awake()
        {
            Instance = this;
            qa = Environment.GetCommandLineArgs().Contains("-denpa-qa");
            font = Resources.Load<Font>("Fonts/NotoSans-Black");
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            journal = new Journal(Path.Combine(Application.persistentDataPath, "denpa-03.json"));
            Bind("f8", ToggleKey);
            Bind("escape", BackKey);
            for (int i = 0; i < keys.Length; i++) Bind(keys[i].ToLowerInvariant(), 1 << i);
            shortcuts.Enable();
            if (qa)
            {
                Application.runInBackground = true;
                StartCoroutine(RunChecks());
            }
        }

        private void Bind(string key, int flag)
        {
            var action = shortcuts.AddAction(key, InputActionType.Button, "<Keyboard>/" + key);
            action.performed += context =>
            {
                if (!qa || context.control.device == qaKeys) pressed |= flag;
            };
        }

        private bool IsDesktop(AppGameState scene)
        {
            if (scene == null || scene.Manager.IsBusy) return false;
            if (scene is HUDScene)
            {
                var hud = ServInjector.Resolve<IHUD>().ViewModel;
                return !hud.InGame && !hud.IsStory && scene.GameUI.UIFrontStack.IsEmpty;
            }
            var type = scene.GetType();
            if (type.FullName != "App.TitleScene") return false;
            if (titleView == null) titleView = type.GetField("m_Current", BindingFlags.Instance | BindingFlags.NonPublic);
            return titleView?.GetValue(scene)?.GetType().Name == "UITitle";
        }

        private AppGameState Current() => GameStateManager.All.GetAllStates<AppGameState>().FirstOrDefault();

        private bool CanOpen()
        {
            var current = Current();
            return !transitioning && !opened && IsDesktop(current) && !current.SystemUI.HasActive() && !current.SystemUI.IsBlock();
        }

        private void Update()
        {
            int keysDown = pressed;
            pressed = 0;
            if (transitioning) return;
            if (!opened)
            {
                if (Time.unscaledTime >= pollAt)
                {
                    pollAt = Time.unscaledTime + .2f;
                    UpdateMenu();
                }
                if ((keysDown & ToggleKey) != 0) Open();
                return;
            }
            if (Current() != host || host.SystemUI.HasActive()) return;
            if ((keysDown & ToggleKey) != 0) { Close(); return; }
            if ((keysDown & BackKey) != 0) { Back(); return; }
            AnimateRoom();
            UpdatePresentation();
            if (playing) UpdateSong(keysDown);
            if (broadcasting) UpdateLive();
        }

        internal void Back()
        {
            if (backFrame == Time.frameCount || transitioning || !opened) return;
            backFrame = Time.frameCount;
            if (playing || broadcasting || ending >= 0) Navigate(page);
            else Close();
        }

        private void Open()
        {
            if (!CanOpen()) return;
            var current = Current();
            vi = LocalizationSettings.SelectedLocale.Identifier.Code.Equals("es-ES", System.StringComparison.OrdinalIgnoreCase);
            if (data == null)
            {
                canSave = !qa;
                try { data = qa ? new Profile() : journal.Load(); }
                catch (Exception e)
                {
                    Debug.LogError("[Denpa] " + e.Message);
                    canSave = false;
                    data = new Profile();
                }
            }
            previousSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            transitioning = true;
            current.Manager.Push<DenpaScene>(current, new ParameterHolder());
        }

        internal void Begin(DenpaScene state)
        {
            host = state;
            sound = state.Sound;
        }

        internal void Mount(AppUIControl control)
        {
            stage = Node(control.transform.Find("Contents"), "Denpa", 0, 0, 1536, 864);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f);
            stage.localScale = Vector3.one * 1.25f;
            LoadGraphics();
            DrawBackground();
            Navigate(page);
        }

        internal void Ready(DenpaScene state)
        {
            if (state != host) return;
            transitioning = false;
            opened = true;
            FocusPage();
        }

        private void Save()
        {
            if (!canSave) return;
            dirty = true;
            try { journal.Save(data); dirty = false; }
            catch (Exception e) { Debug.LogError("[Denpa] Save: " + e.Message); }
        }

        private void Close()
        {
            if (transitioning || !opened) return;
            transitioning = true;
            host.Leave();
        }

        internal void Unmount(DenpaScene state)
        {
            if (state != host) return;
            transitioning = true;
            opened = false;
            StopSong();
            StopPresentation();
            broadcasting = false;
            ending = -1;
            if (dirty) Save();
            screen = stage = panel = null;
            host = null;
            sound = null;
        }

        internal void Returned()
        {
            if (EventSystem.current && previousSelection && previousSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(previousSelection);
            previousSelection = null;
            transitioning = false;
            pollAt = 0;
        }

        private void OnDestroy()
        {
            if (host != null) Unmount(host);
            shortcuts.Dispose();
            if (songClip) Destroy(songClip);
            if (Instance == this) Instance = null;
        }

        private void ClearScreen()
        {
            if (!screen) return;
            screen.gameObject.SetActive(false);
            Destroy(screen.gameObject);
            screen = null;
        }

        private void Navigate(Page next)
        {
            StopSong();
            StopPresentation();
            broadcasting = false;
            ending = -1;
            page = next;
            speech = null;
            Draw();
        }

        private void Commit(string line = null)
        {
            speech = line;
            Save();
            Draw();
        }
    }
}
