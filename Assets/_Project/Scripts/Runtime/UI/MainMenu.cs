using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Menu principal basico: CONTINUAR (se houver save), NOVO JOGO, OPCOES (idioma) e SAIR.
    // Nome do jogo no topo e a faixa de pre-alpha embaixo.
    [RequireComponent(typeof(UIDocument))]
    public class MainMenu : MonoBehaviour
    {
        public const string SceneName = "MainMenu";
        public const string GameScene = "Slice";
        public const string ItchUrl = "https://raphaelgollner.itch.io/pulse-factor";
        public const string ReportUrl = "https://docs.google.com/forms/d/e/1FAIpQLScCS91gYRH_yy8XX_wU9OQMBiH4GUezSRyEQbe3dtATy8rQqQ/viewform?usp=header";

        VisualElement root, main, options, confirm, page;
        Label confirmText, confirmNote, banner;
        Button continueButton, newGame, optionsButton, quit, optionsBack, yes, no;
        bool confirmNewGame; // confirmacao de novo jogo (senao, de sair)
        static bool noticeShown; // aviso de pre-alpha: uma vez por execucao do jogo
        VisualElement notice;
        Label noticeText;
        Button noticeOk, itchButton, reportButton;
        Action refreshVolumes;
        static readonly Vector3 SunDirection = new(0.55f, 0.25f, 1f);

        void OnEnable()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            MusicPlayer.Play(MusicPlayer.Mode.Menu);
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;

            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            UiTheme.Apply(root);
            UiSounds.Attach(root);
            BuildBackdrop();

            // Faixa escura a esquerda (atras do logo e da lista) e versao no canto.
            var shade = new VisualElement();
            shade.AddToClassList("menu-shade");
            root.Add(shade);
            var version = new Label("v" + Application.version);
            version.AddToClassList("menu-version");
            root.Add(version);
            // Boot do computador subindo a direita (efeito de terminal, como a tela de carregamento).
            root.Add(new MenuBootFeed());

            var screen = new VisualElement();
            screen.AddToClassList("menu-screen");
            root.Add(screen);
            // Logo "PULSE FACTOR" (mesmo desenho de letras do icone "PF"); sem subtitulo.
            var logoTex = LogoTexture();
            if (logoTex)
            {
                var logo = new Image { image = logoTex, scaleMode = ScaleMode.ScaleToFit };
                logo.AddToClassList("menu-logo-image");
                screen.Add(logo);
                UiTheme.Changed += () => { if (this) logo.image = LogoTexture(); };
            }
            else
            {
                var logo = new Label("PULSE FACTOR");
                logo.AddToClassList("menu-logo");
                screen.Add(logo);
            }

            var box = new VisualElement();
            box.AddToClassList("menu-box");
            screen.Add(box);

            main = new VisualElement();
            box.Add(main);
            continueButton = Btn(main, Continue);
            newGame = Btn(main, () =>
            {
                if (HasSave) { confirmNewGame = true; Show(confirm); }
                else StartNewGame();
            });
            optionsButton = Btn(main, () => Show(options));
            quit = Btn(main, () => { confirmNewGame = false; Show(confirm); });
            UiIcon.Add(continueButton, "resume", 2);
            UiIcon.Add(newGame, "newgame", 1);
            UiIcon.Add(optionsButton, "settings", 3);
            UiIcon.Add(quit, "quit", 4);

            options = new VisualElement();
            box.Add(options);
            SettingsTabs.Add(options, out refreshVolumes); // idioma, grafico e audio em abas
            optionsBack = Btn(options, () => Show(main));
            UiIcon.Add(optionsBack, "back", 1);

            confirm = new VisualElement();
            box.Add(confirm);
            confirmText = Lbl(confirm, "pause-confirm");
            confirmNote = Lbl(confirm, "pause-note");
            var row = Row(confirm);
            yes = Btn(row, () => { if (confirmNewGame) StartNewGame(); else Quit(); });
            yes.AddToClassList("btn-danger");
            no = Btn(row, () => Show(main));

            // Links no canto superior direito (2026-12-01): pagina do jogo no itch.io e o formulario de bugs.
            var links = new VisualElement();
            links.AddToClassList("menu-links");
            root.Add(links);
            itchButton = Btn(links, () => Application.OpenURL(ItchUrl));
            reportButton = Btn(links, () => Application.OpenURL(ReportUrl));
            itchButton.AddToClassList("menu-link");
            reportButton.AddToClassList("menu-link");

            banner = DevBanner.Add(root);

            // Aviso de pre-alpha por cima de tudo; "BELEZA, ZE" libera o menu.
            notice = new VisualElement();
            notice.AddToClassList("pause-overlay");
            root.Add(notice);
            var noticeBox = new VisualElement();
            noticeBox.AddToClassList("pause-box");
            notice.Add(noticeBox);
            noticeText = Lbl(noticeBox, "notice-text");
            noticeOk = Btn(noticeBox, () => { noticeShown = true; notice.style.display = DisplayStyle.None; box.SetEnabled(true); });
            notice.style.display = noticeShown ? DisplayStyle.None : DisplayStyle.Flex;
            box.SetEnabled(noticeShown);

            Loc.LanguageChanged += Refresh;
            UiTheme.Changed += Refresh;
            Show(main);
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
            UiTheme.Changed -= Refresh;
        }

        static bool HasSave => SaveSystem.Load(SaveSystem.DefaultPath) != null;

        void Refresh() => Show(page ?? main);

        void Show(VisualElement p)
        {
            page = p;
            continueButton.text = UiTheme.Num(1, Loc.T("menu.continue"));
            continueButton.SetEnabled(HasSave);
            newGame.text = UiTheme.Num(2, Loc.T("menu.new_game"));
            optionsButton.text = UiTheme.Num(3, Loc.T("menu.options"));
            quit.text = UiTheme.Num(4, Loc.T("pause.quit"));
            optionsBack.text = Loc.T("pause.back");

            refreshVolumes?.Invoke();
            confirmText.text = Loc.T(confirmNewGame ? "menu.new_game_confirm" : "menu.quit_confirm");
            confirmNote.text = Loc.T(confirmNewGame ? "menu.new_game_note" : "");
            confirmNote.style.display = confirmNewGame ? DisplayStyle.Flex : DisplayStyle.None;
            yes.text = Loc.T("pause.yes");
            no.text = Loc.T("pause.no");
            banner.text = Loc.T("menu.dev_banner");
            noticeText.text = Loc.T("menu.prealpha_notice");
            noticeOk.text = Loc.T("menu.prealpha_ok");
            itchButton.text = Loc.T("menu.link_itch");
            reportButton.text = Loc.T("menu.link_report");
            main.style.display = p == main ? DisplayStyle.Flex : DisplayStyle.None;
            options.style.display = p == options ? DisplayStyle.Flex : DisplayStyle.None;
            confirm.style.display = p == confirm ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Fundo do menu: a mesma nebulosa do jogo, com a camera girando bem devagar.
        static void BuildBackdrop()
        {
            var cam = Camera.main;
            if (!cam || cam.GetComponent<SlowTurn>()) return;
            PostFx.Create(cam);
            SkyDirector.Create(cam).Apply("aster", SunDirection);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(-0.4f, 0.1f, 1f));
            cam.gameObject.AddComponent<SlowTurn>();
        }

        void Continue()
        {
            if (HasSave) LoadingScreen.Load(GameScene);
        }

        void StartNewGame()
        {
            SaveSystem.Delete(SaveSystem.DefaultPath);
            LoadingScreen.Load(GameScene);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static VisualElement Row(VisualElement parent)
        {
            var e = new VisualElement();
            e.AddToClassList("pause-row");
            parent.Add(e);
            return e;
        }

        // Tema CRT: logo cassette (faixas e aberracao cromatica); classico: o logo original.
        static Texture2D LogoTexture() =>
            (UiTheme.Crt ? Resources.Load<Texture2D>("PulseFactor_Logo_Cassette") : null) ?? Resources.Load<Texture2D>("PulseFactor_Logo");

        static Label Lbl(VisualElement parent, string cls)
        {
            var l = new Label();
            l.AddToClassList(cls);
            parent.Add(l);
            return l;
        }

        static Button Btn(VisualElement parent, Action onClick)
        {
            var b = new Button(onClick);
            b.AddToClassList("btn");
            b.AddToClassList("pause-button");
            parent.Add(b);
            return b;
        }
    }
}
