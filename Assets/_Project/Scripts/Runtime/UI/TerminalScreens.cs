using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Telas de enfeite da cabine (pedido do autor, 2026-11-27): terminal em ambar simulando atividade do computador
    // de bordo. Sempre ambar (nao segue o fosforo do tema) e so atualiza na visao do cockpit.
    //   log   : linhas de sistema subindo (sincronia, pings, memoria, reator).
    //   graph : grafico do fluxo do reator correndo, com grade e valor atual.
    //   sys   : barras de sistemas oscilando e um dump de memoria (tela em pe, na parede).
    public class TerminalScreens
    {
        static readonly Color Ink = new(1f, 0.70f, 0.28f), Dim = new(0.54f, 0.33f, 0.09f), Hi = new(1f, 0.93f, 0.78f), Bg = new(0.035f, 0.022f, 0.01f);

        static readonly string[] LogLines =
        {
            "> SYNC NAV.ARRAY ....... OK", "PING CORP-NET {0}ms", "MEM 0x{1:X4}  {2:X2} {3:X2} {4:X2} {5:X2}",
            "REATOR T={6}K  FLUXO 0.{7:D2}", "> DECRIPT PKT {8:D4} ...", "CASCO VARREDURA S{9:D2} OK",
            "COM BANDA {10} SQUELCH", "> CHECKSUM 0x{11:X4} OK", "GIRO X{12:+0;-0} Y{13:+0;-0} Z{14:+0;-0}",
            "BUFFER {15}%  FILA {16}", "> ROTINA AUTO-TESTE {17:D2}", "ESCUDO HARM {18}.{19}Hz",
        };

        class Screen
        {
            public string id;
            public UIDocument doc;
            public RenderTexture texture;
            public readonly List<Label> lines = new();
            public Label value;
            public VisualElement graph;
            public readonly float[] samples = new float[72];
            public float timer, phase;
            public bool cursor;
        }

        readonly List<Screen> screens = new();
        readonly System.Random rng = new();
        Transform host;

        public void Build(AssembledShip ship, PanelSettings baseSettings)
        {
            Clear();
            if (!ship || !baseSettings || ship.Terminals.Count == 0) return;
            host = new GameObject("TerminalScreens").transform;
            foreach (var (id, renderer) in ship.Terminals)
                if (renderer) screens.Add(Create(id, renderer, baseSettings));
        }

        public void Clear()
        {
            foreach (var s in screens)
                if (s.texture) { s.texture.Release(); Object.Destroy(s.texture); }
            screens.Clear();
            if (host) Object.Destroy(host.gameObject);
        }

        Screen Create(string id, MeshRenderer renderer, PanelSettings baseSettings)
        {
            var scale = renderer.transform.localScale;
            float aspect = scale.y > 1e-4f ? scale.x / scale.y : 1.4f;
            const int LongSide = 384;
            var size = aspect >= 1f ? new Vector2Int(LongSide, Mathf.RoundToInt(LongSide / aspect)) : new Vector2Int(Mathf.RoundToInt(LongSide * aspect), LongSide);
            var rt = new RenderTexture(size.x, size.y, 0) { name = "Terminal_" + id };
            var settings = Object.Instantiate(baseSettings);
            settings.targetTexture = rt;
            settings.clearColor = true;
            settings.colorClearValue = Bg;
            settings.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN)); // nao recebe cliques

            var go = new GameObject("Terminal_" + id);
            go.transform.SetParent(host, false);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = settings;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetTexture("_BaseMap", rt);
            renderer.sharedMaterial = mat;

            var s = new Screen { id = id, doc = doc, texture = rt, phase = (float)rng.NextDouble() * 10f };
            var root = doc.rootVisualElement;
            UiTheme.Apply(root);
            root.style.backgroundColor = Bg;
            // Margem generosa: a moldura dos consoles cobre um pouco das bordas da tela.
            root.style.paddingLeft = root.style.paddingRight = size.x * 0.09f;
            root.style.paddingTop = root.style.paddingBottom = size.y * 0.07f;
            float font = Mathf.Max(11f, Mathf.Min(size.x, size.y) / (id switch { "log" => 27f, "sys" => 16f, _ => 15f }));

            var header = Line(root, font * 0.95f, Hi);
            header.text = id switch { "graph" => "FLUXO // REATOR", "sys" => "PULSE-OS // SISTEMAS", _ => "PULSE-OS // REGISTRO" };
            var rule = new VisualElement();
            rule.style.height = 2f;
            rule.style.backgroundColor = Dim;
            rule.style.marginBottom = font * 0.3f;
            root.Add(rule);

            if (id == "graph")
            {
                s.graph = new VisualElement();
                s.graph.style.flexGrow = 1f;
                s.graph.generateVisualContent += ctx => DrawGraph(ctx, s);
                root.Add(s.graph);
                s.value = Line(root, font, Ink);
                for (int i = 0; i < s.samples.Length; i++) Sample(s, i * 0.12f);
            }
            else
            {
                int rows = Mathf.Max(4, Mathf.FloorToInt((size.y * 0.84f - font * 2.2f) / (font * 1.25f)));
                for (int i = 0; i < rows; i++) s.lines.Add(Line(root, font, Ink));
                if (id == "sys") FillSys(s);
                else for (int i = 0; i < rows; i++) Push(s, RandomLog());
            }
            return s;
        }

        static Label Line(VisualElement parent, float font, Color color)
        {
            var l = new Label();
            l.style.fontSize = font;
            l.style.color = color;
            l.style.marginTop = l.style.marginBottom = 0f;
            l.style.paddingTop = l.style.paddingBottom = 0f;
            l.style.unityTextAlign = TextAnchor.MiddleLeft;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.overflow = Overflow.Hidden;
            parent.Add(l);
            return l;
        }

        // ---------- Atualizacao ----------

        public void Tick(bool visible, float dt)
        {
            if (!visible) return;
            foreach (var s in screens)
            {
                s.timer -= dt;
                s.phase += dt;
                if (s.timer > 0f) continue;
                switch (s.id)
                {
                    case "graph":
                        s.timer = 0.12f;
                        System.Array.Copy(s.samples, 1, s.samples, 0, s.samples.Length - 1);
                        Sample(s, s.phase, s.samples.Length - 1);
                        s.value.text = $"FLUXO {s.samples[^1] * 100f:000.0}%   T {780 + Mathf.RoundToInt(s.samples[^1] * 60f)}K";
                        s.graph.MarkDirtyRepaint();
                        break;
                    case "sys":
                        s.timer = 0.45f;
                        FillSys(s);
                        break;
                    default:
                        s.timer = 0.25f + (float)rng.NextDouble() * 0.9f;
                        Push(s, RandomLog());
                        break;
                }
            }
        }

        void Sample(Screen s, float t, int index = -1)
        {
            float v = 0.55f + 0.18f * Mathf.Sin(t * 1.3f) + 0.08f * Mathf.Sin(t * 4.1f + 1f) + ((float)rng.NextDouble() - 0.5f) * 0.08f;
            if (index < 0) { System.Array.Copy(s.samples, 1, s.samples, 0, s.samples.Length - 1); index = s.samples.Length - 1; }
            s.samples[index] = Mathf.Clamp01(v);
        }

        // Linhas sobem: a de baixo e a mais nova (as de cima vao apagando).
        void Push(Screen s, string text)
        {
            for (int i = 0; i < s.lines.Count - 1; i++) s.lines[i].text = s.lines[i + 1].text;
            s.cursor = !s.cursor;
            s.lines[^1].text = text;
            for (int i = 0; i < s.lines.Count; i++) s.lines[i].style.color = Color.Lerp(Dim, Ink, (i + 1f) / s.lines.Count);
            s.lines[^1].style.color = Hi;
        }

        string RandomLog()
        {
            int R(int a, int b) => rng.Next(a, b);
            var line = LogLines[R(0, LogLines.Length)];
            return string.Format(line, R(8, 90), R(0, 0xFFFF), R(0, 256), R(0, 256), R(0, 256), R(0, 256), R(760, 860), R(80, 99), R(0, 9999),
                R(1, 40), R(1, 9), R(0, 0xFFFF), R(-9, 10), R(-9, 10), R(-9, 10), R(10, 99), R(0, 12), R(1, 64), R(40, 60), R(0, 10));
        }

        static readonly string[] SysNames = { "REATOR", "ESCUDO", "SUP.VIDA", "SENSOR", "COMS", "PROPUL", "DOBRA", "CARGA" };

        void FillSys(Screen s)
        {
            int bars = Mathf.Min(SysNames.Length, s.lines.Count - 3);
            var sb = new StringBuilder();
            for (int i = 0; i < bars; i++)
            {
                float v = Mathf.Clamp01(0.62f + 0.3f * Mathf.Sin(s.phase * (0.4f + i * 0.13f) + i * 1.7f) + ((float)rng.NextDouble() - 0.5f) * 0.06f);
                int fill = Mathf.RoundToInt(v * 8f);
                sb.Clear().Append(SysNames[i].PadRight(8)).Append('[').Append('#', fill).Append('.', 8 - fill).Append(']');
                s.lines[i].text = sb.ToString();
                s.lines[i].style.color = v < 0.3f ? UiTheme.Warn : Ink;
            }
            for (int i = bars; i < s.lines.Count - 1; i++)
                s.lines[i].text = $"{rng.Next(0, 0xFFFF):X4}: {rng.Next(0, 256):X2} {rng.Next(0, 256):X2} {rng.Next(0, 256):X2} {rng.Next(0, 256):X2}";
            for (int i = bars; i < s.lines.Count - 1; i++) s.lines[i].style.color = Dim;
            s.cursor = !s.cursor;
            s.lines[^1].text = "> " + (s.cursor ? "_" : " ");
            s.lines[^1].style.color = Hi;
        }

        static void DrawGraph(MeshGenerationContext ctx, Screen s)
        {
            var r = s.graph.contentRect;
            if (r.width < 4f || r.height < 4f) return;
            var p = ctx.painter2D;
            p.lineWidth = 1f;
            p.strokeColor = new Color(Dim.r, Dim.g, Dim.b, 0.55f);
            for (int i = 1; i < 4; i++)
            {
                float y = r.height * i / 4f;
                p.BeginPath(); p.MoveTo(new Vector2(0f, y)); p.LineTo(new Vector2(r.width, y)); p.Stroke();
            }
            for (int i = 0; i <= 6; i++)
            {
                float x = r.width * i / 6f;
                p.BeginPath(); p.MoveTo(new Vector2(x, 0f)); p.LineTo(new Vector2(x, r.height)); p.Stroke();
            }
            p.lineWidth = 2f;
            p.strokeColor = Ink;
            p.BeginPath();
            int n = s.samples.Length;
            for (int i = 0; i < n; i++)
            {
                var pt = new Vector2(r.width * i / (n - 1f), r.height * (1f - s.samples[i]));
                if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
            }
            p.Stroke();
            // Ponto vivo no fim da linha.
            p.fillColor = Hi;
            p.BeginPath();
            p.Arc(new Vector2(r.width, r.height * (1f - s.samples[n - 1])), 3f, 0f, 360f);
            p.Fill();
        }
    }
}
