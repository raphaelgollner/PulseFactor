using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Janela base dos construtores: lista de pecas com miniaturas (categorias e busca) a esquerda; previa que gira,
    // medidas e acoes a direita. Arraste uma miniatura para a Scene View (cai onde o mouse aponta) ou clique em
    // "Adicionar". As pecas ficam em <Raiz>/Parts e se movem com as ferramentas normais da Unity.
    public abstract class PartBuilderWindow : EditorWindow
    {
        protected abstract string RootName { get; }
        protected abstract string ScenePath { get; }
        protected abstract string[] Categories { get; }
        protected abstract List<PaletteItem> LoadPalette();
        protected abstract void SidePanel(GameObject root);
        protected virtual void Guides(GameObject root) { }
        // Modo construcao com encaixe (BuildMode); cada janela ajusta a grade e o giro.
        protected readonly BuildMode build = new();
        protected virtual void ConfigureBuild(BuildMode b) { }

        List<PaletteItem> items = new();
        int category;
        string search = "";
        string selectedId;
        PaletteItem dragCandidate;
        Vector2 paletteScroll, sideScroll;
        Editor preview;
        Object previewTarget;
        float snap = 0.1f;
        double nextSync;

        const int Cell = 92, Columns = 3;

        protected GameObject Root => BuilderCore.FindRoot(RootName);
        protected PaletteItem Selected => selectedId != null && BuilderCore.Registry.TryGetValue(selectedId, out var i) ? i : null;

        protected virtual void OnEnable()
        {
            items = LoadPalette();
            ConfigureBuild(build);
            AssetPreview.SetPreviewTextureCacheSize(Mathf.Max(512, items.Count + 64));
            SceneView.duringSceneGui += OnSceneGUI;
            EditorApplication.update += Tick;
        }

        protected virtual void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            EditorApplication.update -= Tick;
            if (preview) DestroyImmediate(preview);
            build.Clear();
        }

        // Espelhos acompanham a original (10 vezes por segundo, so com a janela aberta).
        void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextSync) return;
            nextSync = EditorApplication.timeSinceStartup + 0.1;
            if (Root) BuilderCore.SyncAll();
        }

        void OnGUI()
        {
            if (items.Count == 0 || items.Any(i => i.prefab == null && i.create == null)) items = LoadPalette();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(Columns * (Cell + 4) + 24))) PaletteGUI();
                using (var s = new EditorGUILayout.ScrollViewScope(sideScroll))
                {
                    sideScroll = s.scrollPosition;
                    SideGUI();
                }
            }
            if (AssetPreview.IsLoadingAssetPreviews()) Repaint();
        }

        void PaletteGUI()
        {
            category = Mathf.Clamp(GUILayout.SelectionGrid(category, Categories, 3, EditorStyles.miniButton), 0, Categories.Length - 1);
            search = EditorGUILayout.TextField("Buscar", search);
            // "All" lista tudo; a busca procura dentro da categoria escolhida (em "All", no pacote inteiro).
            bool all = Categories[category] == BuilderCore.AllCategory;
            var shown = items.Where(i => (all || i.category == Categories[category])
                    && (string.IsNullOrEmpty(search) || i.label.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            EditorGUILayout.LabelField($"{shown.Count} peças · arraste para a Scene View", EditorStyles.miniLabel);
            using var scroll = new EditorGUILayout.ScrollViewScope(paletteScroll);
            paletteScroll = scroll.scrollPosition;
            int rows = (shown.Count + Columns - 1) / Columns;
            var area = GUILayoutUtility.GetRect(Columns * (Cell + 4), rows * (Cell + 18));
            var e = Event.current;
            for (int i = 0; i < shown.Count; i++)
            {
                var item = shown[i];
                var r = new Rect(area.x + (i % Columns) * (Cell + 4), area.y + (i / Columns) * (Cell + 18), Cell, Cell + 14);
                if (e.type == EventType.Repaint)
                {
                    bool sel = item.id == selectedId;
                    EditorStyles.helpBox.Draw(r, false, false, sel, false);
                    if (sel) EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, 2), new Color(1f, 0.62f, 0.17f));
                    var obj = item.prefab ? item.prefab : item.thumbOf;
                    var tex = obj ? AssetPreview.GetAssetPreview(obj) ?? AssetPreview.GetMiniThumbnail(obj) : null;
                    if (tex) GUI.DrawTexture(new Rect(r.x + 4, r.y + 2, Cell - 8, Cell - 8), tex, ScaleMode.ScaleToFit);
                    GUI.Label(new Rect(r.x, r.y + Cell - 6, Cell, 18), item.label, EditorStyles.centeredGreyMiniLabel);
                }
                if (!r.Contains(e.mousePosition)) continue;
                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    selectedId = item.id;
                    dragCandidate = item;
                    if (e.clickCount == 2) AddAtCenter(item);
                    e.Use();
                }
                else if (e.type == EventType.MouseDrag && dragCandidate == item)
                {
                    DragAndDrop.PrepareStartDrag();
                    DragAndDrop.SetGenericData(BuilderCore.DragKey, item.id);
                    DragAndDrop.objectReferences = new Object[0];
                    DragAndDrop.StartDrag(item.label);
                    dragCandidate = null;
                    e.Use();
                }
            }
            if (e.type == EventType.MouseUp) dragCandidate = null;
        }

        void SideGUI()
        {
            var root = Root;
            if (!root)
            {
                EditorGUILayout.HelpBox("Abra a área de montagem para começar (uma cena só dela, salva em " + ScenePath + ").", MessageType.Info);
                if (GUILayout.Button("Abrir área de montagem", GUILayout.Height(28))) BuilderCore.OpenScene(ScenePath, RootName);
            }

            var item = Selected;
            if (item != null)
            {
                EditorGUILayout.LabelField(item.label, EditorStyles.boldLabel);
                var target = item.prefab ? item.prefab : item.thumbOf;
                if (target != previewTarget)
                {
                    if (preview) DestroyImmediate(preview);
                    preview = target ? Editor.CreateEditor(target) : null;
                    previewTarget = target;
                }
                var rect = GUILayoutUtility.GetRect(200, 230, GUILayout.ExpandWidth(true));
                if (preview && preview.HasPreviewGUI()) preview.OnInteractivePreviewGUI(rect, EditorStyles.helpBox);
                var b = item.Size;
                EditorGUILayout.LabelField($"Tamanho: {b.size.x:0.0} x {b.size.y:0.0} x {b.size.z:0.0} m", EditorStyles.miniLabel);
                if (!string.IsNullOrEmpty(item.note)) EditorGUILayout.HelpBox(item.note, MessageType.None);
                using (new EditorGUI.DisabledScope(!root))
                    if (GUILayout.Button("Adicionar na montagem (ou clique duplo na peça)")) AddAtCenter(item);
            }
            else EditorGUILayout.HelpBox("Clique numa peça para ver a prévia. Arraste para a Scene View para colocar.", MessageType.None);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Encaixe", EditorStyles.boldLabel);
            var newSnap = EditorGUILayout.FloatField("Passo (m) com Ctrl", snap);
            if (!Mathf.Approximately(newSnap, snap) || EditorSnapSettings.move.x != snap)
            {
                snap = Mathf.Max(0.01f, newSnap);
                EditorSnapSettings.move = Vector3.one * snap;
            }
            EditorGUILayout.LabelField("Segure Ctrl ao mover para andar de passo em passo.", EditorStyles.miniLabel);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!root)) build.Panel(item);
            if (root) LightPanel(root);

            if (root)
            {
                EditorGUILayout.Space();
                SidePanel(root);
            }
        }

        // Luzes das pecas selecionadas (lampadas do pacote, refletor, giroflex): cor, forca e alcance (2026-11-28).
        void LightPanel(GameObject root)
        {
            var lights = Selection.gameObjects.Where(g => g && g.transform.IsChildOf(root.transform))
                .SelectMany(g => g.GetComponentsInChildren<Light>(true)).Distinct().ToList();
            var lamps = Selection.gameObjects.Where(g => g && g.transform.IsChildOf(root.transform) && BuilderCore.IsLamp(g.name) && !g.GetComponentInChildren<Light>(true)).ToList();
            if (lights.Count == 0 && lamps.Count == 0) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Luz da seleção ({lights.Count})", EditorStyles.boldLabel);
            if (lamps.Count > 0 && GUILayout.Button($"Pôr luz em {lamps.Count} lâmpada(s) sem luz"))
                foreach (var g in lamps) { var l = BuilderCore.AddLamp(g); if (l) Undo.RegisterCreatedObjectUndo(l.gameObject, "Luz da lâmpada"); }
            if (lights.Count == 0) return;
            var first = lights[0];
            EditorGUI.BeginChangeCheck();
            var color = EditorGUILayout.ColorField("Cor", first.color);
            float intensity = EditorGUILayout.Slider("Força", first.intensity, 0f, 40f);
            float range = EditorGUILayout.Slider("Alcance (m)", first.range, 1f, 120f);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObjects(lights.ToArray(), "Luz da seleção");
                foreach (var l in lights) { l.color = color; l.intensity = intensity; l.range = range; }
            }
            using (new EditorGUILayout.HorizontalScope())
                foreach (var (name, c) in new[] { ("Quente", new Color(1f, 0.86f, 0.66f)), ("Âmbar", new Color(1f, 0.62f, 0.2f)), ("Branca", Color.white),
                             ("Ciano", new Color(0.4f, 0.85f, 1f)), ("Vermelha", new Color(1f, 0.2f, 0.15f)) })
                    if (GUILayout.Button(name, EditorStyles.miniButton))
                    {
                        Undo.RecordObjects(lights.ToArray(), "Cor da luz");
                        foreach (var l in lights) l.color = c;
                    }
        }

        // Perto da selecao (ou no centro da montagem).
        void AddAtCenter(PaletteItem item)
        {
            var root = Root ? Root : BuilderCore.EnsureRoot(RootName);
            var near = Selection.activeTransform && Selection.activeTransform.IsChildOf(root.transform)
                ? BuilderCore.BoundsOf(Selection.activeTransform).center + Vector3.up * 2f
                : root.transform.position;
            Selection.activeGameObject = BuilderCore.Spawn(item, root, near);
        }

        void OnSceneGUI(SceneView view)
        {
            var e = Event.current;
            if ((e.type == EventType.DragUpdated || e.type == EventType.DragPerform)
                && DragAndDrop.GetGenericData(BuilderCore.DragKey) is string id && BuilderCore.Registry.TryGetValue(id, out var item)
                && items.Contains(item))
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                if (e.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    var root = Root ? Root : BuilderCore.EnsureRoot(RootName);
                    var go = BuilderCore.Spawn(item, root, BuilderCore.DropPoint(e.mousePosition, root.transform));
                    Selection.activeGameObject = go;
                    DragAndDrop.SetGenericData(BuilderCore.DragKey, null);
                }
                e.Use();
            }
            var r = Root;
            build.OnSceneGUI(view, r, Selected, it => { selectedId = it.id; Repaint(); });
            if (r && e.type == EventType.Repaint) Guides(r);
        }

        // Grade no chao da montagem (linhas a cada "step", ate "half" do centro).
        protected static void Grid(Vector3 center, float half, float step, Color color)
        {
            Handles.color = color;
            for (float x = -half; x <= half + 0.01f; x += step)
            {
                Handles.DrawLine(center + new Vector3(x, 0f, -half), center + new Vector3(x, 0f, half));
                Handles.DrawLine(center + new Vector3(-half, 0f, x), center + new Vector3(half, 0f, x));
            }
        }

        protected static void Box(Bounds b, Color color, string label = null)
        {
            Handles.color = color;
            Handles.DrawWireCube(b.center, b.size);
            if (label != null) Handles.Label(b.max + Vector3.up * 0.5f, label, EditorStyles.whiteMiniLabel);
        }
    }
}
