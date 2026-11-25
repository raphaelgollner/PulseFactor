using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Tela de carregamento entre menu e jogo: terminal CRT dando boot (linhas digitadas no topo, arquivos e
    // pastas subindo embaixo, barra de progresso) e o logo a direita com as listras da marca atravessando a
    // tela da esquerda para a direita por tras dele. Sobrevive a troca de cena e some depois que o jogo montou.
    public class LoadingScreen : MonoBehaviour
    {
        const float MinSeconds = 2.6f;   // tempo minimo na tela (o boot precisa de tempo para ser lido)
        const float FadeSeconds = 0.5f;
        const int MaxFileLines = 18;

        static LoadingScreen current;

        public static bool Busy => current;

        // Troca de cena passando pela tela de carregamento. Usa o PanelSettings de alguma UI da cena atual.
        public static void Load(string scene) => Begin(() => SceneManager.LoadSceneAsync(scene));
        public static void Load(int buildIndex) => Begin(() => SceneManager.LoadSceneAsync(buildIndex));

        static void Begin(System.Func<AsyncOperation> load)
        {
            if (current) return;
            var source = Object.FindAnyObjectByType<UIDocument>();
            if (!source || !source.panelSettings) { load(); return; }
            var go = new GameObject("LoadingScreen");
            DontDestroyOnLoad(go);
            go.SetActive(false); // o UIDocument precisa do PanelSettings antes do OnEnable
            var settings = Instantiate(source.panelSettings);
            settings.sortingOrder = 1000;
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = settings;
            current = go.AddComponent<LoadingScreen>();
            go.SetActive(true);
            current.StartCoroutine(current.Run(load));
        }

        VisualElement root, screen, files, bar, crt, crtRoll;
        Label boot, percent;
        readonly List<VisualElement> stripes = new();
        readonly System.Random rng = new();

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            UiTheme.Apply(root);
            Build();
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        Color Ink => UiTheme.Ink;
        Color Dim => UiTheme.Dim;

        void Build()
        {
            screen = new VisualElement();
            Fill(screen.style);
            screen.style.backgroundColor = UiTheme.Bg;
            root.Add(screen);

            // Listras da marca: atravessam a tela inteira na altura do logo.
            var band = new VisualElement { pickingMode = PickingMode.Ignore };
            band.style.position = Position.Absolute;
            band.style.left = 0; band.style.right = 0;
            band.style.top = Length.Percent(44);
            screen.Add(band);
            var colors = new[] { new Color32(239, 227, 200, 255), new Color32(242, 182, 50, 255), new Color32(236, 111, 30, 255), new Color32(217, 64, 43, 255) };
            foreach (var c in colors)
            {
                var s = new VisualElement { pickingMode = PickingMode.Ignore };
                s.style.height = 11;
                s.style.marginBottom = 7;
                s.style.width = Length.Percent(0);
                s.style.backgroundColor = (Color)c;
                band.Add(s);
                stripes.Add(s);
            }

            // Logo no canto direito, sobre uma placa escura (as listras passam por tras).
            var plate = new VisualElement { pickingMode = PickingMode.Ignore };
            plate.style.position = Position.Absolute;
            plate.style.right = Length.Percent(5);
            plate.style.top = Length.Percent(44);
            plate.style.translate = new Translate(0, Length.Percent(-38));
            plate.style.width = Length.Percent(40);
            plate.style.height = Length.Percent(17);
            plate.style.paddingLeft = 24; plate.style.paddingRight = 24; plate.style.paddingTop = 14; plate.style.paddingBottom = 14;
            plate.style.backgroundColor = UiTheme.Bg;
            Border(plate.style, Dim, 1);
            screen.Add(plate);
            var tex = Resources.Load<Texture2D>("PulseFactor_Logo_Cassette") ?? Resources.Load<Texture2D>("PulseFactor_Logo");
            if (tex)
            {
                var logo = new Image { image = tex, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                logo.style.flexGrow = 1;
                plate.Add(logo);
            }
            else plate.Add(Text("PULSE FACTOR", 64, Ink));

            // Boot no topo esquerdo.
            boot = Text("", 17, Ink);
            boot.style.position = Position.Absolute;
            boot.style.left = 48; boot.style.top = 40;
            boot.style.whiteSpace = WhiteSpace.Normal;
            screen.Add(boot);

            // Arquivos e pastas subindo embaixo.
            files = new VisualElement { pickingMode = PickingMode.Ignore };
            files.style.position = Position.Absolute;
            files.style.left = 48; files.style.bottom = 96;
            files.style.width = Length.Percent(46);
            files.style.height = Length.Percent(32);
            files.style.overflow = Overflow.Hidden;
            files.style.justifyContent = Justify.FlexEnd;
            screen.Add(files);

            // Barra de progresso no rodape.
            var foot = new VisualElement();
            foot.style.position = Position.Absolute;
            foot.style.left = 48; foot.style.right = 48; foot.style.bottom = 40;
            foot.style.flexDirection = FlexDirection.Row;
            foot.style.alignItems = Align.Center;
            screen.Add(foot);
            var title = Text(Loc.T("loading.title"), 18, Ink);
            title.style.marginRight = 18;
            foot.Add(title);
            var track = new VisualElement();
            track.style.flexGrow = 1;
            track.style.height = 14;
            Border(track.style, Dim, 1);
            track.style.paddingLeft = 2; track.style.paddingRight = 2; track.style.paddingTop = 2; track.style.paddingBottom = 2;
            foot.Add(track);
            bar = new VisualElement();
            bar.style.height = Length.Percent(100);
            bar.style.width = Length.Percent(0);
            bar.style.backgroundColor = Ink;
            track.Add(bar);
            percent = Text("000%", 18, Ink);
            percent.style.marginLeft = 18;
            percent.style.width = 64;
            foot.Add(percent);

            // CRT por cima de tudo (linhas, vinheta e a faixa clara que desce).
            crt = new VisualElement { pickingMode = PickingMode.Ignore };
            crt.AddToClassList("crt-overlay");
            crtRoll = new VisualElement { pickingMode = PickingMode.Ignore };
            crtRoll.AddToClassList("crt-roll");
            crt.Add(crtRoll);
            screen.Add(crt);
        }

        IEnumerator Run(System.Func<AsyncOperation> load)
        {
            yield return null; // primeiro quadro desenhado antes de comecar a carregar
            var op = load();
            op.allowSceneActivation = false;
            float t = 0f; // relogio proprio: um quadro travado pelo carregamento nao pula a animacao
            var lines = BootLines();
            int typed = 0;
            float nextLine = 0f, nextFile = 0f, shown = 0f;
            var text = new System.Text.StringBuilder();

            while (true)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
                // Progresso real (0..0.9 do Unity) limitado pelo tempo minimo, para a barra nao pular.
                float real = Mathf.Clamp01(op.progress / 0.9f);
                float target = Mathf.Min(real, t / MinSeconds) * 0.92f;
                shown = Mathf.MoveTowards(shown, target, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f) * 0.8f);
                SetProgress(shown);

                if (t >= nextLine && typed < lines.Length)
                {
                    text.Append(lines[typed++]).Append('\n');
                    nextLine = t + 0.12f + (float)rng.NextDouble() * 0.18f;
                }
                boot.text = text + (Mathf.Repeat(t, 0.8f) < 0.4f ? "_" : " ");
                if (t >= nextFile) { AddFile(); nextFile = t + 0.03f + (float)rng.NextDouble() * 0.06f; }
                AnimateStripes(t);
                AnimateCrt();

                if (real >= 1f && t >= MinSeconds && shown >= 0.9f) break;
                yield return null;
            }

            op.allowSceneActivation = true;
            while (!op.isDone) { AnimateCrt(); yield return null; }
            // Espera a cena nova montar (o jogo constroi o setor no Start) antes de sumir.
            for (int i = 0; i < 6; i++)
            {
                float k = (i + 1) / 6f;
                SetProgress(Mathf.Lerp(shown, 1f, k));
                AnimateCrt();
                yield return null;
            }
            SetProgress(1f);
            for (float f = 0f; f < FadeSeconds; f += Time.unscaledDeltaTime)
            {
                screen.style.opacity = 1f - f / FadeSeconds;
                AnimateCrt();
                yield return null;
            }
            Destroy(gameObject);
        }

        void SetProgress(float p)
        {
            bar.style.width = Length.Percent(p * 100f);
            percent.text = Mathf.RoundToInt(p * 100f).ToString("000") + "%";
        }

        // Cada listra entra da esquerda para a direita, uma depois da outra; depois um brilho corre por elas.
        void AnimateStripes(float t)
        {
            for (int i = 0; i < stripes.Count; i++)
            {
                float k = Mathf.Clamp01((t - 0.15f - i * 0.12f) / 0.9f);
                k = 1f - (1f - k) * (1f - k) * (1f - k);
                stripes[i].style.width = Length.Percent(k * 100f);
                float glow = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat(t * 0.45f - i * 0.05f, 1.4f) - 0.7f) * 6f);
                stripes[i].style.opacity = 0.82f + 0.18f * glow;
            }
        }

        void AnimateCrt()
        {
            if (crt == null) return;
            float t = Time.unscaledTime;
            crt.style.opacity = 0.9f + 0.1f * Mathf.PerlinNoise(t * 6f, 0.3f);
            float h = screen.resolvedStyle.height;
            if (!float.IsNaN(h) && h > 0f) crtRoll.style.top = Mathf.Repeat(t / 5f, 1f) * (h + 120f) - 120f;
        }

        static readonly string[] Dirs = { "nav", "sectors", "stations", "corp", "traffic", "market", "ships", "comms", "contracts", "audio", "flight", "warp" };
        static readonly string[] Names = { "tauceti", "aster", "nymora", "venera", "nulus", "gollner", "apollo", "halden", "federal", "magna", "kestrel", "convoy",
                                           "pads", "queue", "ledger", "routes", "beacons", "charts", "manifest", "lattice", "relay" };
        static readonly string[] Exts = { ".sec", ".dat", ".idx", ".map", ".bin", ".cfg", ".log", ".pak" };

        void AddFile()
        {
            string line;
            if (rng.Next(6) == 0)
                line = $"<DIR>   /sys/{Dirs[rng.Next(Dirs.Length)]}/{Names[rng.Next(Names.Length)]}/";
            else
            {
                var path = $"/sys/{Dirs[rng.Next(Dirs.Length)]}/{Names[rng.Next(Names.Length)]}{Exts[rng.Next(Exts.Length)]}";
                line = $"{rng.Next(1, 9999),5}K  {path.PadRight(38)} OK";
            }
            var l = Text(line, 14, rng.Next(5) == 0 ? UiTheme.Hi : Dim);
            files.Add(l);
            while (files.childCount > MaxFileLines) files.RemoveAt(0);
            // As de cima ficam mais apagadas.
            for (int i = 0; i < files.childCount; i++)
                files[i].style.opacity = 0.25f + 0.75f * (i + 1f) / files.childCount;
        }

        string[] BootLines() => new[]
        {
            "PULSE-OS  BIOS v3.12   (C) PULSE FACTOR SYSTEMS",
            $"MEM CHECK ........ {SystemInfo.systemMemorySize * 1024:N0}K OK",
            $"GPU .............. {SystemInfo.graphicsDeviceName.ToUpperInvariant()}",
            "NAV CORE ......... TAU CETI / 7 SECTORS",
            "WARP DRIVE ....... CALIBRATED",
            "DOCK TELEMETRY ... LINKED",
            "COMMS ARRAY ...... ONLINE",
            "",
            Loc.T("loading.boot"),
        };

        static Label Text(string s, int size, Color c)
        {
            var l = new Label(s) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = c;
            l.style.marginBottom = 0; l.style.marginTop = 0; l.style.paddingTop = 0; l.style.paddingBottom = 0;
            return l;
        }

        static void Fill(IStyle s)
        {
            s.position = Position.Absolute;
            s.left = 0; s.top = 0; s.right = 0; s.bottom = 0;
        }

        static void Border(IStyle s, Color c, float w)
        {
            s.borderLeftColor = c; s.borderRightColor = c; s.borderTopColor = c; s.borderBottomColor = c;
            s.borderLeftWidth = w; s.borderRightWidth = w; s.borderTopWidth = w; s.borderBottomWidth = w;
        }
    }
}
