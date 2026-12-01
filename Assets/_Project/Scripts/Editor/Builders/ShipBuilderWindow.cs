using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // PulseFactor > Ship Builder (refeito em 2026-11-27 so com o pacote POLYGON): monta naves com as pecas do
    // pacote e a cabine da Pioneer. Guias na cena: nariz (seta para -Z), plano do espelho (X = 0), plataforma de
    // pouso P ou M embaixo e a caixa da nave com as medidas. Salvar gera o olho do piloto, as telas, os encaixes de
    // arma, os propulsores e as luzes das asas, com o mesmo acabamento da Pioneer.
    public class ShipBuilderWindow : PartBuilderWindow
    {
        [MenuItem("PulseFactor/Ship Builder")]
        public static void Open() => GetWindow<ShipBuilderWindow>("Ship Builder").minSize = new Vector2(760, 520);

        protected override string RootName => ShipBuild.RootName;
        protected override string ScenePath => ShipBuild.ScenePath;
        protected override string[] Categories => ShipBuild.Categories;
        protected override List<PaletteItem> LoadPalette() => ShipBuild.Palette();
        // Nave: grade fina, giro de 15 graus, livre deitando na superficie e espelho ao por.
        protected override void ConfigureBuild(BuildMode b)
        {
            b.grid = 0.5f; b.rotStep = 15f; b.wallsFaceEdge = false; b.showMirror = true; b.alignToSurface = true;
        }

        string shipName;
        int dockSize; // 0 = P, 1 = M, 2 = G (so a guia)
        static readonly DockSize[] GuideSizes = { DockSize.P, DockSize.M, DockSize.G };
        int sourceIndex, designIndex;
        bool navLights = true;
        string report;

        static readonly string[] Kinds = { "Peça comum", "Arma (vira encaixe)", "Motor (vira propulsor)" };
        static readonly string[] KindIds = { "", "weapon", "engine" };

        protected override void OnEnable()
        {
            base.OnEnable();
            shipName = EditorPrefs.GetString("PulseFactor.ShipBuilder.Name", "NovaNave");
        }

        protected override void SidePanel(GameObject root)
        {
            EditorGUILayout.LabelField("Nave", EditorStyles.boldLabel);
            var n = EditorGUILayout.TextField("Nome", shipName);
            if (n != shipName) { shipName = n; EditorPrefs.SetString("PulseFactor.ShipBuilder.Name", n); }
            dockSize = GUILayout.Toolbar(dockSize, GuideSizes.Select(s => $"Guia {s} ({PrefabStationBuilder.PadFor(s):0} m)").ToArray());
            navLights = EditorGUILayout.ToggleLeft("Luzes piscando nas pontas das asas (vermelho/amarelo)", navLights);

            // Peca selecionada: espelho e tipo.
            var selected = Selection.gameObjects.Select(g => g.GetComponentInParent<BuilderPart>()).Where(p => p && p.transform.IsChildOf(root.transform)).Distinct().ToList();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Seleção ({selected.Count} peça(s))", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(selected.Count == 0))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Espelhar (lado oposto)"))
                        Selection.objects = selected.Where(p => !p.mirrorOf).Select(p => (Object)BuilderCore.Mirror(p, root)).Where(o => o).ToArray();
                    if (GUILayout.Button("Soltar do espelho"))
                        foreach (var p in selected.Where(p => p.mirrorOf)) { Undo.RecordObject(p, "Soltar espelho"); p.mirrorOf = null; }
                }
                if (selected.Count > 0)
                {
                    int k = System.Array.IndexOf(KindIds, selected[0].kind ?? "");
                    int nk = EditorGUILayout.Popup("Tipo", Mathf.Max(0, k), Kinds);
                    if (nk != k)
                        foreach (var p in selected) { Undo.RecordObject(p, "Tipo da peça"); p.kind = KindIds[nk]; }
                }
            }
            if (selected.Any(p => p.mirrorOf))
                EditorGUILayout.HelpBox("Espelhos seguem a peça original: mova a original (o espelho anda junto).", MessageType.None);

            // Cabine.
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Cabine", EditorStyles.boldLabel);
            bool pioneerCabin = BuilderCore.Parts(root).Cast<Transform>().Any(t => t.name.StartsWith(ShipBuild.CabinName));
            var panel = root.transform.Find(ShipBuild.PanelMarker);
            if (pioneerCabin)
                EditorGUILayout.HelpBox("Cabine Pioneer na montagem: olho, telas, luzes e terminais saem dela ao salvar.", MessageType.None);
            else if (!panel)
            {
                EditorGUILayout.HelpBox("Use a \"Cabine Pioneer\" (categoria Cabines) e o olho e as telas saem sozinhos. " +
                                        "Com outra cúpula, ponha os marcadores e arraste o olho (esfera) e as telas (retângulo).", MessageType.None);
                if (GUILayout.Button("Pôr marcadores de olho e telas")) ShipBuild.AddCabinMarkers(root);
            }
            else
            {
                var size = new Vector2(panel.localScale.x, panel.localScale.y);
                var ns = EditorGUILayout.Vector2Field("Telas: largura total, altura (m)", size);
                if (ns != size) { Undo.RecordObject(panel, "Tamanho das telas"); panel.localScale = new Vector3(Mathf.Max(0.1f, ns.x), Mathf.Max(0.05f, ns.y), 1f); }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Selecionar olho")) Selection.activeTransform = root.transform.Find(ShipBuild.EyeMarker);
                    if (GUILayout.Button("Selecionar telas")) Selection.activeTransform = panel;
                    if (GUILayout.Button("Tirar marcadores"))
                    {
                        Undo.DestroyObjectImmediate(panel.gameObject);
                        var eye = root.transform.Find(ShipBuild.EyeMarker);
                        if (eye) Undo.DestroyObjectImmediate(eye.gameObject);
                    }
                }
            }

            // Salvar / abrir / importar.
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Arquivo", EditorStyles.boldLabel);
            if (GUILayout.Button($"Salvar nave em {ShipBuild.OutFolder}/{BuilderCore.Safe(shipName)}.prefab", GUILayout.Height(28)))
                report = ShipBuild.Save(root, shipName, navLights).ToString();
            if (!string.IsNullOrEmpty(report)) EditorGUILayout.HelpBox(report, report.Contains("FALTANDO") || !report.StartsWith("Salva") ? MessageType.Warning : MessageType.Info);

            var sources = BuilderCore.Sources(ShipBuild.SourceFolder);
            using (new EditorGUILayout.HorizontalScope())
            {
                sourceIndex = EditorGUILayout.Popup("Abrir salva", Mathf.Min(sourceIndex, Mathf.Max(0, sources.Length - 1)), sources.Select(Path.GetFileNameWithoutExtension).ToArray());
                using (new EditorGUI.DisabledScope(sources.Length == 0))
                    if (GUILayout.Button("Abrir", GUILayout.Width(60)))
                    {
                        BuilderCore.OpenSource(sources[sourceIndex], ShipBuild.RootName);
                        shipName = Path.GetFileNameWithoutExtension(sources[sourceIndex]);
                    }
            }
            var designs = ShipBuild.Importable();
            using (new EditorGUILayout.HorizontalScope())
            {
                designIndex = EditorGUILayout.Popup("Importar do gerador", Mathf.Min(designIndex, Mathf.Max(0, designs.Length - 1)), designs.Select(d => d.name).ToArray());
                using (new EditorGUI.DisabledScope(designs.Length == 0))
                    if (GUILayout.Button("Importar", GUILayout.Width(60))
                        && EditorUtility.DisplayDialog("Importar", $"Trocar a montagem atual pela {designs[designIndex].name}?", "Trocar", "Cancelar"))
                    {
                        ShipBuild.Import(designs[designIndex], root);
                        shipName = designs[designIndex].name + "_Edit";
                    }
            }
            EditorGUILayout.HelpBox("Salvar grava a nave pronta para o jogo e uma fonte editável (Built/Source) para abrir de novo. " +
                                    "Para a nave aparecer no estaleiro, ela ainda precisa entrar nos dados do jogo (preço, classe, carga).", MessageType.None);
        }

        protected override void Guides(GameObject root)
        {
            var parts = BuilderCore.Parts(root);
            var b = BuilderCore.BoundsOf(parts);
            var o = root.transform.position;
            float floor = parts.childCount > 0 ? b.min.y - 0.5f : o.y;
            var guide = GuideSizes[Mathf.Clamp(dockSize, 0, GuideSizes.Length - 1)];
            float pad = PrefabStationBuilder.PadFor(guide);
            Grid(new Vector3(o.x, floor, o.z), pad * 0.5f, guide == DockSize.G ? 10f : guide == DockSize.M ? 4f : 2f, new Color(1f, 1f, 1f, 0.08f));
            Box(new Bounds(new Vector3(o.x, floor, o.z), new Vector3(pad, 0.01f, pad)), new Color(1f, 0.62f, 0.17f, 0.8f), $"Pouso {guide} {pad:0} m");
            // A nave precisa caber no pouso com folga (10% de cada lado): vermelho quando passa.
            if (parts.childCount > 0 && Mathf.Max(b.size.x, b.size.z) > pad * 0.8f)
                Handles.Label(new Vector3(o.x, floor + 1f, o.z + pad * 0.5f), $"GRANDE DEMAIS PARA O POUSO {guide}", EditorStyles.boldLabel);
            // Nariz e espelho.
            Handles.color = new Color(0.3f, 0.9f, 1f, 0.9f);
            float len = Mathf.Max(6f, b.extents.z + 4f);
            Handles.ArrowHandleCap(0, new Vector3(o.x, floor + 0.2f, o.z), Quaternion.LookRotation(Vector3.back), len, EventType.Repaint);
            Handles.Label(new Vector3(o.x, floor + 0.5f, o.z - len - 1f), "NARIZ", EditorStyles.whiteBoldLabel);
            Handles.color = new Color(0.6f, 0.6f, 1f, 0.25f);
            Handles.DrawDottedLine(new Vector3(o.x, floor, o.z - pad * 0.5f), new Vector3(o.x, floor, o.z + pad * 0.5f), 4f);
            if (parts.childCount > 0) Box(b, new Color(0.5f, 1f, 0.6f, 0.6f), $"{b.size.x:0.0} x {b.size.y:0.0} x {b.size.z:0.0} m");

            // Cabine manual: olho e telas viradas para ele.
            var eye = root.transform.Find(ShipBuild.EyeMarker);
            var panel = root.transform.Find(ShipBuild.PanelMarker);
            if (eye)
            {
                Handles.color = new Color(0.2f, 1f, 0.4f, 0.9f);
                Handles.SphereHandleCap(0, eye.position, Quaternion.identity, 0.18f, EventType.Repaint);
                Handles.Label(eye.position + Vector3.up * 0.25f, "olho", EditorStyles.whiteMiniLabel);
            }
            if (eye && panel)
            {
                var facing = Quaternion.LookRotation((panel.position - eye.position).normalized, Vector3.up);
                var w = panel.localScale.x * 0.5f; var h = panel.localScale.y * 0.5f;
                var r = facing * Vector3.right; var u = facing * Vector3.up;
                var c = panel.position;
                Handles.color = new Color(1f, 0.62f, 0.17f, 1f);
                Handles.DrawSolidRectangleWithOutline(new[] { c - r * w - u * h, c - r * w + u * h, c + r * w + u * h, c + r * w - u * h },
                    new Color(1f, 0.62f, 0.17f, 0.25f), new Color(1f, 0.62f, 0.17f, 1f));
                Handles.DrawDottedLine(eye.position, c, 3f);
                float angle = Vector3.Angle(Vector3.back, (c - eye.position).normalized);
                Handles.Label(c + u * (h + 0.1f), $"telas ({angle:0}° abaixo da visão{(angle > 26f ? ": fora da tela!" : "")})", EditorStyles.whiteMiniLabel);
            }
        }
    }
}
