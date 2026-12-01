using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PulseFactor
{
    // Naves de modelo inteiro (prefabs em Prefabs/Ships, montados com o kit): prepara a instancia para o jogo.
    // O kit modela o nariz em -Z (o jogo usa +Z), entao o modelo entra girado 180 graus.
    // Marcadores lidos pelo nome: Hardpoint*, Thruster*, EyePoint (opcional).
    // Telas: Painel_* > Screen (5 telas) ou Cockpit_Tech_01 > Screen_A..D (Hulker, 4 telas).
    public static class ShipModelSetup
    {
        const string Hardpoint = "hardpoint";

        // Scripts do kit que so animam o visual; o resto (portas, pilotos do kit) sai.
        static readonly HashSet<string> KeptScripts = new() { "Turn_Move", "ScrollTexture", "LedFlash", "AnimateSpriteSheet", "BeaconSpin", "CabinLight", "AdScreen", "HangarDoor", "Billboard", "Spin", "GatePulse" };

        static readonly Dictionary<string, string> PanelKinds = new()
        {
            ["Painel_Inferior_Central"] = "Center",
            ["Painel_Inferior_Esquerdo"] = "Left",
            ["Painel_Inferior_Direito"] = "Right",
            ["Painel_Superior_Esquerdo"] = "TopLeft",
            ["Painel_Superior_Direito"] = "TopRight",
            // Cabines novas (2026-11-22): tres telas, central 19:8 e laterais 2:1.
            ["Painel_Central"] = "Center",
            ["Painel_Esquerdo"] = "Left",
            ["Painel_Direito"] = "Right",
        };

        // A = esquerda do piloto. Sem tela para o painel de sistema.
        static readonly Dictionary<string, string> FourScreenKinds = new()
        {
            ["Screen_A"] = "Left", ["Screen_B"] = "Center", ["Screen_C"] = "TopLeft", ["Screen_D"] = "Right",
        };

        // Instancia sem rodar Awake/OnEnable dos scripts do kit; sem colisores (a nave usa uma caixa so) e sem audio.
        public static GameObject SpawnClean(GameObject prefab, Transform parent)
        {
            var holder = new GameObject("SpawnHolder");
            holder.SetActive(false);
            var go = Object.Instantiate(prefab, holder.transform, false);
            go.SetActive(true);
            StripScripts(go);
            foreach (var joint in go.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(joint);
            foreach (var body in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            foreach (var collider in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (var audio in go.GetComponentsInChildren<AudioSource>(true)) audio.mute = true;
            go.transform.SetParent(parent, false);
            Object.Destroy(holder);
            return go;
        }

        // Tira os scripts do kit que nao sao so visuais (portas, pilotos, controles com o input antigo).
        public static void StripScripts(GameObject go)
        {
            foreach (var script in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (script && !KeptScripts.Contains(script.GetType().Name)) Object.DestroyImmediate(script);
        }

        public static int CountHardpoints(GameObject prefab) => Mounts(prefab.transform).Count;

        // Encaixes de arma (2026-11-27): com Hardpoint_Indicator na nave (posto a mao pelo autor), so eles contam;
        // sem nenhum, os marcadores antigos Hardpoint*. So o objeto de cima de cada marcador (nao os filhos).
        public static List<Transform> Mounts(Transform root)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            bool indicators = Array.Exists(all, t => t.name.StartsWith(WeaponRules.IndicatorName, StringComparison.OrdinalIgnoreCase));
            var list = new List<Transform>();
            foreach (var t in all)
            {
                bool match = indicators ? t.name.StartsWith(WeaponRules.IndicatorName, StringComparison.OrdinalIgnoreCase)
                                        : t.name.StartsWith(Hardpoint, StringComparison.OrdinalIgnoreCase);
                if (!match) continue;
                bool nested = false;
                for (var p = t.parent; p && p != root; p = p.parent)
                    if (p.name.StartsWith(Hardpoint, StringComparison.OrdinalIgnoreCase)) { nested = true; break; }
                if (!nested) list.Add(t);
            }
            return list;
        }

        // Tamanho de cada encaixe: "_M" ou "_P" no nome manda; sem isso, P na nave P e M nas naves M e G.
        public static DockSize[] HardpointSizes(GameObject prefab, DockSize shipSize)
        {
            var mounts = Mounts(prefab.transform);
            var sizes = new DockSize[mounts.Count];
            for (int i = 0; i < mounts.Count; i++)
            {
                var parts = mounts[i].name.ToUpperInvariant().Split('_', ' ', '(', ')');
                bool m = Array.IndexOf(parts, "M") >= 0, p = Array.IndexOf(parts, "P") >= 0;
                sizes[i] = shipSize == DockSize.P ? DockSize.P : m ? DockSize.M : p ? DockSize.P : DockSize.M;
            }
            return sizes;
        }

        public static void Build(AssembledShip ship, ShipBlueprint bp)
        {
            var body = SpawnClean(bp.body.prefab, ship.transform).transform;
            body.name = "Body";
            body.localRotation = Quaternion.Euler(0f, 180f, 0f);
            ship.Body = body;
            ship.Cockpit = ship.Tail = ship.WingL = ship.WingR = null;

            var all = body.GetComponentsInChildren<Transform>(true);
            int navLights = 0;
            ship.WeaponMounts.AddRange(Mounts(body));
            foreach (var t in all)
            {
                if (t.name.StartsWith(Hardpoint, StringComparison.OrdinalIgnoreCase)) continue;
                else if (t.name.StartsWith("Thruster", StringComparison.OrdinalIgnoreCase)) ship.Thrusters.Add(t);
                else if (t.name == "EyePoint") ship.EyePoint = t;
                else if (t.name.StartsWith("NavLight")) NavLight.Add(t, navLights++);
                else if (t.name.StartsWith("Terminal_"))
                {
                    var screen = t.Find("Screen");
                    if (screen && screen.TryGetComponent<MeshRenderer>(out var r)) ship.Terminals.Add((t.name.Substring(9), r));
                }
            }
            if (ship.Thrusters.Count == 0) AddThrustersFromReactors(ship, body);
            BuildScreens(ship, body, all);
            FixSides(ship, "Left", "Right");
            FixSides(ship, "TopLeft", "TopRight");
            if (!ship.EyePoint) AddEyePoint(ship, body, all);
            DropUpperScreens(ship, all);
            ClearCockpitView(ship, body);
            if (bp.paint != null) Tint(body, bp.paint.body.primary, bp.paint.body.secondary);
        }

        // Prefab sem marcador Thruster: usa a traseira dos reatores do modelo; sem reatores, a traseira da nave.
        static void AddThrustersFromReactors(AssembledShip ship, Transform body)
        {
            int n = 0;
            foreach (var r in body.GetComponentsInChildren<MeshRenderer>(true))
            {
                var name = r.name;
                if (name.IndexOf("Reactor", StringComparison.OrdinalIgnoreCase) < 0 || name.IndexOf("Support", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                var b = r.bounds;
                ship.Thrusters.Add(Marker(body, "Thruster_Auto" + n++, new Vector3(b.center.x, b.center.y, b.min.z)));
            }
            if (n > 0) return;
            var all = BoundsOf(body);
            ship.Thrusters.Add(Marker(body, "Thruster_Auto", new Vector3(all.center.x, all.center.y, all.min.z)));
        }

        static Transform Marker(Transform parent, string name, Vector3 worldPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = worldPos;
            return t;
        }

        static Bounds BoundsOf(Transform root)
        {
            var b = new Bounds(root.position, Vector3.zero);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) b.Encapsulate(r.bounds);
            return b;
        }

        static void BuildScreens(AssembledShip ship, Transform body, Transform[] all)
        {
            foreach (var t in all)
            {
                if (PanelKinds.TryGetValue(t.name, out var kind))
                {
                    foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                        if (r.name == "Screen") { ship.ScreenMounts.Add(Mount(ship, body, r, kind)); break; }
                }
                else if (FourScreenKinds.TryGetValue(t.name, out var four) && t.parent && t.parent.name.StartsWith("Cockpit_Tech_01"))
                {
                    if (t.TryGetComponent<MeshRenderer>(out var r)) ship.ScreenMounts.Add(Mount(ship, body, r, four));
                }
            }
        }

        // Esquerda e direita do piloto (nariz em +Z): se a tela "Left" estiver a direita da "Right", troca os nomes.
        static void FixSides(AssembledShip ship, string left, string right)
        {
            var l = ship.ScreenMounts.Find(m => m && m.name == "ScreenMount_" + left);
            var r = ship.ScreenMounts.Find(m => m && m.name == "ScreenMount_" + right);
            if (!l || !r) return;
            float xl = ship.transform.InverseTransformPoint(l.position).x;
            float xr = ship.transform.InverseTransformPoint(r.position).x;
            if (xl <= xr) return;
            l.name = "ScreenMount_" + right;
            r.name = "ScreenMount_" + left;
        }

        // Quad do nosso painel exatamente sobre a tela modelada; a tela original deixa de ser desenhada.
        static Transform Mount(AssembledShip ship, Transform body, MeshRenderer screen, string kind)
        {
            var mesh = screen.GetComponent<MeshFilter>().sharedMesh;
            var b = mesh.bounds;
            var s = b.size;
            int thin = s.x <= s.y && s.x <= s.z ? 0 : s.y <= s.z ? 1 : 2;
            var axisA = thin == 0 ? new Vector3(0, s.y, 0) : new Vector3(s.x, 0, 0);
            var axisB = thin == 2 ? new Vector3(0, s.y, 0) : new Vector3(0, 0, s.z);
            var worldA = screen.transform.TransformVector(axisA);
            var worldB = screen.transform.TransformVector(axisB);

            var right = ship.transform.right;
            var up = ship.transform.up;
            bool aIsWidth = Mathf.Abs(Vector3.Dot(worldA.normalized, right)) >= Mathf.Abs(Vector3.Dot(worldB.normalized, right));
            var width = aIsWidth ? worldA : worldB;
            var height = aIsWidth ? worldB : worldA;
            if (Vector3.Dot(height, up) < 0f) height = -height;

            // A normal aponta para longe do piloto (para o nariz), como nos paineis antigos.
            var normal = Vector3.Cross(worldA, worldB).normalized;
            if (Vector3.Dot(normal, ship.transform.forward) < 0f) normal = -normal;

            var mount = new GameObject("ScreenMount_" + kind).transform;
            mount.SetParent(body, true);
            mount.SetPositionAndRotation(screen.transform.TransformPoint(b.center) - normal * 0.004f, Quaternion.LookRotation(normal, height));
            mount.localScale = new Vector3(width.magnitude, height.magnitude, 1f);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>()); // colisor concavo nao pode ficar sob corpo dinamico
            quad.name = "Display";
            quad.transform.SetParent(mount, false);
            screen.enabled = false;
            return mount;
        }

        const float CockpitPitch = 10f;  // graus para baixo: a frente da nave fica acima do centro da tela
        const float EyeAboveScreens = 1.5f; // acima das telas de cima, em vezes a distancia entre as linhas de telas
        const float RaiseWithoutUpperScreens = 0.3f;

        // Olho do piloto: acima da cadeira mais proxima do painel central; sem cadeira, recuado do painel.
        static void AddEyePoint(AssembledShip ship, Transform body, Transform[] all)
        {
            Transform center = ship.ScreenMounts.Find(m => m.name == "ScreenMount_Center");
            var forward = ship.transform.forward;
            var up = ship.transform.up;
            Vector3 eye;
            if (!center)
            {
                var b = BoundsOf(body);
                eye = b.center + forward * (b.extents.z * 0.8f) + up * (b.extents.y * 0.3f);
            }
            else
            {
                Transform chair = null;
                float best = 6f; // cadeira mais longe que isso e de outro compartimento
                foreach (var t in all)
                {
                    if (!t.name.StartsWith("P_Chair")) continue;
                    float d = Vector3.Distance(t.position, center.position);
                    if (d < best) { best = d; chair = t; }
                }
                float w = center.localScale.x;
                eye = chair
                    ? chair.position + up * (1.25f * chair.lossyScale.y)
                    : center.position - forward * (w * 2f) + up * (w * 0.6f);

                // Alto o bastante para enxergar por cima do console.
                var upper = ship.ScreenMounts.Find(m => m.name == "ScreenMount_TopRight") ?? ship.ScreenMounts.Find(m => m.name == "ScreenMount_TopLeft");
                float rows = upper ? Vector3.Dot(upper.position - center.position, up) : 0f;
                if (rows > 0.05f)
                {
                    float wanted = Vector3.Dot(upper.position - eye, up) + rows * EyeAboveScreens;
                    if (wanted > 0f) eye += up * wanted;
                }
                else eye += up * RaiseWithoutUpperScreens;
            }
            // Piloto sempre no eixo da nave.
            var local = ship.transform.InverseTransformPoint(eye);
            local.x = 0f;
            var marker = new GameObject("EyePoint").transform;
            marker.SetParent(body, false);
            marker.position = ship.transform.TransformPoint(local);
            marker.rotation = ship.transform.rotation;
            ship.EyePoint = marker;
            ship.EyePitchDeg = CockpitPitch;
        }

        // So tres telas em toda nave (2026-11-24): as de cima so servem para posicionar o olho do piloto e
        // depois saem; os paineis superiores do modelo somem e a tela original da Hulker (Screen_C) volta.
        static void DropUpperScreens(AssembledShip ship, Transform[] all)
        {
            for (int i = ship.ScreenMounts.Count - 1; i >= 0; i--)
            {
                var m = ship.ScreenMounts[i];
                if (!m || m.name is not ("ScreenMount_TopLeft" or "ScreenMount_TopRight")) continue;
                ship.ScreenMounts.RemoveAt(i);
                Object.Destroy(m.gameObject);
            }
            foreach (var t in all)
            {
                if (!t) continue;
                if (t.name.StartsWith("Painel_Superior")) t.gameObject.SetActive(false);
                else if (t.name == "Screen_C" && t.parent && t.parent.name.StartsWith("Cockpit_Tech_01") && t.TryGetComponent<MeshRenderer>(out var r)) r.enabled = true;
            }
        }

        const float CabinLightRange = 6f;
        const float CabinLightScale = 0.15f;
        // Visao de dentro: as luzes dos paineis ficam bem fracas e o vidro e registrado para sumir no cockpit.
        static void ClearCockpitView(AssembledShip ship, Transform body)
        {
            foreach (var light in body.GetComponentsInChildren<Light>(true))
            {
                if (light.GetComponent<CabinLight>()) { ship.AddCabinLight(light); continue; }
                if (Vector3.Distance(light.transform.position, ship.EyePoint.position) < CabinLightRange)
                    light.intensity *= CabinLightScale;
            }

            foreach (var r in body.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool glass = r.sharedMaterials.Length > 0;
                foreach (var m in r.sharedMaterials) glass &= IsTransparentLit(m);
                if (glass) ship.AddGlass(r);
            }
        }

        static bool IsTransparentLit(Material m) =>
            m && m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f && m.HasProperty("_Smoothness");

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly string[] Untinted = { "Screen", "Panel", "Glass", "Light", "Chair", "Holo", "Display", "Cockpit" };

        // Cor da nave: multiplica a textura do casco (o interior e as luzes ficam como estao).
        // Pecas da cor secundaria (asas, detalhes, antenas, trem de pouso), como a pintura de fabrica da Magna.
        static readonly string[] SecondaryParts = { "Wing", "Greeble", "Misc", "Antenna", "Detail", "LandingGear" };

        public static bool IsSecondary(string name)
        {
            foreach (var w in SecondaryParts) if (name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // Customizacao (2026-11-27): cor primaria no casco e secundaria nas pecas de detalhe.
        public static void Tint(Transform body, Color primary, Color secondary)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in body.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool skip = false;
                if (!r.name.StartsWith("SM_Veh_Part_"))
                foreach (var word in Untinted)
                    if (r.name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) { skip = true; break; }
                if (skip) continue;
                bool second = false;
                for (var t = r.transform; t && t != body && !second; t = t.parent) second = IsSecondary(t.name);
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColor, second ? secondary : primary);
                r.SetPropertyBlock(mpb);
            }
        }

        public static void Tint(Transform body, Color color)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in body.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Pecas de fora do pacote POLYGON (inclusive a cupula, opaca) levam a cor; a cabine POV nao.
                bool skip = false;
                if (!r.name.StartsWith("SM_Veh_Part_"))
                foreach (var word in Untinted)
                    if (r.name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) { skip = true; break; }
                if (skip) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColor, color);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
