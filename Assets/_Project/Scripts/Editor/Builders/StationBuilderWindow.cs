using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // PulseFactor > Station Builder (refeito em 2026-11-27 so com o pacote POLYGON): monta estacoes com as pecas do
    // pacote e as pecas prontas da Apollo (pousos com luzes, refletor, giroflex). Guias na cena: grade de 50 m,
    // colunas livres acima das plataformas (as naves descem por ali) e naves P e M de referencia.
    public class StationBuilderWindow : PartBuilderWindow
    {
        [MenuItem("PulseFactor/Station Builder")]
        public static void Open() => GetWindow<StationBuilderWindow>("Station Builder").minSize = new Vector2(760, 520);

        protected override string RootName => StationBuild.RootName;
        protected override string ScenePath => StationBuild.ScenePath;
        protected override string[] Categories => StationBuild.Categories;
        protected override List<PaletteItem> LoadPalette() => StationBuild.Palette();
        protected override void ConfigureBuild(BuildMode b) { b.grid = 5f; b.rotStep = 90f; }

        string stationId;
        int sourceIndex;
        string report;

        protected override void OnEnable()
        {
            base.OnEnable();
            stationId = EditorPrefs.GetString("PulseFactor.StationBuilder.Id", "nova_estacao");
            StationBuild.ThemeIndex = EditorPrefs.GetInt("PulseFactor.StationBuilder.Theme", 0);
        }

        protected override void SidePanel(GameObject root)
        {
            EditorGUILayout.LabelField("Estação", EditorStyles.boldLabel);
            var id = EditorGUILayout.TextField("Id", stationId);
            if (id != stationId) { stationId = id; EditorPrefs.SetString("PulseFactor.StationBuilder.Id", id); }
            var t = EditorGUILayout.Popup("Tema (pintura e luzes)", StationBuild.ThemeIndex, StationBuild.ThemeNames);
            if (t != StationBuild.ThemeIndex) { StationBuild.ThemeIndex = t; EditorPrefs.SetInt("PulseFactor.StationBuilder.Theme", t); }
            EditorGUILayout.HelpBox("A pintura do tema (opcional) é aplicada ao salvar, por cima do casco com detalhe.", MessageType.None);

            var pads = PrefabStationBuilder.PadSizes(root);
            EditorGUILayout.LabelField($"Plataformas de pouso: P {pads.Count(s => s == DockSize.P)} · M {pads.Count(s => s == DockSize.M)} · G {pads.Count(s => s == DockSize.G)}");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Arquivo", EditorStyles.boldLabel);
            if (GUILayout.Button($"Salvar estação em {StationBuild.PrefabFor(stationId)}", GUILayout.Height(28)))
                report = StationBuild.Save(root, stationId).ToString();
            if (!string.IsNullOrEmpty(report)) EditorGUILayout.HelpBox(report, report.Contains("ATENÇÃO") || !report.StartsWith("Salva") ? MessageType.Warning : MessageType.Info);

            var sources = BuilderCore.Sources(StationBuild.SourceFolder);
            using (new EditorGUILayout.HorizontalScope())
            {
                sourceIndex = EditorGUILayout.Popup("Abrir salva", Mathf.Min(sourceIndex, Mathf.Max(0, sources.Length - 1)), sources.Select(Path.GetFileNameWithoutExtension).ToArray());
                using (new EditorGUI.DisabledScope(sources.Length == 0))
                    if (GUILayout.Button("Abrir", GUILayout.Width(60)))
                    {
                        BuilderCore.OpenSource(sources[sourceIndex], StationBuild.RootName);
                        stationId = Path.GetFileNameWithoutExtension(sources[sourceIndex]).Replace("Station_", "");
                    }
            }
            EditorGUILayout.HelpBox("Salvar faz como na Apollo: casco com detalhe, ficam só as luzes do jogo (pousos, refletores, giroflex), " +
                                    "colisão só por fora em cubos de 4 m e malhas juntadas. Para a estação aparecer num setor, ela ainda precisa entrar nos dados do mundo.", MessageType.None);
        }

        protected override void Guides(GameObject root)
        {
            var parts = BuilderCore.Parts(root);
            var b = BuilderCore.BoundsOf(parts);
            var o = root.transform.position;
            float half = Mathf.Max(200f, Mathf.Ceil((Mathf.Max(b.extents.x, b.extents.z) + 60f) / 50f) * 50f);
            Grid(new Vector3(o.x, parts.childCount > 0 ? b.min.y : o.y, o.z), half, 50f, new Color(1f, 1f, 1f, 0.07f));
            foreach (var col in PrefabStationBuilder.PadColumns(root))
                Box(col, new Color(0.3f, 1f, 0.4f, 0.5f), "livre p/ pouso");
            if (parts.childCount > 0) Box(b, new Color(0.5f, 0.8f, 1f, 0.5f), $"{b.size.x:0} x {b.size.y:0} x {b.size.z:0} m");
            // Naves de referencia ao lado da estacao.
            var side = new Vector3(b.max.x + 30f, b.min.y, b.center.z);
            Box(new Bounds(side + new Vector3(0f, 2.5f, 0f), new Vector3(13f, 5f, 15f)), new Color(1f, 0.62f, 0.17f, 0.8f), "nave P");
            Box(new Bounds(side + new Vector3(0f, 4f, 40f), new Vector3(10f, 8f, 32f)), new Color(1f, 0.62f, 0.17f, 0.8f), "nave M");
        }
    }
}
