using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Terminal da estacao (painel a esquerda, nave pousada em cena a direita): mercado, contratos, servicos, estaleiro, armazenamento e decolagem.
    [RequireComponent(typeof(UIDocument))]
    public class StationTerminal : MonoBehaviour
    {
        enum Tab { Market, Trade, Contracts, Services, Shipyard, Modules, Storage }

        const long WelcomeMs = 8300; // tela de boas-vindas animada (logo, linhas digitadas, nome); +5 s parada (playtest 2026-11-25)

        public PlayerContext Player;
        public List<ResourceDef> Resources = new();

        VisualElement root, window, content, fixedContent, welcome;
        Label title, corp, credits, testMode, cargoLabel, welcomeLabel, welcomeLines, welcomeHello;
        VisualElement welcomeBox, welcomeStripes, welcomeCursor;
        IVisualElementScheduledItem welcomeAnim;
        Image corpLogo, welcomeLogo;
        VisualElement crt, crtRoll;

        // Terminal com defeito nas estacoes piratas (pedido do autor, ALPHA 2): de tempos em tempos (1,5 a 4 s) uma
        // rajada curta em que a tela pula para o lado, pisca, rasga numa faixa e o titulo vira lixo de caracteres.
        float glitchNext, glitchEnd;
        readonly System.Random glitchRng = new();
        VisualElement glitchTear;
        string glitchTitle;
        const string GlitchChars = "#%&@$?!<>/|=+*01";

        bool Glitchy => Station && Station.Def && Station.Def.CorpId == "pirates";

        void AnimateGlitch()
        {
            if (window == null) return;
            float t = Time.unscaledTime;
            bool on = Glitchy && IsOpen && !Minimized && t < glitchEnd;
            if (Glitchy && IsOpen && t >= glitchNext && t >= glitchEnd)
            {
                glitchEnd = t + 0.08f + (float)glitchRng.NextDouble() * 0.2f;
                glitchNext = glitchEnd + 1.5f + (float)glitchRng.NextDouble() * 2.5f;
                on = true;
                if (glitchRng.NextDouble() < 0.35) Sfx.Ui(Sfx.GlitchName(), 0.3f);
            }
            if (glitchTear == null)
            {
                glitchTear = new VisualElement { pickingMode = PickingMode.Ignore };
                glitchTear.style.position = Position.Absolute;
                glitchTear.style.left = 0; glitchTear.style.right = 0;
                window.Add(glitchTear);
            }
            if (!on)
            {
                window.style.translate = new Translate(0, 0);
                window.style.opacity = 1f;
                glitchTear.style.display = DisplayStyle.None;
                if (glitchTitle != null) { title.text = glitchTitle; glitchTitle = null; }
                return;
            }
            float jump = ((float)glitchRng.NextDouble() - 0.5f) * 26f;
            window.style.translate = new Translate(jump, 0);
            window.style.opacity = 0.55f + (float)glitchRng.NextDouble() * 0.4f;
            glitchTear.style.display = DisplayStyle.Flex;
            glitchTear.style.top = Length.Percent((float)glitchRng.NextDouble() * 90f);
            glitchTear.style.height = 4f + (float)glitchRng.NextDouble() * 22f;
            glitchTear.style.backgroundColor = new Color(UiTheme.Ink.r, UiTheme.Ink.g, UiTheme.Ink.b, 0.25f);
            glitchTear.BringToFront();
            glitchTitle ??= title.text;
            var chars = glitchTitle.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (glitchRng.NextDouble() < 0.3) chars[i] = GlitchChars[glitchRng.Next(GlitchChars.Length)];
            title.text = new string(chars);
        }

        // Covil pirata (playtest ALPHA 2): o terminal fica avermelhado. As cores do tema (ambar/fosforo) viram
        // vermelho no proprio elemento; ao docar numa estacao normal, os estilos originais voltam.
        readonly Dictionary<VisualElement, (StyleColor c, StyleColor bg, StyleColor b)> reddened = new();
        readonly Dictionary<Image, Color> reddenedImages = new();
        float nextRedden;
        static readonly Color PirateInk = new(1f, 0.3f, 0.22f), PirateDim = new(0.5f, 0.1f, 0.07f), PirateHi = new(1f, 0.8f, 0.76f);

        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.12f;

        static Color Redden(Color c)
        {
            if (c.a <= 0.001f) return c;
            Color? to = Near(c, UiTheme.Ink) ? PirateInk : Near(c, UiTheme.Dim) ? PirateDim : Near(c, UiTheme.Hi) ? PirateHi : null;
            return to.HasValue ? new Color(to.Value.r, to.Value.g, to.Value.b, c.a) : c;
        }

        void Redden(VisualElement top)
        {
            top.Query<VisualElement>().ForEach(e =>
            {
                var rs = e.resolvedStyle;
                Color c = rs.color, bg = rs.backgroundColor, bc = rs.borderTopColor;
                Color c2 = Redden(c), bg2 = Redden(bg), bc2 = Redden(bc);
                if (c2 == c && bg2 == bg && bc2 == bc) return;
                if (!reddened.ContainsKey(e)) reddened[e] = (e.style.color, e.style.backgroundColor, e.style.borderTopColor);
                if (c2 != c) e.style.color = c2;
                if (bg2 != bg) e.style.backgroundColor = bg2;
                if (bc2 != bc) e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = bc2;
            });
            top.Query<Image>().ForEach(img =>
            {
                var t = Redden(img.tintColor);
                if (t == img.tintColor) return;
                if (!reddenedImages.ContainsKey(img)) reddenedImages[img] = img.tintColor;
                img.tintColor = t;
            });
        }

        void Unredden()
        {
            foreach (var kv in reddened)
            {
                var e = kv.Key;
                e.style.color = kv.Value.c;
                e.style.backgroundColor = kv.Value.bg;
                e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = kv.Value.b;
            }
            foreach (var kv in reddenedImages) if (kv.Key != null) kv.Key.tintColor = kv.Value;
            reddened.Clear();
            reddenedImages.Clear();
        }

        // Tremida leve do tubo e a faixa clara que desce devagar pela tela (a cada ~7 s).
        void AnimateCrt()
        {
            AnimateGlitch();
            if (Time.unscaledTime >= nextRedden)
            {
                nextRedden = Time.unscaledTime + 0.2f;
                if (Glitchy && IsOpen) Redden(window);
                else if (reddened.Count > 0 && !Glitchy) Unredden();
            }
            if (crt == null || !IsOpen) return;
            if (crt.parent != window) window.Add(crt); // sempre por cima do conteudo
            float t = Time.unscaledTime;
            crt.style.opacity = 0.9f + 0.1f * Mathf.PerlinNoise(t * 6f, 0.3f);
            float h = window.resolvedStyle.height;
            if (float.IsNaN(h) || h <= 0f) return;
            crtRoll.style.top = Mathf.Repeat(t / 7f, 1f) * (h + 120f) - 120f;
        }
        VisualElement cargoFill;
        Button tabMarket, tabTrade, tabContracts, tabServices, tabShipyard, tabModules, tabStorage;
        ModulesView modules;
        TradeTableView trade;
        ShipyardView shipyard;
        Tab tab = Tab.Market;
        readonly Dictionary<ResourceDef, int> quantities = new();

        public bool IsOpen { get; private set; }
        // Minimizado (TAB ou o botao do canto, ALPHA 2): a janela some e fica uma aba "TERMINAL [TAB]" no topo;
        // assim da para abrir o mapa (M) e as telas da nave (4/5/6) docado.
        public bool Minimized { get; private set; }
        public bool Visible => IsOpen && !Minimized;
        public event System.Action MinimizedChanged;
        Button restoreTab;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            UiTheme.Apply(root);
            UiSounds.Attach(root);

            welcome = new VisualElement();
            welcome.AddToClassList("welcome");
            root.Add(welcome);
            // Tela de boas-vindas de computador antigo: logo, linhas de conexao digitadas e o nome com cursor.
            welcomeBox = new VisualElement();
            welcomeBox.AddToClassList("welcome-box");
            welcome.Add(welcomeBox);
            welcomeLogo = CorpLogo.Create(110, "welcome-logo");
            welcomeBox.Add(welcomeLogo);
            welcomeLines = Lbl(welcomeBox, "welcome-lines");
            welcomeHello = Lbl(welcomeBox, "welcome-hello");
            // Nome e cursor lado a lado: o cursor e um bloco fino desenhado (a fonte nao tem bloco fino) com um
            // espaco depois da ultima letra.
            var nameRow = new VisualElement();
            nameRow.style.flexDirection = FlexDirection.Row;
            nameRow.style.alignItems = Align.Center;
            nameRow.style.maxWidth = Length.Percent(100);
            welcomeBox.Add(nameRow);
            welcomeLabel = Lbl(nameRow, "welcome-text");
            welcomeLabel.style.flexShrink = 1;
            welcomeCursor = new VisualElement();
            welcomeCursor.AddToClassList("welcome-cursor");
            nameRow.Add(welcomeCursor);
            welcomeStripes = UiTheme.Stripes(welcomeBox);

            window = new VisualElement();
            window.AddToClassList("terminal");
            root.Add(window);

            var header = Row(window, "terminal-header");
            var leftRow = new VisualElement();
            leftRow.style.flexDirection = FlexDirection.Row;
            leftRow.style.alignItems = Align.Center;
            header.Add(leftRow);
            corpLogo = CorpLogo.Create(64, "terminal-logo");
            corpLogo.style.marginRight = 14;
            leftRow.Add(corpLogo);
            var left = new VisualElement();
            leftRow.Add(left);
            title = Lbl(left, "label-big");
            corp = Lbl(left, "label-small");
            var right = new VisualElement();
            right.style.marginRight = 44; // espaco do botao de minimizar
            header.Add(right);
            credits = Lbl(right, "label");
            testMode = Lbl(right, "test-mode");
            testMode.style.position = Position.Relative;
            var minimize = Btn(window, "_", () => SetMinimized(true), "btn window-minimize");
            minimize.tooltip = "TAB";
            restoreTab = Btn(root, "", () => SetMinimized(false), "btn terminal-restore");
            restoreTab.style.display = DisplayStyle.None;
            // Idioma so nas configuracoes (o botao PT / EN saiu do terminal no playtest de 2026-11-25).

            UiTheme.Stripes(window);
            var tabs = Row(window, "terminal-tabs");
            crt = new VisualElement { pickingMode = PickingMode.Ignore };
            crt.AddToClassList("crt-overlay");
            crtRoll = new VisualElement { pickingMode = PickingMode.Ignore };
            crtRoll.AddToClassList("crt-roll");
            crt.Add(crtRoll);
            root.schedule.Execute(AnimateCrt).Every(40);
            tabMarket = Btn(tabs, "", () => SelectTab(Tab.Market), "tab");
            tabTrade = Btn(tabs, "", () => SelectTab(Tab.Trade), "tab");
            tabContracts = Btn(tabs, "", () => SelectTab(Tab.Contracts), "tab");
            tabServices = Btn(tabs, "", () => SelectTab(Tab.Services), "tab");
            tabShipyard = Btn(tabs, "", () => SelectTab(Tab.Shipyard), "tab");
            tabModules = Btn(tabs, "", () => SelectTab(Tab.Modules), "tab");
            tabStorage = Btn(tabs, "", () => SelectTab(Tab.Storage), "tab");
            UiIcon.Add(tabMarket, "market", 2);
            UiIcon.Add(tabTrade, "map", 3);
            UiIcon.Add(tabContracts, "contracts", 1);
            UiIcon.Add(tabServices, "services", 3);
            UiIcon.Add(tabShipyard, "shipyard", 4);
            UiIcon.Add(tabModules, "status", 3);
            UiIcon.Add(tabStorage, "storage", 2);

            content = new ScrollView();
            content.style.flexGrow = 1;
            window.Add(content);
            // Estaleiro: sem rolagem geral (a previa fica parada; so a coluna de pecas rola).
            fixedContent = new VisualElement();
            fixedContent.AddToClassList("terminal-fixed");
            window.Add(fixedContent);

            cargoLabel = Lbl(window, "label");
            var bar = new VisualElement();
            bar.AddToClassList("cargo-bar");
            window.Add(bar);
            cargoFill = new VisualElement();
            cargoFill.AddToClassList("cargo-fill");
            bar.Add(cargoFill);

            var footer = Row(window, "terminal-header");
            footer.style.marginTop = 14;
            footer.Add(new VisualElement());
            var launchButton = Btn(footer, "", Launch, "btn btn-launch");
            launchButton.name = "launch";
            UiIcon.Add(launchButton, "launch", 1);

            Close();
            Loc.LanguageChanged += Refresh;
        }

        void OnDisable() => Loc.LanguageChanged -= Refresh;

        void SelectTab(Tab t)
        {
            tab = t;
            Refresh();
        }

        // Q/E: aba anterior/seguinte (so as que estao a mostra e liberadas).
        public void CycleTab(int dir)
        {
            if (!Visible) return;
            var buttons = new[] { tabMarket, tabTrade, tabContracts, tabServices, tabShipyard, tabModules, tabStorage };
            var tabs = new[] { Tab.Market, Tab.Trade, Tab.Contracts, Tab.Services, Tab.Shipyard, Tab.Modules, Tab.Storage };
            int i = System.Array.IndexOf(tabs, tab);
            for (int n = 0; n < tabs.Length; n++)
            {
                i = (i + dir + tabs.Length) % tabs.Length;
                if (buttons[i].resolvedStyle.display != DisplayStyle.None && buttons[i].enabledSelf)
                {
                    Sfx.Ui("ui_click", 0.5f);
                    SelectTab(tabs[i]);
                    return;
                }
            }
        }

        public void ToggleMinimized() => SetMinimized(!Minimized);

        public void SetMinimized(bool value)
        {
            if (!IsOpen || Minimized == value) return;
            Minimized = value;
            window.style.display = value ? DisplayStyle.None : DisplayStyle.Flex;
            restoreTab.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            restoreTab.text = Loc.T("terminal.restore");
            if (value) shipyard?.Hide();
            else Refresh();
            Sfx.Ui(value ? "ui_close" : "ui_open", 0.6f);
            MinimizedChanged?.Invoke();
        }

        // "Bem-vindo a <estacao>" por 2 s e depois o terminal.
        public void OpenWithWelcome()
        {
            if (!Station) { Open(); return; }
            IsOpen = false;
            root.style.display = DisplayStyle.Flex;
            window.style.display = DisplayStyle.None;
            welcome.style.display = DisplayStyle.Flex;
            PlayWelcome();
            root.schedule.Execute(Open).ExecuteLater(WelcomeMs);
        }

        // Linha do tempo (ms): caixa e logo piscando (0-500), linhas digitadas (400-1500), "BEM-VINDO A" e o
        // nome letra a letra com cursor (1500-2500), faixas abrindo (2400-2900), e o terminal abre em 3300.
        void PlayWelcome()
        {
            welcomeAnim?.Pause();
            ResetWelcomeStyle();
            if (Glitchy) { PlayPirateWelcome(); return; }
            string corpId = Station.Def ? Station.Def.CorpId : null;
            CorpLogo.Show(welcomeLogo, corpId, false);
            string name = Loc.T("target." + Station.DisplayId).ToUpperInvariant();
            string corpName = corpId != null ? Loc.T("corp." + corpId).ToUpperInvariant() : "";
            string lines = Loc.T("welcome.line1", name) + "\n" + Loc.T("welcome.line2", corpName) + "\n" + Loc.T("welcome.line3");
            string hello = Loc.T("welcome.hello");
            welcomeLabel.style.fontSize = name.Length > 22 ? 28 : name.Length > 16 ? 34 : 40;
            float start = Time.unscaledTime;
            int typed = -1;
            welcomeLabel.text = welcomeLines.text = welcomeHello.text = "";
            welcomeBox.style.opacity = 0f;
            welcomeStripes.style.scale = new Scale(new Vector3(0f, 1f, 1f));
            welcomeAnim = root.schedule.Execute(() =>
            {
                float ms = (Time.unscaledTime - start) * 1000f;
                // Caixa aparece com tremida de tubo ligando.
                welcomeBox.style.opacity = ms < 500f ? (Mathf.Repeat(ms, 90f) < 60f ? ms / 500f : 0.15f) : 1f;
                welcomeLogo.style.opacity = ms < 600f ? (Mathf.Repeat(ms, 120f) < 70f ? 1f : 0.2f) : 1f;
                int lineChars = Mathf.Clamp((int)((ms - 400f) / 1100f * lines.Length), 0, lines.Length);
                welcomeLines.text = lines.Substring(0, lineChars) + (lineChars < lines.Length && ms > 400f ? "█" : "");
                welcomeHello.text = ms > 1500f ? hello : "";
                int nameChars = Mathf.Clamp((int)((ms - 1650f) / 850f * name.Length), 0, name.Length);
                bool blink = Mathf.Repeat(ms, 500f) < 250f;
                welcomeLabel.text = ms > 1650f ? name.Substring(0, nameChars) : "";
                welcomeCursor.style.visibility = ms > 1650f && blink ? Visibility.Visible : Visibility.Hidden;
                float size = welcomeLabel.resolvedStyle.fontSize;
                if (!float.IsNaN(size) && size > 0f)
                {
                    welcomeCursor.style.width = Mathf.Max(3f, size * 0.22f);
                    welcomeCursor.style.height = size * 0.85f;
                    welcomeCursor.style.marginLeft = size * 0.3f;
                    welcomeCursor.style.marginBottom = 8f; // centra no texto (o nome tem 2 px de margem em cima e 10 embaixo)
                    welcomeCursor.style.backgroundColor = welcomeLabel.resolvedStyle.color;
                }
                if (nameChars != typed && nameChars > 0 && nameChars % 2 == 0) Sfx.Ui("ui_click", 0.18f);
                typed = nameChars;
                float open = Mathf.Clamp01((ms - 2400f) / 500f);
                welcomeStripes.style.scale = new Scale(new Vector3(Mathf.SmoothStep(0f, 1f, open), 1f, 1f));
            }).Every(30).Until(() => !welcome.visible || welcome.resolvedStyle.display == DisplayStyle.None || IsOpen);
            Sfx.Ui("ui_notice", 0.6f);
        }

        void ResetWelcomeStyle()
        {
            foreach (var l in new VisualElement[] { welcomeLabel, welcomeLines, welcomeHello })
                l.style.color = StyleKeyword.Null;
            welcomeBox.style.translate = new Translate(0, 0);
            welcomeLogo.style.scale = new Scale(Vector3.one);
            welcomeLogo.style.rotate = new Rotate(0);
            welcomeLogo.style.translate = new Translate(0, 0);
            welcomeLogo.style.opacity = 1f;
            Unredden();
        }

        // Covil pirata (playtest ALPHA 2): a tela comeca como uma estacao da Federacao (logo, linhas e um nome
        // federal), da um glitch, fica vermelha e falhando, o logo da Federacao se deforma, as linhas viram
        // mensagens de invasao e o nome e redigitado como o do covil.
        // Linha do tempo (ms): federal 0-2600; invasao 2600-4300; nome pirata 4400-5250; faixas 5200-5700.
        void PlayPirateWelcome()
        {
            CorpLogo.Show(welcomeLogo, "federation", false);
            string fake = Loc.T("welcome.fake_name").ToUpperInvariant();
            string name = Loc.T("target." + Station.DisplayId).ToUpperInvariant();
            string nl = "\n";
            string fedLines = Loc.T("welcome.line1", fake) + nl + Loc.T("welcome.line2", Loc.T("corp.federation").ToUpperInvariant()) + nl + Loc.T("welcome.line3");
            string hack = Loc.T("welcome.hack1") + nl + Loc.T("welcome.hack2") + nl + Loc.T("welcome.hack3") + nl + Loc.T("welcome.hack_sig");
            string hello = Loc.T("welcome.hello"), helloHacked = Loc.T("welcome.hello_hacked");
            int longest = Mathf.Max(fake.Length, name.Length);
            welcomeLabel.style.fontSize = longest > 22 ? 28 : longest > 16 ? 34 : 40;
            float start = Time.unscaledTime;
            var rng = new System.Random();
            float R() => (float)rng.NextDouble();
            string Garble(string s, float p)
            {
                var ch = s.ToCharArray();
                for (int i = 0; i < ch.Length; i++)
                    if (ch[i] != nl[0] && R() < p) ch[i] = GlitchChars[rng.Next(GlitchChars.Length)];
                return new string(ch);
            }
            welcomeLabel.text = welcomeLines.text = welcomeHello.text = "";
            welcomeBox.style.opacity = 0f;
            welcomeStripes.style.scale = new Scale(new Vector3(0f, 1f, 1f));
            bool red = false, renamed = false;
            welcomeAnim = root.schedule.Execute(() =>
            {
                float ms = (Time.unscaledTime - start) * 1000f;
                welcomeBox.style.opacity = ms < 500f ? (Mathf.Repeat(ms, 90f) < 60f ? ms / 500f : 0.15f) : 1f;
                bool blink = Mathf.Repeat(ms, 500f) < 250f;
                if (ms < 2600f)
                {
                    // Estacao federal "normal".
                    int lineChars = Mathf.Clamp((int)((ms - 400f) / 1100f * fedLines.Length), 0, fedLines.Length);
                    welcomeLines.text = fedLines.Substring(0, lineChars) + (lineChars < fedLines.Length && ms > 400f ? "█" : "");
                    welcomeHello.text = ms > 1500f ? hello : "";
                    int n = Mathf.Clamp((int)((ms - 1650f) / 650f * fake.Length), 0, fake.Length);
                    welcomeLabel.text = ms > 1650f ? fake.Substring(0, n) : "";
                    welcomeCursor.style.visibility = ms > 1650f && blink ? Visibility.Visible : Visibility.Hidden;
                    return;
                }
                if (!red)
                {
                    red = true;
                    Redden(welcome);
                    welcomeLogo.tintColor = PirateInk;
                    foreach (var l in new VisualElement[] { welcomeLabel, welcomeLines, welcomeHello }) l.style.color = PirateInk;
                    welcomeCursor.style.backgroundColor = PirateInk;
                    Sfx.Ui(Sfx.GlitchName(), 0.8f); // a invasao comeca
                }
                // Invasao: a caixa treme, o logo se deforma e pisca, linhas de invasao com lixo de caracteres.
                bool burst = ms < 4300f || R() < 0.08f;
                welcomeBox.style.translate = burst ? new Translate((R() - 0.5f) * 28f, (R() - 0.5f) * 8f) : new Translate(0, 0);
                welcomeLogo.style.scale = new Scale(new Vector3(0.8f + R() * (burst ? 0.9f : 0.15f), 0.7f + R() * (burst ? 0.9f : 0.1f), 1f));
                welcomeLogo.style.rotate = new Rotate((burst ? (R() - 0.5f) * 50f : 0f) + 12f);
                welcomeLogo.style.translate = new Translate(burst ? (R() - 0.5f) * 30f : 6f, 0);
                welcomeLogo.style.opacity = burst && R() < 0.3f ? 0.15f : 1f;
                int hackChars = Mathf.Clamp((int)((ms - 2700f) / 1200f * hack.Length), 0, hack.Length);
                welcomeLines.text = Garble(hack.Substring(0, hackChars), burst ? 0.12f : 0.03f);
                welcomeHello.text = Garble(helloHacked, ms < 4300f ? 0.5f : 0.08f);
                if (ms < 4300f) welcomeLabel.text = Garble(fake, 0.25f + (ms - 2600f) / 1700f * 0.75f);
                else
                {
                    if (!renamed)
                    {
                        // O nome do covil entra e o logo vira o da faccao dona dele.
                        renamed = true;
                        Sfx.Ui(Sfx.GlitchName(), 0.6f);
                        if (Station.Def && !string.IsNullOrEmpty(Station.Def.factionId)) CorpLogo.Show(welcomeLogo, Station.Def.factionId, false);
                    }
                    int n = Mathf.Clamp((int)((ms - 4400f) / 850f * name.Length), 0, name.Length);
                    welcomeLabel.text = Garble(name.Substring(0, n), 0.04f);
                }
                welcomeCursor.style.visibility = blink ? Visibility.Visible : Visibility.Hidden;
                if (R() < 0.12f) Sfx.Ui("ui_click", 0.1f);
                float open = Mathf.Clamp01((ms - 5200f) / 500f);
                welcomeStripes.style.scale = new Scale(new Vector3(Mathf.SmoothStep(0f, 1f, open), 1f, 1f));
            }).Every(30).Until(() => !welcome.visible || welcome.resolvedStyle.display == DisplayStyle.None || IsOpen);
            Sfx.Ui("ui_notice", 0.6f);
        }

        public void Open()
        {
            if (Player?.Docking && Player.Docking.Current != DockingAutopilot.Phase.Docked) return;
            IsOpen = true;
            Minimized = false;
            restoreTab.style.display = DisplayStyle.None;
            root.style.display = DisplayStyle.Flex;
            welcome.style.display = DisplayStyle.None;
            window.style.display = DisplayStyle.Flex;
            Sfx.Ui("ui_open");
            tab = Tab.Market;
            Refresh();
        }

        public void Close()
        {
            IsOpen = false;
            bool wasMin = Minimized;
            Minimized = false;
            root.style.display = DisplayStyle.None;
            shipyard?.Hide();
            if (wasMin) MinimizedChanged?.Invoke();
        }

        void Launch()
        {
            if (Player?.Fleet) Player.Fleet.CancelPreparing();
            Close();
            if (Player?.Docking) Player.Docking.Undock();
        }

        Station Station => Player?.Docking ? Player.Docking.Station : null;

        public void Refresh()
        {
            if (!Visible || Player == null || !Station) return;
            var ship = Player.Ship;
            title.text = Loc.T("target." + Station.DisplayId);
            var corpId = Station.Def.CorpId;
            CorpLogo.Show(corpLogo, Station.Def.BrandId, false); // covil: logo da faccao pirata
            var rep = Player.Contracts ? Player.Contracts.Reputation : null;
            corp.text = Loc.T("terminal.corp_rep", Loc.T("corp." + Station.Def.BrandId), rep?.Get(corpId) ?? 0,
                Mathf.RoundToInt((rep?.DiscountFor(corpId) ?? 0f) * 100));
            credits.text = Loc.T("hud.credits", Player.Wallet.Credits.ToString("N0"));
            testMode.text = Player.Config && Player.Config.testMode ? Loc.T("hud.test_mode") : "";
            tabMarket.text = Loc.T("terminal.market");
            tabTrade.text = Loc.T("terminal.trade_table");
            tabTrade.EnableInClassList("tab-active", tab == Tab.Trade);
            tabContracts.text = Loc.T("terminal.contracts");
            tabServices.text = Loc.T("terminal.services");
            tabMarket.EnableInClassList("tab-active", tab == Tab.Market);
            tabContracts.EnableInClassList("tab-active", tab == Tab.Contracts);
            tabServices.EnableInClassList("tab-active", tab == Tab.Services);
            // Divida nesta estacao ou multa da corporacao dona (fase 5): so pagar e contratos.
            long owed = Player.Debts.Owed(Station.DisplayId);
            long fine = Player.Fines.Owed(corpId);
            bool locked = owed > 0 || fine > 0;
            if (locked) tab = Tab.Contracts;
            tabMarket.SetEnabled(!locked);
            tabServices.SetEnabled(!locked);
            tabShipyard.SetEnabled(!locked);
            tabStorage.SetEnabled(!locked);
            tabModules.SetEnabled(!locked);
            bool hasShipyard = ShipyardView.HasShipyard(Station) && Player.Fleet;
            if (!hasShipyard && tab == Tab.Shipyard) tab = Tab.Market;
            // Guardar e trazer naves so em estacao com estaleiro (playtest 2026-11-25).
            if (!hasShipyard && tab == Tab.Storage) tab = Tab.Market;
            if (!hasShipyard && tab == Tab.Modules) tab = Tab.Market;
            tabModules.text = Loc.T("terminal.modules");
            tabModules.style.display = hasShipyard ? DisplayStyle.Flex : DisplayStyle.None;
            tabModules.EnableInClassList("tab-active", tab == Tab.Modules);
            tabShipyard.text = Loc.T("terminal.shipyard");
            tabStorage.text = Loc.T("terminal.storage");
            tabShipyard.style.display = hasShipyard ? DisplayStyle.Flex : DisplayStyle.None;
            tabStorage.style.display = hasShipyard ? DisplayStyle.Flex : DisplayStyle.None;
            tabShipyard.EnableInClassList("tab-active", tab == Tab.Shipyard);
            tabStorage.EnableInClassList("tab-active", tab == Tab.Storage);
            tabMarket.EnableInClassList("tab-active", tab == Tab.Market);
            window.Q<Button>("launch").text = Loc.T("terminal.launch");

            cargoLabel.text = Loc.T("hud.cargo", ship.Cargo.Used, ship.Cargo.Capacity);
            cargoFill.style.width = Length.Percent(ship.Cargo.LoadFraction * 100f);
            // No estaleiro a carga atual confundia com a carga da nave a venda.
            var cargoShown = tab == Tab.Shipyard ? DisplayStyle.None : DisplayStyle.Flex;
            cargoLabel.style.display = cargoShown;
            cargoFill.parent.style.display = cargoShown;

            // Estaleiro e armazenamento usam a tela toda; as outras abas deixam a nave a vista.
            window.EnableInClassList("terminal-wide", tab == Tab.Shipyard || tab == Tab.Storage);
            content.Clear();
            fixedContent.Clear();
            bool fixedTab = tab == Tab.Shipyard;
            content.style.display = fixedTab ? DisplayStyle.None : DisplayStyle.Flex;
            fixedContent.style.display = fixedTab ? DisplayStyle.Flex : DisplayStyle.None;
            shipyard ??= new ShipyardView(Player, Refresh);
            if (tab != Tab.Shipyard) shipyard.Hide();
            if (fine > 0)
            {
                var fineRow = Row(content, "market-row");
                Lbl(fineRow, "cell cell-wide").text = Loc.T("terminal.fine", fine.ToString("N0"), Loc.T("corp." + corpId));
                Btn(fineRow, Loc.T("terminal.pay"), () =>
                {
                    if (!Player.Fines.Pay(corpId, Player.Wallet)) { GameMessages.Post("trade.NotEnoughCredits"); return; }
                    GameMessages.Post("msg.fine_paid", fine.ToString("N0"));
                    Refresh();
                }, "btn");
            }
            if (owed > 0)
            {
                var debtRow = Row(content, "market-row");
                Lbl(debtRow, "cell cell-wide").text = Loc.T("terminal.debt", owed.ToString("N0"));
                Btn(debtRow, Loc.T("terminal.pay"), () =>
                {
                    if (!Player.Debts.Pay(Station.DisplayId, Player.Wallet)) { GameMessages.Post("trade.NotEnoughCredits"); return; }
                    GameMessages.Post("msg.debt_paid", owed.ToString("N0"));
                    Refresh();
                }, "btn");
            }
            if (locked) Lbl(content, "label").text = Loc.T(fine > 0 ? "terminal.locked_fine" : "terminal.locked_debt");
            else if (!LawRules.AllowsBuying(Player.ReputationWith(corpId)))
                Lbl(content, "label").text = Loc.T("terminal.low_rep");
            switch (tab)
            {
                case Tab.Market: BuildMarket(); break;
                case Tab.Trade: (trade ??= new TradeTableView(Player, Refresh)).Build(content, Station); break;
                case Tab.Contracts: BuildContracts(); break;
                case Tab.Shipyard: shipyard.BuildShipyard(fixedContent, Station); break;
                case Tab.Storage: shipyard.BuildStorage(content, Station); break;
                case Tab.Modules: (modules ??= new ModulesView(Player, Refresh)).Build(content); break;
                default: BuildServices(); break;
            }
        }

        void BuildMarket()
        {
            var header = Row(content, "market-row");
            foreach (var key in new[] { "terminal.col_resource", "terminal.col_stock", "terminal.col_demand", "terminal.col_buy", "terminal.col_sell", "terminal.col_cargo", "terminal.col_qty" })
                Lbl(header, key == "terminal.col_resource" ? "cell cell-wide" : key is "terminal.col_stock" or "terminal.col_demand" ? "cell cell-narrow" : "cell").text = Loc.T(key);

            var market = Station.Market;
            var cargo = Player.Ship.Cargo;
            // Vender tudo (ALPHA 2): toda a carga que a estacao compra, de uma vez.
            bool anyToSell = false;
            foreach (var r in Resources)
            {
                var e = market.Entry(r);
                if (e != null && e.buys && cargo.Sellable(r) > 0) { anyToSell = true; break; }
            }
            var sellAllRow = Row(content, "market-row");
            sellAllRow.style.justifyContent = Justify.FlexEnd;
            var sellAll = Btn(sellAllRow, Loc.T("terminal.sell_all"), SellAll, "btn btn-deliver");
            sellAll.SetEnabled(anyToSell);
            foreach (var r in Resources)
            {
                var entry = market.Entry(r);
                if (entry == null) continue;
                if (!quantities.ContainsKey(r)) quantities[r] = 10;

                var row = Row(content, "market-row");
                Lbl(row, "cell cell-wide").text = Loc.T("target." + r.id);
                bool stocked = market.HasStock(r);
                Lbl(row, "cell cell-narrow").text = stocked ? $"{market.Stock(r)}/{market.Capacity(r)}" : "—";
                var demand = Lbl(row, "cell cell-narrow");
                if (stocked && entry.buys)
                {
                    var level = market.Demand(r);
                    demand.text = Loc.T("demand." + level);
                    demand.AddToClassList("demand-" + level.ToString().ToLowerInvariant());
                }
                else demand.text = "—";
                Lbl(row, "cell").text = entry.sells ? market.BuyPriceOf(r).ToString("N0") : "—";
                Lbl(row, "cell").text = entry.buys ? market.PriceOf(r).ToString("N0") : "—";
                int reserved = cargo.Reserved(r);
                Lbl(row, "cell").text = reserved > 0 ? Loc.T("terminal.reserved", cargo.Count(r), reserved) : cargo.Count(r).ToString();

                var qtyBox = Row(row, "cell");
                qtyBox.AddToClassList("cell-qty");
                qtyBox.style.flexDirection = FlexDirection.Row;
                Btn(qtyBox, "−", () => { quantities[r] = Step(quantities[r], -1); Refresh(); }, "btn");
                Lbl(qtyBox, "qty").text = quantities[r].ToString();
                Btn(qtyBox, "+", () => { quantities[r] = Step(quantities[r], +1); Refresh(); }, "btn");
                // Max: para vender, tudo o que esta no porao; para comprar, o que cabe e da para pagar.
                Btn(qtyBox, Loc.T("terminal.qty_max"), () => { quantities[r] = MaxQuantity(r); Refresh(); }, "btn btn-max");

                var buy = Btn(row, Loc.T("terminal.buy"), () => Trade(r, true), "btn");
                buy.SetEnabled(entry.sells);
                var sell = Btn(row, Loc.T("terminal.sell"), () => Trade(r, false), "btn");
                sell.SetEnabled(entry.buys && cargo.Sellable(r) > 0);
            }
        }

        int MaxQuantity(ResourceDef r)
        {
            var cargo = Player.Ship.Cargo;
            int sellable = cargo.Sellable(r);
            if (sellable > 0) return sellable;
            int price = Mathf.Max(1, Station.Market.BuyPriceOf(r));
            long afford = Player.Wallet.Credits / price;
            return Mathf.Max(1, (int)Mathf.Min(cargo.Free, afford));
        }

        void SellAll()
        {
            var m = Station.Market;
            int units = 0;
            long credits = 0;
            foreach (var r in Resources)
            {
                var e = m.Entry(r);
                int n = Player.Ship.Cargo.Sellable(r);
                if (e == null || !e.buys || n <= 0) continue;
                var result = m.Sell(r, n, Player.Ship.Cargo, Player.Wallet);
                if (!result.ok) continue;
                units += result.quantity;
                credits += result.credits;
            }
            GameMessages.Post(units > 0 ? "msg.sold_all" : "trade.NotInCargo", units, credits);
            Refresh();
        }

        // Passos de 1 ate 10 e de 10 em 10 acima disso.
        static int Step(int q, int dir) =>
            dir > 0 ? (q < 10 ? q + 1 : q + 10) : Mathf.Max(1, q <= 10 ? q - 1 : q - 10);

        void BuildContracts()
        {
            var service = Player.Contracts;
            if (!service) return;
            var stationId = Station.DisplayId;
            double now = service.Clock.Seconds;

            // Ativos (com Entregar nesta estacao quando for o destino).
            Lbl(content, "section-title").text = Loc.T("terminal.contracts_active", service.Log.Active.Count, ContractLog.MaxActive);
            bool anyHere = false;
            foreach (var c in service.Log.Active)
            {
                var row = Row(content, "contract-row");
                ContractCells(row, c, now, true);
                bool here = c.destinationStationId == stationId;
                anyHere |= here;
                Btn(row, Loc.T("terminal.abandon"), () => { service.Abandon(c); Refresh(); }, "btn btn-danger");
            }
            if (anyHere)
                Btn(content, Loc.T("terminal.deliver_all"), () => { service.DeliverAt(stationId); Refresh(); }, "btn btn-deliver");

            // Mural da estacao.
            Lbl(content, "section-title").text = Loc.T("terminal.contracts_board");
            int rep = Player.ReputationWith(Station.Def.CorpId);
            foreach (var c in service.Offers(stationId))
            {
                if (!LawRules.AllowsContract(rep, c.reward)) continue; // reputacao negativa: so os pequenos
                var row = Row(content, "contract-row");
                ContractCells(row, c, now, false);
                var accept = Btn(row, Loc.T("terminal.accept"), () => { service.Accept(stationId, c); Refresh(); }, "btn");
                bool fits = c.type != ContractType.Delivery || Player.Ship.Cargo.Free >= c.quantity;
                accept.SetEnabled(fits && service.Log.Active.Count < ContractLog.MaxActive);
            }
        }

        void ContractCells(VisualElement row, Contract c, double now, bool active)
        {
            Lbl(row, "cell").text = Loc.T(c.type == ContractType.Delivery ? "contract.type_delivery"
                : c.type == ContractType.Hunt ? "contract.type_hunt" : c.type == ContractType.Escort ? "contract.type_escort" : "contract.type_requisition");
            if (c.type == ContractType.Escort)
            {
                Lbl(row, "cell cell-wide").text = Loc.T("contract.escort_ships", c.quantity);
                Lbl(row, "cell cell-wide").text = Loc.T("contract.escort_where", Loc.T("target." + c.issuerStationId));
                Lbl(row, "cell").text = $"{c.reward:N0} cr";
                Lbl(row, "cell").text = active ? ContractService.FormatTime(c.TimeLeft(now)) : ContractService.FormatTime(c.duration);
                return;
            }
            if (c.type == ContractType.Hunt)
            {
                Lbl(row, "cell cell-wide").text = Loc.T("contract.hunt_count", active ? $"{c.delivered}/{c.quantity}" : c.quantity.ToString());
                Lbl(row, "cell cell-wide").text = Loc.T("target." + c.huntFieldId);
                Lbl(row, "cell").text = $"{c.reward:N0} cr";
                Lbl(row, "cell").text = active ? ContractService.FormatTime(c.TimeLeft(now)) : ContractService.FormatTime(c.duration);
                return;
            }
            var what = c.type == ContractType.Requisition && active
                ? $"{Loc.T("target." + c.resourceId)} {c.delivered}/{c.quantity}"
                : $"{Loc.T("target." + c.resourceId)} ×{c.quantity}";
            Lbl(row, "cell cell-wide").text = what;
            Lbl(row, "cell cell-wide").text = c.type == ContractType.Delivery
                ? $"{Loc.T("target." + c.issuerStationId)} → {Loc.T("target." + c.destinationStationId)}"
                : Loc.T("target." + c.destinationStationId);
            Lbl(row, "cell").text = $"{c.reward:N0} cr";
            Lbl(row, "cell").text = active ? ContractService.FormatTime(c.TimeLeft(now)) : ContractService.FormatTime(c.duration);
        }

        void BuildServices()
        {
            // Nome da nave (max. 18 caracteres): so em estacao com estaleiro (a nave nova vem com o nome do modelo).
            if (ShipyardView.HasShipyard(Station))
            {
                var nameRow = Row(content, "market-row");
                Lbl(nameRow, "cell cell-wide").text = Loc.T("terminal.ship_name");
                var field = new TextField { value = Player.ShipName, maxLength = PlayerContext.MaxShipNameLength };
                field.AddToClassList("name-field");
                nameRow.Add(field);
                Btn(nameRow, Loc.T("terminal.rename"), () =>
                {
                    var clean = PlayerContext.CleanShipName(field.value);
                    if (clean.Length == 0) return;
                    Player.ShipName = clean;
                    GameMessages.Post("msg.ship_renamed", clean);
                    Refresh();
                }, "btn");
            }

            // Combustivel (fase 5): cobra sempre, mesmo no modo de teste.
            var tank = Player.Fuel ? Player.Fuel.Tank : null;
            int refuel = tank != null ? tank.RefuelCost() : 0;
            var fuelRow = Row(content, "market-row");
            Lbl(fuelRow, "cell cell-wide").text = Loc.T("terminal.fuel");
            Lbl(fuelRow, "label").text = refuel > 0
                ? Loc.T("terminal.fuel_cost", Mathf.FloorToInt(tank.Fraction * 100f), refuel.ToString("N0"))
                : Loc.T("terminal.service_ok");
            if (refuel > 0)
                Btn(fuelRow, Loc.T("terminal.do_refuel"), () =>
                {
                    if (!Player.Wallet.TrySpend(refuel)) { GameMessages.Post("trade.NotEnoughCredits"); return; }
                    tank.Fill();
                    GameMessages.Post("msg.refueled", refuel);
                    Refresh();
                }, "btn");

            var hp = Player.Health ? Player.Health.State : null;
            int repair = hp != null ? Mathf.CeilToInt((hp.MaxHull - hp.Hull) * RepairPerHp) : 0;
            var repairRow = Row(content, "market-row");
            Lbl(repairRow, "cell cell-wide").text = Loc.T("terminal.repair");
            Lbl(repairRow, "label").text = repair > 0
                ? Loc.T("terminal.repair_cost", Mathf.RoundToInt(hp.HullFraction * 100), repair.ToString("N0"))
                : Loc.T("terminal.service_ok");
            if (repair > 0)
                Btn(repairRow, Loc.T("terminal.do_repair"), () =>
                {
                    if (!Player.Wallet.TrySpend(repair)) { GameMessages.Post("trade.NotEnoughCredits"); return; }
                    hp.RepairHull();
                    GameMessages.Post("msg.repaired", repair);
                    Refresh();
                }, "btn");

            int ammo = AmmoCost();
            var ammoRow = Row(content, "market-row");
            Lbl(ammoRow, "cell cell-wide").text = Loc.T("terminal.ammo");
            Lbl(ammoRow, "label").text = ammo > 0 ? Loc.T("terminal.ammo_cost", ammo.ToString("N0")) : Loc.T("terminal.service_ok");
            if (ammo > 0)
                Btn(ammoRow, Loc.T("terminal.do_ammo"), () =>
                {
                    if (!Player.Wallet.TrySpend(ammo)) { GameMessages.Post("trade.NotEnoughCredits"); return; }
                    Player.Weapons.Loadout.RefillAmmo();
                    GameMessages.Post("msg.rearmed", ammo);
                    Refresh();
                }, "btn");
        }

        const float RepairPerHp = 4f; // creditos por ponto de casco

        int AmmoCost()
        {
            var loadout = Player.Weapons ? Player.Weapons.Loadout : null;
            if (loadout == null) return 0;
            int cost = 0;
            foreach (var s in loadout.slots)
            {
                var def = WeaponCatalog.Get(s);
                if (def && def.UsesAmmo) cost += (def.ammoCapacity - s.ammo) * def.ammoPrice;
            }
            return cost;
        }

        void Trade(ResourceDef r, bool buy)
        {
            if (buy && !LawRules.AllowsBuying(Player.ReputationWith(Station.Def.CorpId))) { GameMessages.Post("msg.low_rep_buy"); return; }
            var m = Station.Market;
            var result = buy
                ? m.Buy(r, quantities[r], Player.Ship.Cargo, Player.Wallet)
                : m.Sell(r, quantities[r], Player.Ship.Cargo, Player.Wallet);
            GameMessages.Post(result.ok
                ? (buy ? "msg.bought" : "msg.sold")
                : "trade." + result.reason, result.quantity, Loc.T("target." + r.id), result.credits);
            Refresh();
        }

        static VisualElement Row(VisualElement parent, string cls)
        {
            var e = new VisualElement();
            e.AddToClassList(cls);
            parent.Add(e);
            return e;
        }

        static Label Lbl(VisualElement parent, string classes)
        {
            var l = new Label();
            foreach (var c in classes.Split(' ')) l.AddToClassList(c);
            parent.Add(l);
            return l;
        }

        static Button Btn(VisualElement parent, string text, System.Action onClick, string classes)
        {
            var b = new Button(onClick) { text = text };
            foreach (var c in classes.Split(' ')) b.AddToClassList(c);
            parent.Add(b);
            return b;
        }
    }
}
