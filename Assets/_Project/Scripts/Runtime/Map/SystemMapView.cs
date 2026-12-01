using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Mapa de Tau Ceti (M), aprovado em mockup em 2026-11-22.
    //  Visao do sistema: estrela no centro, setores como regioes organicas, orbitas, portais entre vizinhos,
    //  Cinturao Externo na borda, rota pelos portais e o marcador do jogador.
    //  Zoom no setor (clique ou scroll numa regiao): planeta, luas, estacoes com traco de altura ate o plano do
    //  planeta, campos e portais (com o setor de destino). Scroll aproxima; arrastar move; scroll para tras volta.
    //  So icones: o nome aparece com o mouse em cima (alvo marcado, setor atual e destino da rota sempre).
    //  Esquerda: busca com "Traçar rota" e "Ver no mapa". Direita: contratos ativos com rota. Topo: hora, creditos,
    //  nave e localizacao.
    [RequireComponent(typeof(UIDocument))]
    public class SystemMapView : MonoBehaviour
    {
        const float MaxZoom = 6f, ZoomStep = 1.3f, ZoomSmoothing = 12f, Tilt = 0.62f;

        public GalaxyDef Galaxy;
        public PlayerContext Player;

        VisualElement root, canvas, nodeLayer, info, results, contractList, infoButtons;
        Label title, hint, infoName, infoDesc, infoFaction, infoCorp, infoTrade, topClock, topCredits, topShip, topWhere;
        TextField search;
        Image infoLogo;
        Button routeButton, viewButton;
        SectorDef zoom;
        (SectorDef sector, string id) selected;
        int hoveredSector = -1;
        Entry hovered;
        List<List<Vector2>> regions;
        List<Vector2> sites;
        readonly List<Vector2> beltDots = new();

        // Zoom/deslocamento do mapa (atual e alvo, para suavizar).
        float scale = 1f, targetScale = 1f;
        Vector2 offset, targetOffset;
        bool dragging, dragMoved, flightPaused;
        Vector2 dragStart, dragOffsetStart;

        class Entry
        {
            public VisualElement node, diamond;
            public Label label;
            public Vector2 unit;
            public float size, height;
            public bool always;
            public int priority;      // quem ganha quando dois nomes se sobrepoem
            public Vector2 labelAt;
            public MapNodeKind kind;
            public SectorDef sector;
            public string id;
        }

        readonly List<Entry> entries = new();

        public bool IsOpen { get; private set; }

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            UiTheme.Apply(root);
            UiSounds.Attach(root);

            var frame = Box(root, "map tcm");
            var closeX = UiTheme.CloseX(frame, Close);
            frame.schedule.Execute(() => closeX.BringToFront()); // depois de montado, por cima de tudo

            // Topo: titulo e informacoes de "topo de pagina".
            var top = Box(frame, "tcm-top");
            var titleRow = Box(top, "tcm-title-row");
            var mapIcon = Box(titleRow, "ui-icon ui-icon-c2 tcm-title-icon");
            mapIcon.style.backgroundImage = UiIcon.Texture("map");
            var titleBox = Box(titleRow, "tcm-title-box");
            title = Lbl(titleBox, "tcm-title");
            hint = Lbl(titleBox, "tcm-hint");
            var stats = Box(top, "tcm-stats");
            topWhere = Stat(stats, "map.top_location");
            topShip = Stat(stats, "map.top_ship");
            topCredits = Stat(stats, "map.top_credits");
            topClock = Stat(stats, "map.top_time");

            canvas = Box(frame, "tcm-canvas");
            canvas.pickingMode = PickingMode.Position;
            canvas.focusable = true;
            canvas.generateVisualContent += Draw;
            canvas.RegisterCallback<WheelEvent>(OnWheel);
            canvas.RegisterCallback<PointerDownEvent>(OnPointerDown);
            canvas.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            canvas.RegisterCallback<PointerUpEvent>(OnPointerUp);
            canvas.RegisterCallback<PointerLeaveEvent>(_ => { hoveredSector = -1; });
            canvas.RegisterCallback<GeometryChangedEvent>(_ => Rebuild());
            nodeLayer = Box(canvas, "map-nodes");
            nodeLayer.pickingMode = PickingMode.Ignore;

            // Esquerda: busca e detalhes do ponto escolhido.
            var left = Box(frame, "tcm-side tcm-left");
            Lbl(left, "tcm-side-title").text = Loc.T("map.search_title");
            search = new TextField();
            search.AddToClassList("tcm-search");
            search.RegisterValueChangedCallback(_ => RebuildResults());
            search.RegisterCallback<FocusInEvent>(_ => PauseFlight(true));
            search.RegisterCallback<FocusOutEvent>(_ => PauseFlight(false));
            left.Add(search);
            // O tema padrao pinta a caixa de branco: cores direto no elemento de texto.
            foreach (var part in search.Query<VisualElement>().ToList())
            {
                if (part == search) continue;
                part.style.backgroundColor = UiTheme.T(new Color(0.07f, 0.1f, 0.13f));
                part.style.backgroundImage = StyleKeyword.None;
                part.style.color = UiTheme.T(new Color(0.89f, 0.93f, 0.96f));
            }
            results = Box(left, "tcm-results");
            info = Box(left, "tcm-info");
            infoLogo = CorpLogo.Create(44, "tcm-info-logo");
            info.Add(infoLogo);
            infoName = Lbl(info, "tcm-info-name");
            infoDesc = Lbl(info, "map-desc");
            infoFaction = Lbl(info, "tcm-info-line");
            infoCorp = Lbl(info, "tcm-info-line");
            infoTrade = Lbl(info, "map-desc");
            infoButtons = Box(info, "tcm-info-buttons");
            routeButton = Btn(infoButtons, SetRoute);
            viewButton = Btn(infoButtons, () => { if (selected.sector) Focus(selected.sector, selected.id); });
            viewButton.text = Loc.T("map.view");

            // Direita: contratos ativos.
            var right = Box(frame, "tcm-side tcm-right");
            Lbl(right, "tcm-side-title").text = Loc.T("map.contracts_title");
            contractList = Box(right, "tcm-contracts");

            Close();
            Loc.LanguageChanged += Rebuild;
        }

        void OnDisable() => Loc.LanguageChanged -= Rebuild;

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            if (!IsOpen) Sfx.Ui("ui_open");
            IsOpen = true;
            root.style.display = DisplayStyle.Flex;
            zoom = null;
            selected = default;
            hovered = null;
            ResetZoom();
            BuildRegions();
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            search.SetValueWithoutNotify("");
            Rebuild();
            RebuildResults();
            RebuildContracts();
        }

        public void Close()
        {
            if (IsOpen) Sfx.Ui("ui_close");
            IsOpen = false;
            dragging = false;
            PauseFlight(false);
            root.style.display = DisplayStyle.None;
            bool docked = Player?.Docking && Player.Docking.Current == DockingAutopilot.Phase.Docked;
            if (!docked && Player != null)
            {
                UnityEngine.Cursor.lockState = CursorLockMode.Locked;
                UnityEngine.Cursor.visible = false;
            }
        }

        // Digitando na busca: as teclas de voo (W, M...) nao podem pilotar nem fechar o mapa.
        void PauseFlight(bool typing)
        {
            var controls = Player?.Input ? Player.Input.Controls : null;
            if (controls == null) return;
            if (typing && controls.Flight.enabled) { controls.Flight.Disable(); flightPaused = true; }
            else if (!typing && flightPaused) { controls.Flight.Enable(); flightPaused = false; }
        }

        void ResetZoom()
        {
            scale = targetScale = 1f;
            offset = targetOffset = Vector2.zero;
        }

        float infoTimer;

        void Update()
        {
            if (!IsOpen) return;
            float k = 1f - Mathf.Exp(-ZoomSmoothing * Time.unscaledDeltaTime);
            scale = Mathf.Lerp(scale, targetScale, k);
            offset = Vector2.Lerp(offset, targetOffset, k);
            Layout();
            canvas.MarkDirtyRepaint(); // orbitas acompanham o zoom; a nave se move
            infoTimer -= Time.unscaledDeltaTime;
            if (infoTimer <= 0f)
            {
                infoTimer = 0.5f;
                UpdateTop();
            }
        }

        void UpdateTop()
        {
            topClock.text = DateTime.Now.ToString("HH:mm");
            topCredits.text = Player != null ? Loc.T("hud.credits_short", Player.Wallet.Credits.ToString("N0")) : "—";
            var bp = Player?.Visual ? Player.Visual.Blueprint : null;
            string model = bp != null && bp.body ? Loc.T("model." + bp.body.id.Replace("_body", "")) : "";
            topShip.text = Player != null ? $"{Player.ShipName}  {model}" : "—";
            topWhere.text = Loc.T("cp.header", Loc.T("system.name"), CurrentSector ? Loc.T("body." + CurrentSector.id) : "—");
        }

        // ---------- Geometria ----------

        Vector2 Center => canvas.contentRect.center;
        float Radius => Mathf.Min(canvas.contentRect.width, canvas.contentRect.height) * 0.47f;
        SectorDef CurrentSector => Player?.Sectors ? Player.Sectors.Current : null;

        // Sistema: circulo unitario (y para cima) -> tela, com zoom e deslocamento.
        Vector2 SystemPoint(Vector2 unit) => Center + offset + new Vector2(unit.x, -unit.y) * Radius * scale;
        Vector2 ScreenToSystem(Vector2 screen) { var v = (screen - Center - offset) / (Radius * scale); return new Vector2(v.x, -v.y); }

        // Setor: plano do planeta inclinado (elipses) e altura para cima.
        Vector2 SectorPlane(Vector2 unit) => Center + offset + new Vector2(unit.x, -unit.y * Tilt) * Radius * scale;
        Vector2 SectorPoint(Entry e) => SectorPlane(e.unit) + new Vector2(0, -e.height * e.unit.magnitude * Radius * scale * 0.9f);

        void BuildRegions()
        {
            if (Galaxy == null) return;
            sites = Galaxy.sectors.Select(s => s.MapPosition).ToList();
            regions = MapRegions.Build(sites);
            if (beltDots.Count == 0)
            {
                var rng = new System.Random(77);
                for (int i = 0; i < 520; i++)
                {
                    double a = rng.NextDouble() * Math.PI * 2;
                    double r = 0.955 + 0.035 * (rng.NextDouble() + rng.NextDouble() - 1);
                    beltDots.Add(new Vector2((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r)));
                }
            }
        }

        // ---------- Montagem ----------

        void Rebuild()
        {
            if (!IsOpen || canvas == null || Galaxy == null) return;
            if (regions == null) BuildRegions();
            nodeLayer.Clear();
            entries.Clear();
            hovered = null;
            var route = Player?.Route;
            if (zoom == null)
            {
                title.text = Loc.T("map.title_system", Loc.T("system.name"));
                hint.text = Loc.T("map.hint_overview");
                foreach (var s in Galaxy.sectors)
                {
                    var main = s.bodies.Count > 0 ? s.bodies[0] : null;
                    bool belt = main != null && main.radius < 5e5;
                    var sector = s;
                    var e = AddNode(belt ? 16f : 24f, belt ? IconKind.Field : IconKind.Planet, main != null && !belt ? UiTheme.T(main.color) : Color.clear,
                        Loc.T("body." + s.id), () => EnterSector(sector));
                    e.unit = s.MapPosition;
                    e.sector = s;
                    e.id = s.id;
                    // Nome do setor sempre visivel (2026-11-24).
                    e.always = true;
                    e.priority = s == CurrentSector || route != null && route.HasRoute && route.DestinationSectorId == s.id ? 3 : 2;
                    if (s == CurrentSector) e.node.AddToClassList("map-node-here");
                    if (route != null && route.HasRoute && route.DestinationSectorId == s.id) e.diamond = AddDiamond();
                }
            }
            else
            {
                title.text = Loc.T("map.title_sector", Loc.T("system.name"), Loc.T("body." + zoom.id));
                hint.text = Loc.T("map.hint_sector");
                foreach (var n in SystemMapLayout.BuildSector(zoom))
                {
                    float size = n.kind switch
                    {
                        MapNodeKind.MainBody => 40f,
                        MapNodeKind.Moon => 18f,
                        _ => 20f,
                    };
                    var kind = HudIcons.For(n.kind);
                    var body = n.kind is MapNodeKind.MainBody or MapNodeKind.Moon ? zoom.bodies.FirstOrDefault(b => b.id == n.id) : null;
                    bool belt = n.kind == MapNodeKind.MainBody && body != null && body.radius < 5e5;
                    var color = body != null && !belt ? UiTheme.T(body.color) : Color.clear;
                    var sector = zoom;
                    var id = n.id;
                    string label = Loc.T("target." + n.id);
                    if (n.kind == MapNodeKind.Gate)
                    {
                        var gate = zoom.Gate(n.id);
                        if (gate != null && gate.target) label = Loc.T("map.gate_to", Loc.T("body." + gate.target.id));
                    }
                    var e = AddNode(size, belt ? IconKind.Asteroid : kind, color, label, () => Select(sector, id));
                    e.unit = n.position;
                    e.height = n.kind is MapNodeKind.MainBody or MapNodeKind.Moon ? 0f : n.height;
                    e.kind = n.kind;
                    e.sector = sector;
                    e.id = id;
                    // Planeta, luas e portais com nome fixo; estacoes e campos so com o mouse em cima (ou escolhidos).
                    bool chosen = selected.id == n.id || route != null && route.DestinationSectorId == zoom.id && route.DestinationId == n.id;
                    e.always = n.kind is MapNodeKind.MainBody or MapNodeKind.Moon or MapNodeKind.Gate || chosen;
                    e.priority = chosen ? 4 : n.kind == MapNodeKind.MainBody ? 3 : n.kind == MapNodeKind.Gate ? 2 : 1;
                    if (n.kind == MapNodeKind.Gate) e.label.AddToClassList("tcm-gate-label");
                    if (selected.id == n.id) e.node.AddToClassList("map-node-selected");
                    if (route != null && route.DestinationSectorId == zoom.id && route.DestinationId == n.id) e.diamond = AddDiamond();
                }
            }
            Layout();
            ShowInfo();
            canvas.MarkDirtyRepaint();
        }

        void EnterSector(SectorDef s)
        {
            zoom = s;
            selected = default;
            // Entra com um zoom suave a partir da posicao do setor no mapa do sistema.
            scale = 0.35f;
            targetScale = 1f;
            offset = (SystemPoint(s.MapPosition) - Center) * 0.6f;
            targetOffset = Vector2.zero;
            Sfx.Ui("ui_click", 0.6f);
            Rebuild();
        }

        void Select(SectorDef sector, string id)
        {
            selected = (sector, id);
            Rebuild();
        }

        // Abre direto num setor (e opcionalmente num ponto dele).
        public void ShowSector(SectorDef sector, string selectId = null)
        {
            if (!IsOpen) Open();
            if (selectId != null) Focus(sector, selectId);
            else EnterSector(sector);
        }

        // "Ver no mapa": entra no setor, seleciona e centraliza com um pouco de zoom.
        void Focus(SectorDef sector, string id)
        {
            if (zoom != sector) EnterSector(sector);
            selected = (sector, id);
            Rebuild();
            var e = entries.Find(x => x.id == id);
            if (e == null) return;
            targetScale = 2f;
            var p = SectorPlane(e.unit) - Center - offset; // em escala atual
            targetOffset = -p / scale * targetScale;
        }

        Entry AddNode(float size, IconKind kind, Color color, string label, Action onClick)
        {
            var e = new Entry { size = size };
            e.node = HudIcons.Create();
            e.node.pickingMode = PickingMode.Position;
            e.node.AddToClassList("map-node");
            HudIcons.Apply(e.node, kind);
            e.node.style.width = size;
            e.node.style.height = size;
            if (color.a > 0) e.node.style.backgroundColor = color;
            e.node.RegisterCallback<ClickEvent>(ev => { if (!dragMoved) onClick(); ev.StopPropagation(); });
            e.node.RegisterCallback<PointerEnterEvent>(_ => hovered = e);
            e.node.RegisterCallback<PointerLeaveEvent>(_ => { if (hovered == e) hovered = null; });
            nodeLayer.Add(e.node);
            e.label = new Label(label) { pickingMode = PickingMode.Ignore };
            e.label.AddToClassList("map-label");
            nodeLayer.Add(e.label);
            entries.Add(e);
            return e;
        }

        VisualElement AddDiamond()
        {
            var d = new VisualElement { pickingMode = PickingMode.Ignore };
            d.AddToClassList("map-route");
            nodeLayer.Add(d);
            return d;
        }

        // Reposiciona os icones a cada quadro (zoom suave) e mostra os nomes de quem esta sob o mouse.
        void Layout()
        {
            foreach (var e in entries)
            {
                var p = zoom == null ? SystemPoint(e.unit) : SectorPoint(e);
                e.node.style.left = p.x - e.size / 2f;
                e.node.style.top = p.y - e.size / 2f;
                e.label.style.left = p.x;
                e.label.style.top = p.y + e.size / 2f + 2;
                e.labelAt = new Vector2(p.x, p.y + e.size / 2f + 2);
                if (e.diamond != null)
                {
                    e.diamond.style.left = p.x + e.size / 2f - 4;
                    e.diamond.style.top = p.y - e.size / 2f - 12;
                }
            }
            PlaceLabels();
        }

        // Mostra os nomes sem sobreposicao: o que esta sob o mouse primeiro, depois escolhido/rota, planeta,
        // portais e luas. Um nome que cairia em cima de outro ja mostrado fica escondido.
        readonly List<Rect> placed = new();
        readonly List<Entry> order = new();

        void PlaceLabels()
        {
            placed.Clear();
            order.Clear();
            order.AddRange(entries);
            int Rank(Entry e)
            {
                bool sectorHover = zoom == null && hoveredSector >= 0 && Galaxy.sectors[hoveredSector] == e.sector;
                return hovered == e || sectorHover ? 10 : e.priority;
            }
            order.Sort((a, b) => Rank(b).CompareTo(Rank(a)));
            foreach (var e in order)
            {
                bool want = e.always || Rank(e) >= 10;
                if (!want) { e.label.style.display = DisplayStyle.None; continue; }
                float w = e.label.resolvedStyle.width;
                if (float.IsNaN(w) || w < 4f) w = e.label.text.Length * 8f + 12f;
                var r = new Rect(e.labelAt.x - w / 2f - 2f, e.labelAt.y - 1f, w + 4f, 20f);
                bool clash = false;
                foreach (var o in placed) if (o.Overlaps(r)) { clash = true; break; }
                e.label.style.display = clash ? DisplayStyle.None : DisplayStyle.Flex;
                if (!clash) placed.Add(r);
            }
        }

        // ---------- Desenho ----------

        static Color RouteColor => UiTheme.T(new Color(0.72f, 0.45f, 1f));

        void Draw(MeshGenerationContext ctx)
        {
            if (!IsOpen || Galaxy == null || Radius <= 0) return;
            var p = ctx.painter2D;
            if (zoom == null) DrawSystem(p);
            else DrawSector(p);
        }

        void DrawSystem(Painter2D p)
        {
            float R = Radius * scale;
            var c = SystemPoint(Vector2.zero);

            // Cinturao Externo: pontos na borda.
            p.fillColor = UiTheme.T(new Color(0.55f, 0.5f, 0.45f, 0.55f));
            foreach (var d in beltDots)
            {
                p.BeginPath();
                p.Arc(SystemPoint(d), 1.2f, 0, 360);
                p.Fill();
            }

            // Regioes dos setores.
            for (int i = 0; i < Galaxy.sectors.Count && regions != null && i < regions.Count; i++)
            {
                var s = Galaxy.sectors[i];
                var col = UiTheme.T(s.bodies.Count > 0 ? s.bodies[0].color : Color.gray);
                if (s.id == "cinturao") col = UiTheme.T(new Color(0.75f, 0.62f, 0.45f));
                bool here = s == CurrentSector;
                bool hover = i == hoveredSector;
                p.BeginPath();
                var poly = regions[i];
                p.MoveTo(SystemPoint(poly[0]));
                for (int k = 1; k < poly.Count; k++) p.LineTo(SystemPoint(poly[k]));
                p.ClosePath();
                p.fillColor = new Color(col.r, col.g, col.b, (hover ? 0.16f : here ? 0.11f : 0.06f) * (UiTheme.Crt ? 0.55f : 1f)); // col ja vem no fosforo
                p.Fill();
                p.strokeColor = UiTheme.T(new Color(col.r, col.g, col.b, hover || here ? 0.85f : 0.45f));
                p.lineWidth = hover || here ? 2f : 1.2f;
                p.Stroke();
            }

            // Orbitas dos planetas.
            p.strokeColor = UiTheme.T(new Color(0.6f, 0.72f, 0.82f, 0.16f));
            p.lineWidth = 1f;
            foreach (var s in Galaxy.sectors) Circle(p, c, s.mapOrbit * R, false);

            // Portais: ligacoes tracejadas entre setores vizinhos.
            p.strokeColor = UiTheme.T(new Color(0.62f, 0.7f, 1f, 0.5f));
            p.lineWidth = 1.5f;
            var drawn = new HashSet<(SectorDef, SectorDef)>();
            foreach (var s in Galaxy.sectors)
                foreach (var g in s.gates)
                {
                    if (!g.target || drawn.Contains((g.target, s))) continue;
                    drawn.Add((s, g.target));
                    Dashed(p, SystemPoint(s.MapPosition), SystemPoint(g.target.MapPosition));
                }

            // Rota: pelos setores do caminho.
            var path = RouteSectors();
            if (path.Count > 1)
            {
                p.strokeColor = RouteColor;
                p.lineWidth = 3.5f;
                p.BeginPath();
                p.MoveTo(SystemPoint(path[0].MapPosition));
                for (int i = 1; i < path.Count; i++) p.LineTo(SystemPoint(path[i].MapPosition));
                p.Stroke();
            }

            // Luas em volta de cada planeta (so decoracao, na ordem das orbitas).
            foreach (var s in Galaxy.sectors)
            {
                var center = SystemPoint(s.MapPosition);
                var moons = s.bodies.Where(b => !string.IsNullOrEmpty(b.parentId)).ToList();
                for (int m = 0; m < moons.Count; m++)
                {
                    float orbit = 20f + 7f * m;
                    p.strokeColor = UiTheme.T(new Color(0.7f, 0.75f, 0.8f, 0.18f));
                    p.lineWidth = 1f;
                    Circle(p, center, orbit, false);
                    float a = moons[m].orbitAngleDeg * Mathf.Deg2Rad;
                    p.fillColor = UiTheme.T(moons[m].color);
                    p.BeginPath();
                    p.Arc(center + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * orbit, 3f, 0, 360);
                    p.Fill();
                }
            }

            // Estrela.
            p.fillColor = UiTheme.T(new Color(1f, 0.75f, 0.3f, 0.12f));
            Circle(p, c, R * 0.075f, true);
            p.fillColor = UiTheme.T(new Color(1f, 0.82f, 0.4f, 0.3f));
            Circle(p, c, R * 0.05f, true);
            p.fillColor = UiTheme.T(new Color(1f, 0.92f, 0.65f));
            Circle(p, c, R * 0.032f, true);

            // Jogador: triangulo perto do planeta do setor atual, na direcao em que ele esta dentro do setor.
            var current = CurrentSector;
            if (current && Player?.Ship && FloatingOrigin.Instance)
            {
                var world = FloatingOrigin.Instance.ToWorld(Player.Ship.transform.position);
                var local = SystemMapLayout.Project(current, world);
                var sp = SystemPoint(current.MapPosition) + new Vector2(local.x, -local.y) * 34f;
                PlayerMarker(p, sp, Player.Ship.transform.forward);
            }
        }

        List<SectorDef> RouteSectors()
        {
            var list = new List<SectorDef>();
            var route = Player?.Route;
            var from = CurrentSector;
            if (route == null || !route.HasRoute || !from) return list;
            var to = Galaxy.sectors.Find(s => s.id == route.DestinationSectorId);
            if (!to) return list;
            list.Add(from);
            var s = from;
            for (int i = 0; i < 12 && s != to; i++)
            {
                var g = Galaxy.NextGate(s, to);
                if (g == null || !g.target) break;
                s = g.target;
                list.Add(s);
            }
            return list;
        }

        void DrawSector(Painter2D p)
        {
            var center = SectorPlane(Vector2.zero);
            float R = Radius * scale;

            // Orbitas (elipses no plano do planeta).
            p.strokeColor = UiTheme.T(new Color(0.6f, 0.75f, 0.85f, 0.22f));
            p.lineWidth = 1f;
            foreach (var e in entries)
            {
                float r = e.unit.magnitude * R;
                if (r > 1f) Ellipse(p, center, r, r * Tilt);
            }
            p.strokeColor = UiTheme.T(new Color(1f, 0.6f, 0.17f, 0.25f));
            Ellipse(p, center, R, R * Tilt);

            // Tracos de altura: do icone ate o plano, com a marca de acima/abaixo.
            foreach (var e in entries)
            {
                if (Mathf.Abs(e.height) < 0.01f) continue;
                var top = SectorPoint(e);
                var basePt = SectorPlane(e.unit);
                p.strokeColor = UiTheme.T(new Color(0.65f, 0.8f, 0.9f, 0.6f));
                p.lineWidth = 1.5f;
                p.BeginPath(); p.MoveTo(basePt); p.LineTo(top); p.Stroke();
                p.fillColor = UiTheme.T(new Color(0.65f, 0.8f, 0.9f, 0.8f));
                p.BeginPath(); p.Arc(basePt, 2.5f, 0, 360); p.Fill();
                // Triangulo: para cima = acima do plano; para baixo = abaixo.
                float s = 5f, dir = e.height > 0 ? -1f : 1f;
                var t = basePt + new Vector2(9f, 0);
                p.fillColor = e.height > 0 ? UiTheme.T(new Color(0.45f, 0.9f, 0.6f, 0.9f)) : UiTheme.T(new Color(1f, 0.55f, 0.4f, 0.9f));
                p.BeginPath();
                p.MoveTo(t + new Vector2(0, dir * s)); p.LineTo(t + new Vector2(s, -dir * s)); p.LineTo(t + new Vector2(-s, -dir * s));
                p.ClosePath();
                p.Fill();
            }

            var route = Player?.Route;
            var ship = Player?.Ship;
            var origin = FloatingOrigin.Instance;
            Vector2? shipPoint = null;
            if (zoom == CurrentSector && ship && origin)
            {
                var world = origin.ToWorld(ship.transform.position);
                var unit = SystemMapLayout.Project(zoom, world);
                var main = zoom.BodyPositions()[zoom.bodies[0].id];
                var d = world.value - main;
                double len = Unity.Mathematics.math.length(d);
                float h = len > 1 ? (float)(d.y / len) : 0f;
                var plane = SectorPlane(unit);
                var pt = plane + new Vector2(0, -h * unit.magnitude * R * 0.9f);
                if (Mathf.Abs(h) > 0.01f)
                {
                    p.strokeColor = UiTheme.T(new Color(0.4f, 1f, 0.55f, 0.6f));
                    p.lineWidth = 1.5f;
                    p.BeginPath(); p.MoveTo(plane); p.LineTo(pt); p.Stroke();
                }
                shipPoint = pt;
            }

            // Rota: da nave ate o proximo ponto (ou, no setor de destino visto de fora, do portal de chegada).
            if (route != null && route.HasRoute)
            {
                Entry to = null;
                if (zoom == CurrentSector) to = entries.Find(e => e.id == route.Waypoint?.DisplayId);
                else if (route.DestinationSectorId == zoom.id) to = entries.Find(e => e.id == route.DestinationId);
                Vector2? from = shipPoint;
                if (from == null && to != null && route.DestinationSectorId == zoom.id)
                {
                    var path = RouteSectors();
                    var prev = path.Count > 1 ? path[path.Count - 2] : null;
                    var entryGate = prev ? zoom.gates.Find(g => g.target == prev) : null;
                    var ge = entryGate != null ? entries.Find(e => e.id == entryGate.id) : null;
                    if (ge != null) from = SectorPoint(ge);
                }
                if (from.HasValue && to != null)
                {
                    p.strokeColor = RouteColor;
                    p.lineWidth = 3f;
                    p.BeginPath(); p.MoveTo(from.Value); p.LineTo(SectorPoint(to)); p.Stroke();
                }
            }

            if (shipPoint.HasValue) PlayerMarker(p, shipPoint.Value, ship.transform.forward);
        }

        // Triangulo verde com o nariz na direcao da nave (vista de cima, y do mapa para cima).
        static void PlayerMarker(Painter2D p, Vector2 at, Vector3 forward)
        {
            var f = new Vector2(forward.x, -forward.z);
            if (f.sqrMagnitude < 1e-4f) f = Vector2.down;
            f.Normalize();
            var n = new Vector2(-f.y, f.x);
            p.fillColor = UiTheme.T(new Color(0.12f, 0.2f, 0.12f, 0.8f));
            Circle(p, at, 13f, true);
            p.fillColor = UiTheme.T(new Color(0.35f, 1f, 0.5f));
            p.BeginPath();
            p.MoveTo(at + f * 11f); p.LineTo(at - f * 7f + n * 7f); p.LineTo(at - f * 3f); p.LineTo(at - f * 7f - n * 7f);
            p.ClosePath();
            p.Fill();
        }

        static void Circle(Painter2D p, Vector2 c, float r, bool fill)
        {
            p.BeginPath();
            p.Arc(c, r, 0, 360);
            if (fill) p.Fill(); else p.Stroke();
        }

        static void Ellipse(Painter2D p, Vector2 c, float rx, float ry)
        {
            p.BeginPath();
            const int n = 96;
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var q = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                if (i == 0) p.MoveTo(q); else p.LineTo(q);
            }
            p.Stroke();
        }

        static void Dashed(Painter2D p, Vector2 a, Vector2 b)
        {
            const float dash = 9f, gap = 6f;
            float len = Vector2.Distance(a, b);
            var dir = (b - a) / Mathf.Max(len, 1e-3f);
            for (float t = 0; t < len; t += dash + gap)
            {
                p.BeginPath();
                p.MoveTo(a + dir * t);
                p.LineTo(a + dir * Mathf.Min(t + dash, len));
                p.Stroke();
            }
        }

        // ---------- Interacao ----------

        void OnWheel(WheelEvent e)
        {
            var mouse = (Vector2)e.localMousePosition;
            if (zoom == null)
            {
                if (e.delta.y > 0) return;
                int i = MapRegions.SectorAt(sites, ScreenToSystem(mouse));
                if (i >= 0) EnterSector(Galaxy.sectors[i]);
                e.StopPropagation();
                return;
            }

            if (e.delta.y > 0 && targetScale <= 1.001f)
            {
                zoom = null; // ja no 1x: volta a visao do sistema
                selected = default;
                ResetZoom();
                Rebuild();
                e.StopPropagation();
                return;
            }
            // Zoom em volta do mouse: o ponto sob o cursor fica parado.
            float newScale = Mathf.Clamp(e.delta.y < 0 ? targetScale * ZoomStep : targetScale / ZoomStep, 1f, MaxZoom);
            var anchor = mouse - Center - targetOffset;
            targetOffset = mouse - Center - anchor * (newScale / targetScale);
            targetScale = newScale;
            if (targetScale <= 1.001f) targetOffset = Vector2.zero;
            e.StopPropagation();
        }

        void OnPointerDown(PointerDownEvent e)
        {
            canvas.Focus(); // tira o foco da busca
            dragging = zoom != null;
            dragMoved = false;
            dragStart = e.localPosition;
            dragOffsetStart = targetOffset;
        }

        void OnPointerMove(PointerMoveEvent e)
        {
            if (zoom == null)
            {
                int i = sites != null ? MapRegions.SectorAt(sites, ScreenToSystem(e.localPosition)) : -1;
                hoveredSector = i;
            }
            if (!dragging) return;
            var delta = (Vector2)e.localPosition - dragStart;
            if (delta.sqrMagnitude > 16f) dragMoved = true;
            if (!dragMoved) return;
            targetOffset = dragOffsetStart + delta;
            offset = targetOffset; // arrastar responde na hora
        }

        // Clique numa regiao do sistema (fora dos icones) entra no setor.
        void OnPointerUp(PointerUpEvent e)
        {
            bool click = !dragMoved;
            dragging = false;
            if (!click || zoom != null || sites == null) return;
            int i = MapRegions.SectorAt(sites, ScreenToSystem(e.localPosition));
            if (i >= 0) EnterSector(Galaxy.sectors[i]);
        }

        // ---------- Painel esquerdo: busca e detalhes ----------

        static readonly CompareInfo Compare = CultureInfo.InvariantCulture.CompareInfo;

        void RebuildResults()
        {
            if (results == null || Galaxy == null) return;
            results.Clear();
            string q = search.value?.Trim() ?? "";
            if (q.Length == 0)
            {
                Lbl(results, "tcm-muted").text = Loc.T("map.search_hint");
                return;
            }
            int shown = 0;
            foreach (var s in Galaxy.sectors)
            {
                foreach (var (id, kind) in Searchable(s))
                {
                    string name = Loc.T("target." + id);
                    if (Compare.IndexOf(name, q, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) < 0) continue;
                    var row = Box(results, "tcm-result");
                    var text = Box(row, "tcm-result-text");
                    Lbl(text, "tcm-result-name").text = name;
                    Lbl(text, "tcm-result-sector").text = $"{Loc.T("map.kind_" + kind)} · {Loc.T("body." + s.id)}";
                    var sector = s;
                    var target = id;
                    var b = Btn(row, () => { Player?.Route?.SetDestination(sector.id, target); Rebuild(); RebuildContracts(); });
                    b.text = Loc.T("map.route_short");
                    b.AddToClassList("tcm-small-btn");
                    var v = Btn(row, () => Focus(sector, target));
                    v.text = Loc.T("map.view_short");
                    v.AddToClassList("tcm-small-btn");
                    if (++shown >= 7) return;
                }
            }
            if (shown == 0) Lbl(results, "tcm-muted").text = Loc.T("map.search_none");
        }

        static IEnumerable<(string id, string kind)> Searchable(SectorDef s)
        {
            for (int i = 0; i < s.bodies.Count; i++) yield return (s.bodies[i].id, i == 0 ? "planet" : "moon");
            foreach (var st in s.stations) if (st.def) yield return (st.def.id, "station");
            foreach (var f in s.fields) if (f.def) yield return (f.def.id, "field");
        }

        void ShowInfo()
        {
            info.style.display = selected.sector ? DisplayStyle.Flex : DisplayStyle.None;
            if (!selected.sector) return;
            var id = selected.id;
            var gate = selected.sector.Gate(id);
            infoName.text = gate != null && gate.target ? Loc.T("map.gate_to", Loc.T("body." + gate.target.id)) : Loc.T("target." + id);
            infoDesc.text = Loc.T("desc." + id);
            infoFaction.text = Loc.T("map.faction", Loc.T("corp.federation"));

            var station = selected.sector.stations.FirstOrDefault(s => s.def && s.def.id == id);
            var field = selected.sector.fields.FirstOrDefault(f => f.def && f.def.id == id)?.def;
            CorpLogo.Show(infoLogo, station?.def ? station.def.CorpId : null, true);
            infoCorp.text = Loc.T("map.corporation", station?.def ? Loc.T("corp." + station.def.CorpId) : "—");
            if (station?.def)
            {
                var def = station.def;
                var sells = string.Join(", ", def.market.Where(m => m.sells && m.resource).Select(m => Loc.T("target." + m.resource.id)));
                var buys = string.Join(", ", def.market.Where(m => m.buys && m.resource).Select(m => Loc.T("target." + m.resource.id)));
                float elev = station.at.elevationDeg;
                string height = Mathf.Abs(elev) < 0.5f ? Loc.T("map.height_plane") : Loc.T(elev > 0 ? "map.height_above" : "map.height_below", Mathf.RoundToInt(Mathf.Abs(elev)));
                infoTrade.text = Loc.T("map.trade", sells, buys) + "\n" + height;
            }
            else if (field)
            {
                infoTrade.text = Loc.T("map.resources", string.Join(", ", field.composition.OrderByDescending(c => c.weight)
                    .Where(c => c.resource).Select(c => Loc.T("target." + c.resource.id))));
            }
            else infoTrade.text = "";

            var route = Player?.Route;
            bool isDest = route != null && route.DestinationSectorId == selected.sector.id && route.DestinationId == id;
            routeButton.text = Loc.T(isDest ? "map.route_clear" : "map.route_set");
            viewButton.style.display = zoom == selected.sector ? DisplayStyle.None : DisplayStyle.Flex;
        }

        void SetRoute()
        {
            var route = Player?.Route;
            if (route == null || !selected.sector) return;
            if (route.DestinationSectorId == selected.sector.id && route.DestinationId == selected.id) route.Clear();
            else route.SetDestination(selected.sector.id, selected.id);
            Rebuild();
            RebuildContracts();
        }

        // ---------- Painel direito: contratos ----------

        void RebuildContracts()
        {
            if (contractList == null) return;
            contractList.Clear();
            var service = Player?.Contracts;
            if (!service || service.Log.Active.Count == 0)
            {
                Lbl(contractList, "tcm-muted").text = Loc.T("panel.no_contracts");
                return;
            }
            var route = Player.Route;
            foreach (var c in service.Log.Active)
            {
                var card = Box(contractList, "tcm-contract");
                Lbl(card, "tcm-contract-type").text = Loc.T(c.type == ContractType.Delivery ? "contract.type_delivery" : "contract.type_requisition")
                    + "   " + ContractService.FormatTime(c.TimeLeft(service.Clock.Seconds));
                Lbl(card, "tcm-contract-text").text = c.type == ContractType.Requisition
                    ? $"{Loc.T("target." + c.resourceId)} {c.delivered}/{c.quantity} → {Loc.T("target." + c.destinationStationId)}"
                    : $"{Loc.T("target." + c.resourceId)} ×{c.quantity} → {Loc.T("target." + c.destinationStationId)}";
                var found = Galaxy.FindStation(c.destinationStationId);
                if (found == null || route == null) continue;
                var sector = found.Value.sector;
                string stationId = c.destinationStationId;
                Lbl(card, "tcm-contract-where").text = Loc.T("body." + sector.id);
                bool routed = route.DestinationId == stationId && route.DestinationSectorId == sector.id;
                var b = Btn(card, () => { route.SetDestination(sector.id, stationId); Rebuild(); RebuildContracts(); });
                b.text = Loc.T(routed ? "map.route_active" : "map.route_set");
                b.AddToClassList("tcm-contract-btn");
                b.SetEnabled(!routed);
            }
        }

        // ---------- Utilitarios ----------

        static VisualElement Box(VisualElement parent, string classes)
        {
            var e = new VisualElement();
            foreach (var c in classes.Split(' ')) e.AddToClassList(c);
            parent.Add(e);
            return e;
        }

        static Label Lbl(VisualElement parent, string classes)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            foreach (var c in classes.Split(' ')) l.AddToClassList(c);
            parent.Add(l);
            return l;
        }

        static Button Btn(VisualElement parent, Action onClick)
        {
            var b = new Button(onClick);
            b.AddToClassList("btn");
            parent.Add(b);
            return b;
        }

        static Label Stat(VisualElement parent, string captionKey)
        {
            var box = Box(parent, "tcm-stat");
            Lbl(box, "tcm-stat-caption").text = Loc.T(captionKey);
            return Lbl(box, "tcm-stat-value");
        }
    }
}
