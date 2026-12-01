using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Estacoes grandes com estaleiro, uma por setor (pedido do autor, 2026-11-28), montadas com os modulos do
    // POLYGON Sci-Fi Worlds pelo mesmo caminho do Station Builder (pecas marcadas, fonte editavel em Built/Source e
    // prefab em Built/). Referencia: o Entreposto Federal de Carga do autor:
    //   - todos os modulos com o piso na mesma altura (o pivo das pecas Pod e o piso);
    //   - eclusa (Air_Lock_02) entre os modulos, entrando ~1,5 m no hub octogonal e ~2 m no domo;
    //   - pontes (Bridge_01, 10 m) saindo da ponta ou do lado do habitat, com arcos (Corridor_Round_Support_01);
    //   - plataforma de pouso encostada na ponta da ponte, um pouco acima do piso.
    // Planta: domo no centro (Research_05 em cima e de cabeca para baixo: uma esfera), braços em cruz. Cada braco:
    // eclusa, habitat, eclusa, hub octogonal (as vezes em torre), eclusa, habitat, pontes e plataforma na ponta;
    // plataformas nos lados dos habitats quando cabem (sem encostar em outra plataforma nem nos modulos).
    // Cores da corporacao e o nosso casco (HullDetail) entram no StationBuild.Save.
    //   -executeMethod PulseFactor.EditorTools.WorldsStationFactory.GenerateAll
    public static class WorldsStationFactory
    {
        public struct Spec
        {
            public string id, corp;
            public int arms;      // 3 ou 4
            public int bigPads;   // plataformas M/G nas pontas dos bracos
            public int towers;    // hubs em torre
            public int seed;
            public bool wrecked;  // estacao tomada pelos piratas e largada aos pedacos (Glacio)
        }

        public static readonly Spec[] Stations =
        {
            new() { id = "aster_federal_station", corp = "federation", arms = 4, bigPads = 2, towers = 2, seed = 11 },
            new() { id = "luna_nova_station", corp = "nova", arms = 4, bigPads = 1, towers = 1, seed = 12 },
            new() { id = "venera_magna_station", corp = "magna", arms = 4, bigPads = 2, towers = 1, seed = 13 },
            new() { id = "nymora_nova_station", corp = "nova", arms = 3, bigPads = 1, towers = 2, seed = 14 },
            // Mapa do autor (2026-11-30). Provisorias: o autor vai refazer todas a mao no Station Builder.
            new() { id = "centaurus_atlas_station", corp = "atlas", arms = 4, bigPads = 2, towers = 1, seed = 15 },  // Alpha Legion
            new() { id = "glacio_magna_station", corp = "magna", arms = 4, bigPads = 2, towers = 2, seed = 21 },     // Aksel
            new() { id = "nulus_atlas_station", corp = "atlas", arms = 3, bigPads = 1, towers = 2, seed = 20 },      // Bravo Legion
            // O Refugio de Kessel era uma estacao comum, foi tomado pelos Rogue$ e hoje e uma carcaca remendada com
            // sucata (2026-11-30: mudou de Glacio para o Cinturao Interno).
            new() { id = "kessel_den", corp = "pirates", arms = 3, bigPads = 1, towers = 1, seed = 19, wrecked = true },
            new() { id = "nulus_federal_station", corp = "federation", arms = 3, bigPads = 1, towers = 2, seed = 18 }, // Frontier
        };

        public static bool Has(string id) => Stations.Any(s => s.id == id);
        public static bool HasShipyard(string id) => Stations.Any(s => s.id == id && !s.wrecked);

        // Editadas a mao pelo autor no Station Builder: o "overwrite" nao mexe nelas (2026-11-28: luzes e paineis
        // tortos no Refugio de Kessel). Para refazer uma delas do zero, tire daqui.
        public static readonly string[] HandEdited = { "kessel_den" };

        [MenuItem("PulseFactor/Generate Worlds Stations (overwrite)")]
        public static void GenerateAll()
        {
            foreach (var s in Stations)
                if (!HandEdited.Contains(s.id)) Build(s);
            AssetDatabase.SaveAssets();
        }

        // So as que ainda nao existem (o autor pode ter editado e salvo uma no Station Builder).
        public static void EnsureAll()
        {
            if (!AssetDatabase.IsValidFolder(StationBuild.WorldsPack)) return;
            foreach (var s in Stations)
                if (!File.Exists(StationBuild.PrefabFor(s.id))) Build(s);
        }

        // ---------- Montagem ----------

        const string W = "station:worlds:";
        const float Floor = 0f, PadTop = 0.6f;
        const float CoreDoor = 14.7f;    // raio da porta do domo (Research_05)
        const float HubDoor = 7.5f;      // raio da porta do hub octogonal (Research_03)
        const float AirLock = 2.76f, Hab = 20f, HabHalfWidth = 5.18f, Bridge = 10f;
        const float PadP = 48f, PadMG = 84f, PadOverlap = 1.3f, Clear = 6f;

        public static StationBuild.Report Build(Spec spec)
        {
            var palette = StationBuild.Palette();
            BuilderCore.Register(palette);
            var root = new GameObject("StationBuilderRoot");
            BuilderCore.Parts(root);
            var b = new Builder(root, spec);
            b.Layout();
            int old = StationBuild.ThemeIndex;
            // Carcaca pirata: tema "pirates" (ferrugem e chapa encardida).
            StationBuild.ThemeIndex = System.Array.FindIndex(CorpStationFactory.Themes, t => t.id == spec.corp) + 1;
            var report = StationBuild.Save(root, spec.id);
            StationBuild.ThemeIndex = old;
            Object.DestroyImmediate(root);
            Debug.Log($"[WorldsStations] {spec.id}: {b.padsP} P + {b.padsMG} M/G · {report}");
            return report;
        }

        class Builder
        {
            readonly GameObject root;
            readonly Spec spec;
            readonly System.Random rng;
            readonly List<Rect> used = new(); // pegadas no plano XZ (modulos, pontes, plataformas)
            public int padsP, padsMG;

            public Builder(GameObject root, Spec spec)
            {
                this.root = root;
                this.spec = spec;
                rng = new System.Random(spec.seed);
            }

            GameObject Put(string item, Vector3 pos, Quaternion rot)
            {
                if (!BuilderCore.Registry.TryGetValue(item, out var it)) { Debug.LogWarning("[WorldsStations] falta a peca " + item); return null; }
                var go = BuilderCore.Spawn(it, root, pos);
                if (!go) return null;
                go.transform.rotation = rot * it.rotation;
                go.transform.position = pos;
                return go;
            }

            static Quaternion Yaw(float y) => Quaternion.Euler(0f, y, 0f);

            // Moldura de anuncio do Worlds com o ciclo escolhido (AdBoard); na carcaca, sempre o pirata.
            GameObject Ad(string frame, string cycle, Vector3 pos, Quaternion rot)
            {
                var go = Put("station:adworlds:SM_Prop_Billboard_" + frame, pos, rot);
                AdBoards.SetCycle(go, spec.wrecked ? "pirates" : cycle);
                return go;
            }

            // Ciclos dos postes: a corporacao dona, comida e bebida, naves a venda, avisos de seguranca.
            string PoleCycle(int i) => (i % 4) switch { 0 => spec.corp, 1 => "commerce", 2 => "ships", _ => "safety" };

            // Ponto no braco: "along" na direcao do braco, "side" para o lado (direita do braco).
            static Vector3 At(float yaw, float along, float side, float y) => Yaw(yaw) * new Vector3(side, y, along);

            static Rect Foot(float yaw, float a0, float a1, float s0, float s1)
            {
                var p = new[] { At(yaw, a0, s0, 0f), At(yaw, a1, s1, 0f), At(yaw, a0, s1, 0f), At(yaw, a1, s0, 0f) };
                return Rect.MinMaxRect(p.Min(v => v.x), p.Min(v => v.z), p.Max(v => v.x), p.Max(v => v.z));
            }

            bool Free(Rect r) => !used.Any(u => u.Overlaps(new Rect(r.x - Clear, r.y - Clear, r.width + 2 * Clear, r.height + 2 * Clear)));

            public void Layout()
            {
                // Domo central: Research_05 em pe e outro de cabeca para baixo no mesmo ponto (esfera).
                Put(W + "SM_Bld_Pod_Research_05", new Vector3(0f, Floor - 0.3f, 0f), Yaw(90f));
                Put(W + "SM_Bld_Pod_Research_05", new Vector3(0f, Floor - 0.3f, 0f), Quaternion.Euler(0f, 90f, 180f));
                used.Add(Rect.MinMaxRect(-20f, -20f, 20f, 20f));

                float start = rng.Next(4) * 90f;
                int brokenArm = spec.wrecked ? rng.Next(spec.arms) : -1;
                var yaws = Enumerable.Range(0, spec.arms).Select(i => start + i * 90f).ToList();
                var ends = new List<(float yaw, float at)>();
                var sides = new List<(float yaw, float center, float dir)>();
                // Cada estacao sorteia quais bracos tem torre e quais pontas levam a plataforma M/G.
                var towerArms = Enumerable.Range(0, yaws.Count).OrderBy(_ => rng.Next()).Take(spec.towers).ToHashSet();
                for (int i = 0; i < yaws.Count; i++)
                {
                    float yaw = yaws[i];
                    float c = CoreDoor;
                    Put(W + "SM_Bld_Pod_Air_Lock_02", At(yaw, c, 0f, Floor), Yaw(yaw)); c += AirLock;
                    float hab1 = c + Hab / 2f;
                    Put(W + "SM_Bld_Pod_Hab_Large_01", At(yaw, hab1, 0f, Floor), Yaw(yaw - 90f)); c += Hab;
                    Put(W + "SM_Bld_Pod_Air_Lock_02", At(yaw, c, 0f, Floor), Yaw(yaw)); c += AirLock;
                    float hub = c + HubDoor;
                    Hub(yaw, hub, towerArms.Contains(i), i); c = hub + HubDoor;
                    // Carcaca: o braco quebrado termina no hub; o resto do habitat flutua solto, torto, mais adiante.
                    if (i == brokenArm)
                    {
                        BrokenArm(yaw, c);
                        used.Add(Foot(yaw, CoreDoor, c + 42f, -14f, 14f));
                        sides.Add((yaw, hab1, -1f));
                        sides.Add((yaw, hab1, 1f));
                    }
                    else
                    {
                        Put(W + "SM_Bld_Pod_Air_Lock_02", At(yaw, c, 0f, Floor), Yaw(yaw)); c += AirLock;
                        float hab2 = c + Hab / 2f;
                        Put(W + "SM_Bld_Pod_Hab_Large_01", At(yaw, hab2, 0f, Floor), Yaw(yaw - 90f)); c += Hab;
                        used.Add(Foot(yaw, CoreDoor, c, -9f, 9f));
                        ends.Add((yaw, c));
                        sides.Add((yaw, hab2, 1f));
                        sides.Add((yaw, hab1, -1f));
                        sides.Add((yaw, hab2, -1f));
                        sides.Add((yaw, hab1, 1f));
                        if (spec.wrecked) Junk(At(yaw, hab2, 0f, Floor + 5.7f), yaw); // sucata amontoada no teto
                    }
                    // Enfeite: poste de anuncio giratorio no teto do primeiro habitat.
                    Ad(i % 2 == 0 ? "09" : "10", PoleCycle(i), At(yaw, hab1, 0f, Floor + 5.7f), Yaw(yaw));
                }

                // Plataformas nas pontas: as M/G primeiro (as maiores), depois as P.
                int big = spec.bigPads;
                foreach (var (yaw, at) in ends.OrderBy(_ => rng.Next()).ToList()) EndPad(yaw, at, big-- > 0);
                // Lados dos habitats, onde couber (uma P cada).
                foreach (var (yaw, center, dir) in sides) SidePad(yaw, center, dir);
                if (spec.wrecked) Debris();
            }

            // ---------- Carcaca pirata (Glacio) ----------

            // Ponta do braco arrancada: estrutura retorcida e canos soltos na boca do hub e o habitat solto, torto,
            // flutuando mais adiante.
            void BrokenArm(float yaw, float at)
            {
                Scaled("station:poly:SM_Env_Debris_Structure_01", At(yaw, at + 3f, 0f, Floor + 2f), Quaternion.Euler(70f, yaw + 20f, 10f), 2.5f);
                Scaled("station:poly:SM_Env_Debris_Pipe_01", At(yaw, at + 6f, 2f, Floor + 1f), Quaternion.Euler(10f, yaw + 35f, 25f), 2.5f);
                var hab = Put(W + "SM_Bld_Pod_Hab_Large_01", At(yaw, at + 24f, 3f, Floor - 2.5f), Yaw(yaw - 90f));
                if (hab) hab.transform.rotation = Quaternion.Euler(11f, yaw - 74f, 9f);
                Scaled("station:poly:SM_Env_Debris_Structure_02", At(yaw, at + 40f, -3f, Floor - 4f), Quaternion.Euler(-8f, yaw + 160f, 64f), 3f);
                Scaled("station:poly:SM_Env_Debris_Shell_03", At(yaw, at + 14f, -6f, Floor + 6f), Quaternion.Euler(30f, yaw, 80f), 5f);
            }

            GameObject Scaled(string item, Vector3 pos, Quaternion rot, float scale)
            {
                var go = Put(item, pos, rot);
                if (go) go.transform.localScale *= scale;
                return go;
            }

            // Sucata no teto (pilha e um pedaco grande), remendos dos piratas.
            void Junk(Vector3 roof, float yaw)
            {
                Scaled(W + $"SM_Prop_Scav_Scrap_Pile_0{1 + rng.Next(4)}", roof, Yaw(yaw + rng.Next(360)), 0.35f); // a pilha tem 27 m
                Put(W + $"SM_Prop_Scav_Scrap_{10 + rng.Next(40)}", roof + Yaw(yaw) * new Vector3(2.5f, 0f, 5f), Yaw(rng.Next(360)));
            }

            // Destrocos de nave e de estrutura em volta (POLYGON Sci-Fi Space e Worlds), longe das plataformas e da
            // coluna de aproximacao delas.
            void Debris()
            {
                string[] big =
                {
                    "station:poly:SM_Env_Debris_Shell_01", "station:poly:SM_Env_Debris_Shell_02", "station:poly:SM_Env_Debris_Shell_03",
                    "station:poly:SM_Env_Debris_Shell_04", "station:poly:SM_Env_Debris_Shell_05", "station:poly:SM_Env_Debris_Shell_06",
                    "station:poly:SM_Env_Debris_Shell_07", "station:poly:SM_Env_Debris_Shell_08", "station:poly:SM_Env_Debris_Structure_01",
                    "station:poly:SM_Env_Debris_Structure_02", "station:poly:SM_Env_Debris_Structure_03", "station:poly:SM_Env_Debris_Pipe_01",
                };
                // Ao fundo, o casco de uma nave que nao escapou (os destrocos do Worlds sao naves caidas de 300-400 m).
                Scaled(W + "SM_Bld_Scav_Wreckage_01", Yaw(rng.Next(360)) * new Vector3(0f, -70f, 330f), Quaternion.Euler(18f, rng.Next(360), 25f), 0.45f);
                int placed = 0;
                for (int tries = 0; tries < 400 && placed < 30; tries++)
                {
                    float a = (float)rng.NextDouble() * 360f, d = 80f + (float)rng.NextDouble() * 120f;
                    var p = Yaw(a) * new Vector3(0f, 0f, d) + Vector3.up * (-35f + (float)rng.NextDouble() * 55f);
                    var foot = new Rect(p.x - 10f, p.z - 10f, 20f, 20f);
                    if (used.Any(u => u.Overlaps(foot))) continue;
                    var go = Put(big[rng.Next(big.Length)], p, Quaternion.Euler(rng.Next(360), rng.Next(360), rng.Next(360)));
                    if (!go) continue;
                    // Os destrocos do Sci-Fi Space tem 1 a 6 m: em escala de estacao.
                    go.transform.localScale *= 3f + (float)rng.NextDouble() * 3f;
                    placed++;
                }
                Debug.Log($"[WorldsStations] {spec.id}: {placed} destrocos");
            }

            // Hub octogonal; em torre: mais um em cima, corredor vertical de 20 m e um terceiro no alto.
            void Hub(float yaw, float along, bool tower, int i)
            {
                var p = At(yaw, along, 0f, Floor);
                Put(W + "SM_Bld_Pod_Research_03", p, Yaw(yaw + 90f));
                Put(W + "SM_Bld_Pod_Research_03", p + Vector3.up * 6.4f, Yaw(yaw + 90f));
                if (tower)
                {
                    var down = Quaternion.Euler(90f, 0f, 0f); // corredor em pe (a boca sobe)
                    Put(W + "SM_Bld_Pod_Corridor_Round_01", p + new Vector3(0f, 10.6f, -1.61f), down);
                    Put(W + "SM_Bld_Pod_Corridor_Round_01", p + new Vector3(0f, 20.6f, -1.61f), down);
                    Put(W + "SM_Bld_Pod_Research_03", p + Vector3.up * 31.8f, Yaw(yaw + 90f));
                }
                else
                {
                    // Outdoor no teto, virado para o lado do braco: a corporacao dona ou comida e bebida.
                    Ad("Large_01", i % 2 == 0 ? spec.corp : "commerce", p + Vector3.up * 11.45f, Yaw(yaw + (i % 2 == 0 ? 90f : -90f)));
                }
            }

            // Pontes (10 m cada) de "from" para frente na direcao "dirYaw", com arcos na primeira e na ultima.
            void Bridges(Vector3 from, float dirYaw, int n)
            {
                var fwd = Yaw(dirYaw) * Vector3.forward;
                for (int k = 0; k < n; k++)
                    Put(W + "SM_Bld_Bridge_01", from + fwd * (k * Bridge), Yaw(dirYaw));
                Put(W + "SM_Bld_Pod_Corridor_Round_Support_01", from + fwd * 1f + Vector3.up * 1.7f, Yaw(dirYaw));
                Put(W + "SM_Bld_Pod_Corridor_Round_Support_01", from + fwd * (n * Bridge - 1f) + Vector3.up * 1.7f, Yaw(dirYaw));
            }

            void EndPad(float yaw, float at, bool big)
            {
                float size = big ? PadMG : PadP;
                int n = big ? 3 : 2;
                float near = at + n * Bridge - PadOverlap;
                var foot = Foot(yaw, near, near + size, -size / 2f, size / 2f);
                if (!Free(foot) && big) { EndPad(yaw, at, false); return; } // M/G nao coube: vira P
                if (!Free(foot)) return;
                Bridges(At(yaw, at, 0f, Floor), yaw, n);
                Put(big ? "station:gen:pad_mg" : "station:gen:pad_p", At(yaw, near + size / 2f, 0f, PadTop), Yaw(yaw));
                used.Add(foot);
                used.Add(Foot(yaw, at, near, -5f, 5f));
                if (big) padsMG++; else padsP++;
            }

            void SidePad(float yaw, float center, float dir)
            {
                const int n = 2;
                float near = HabHalfWidth - 0.2f + n * Bridge - PadOverlap;
                var foot = Foot(yaw, center - PadP / 2f, center + PadP / 2f, dir * near, dir * (near + PadP));
                var bridge = Foot(yaw, center - 5f, center + 5f, dir * HabHalfWidth, dir * near);
                if (!Free(foot)) return;
                float sideYaw = yaw + 90f * dir;
                Bridges(At(yaw, center, dir * (HabHalfWidth - 0.2f), Floor), sideYaw, n);
                Put("station:gen:pad_p", At(yaw, center, dir * (near + PadP / 2f), PadTop), Yaw(sideYaw));
                used.Add(foot);
                used.Add(bridge);
                padsP++;
            }
        }
    }
}
