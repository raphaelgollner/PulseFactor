using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Modo construcao dos construtores (estilo No Man's Sky, pedido do autor em 2026-11-27): a peca escolhida na
    // lista vira um fantasma que segue o mouse na Scene View e encaixa na vizinha (BuildSnap); clique esquerdo poe e
    // continua com a mesma peca. Fora de qualquer peca, cai na grade ajustavel.
    //   G gira (Shift+G volta) · U inclina · I rola · Ctrl segurado = livre (sem encaixe)
    //   N pega a peca sob o mouse para mover · B pega a mesma peca da montagem · Esc sai
    // As teclas sao as que a Unity nao usa por padrao (W/E/R/F/V... continuam sendo da Unity).
    public class BuildMode
    {
        public bool active;
        public float grid = 5f;
        public float rotStep = 90f;
        public float planeHeight;
        public bool freeByDefault;   // nave: livre e o normal, Ctrl encaixa
        public bool alignToSurface;  // livre: a peca deita na superficie (normal da malha)
        public bool wallsFaceEdge = true;
        public bool mirrorOnPlace;   // nave: espelha no X = 0 ao por
        public bool showMirror;      // a opcao aparece (so na nave)
        public bool connect = true;  // modulos do Sci-Fi Worlds ligam pelas bocas (corredores, hubs, pods, pontes)

        Quaternion rot = Quaternion.identity;
        PaletteItem ghostItem;
        GameObject ghost;            // fantasma (nao salva com a cena)
        Bounds ghostLocal;           // caixa da peca no espaco do fantasma
        Transform moving;            // peca da montagem sendo movida (N)
        Vector3 movingPos; Quaternion movingRot;
        Material okMat, freeMat;
        Vector3 pos;                 // posicao do pivo do fantasma
        Quaternion placeRot;         // giro final (com o giro automatico da parede)
        bool snapped, valid;
        string status = "";
        Bounds? target;              // vizinha onde encaixou (desenho)
        string bodyItem;             // id da peca do fantasma (ou da que esta sendo movida)
        List<BuildSnap.Socket> bodySockets = new();
        (Vector3 at, Vector3 normal, Vector2 size)? link; // conexao usada (desenho)
        Transform hoverPart;         // modulo sob o mouse (desenho das bocas)
        static readonly Dictionary<string, List<BuildSnap.Socket>> SocketCache = new();

        public string Status => status;

        public void Toggle(bool on)
        {
            active = on;
            if (!on) Clear();
            SceneView.RepaintAll();
        }

        public void Clear()
        {
            CancelMove();
            if (ghost) Object.DestroyImmediate(ghost);
            ghost = null;
            ghostItem = null;
        }

        void CancelMove()
        {
            if (!moving) return;
            moving.SetPositionAndRotation(movingPos, movingRot);
            moving = null;
        }

        // ---------- Fantasma ----------

        void EnsureGhost(PaletteItem item)
        {
            if (moving) return;
            if (ghost && ghostItem == item) return;
            if (ghost) Object.DestroyImmediate(ghost);
            ghostItem = item;
            ghost = null;
            if (item == null) return;
            ghost = new GameObject("BuildGhost") { hideFlags = HideFlags.HideAndDontSave };
            var go = item.Spawn(ghost.transform);
            if (!go) { Object.DestroyImmediate(ghost); ghost = null; return; }
            go.transform.localPosition = Vector3.zero;
            foreach (var t in ghost.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
            foreach (var c in ghost.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var l in ghost.GetComponentsInChildren<Light>(true)) l.enabled = false;
            ghostLocal = LocalBounds(ghost.transform);
            bodyItem = item.id;
            bodySockets = SocketsOf(item.id, ghost.transform);
            Tint(true);
        }

        void Tint(bool ok)
        {
            if (!ghost) return;
            okMat ??= Hidden(PadBuilder.Transparent(new Color(0.3f, 1f, 0.45f, 0.35f)));
            freeMat ??= Hidden(PadBuilder.Transparent(new Color(1f, 0.75f, 0.2f, 0.35f)));
            var m = ok ? okMat : freeMat;
            foreach (var r in ghost.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
        }

        static Material Hidden(Material m) { m.hideFlags = HideFlags.HideAndDontSave; return m; }

        // Caixa das malhas no espaco de "t" (fiel mesmo com a peca girada).
        public static Bounds LocalBounds(Transform t)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                var m = t.worldToLocalMatrix * r.transform.localToWorldMatrix;
                var mb = mesh.bounds;
                var e = mb.extents;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return any ? b : new Bounds(Vector3.zero, Vector3.one);
        }

        Transform Body => moving ? moving : ghost ? ghost.transform : null;

        // ---------- Scene View ----------

        public void OnSceneGUI(SceneView view, GameObject root, PaletteItem item, System.Action<PaletteItem> pick)
        {
            if (!active || !root) return;
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(id);
            EnsureGhost(item);

            if (e.type == EventType.KeyDown && Key(e, root, pick)) { e.Use(); Update(e.mousePosition, e.control, root); }

            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag && e.button == 0)
            {
                Update(e.mousePosition, e.control, root);
                view.Repaint();
            }
            if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
            {
                Update(e.mousePosition, e.control, root);
                if (valid) Place(root);
                e.Use();
            }
            if (e.type == EventType.Repaint) Draw(root);
            if (Body) Help(view);
        }

        bool Key(Event e, GameObject root, System.Action<PaletteItem> pick)
        {
            float s = e.shift ? -rotStep : rotStep;
            switch (e.keyCode)
            {
                case KeyCode.G: Rotate(Quaternion.Euler(0f, s, 0f)); return true;
                case KeyCode.U: Rotate(Quaternion.Euler(s, 0f, 0f)); return true;
                case KeyCode.I: Rotate(Quaternion.Euler(0f, 0f, s)); return true;
                case KeyCode.Escape:
                    if (moving) { CancelMove(); return true; }
                    Toggle(false); return true;
                case KeyCode.N:
                {
                    var p = Under(e.mousePosition, root);
                    if (!p) return true;
                    if (p.mirrorOf) p = p.mirrorOf; // o espelho segue a original
                    if (ghost) ghost.SetActive(false);
                    moving = p.transform;
                    movingPos = moving.position;
                    movingRot = moving.rotation;
                    rot = moving.rotation;
                    ghostLocal = LocalBounds(moving);
                    bodyItem = p.item;
                    bodySockets = SocketsOf(p.item, moving);
                    return true;
                }
                case KeyCode.B:
                {
                    var p = Under(e.mousePosition, root);
                    if (p && BuilderCore.Registry.TryGetValue(p.item ?? "", out var it))
                    {
                        pick?.Invoke(it);
                        rot = p.transform.rotation * Quaternion.Inverse(it.rotation);
                    }
                    return true;
                }
            }
            return false;
        }

        void Rotate(Quaternion delta)
        {
            rot = (rot * delta).normalized;
        }

        BuilderPart Under(Vector2 mouse, GameObject root)
        {
            var ignore = ghost ? ghost.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject).ToArray() : new GameObject[0];
            var go = HandleUtility.PickGameObject(mouse, false, ignore);
            if (!go) return null;
            var p = go.GetComponentInParent<BuilderPart>();
            return p && p.transform.IsChildOf(root.transform) ? p : null;
        }

        void Update(Vector2 mouse, bool ctrl, GameObject root)
        {
            Compute(mouse, ctrl, root);
            // O fantasma (ou a peca movida) vai para onde vai cair; sem lugar valido, o fantasma some.
            var body = Body;
            if (!body) return;
            if (!moving) ghost.SetActive(valid);
            if (valid) body.SetPositionAndRotation(pos, placeRot);
        }

        void Compute(Vector2 mouse, bool ctrl, GameObject root)
        {
            var body = Body;
            valid = false;
            target = null;
            if (!body) { status = "Escolha uma peça na lista."; return; }
            bool free = freeByDefault != ctrl;
            var ray = HandleUtility.GUIPointToWorldRay(mouse);
            var size = BuildSnap.Rotated(ghostLocal, rot);
            placeRot = rot;

            // Peca sob o mouse (sem o fantasma nem a peca que esta sendo movida).
            var ignore = body.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject).ToArray();
            var hitGo = HandleUtility.PickGameObject(mouse, false, ignore);
            var part = hitGo ? hitGo.GetComponentInParent<BuilderPart>() : null;
            if (part && !part.transform.IsChildOf(root.transform)) part = null;
            link = null;
            hoverPart = part && connect && Connectable(part.item) ? part.transform : null;

            if (part && free)
            {
                // Livre: encosta na superficie da malha (normal), sem alinhar.
                var restore = body.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
                foreach (var r in restore) r.enabled = false;
                bool hit = HandleUtility.PlaceObject(mouse, out var point, out var normal);
                foreach (var r in restore) r.enabled = true;
                if (hit)
                {
                    if (alignToSurface) placeRot = Quaternion.FromToRotation(Vector3.up, normal) * rot;
                    var local = BuildSnap.Rotated(ghostLocal, placeRot);
                    // A base da peca (lado oposto a normal) encosta no ponto.
                    float push = Mathf.Abs(Vector3.Dot(local.extents, new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z))));
                    pos = point + normal * push - local.center;
                    snapped = false;
                    valid = true;
                    status = "Livre na superfície" + (freeByDefault ? " (Ctrl encaixa)" : " (solte Ctrl para encaixar)");
                    Tint(false);
                    return;
                }
            }

            if (part && !free && Connect(part, ray, body)) return;

            if (part)
            {
                var nb = BuilderCore.BoundsOf(part.transform);
                if (BuildSnap.RayBox(ray, nb, out float dist, out int axis, out float side))
                {
                    var hit = ray.GetPoint(dist);
                    // Parede em cima: atravessa a borda mais perto.
                    if (wallsFaceEdge && axis == 1 && side > 0f && BuildSnap.IsThin(size.size))
                    {
                        int thin = size.size.x < size.size.z ? 0 : 2;
                        if (thin != BuildSnap.NearestEdgeAxis(nb, hit))
                        {
                            placeRot = Quaternion.Euler(0f, 90f, 0f) * rot;
                            size = BuildSnap.Rotated(ghostLocal, placeRot);
                        }
                    }
                    var center = BuildSnap.OnFace(nb, axis, side, size.size, hit, grid);
                    pos = center - size.center;
                    snapped = true;
                    valid = true;
                    target = nb;
                    status = $"Encaixe em {part.name}" + (freeByDefault ? "" : " (Ctrl = livre)");
                    Tint(true);
                    return;
                }
            }

            // Vazio: grade no plano da montagem.
            var plane = new Plane(Vector3.up, new Vector3(0f, root.transform.position.y + planeHeight, 0f));
            if (plane.Raycast(ray, out float d) && d < 20000f)
            {
                var hit = ray.GetPoint(d);
                float y = root.transform.position.y + planeHeight;
                var center = free
                    ? new Vector3(hit.x, y + size.size.y * 0.5f, hit.z)
                    : BuildSnap.OnGrid(hit, size.size, grid, y, root.transform.position);
                pos = center - size.center;
                snapped = !free;
                valid = true;
                status = free ? "Livre no plano" : $"Na grade de {grid:0.##} m";
                Tint(!free);
            }
            else status = "Aponte para o plano da montagem ou para uma peça.";
        }

        // ---------- Conexoes dos modulos (Sci-Fi Worlds, 2026-11-28) ----------

        // Corredores, hubs, pods, habitats, eclusas e pontes do Worlds: tem bocas padronizadas.
        public static bool Connectable(string item) => !string.IsNullOrEmpty(item) && (item.Contains(":SM_Bld_Pod_") || item.Contains(":SM_Bld_Bridge"));

        // Bocas da peca no espaco de "frame" (guardadas por peca: todas as copias tem as mesmas).
        static List<BuildSnap.Socket> SocketsOf(string item, Transform frame)
        {
            if (!Connectable(item)) return new List<BuildSnap.Socket>();
            if (SocketCache.TryGetValue(item, out var s)) return s;
            var verts = new List<Vector3>();
            foreach (var mf in frame.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || mf.GetComponentInParent<Light>()) continue;
                var m = frame.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices) verts.Add(m.MultiplyPoint3x4(v));
            }
            s = BuildSnap.Sockets(verts);
            SocketCache[item] = s;
            return s;
        }

        // Liga a boca da peca nova na boca da vizinha mais perto do mouse (a de frente para a camera).
        bool Connect(BuilderPart part, Ray ray, Transform body)
        {
            if (!connect || !Connectable(part.item) || bodySockets.Count == 0) return false;
            var theirs = SocketsOf(part.item, part.transform);
            if (theirs.Count == 0) return false;
            var nb = BuilderCore.BoundsOf(part.transform);
            if (!BuildSnap.RayBox(ray, nb, out float dist, out _, out _)) return false;
            var hit = ray.GetPoint(dist);
            float best = float.MaxValue;
            BuildSnap.Socket target = default;
            Vector3 at = Vector3.zero, normal = Vector3.zero;
            foreach (var s in theirs)
            {
                var w = part.transform.TransformPoint(s.center);
                var n = part.transform.TransformDirection(s.normal).normalized;
                if (Vector3.Dot(n, ray.direction) > 0.2f) continue; // boca de costas para a camera
                float d = Vector3.Distance(w, hit);
                if (d > s.Big * 0.9f + 1f || d >= best) continue;
                best = d; target = s; at = w; normal = n;
            }
            if (best == float.MaxValue) return false;
            if (!BuildSnap.Mate(bodySockets, rot, normal, target, out var r, out var mine)) return false;
            placeRot = r;
            pos = BuildSnap.MatePosition(mine, r, at);
            snapped = true;
            valid = true;
            this.target = null;
            link = (at, normal, target.size);
            status = $"Conectado em {part.name}" + (freeByDefault ? "" : " (Ctrl = livre · G troca a boca)");
            Tint(true);
            return true;
        }

        void Place(GameObject root)
        {
            if (moving)
            {
                var t = moving;
                var finalPos = pos;
                var finalRot = placeRot;
                t.SetPositionAndRotation(movingPos, movingRot);
                Undo.RecordObject(t, "Mover peça");
                t.SetPositionAndRotation(finalPos, finalRot);
                moving = null;
                if (ghost) ghost.SetActive(true);
                return;
            }
            if (ghostItem == null) return;
            var go = BuilderCore.Spawn(ghostItem, root, pos);
            if (!go) return;
            go.transform.rotation = placeRot * ghostItem.rotation;
            go.transform.position = pos;
            if (mirrorOnPlace && Mathf.Abs(go.transform.localPosition.x) > 0.05f)
                BuilderCore.Mirror(go.GetComponent<BuilderPart>(), root);
            Selection.activeGameObject = go;
        }

        void Draw(GameObject root)
        {
            var body = Body;
            if (!body || !valid) return;
            var wb = BuildSnap.Rotated(ghostLocal, placeRot);
            wb.center += pos;
            Handles.color = snapped ? new Color(0.3f, 1f, 0.45f, 0.9f) : new Color(1f, 0.75f, 0.2f, 0.9f);
            Handles.DrawWireCube(wb.center, wb.size);
            Handles.Label(wb.max + Vector3.up * 0.3f, $"{wb.size.x:0.##} x {wb.size.y:0.##} x {wb.size.z:0.##} m", EditorStyles.whiteMiniLabel);
            if (hoverPart)
            {
                // Bocas do modulo sob o mouse; a usada fica mais forte.
                foreach (var s in SocketsOf(hoverPart.GetComponent<BuilderPart>()?.item, hoverPart))
                {
                    var w = hoverPart.TransformPoint(s.center);
                    var n = hoverPart.TransformDirection(s.normal);
                    bool used = link.HasValue && Vector3.Distance(link.Value.at, w) < 0.01f;
                    Handles.color = used ? new Color(0.3f, 1f, 0.45f, 1f) : new Color(0.4f, 0.85f, 1f, 0.6f);
                    Handles.DrawWireDisc(w, n, s.Small * 0.5f, used ? 3f : 1.5f);
                }
            }
            if (target.HasValue)
            {
                Handles.color = new Color(0.3f, 1f, 0.45f, 0.35f);
                Handles.DrawWireCube(target.Value.center, target.Value.size);
            }
            else if (snapped && grid > 0.001f)
            {
                // Grade em volta do fantasma, no plano.
                var o = root.transform.position;
                float y = o.y + planeHeight;
                int cells = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(wb.size.x, wb.size.z) / grid) + 6, 6, 40);
                float cx = Mathf.Round((wb.center.x - o.x) / grid) * grid + o.x, cz = Mathf.Round((wb.center.z - o.z) / grid) * grid + o.z;
                Handles.color = new Color(1f, 1f, 1f, 0.18f);
                for (int i = -cells; i <= cells; i++)
                {
                    Handles.DrawLine(new Vector3(cx + i * grid, y, cz - cells * grid), new Vector3(cx + i * grid, y, cz + cells * grid));
                    Handles.DrawLine(new Vector3(cx - cells * grid, y, cz + i * grid), new Vector3(cx + cells * grid, y, cz + i * grid));
                }
            }
        }

        void Help(SceneView view)
        {
            Handles.BeginGUI();
            var r = new Rect(10, view.position.height - 92, 470, 64);
            GUI.Box(r, GUIContent.none, EditorStyles.helpBox);
            GUI.Label(new Rect(r.x + 8, r.y + 4, r.width - 16, 18), (moving ? "MOVENDO · " : "CONSTRUÇÃO · ") + status, EditorStyles.boldLabel);
            GUI.Label(new Rect(r.x + 8, r.y + 22, r.width - 16, 40),
                $"Clique põe · G gira {rotStep:0.#}° (Shift volta) · U inclina · I rola · Ctrl {(freeByDefault ? "encaixa" : "livre")}\n" +
                "N move a peça sob o mouse · B pega a mesma peça · Esc " + (moving ? "cancela" : "sai"), EditorStyles.miniLabel);
            Handles.EndGUI();
        }

        // ---------- Painel ----------

        public void Panel(PaletteItem item)
        {
            EditorGUILayout.LabelField("Modo construção (encaixe)", EditorStyles.boldLabel);
            var on = GUILayout.Toggle(active, active ? "CONSTRUINDO — clique na Scene View para pôr (Esc sai)" : "Entrar no modo construção", "Button", GUILayout.Height(26));
            if (on != active) Toggle(on);
            using (new EditorGUILayout.HorizontalScope())
            {
                grid = Mathf.Max(0f, EditorGUILayout.FloatField("Grade (m)", grid));
                using (new EditorGUI.DisabledScope(item == null))
                    if (GUILayout.Button("Tamanho da peça", GUILayout.Width(120)))
                    {
                        var s = item.Size.size;
                        grid = Mathf.Round(Mathf.Max(s.x, s.z) * 100f) / 100f;
                    }
            }
            rotStep = Mathf.Clamp(EditorGUILayout.FloatField("Giro por tecla (°)", rotStep), 1f, 180f);
            planeHeight = EditorGUILayout.FloatField("Altura do plano (m)", planeHeight);
            freeByDefault = EditorGUILayout.ToggleLeft(freeByDefault ? "Livre por padrão (Ctrl encaixa)" : "Encaixe por padrão (Ctrl = livre)", freeByDefault);
            alignToSurface = EditorGUILayout.ToggleLeft("Livre: deitar a peça na superfície (segue a inclinação)", alignToSurface);
            wallsFaceEdge = EditorGUILayout.ToggleLeft("Paredes viram sozinhas para a borda do piso", wallsFaceEdge);
            connect = EditorGUILayout.ToggleLeft("Módulos do Worlds ligam pelas bocas (corredor, hub, pod, ponte)", connect);
            if (showMirror) mirrorOnPlace = EditorGUILayout.ToggleLeft("Espelhar ao pôr (lado oposto, X = 0)", mirrorOnPlace);
            if (GUILayout.Button("Zerar giro")) rot = Quaternion.identity;
        }
    }
}
