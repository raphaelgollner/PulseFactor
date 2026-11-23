using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static PulseFactor.EditorTools.GeneratedBlockConventions;

namespace PulseFactor.EditorTools
{
    // Transforma <id>.glb + <id>.block.json (SpaceshipMaker) em prefab + materiais URP + BlockDef.
    // O GLB é lido pelo glTFast; as texturas são extraídas do próprio GLB para PNGs com o tipo certo
    // (normal map), e os materiais viram URP Lit (o jogo pinta por canal com _BaseColor).
    public static class GeneratedBlockImporter
    {
        public struct Result
        {
            public GameObject prefab;
            public BlockDef blockDef; // null em blocos capitais (C)
        }

        public static string MetaPathFor(string glbPath) => glbPath.Substring(0, glbPath.Length - ".glb".Length) + MetaSuffix;

        [MenuItem("PulseFactor/Reimportar blocos gerados")]
        public static void ReimportAll()
        {
            if (!AssetDatabase.IsValidFolder(SourceFolder)) { Debug.Log($"Nada em {SourceFolder}"); return; }
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("", new[] { SourceFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".glb") || !File.Exists(MetaPathFor(path))) continue;
                Import(path);
                n++;
            }
            Debug.Log($"SpaceshipMaker: {n} bloco(s) reimportado(s)");
        }

        public static Result Import(string glbPath)
        {
            var metaPath = MetaPathFor(glbPath);
            if (!File.Exists(metaPath)) throw new FileNotFoundException($"Falta {metaPath}");
            var meta = JsonUtility.FromJson<GeneratedBlockMeta>(File.ReadAllText(metaPath));
            if (string.IsNullOrEmpty(meta.id)) throw new InvalidDataException($"{metaPath}: sem id");

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (!model) throw new InvalidDataException($"{glbPath}: o glTFast não importou o GLB (pacote com.unity.cloud.gltfast instalado?)");

            var materials = BuildMaterials(glbPath, meta.id);

            var instance = Object.Instantiate(model);
            var node = GeneratedBlockProcessor.Find(instance.transform, meta.id) ?? instance.transform;
            if (node != instance.transform)
            {
                node.SetParent(null, true);
                Object.DestroyImmediate(instance);
            }
            node.name = meta.id;
            node.localPosition = Vector3.zero;
            node.localRotation = Quaternion.identity;
            node.localScale = Vector3.one;
            GeneratedBlockProcessor.Process(node.gameObject, materials);

            EnsureFolder(PrefabFolder);
            var prefabPath = $"{PrefabFolder}/{meta.id}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(node.gameObject, prefabPath); // mesmo caminho → mesmo GUID
            Object.DestroyImmediate(node.gameObject);

            BlockDef def = null;
            if (!meta.IsCapital) def = UpdateBlockDef(meta, prefab);
            AssetDatabase.SaveAssets();
            return new Result { prefab = prefab, blockDef = def };
        }

        // ------------------------------------------------------------------ BlockDef

        static BlockDef UpdateBlockDef(GeneratedBlockMeta meta, GameObject prefab)
        {
            EnsureFolder(DataFolder);
            var path = $"{DataFolder}/{meta.id}.asset";
            var def = AssetDatabase.LoadAssetAtPath<BlockDef>(path);
            bool created = !def;
            if (created) def = ScriptableObject.CreateInstance<BlockDef>();
            // só os campos que vêm do JSON; preço e outros ajustes manuais ficam como estão
            def.id = meta.id;
            def.type = meta.BlockType;
            def.size = meta.DockSize;
            def.originClass = meta.ShipClass;
            def.multiclass = meta.multiclass;
            def.hardpoints = meta.hardpoints;
            def.prefab = prefab;
            def.manufacturer = FindManufacturer(meta.manufacturer);
            if (def.type == BlockType.Body) def.classDef = FindClass(meta.ShipClass, meta.DockSize);
            if (created) AssetDatabase.CreateAsset(def, path);
            else EditorUtility.SetDirty(def);
            return def;
        }

        static ManufacturerDef FindManufacturer(string toolId)
        {
            if (string.IsNullOrEmpty(toolId)) return null;
            var id = ManufacturerId(toolId);
            return All<ManufacturerDef>().FirstOrDefault(m => m.id == id);
        }

        // Classe padrão do tamanho: "Class_<Classe>_<Tam>" ou "Class_<Classe>" com o mesmo dockSize; senão qualquer da classe.
        static ShipClassDef FindClass(ShipClass c, DockSize size)
        {
            var same = All<ShipClassDef>().Where(d => d.shipClass == c).ToList();
            return same.FirstOrDefault(d => d.dockSize == size && (d.name == $"Class_{c}_{size}" || d.name == $"Class_{c}"))
                ?? same.FirstOrDefault(d => d.dockSize == size)
                ?? same.FirstOrDefault(d => d.name == $"Class_{c}")
                ?? same.FirstOrDefault();
        }

        static IEnumerable<T> All<T>() where T : Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}").Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).Where(x => x);

        // ------------------------------------------------------------------ texturas e materiais

        static Dictionary<string, Material> BuildMaterials(string glbPath, string id)
        {
            var folder = $"{MaterialFolder}/{id}";
            EnsureFolder(folder);
            var images = GlbTextures.Read(glbPath);
            Texture2D Tex(string role, bool normal, bool clamp)
            {
                if (!images.TryGetValue(role, out var png)) return null;
                var path = $"{folder}/T_{id}_{role}.png";
                if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png))
                {
                    File.WriteAllBytes(path, png);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                var wrap = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (ti.textureType != type || ti.wrapMode != wrap || ti.alphaIsTransparency != clamp)
                {
                    ti.textureType = type;
                    ti.wrapMode = wrap;
                    ti.alphaIsTransparency = clamp;
                    ti.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            var detail = Tex(GlbTextures.Detail, false, false);
            var normalMap = Tex(GlbTextures.Normal, true, false);
            var emission = Tex(GlbTextures.Emission, false, false);
            var decal = Tex(GlbTextures.DecalAtlas, false, true);

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string ch, System.Action<Material> setup)
            {
                var path = $"{folder}/M_{id}_{ch}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool created = !m;
                if (created) m = new Material(lit);
                m.shader = lit;
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Metallic", 0.1f);
                m.SetFloat("_Smoothness", 0.3f);
                setup(m);
                if (created) AssetDatabase.CreateAsset(m, path);
                else EditorUtility.SetDirty(m);
                return m;
            }
            void Surface(Material m)
            {
                if (detail) m.SetTexture("_BaseMap", detail);
                if (normalMap) { m.SetTexture("_BumpMap", normalMap); m.EnableKeyword("_NORMALMAP"); }
            }
            var outp = new Dictionary<string, Material>();
            foreach (var ch in new[] { Primary, Secondary, Accent, Interior }) outp[ch] = Mat(ch, Surface);
            outp[Emissive] = Mat(Emissive, m =>
            {
                Surface(m);
                if (emission) m.SetTexture("_EmissionMap", emission);
                m.SetColor("_EmissionColor", Color.white);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            });
            outp[ChScreen] = Mat(ChScreen, m =>
            {
                m.SetColor("_BaseColor", new Color(0.04f, 0.06f, 0.07f));
                m.SetColor("_EmissionColor", new Color(0.02f, 0.08f, 0.06f));
                m.EnableKeyword("_EMISSION");
                m.SetFloat("_Smoothness", 0.8f);
            });
            outp[Decal] = Mat(Decal, m =>
            {
                if (decal) m.SetTexture("_BaseMap", decal);
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            });
            var glass = All<Material>().FirstOrDefault(m => m.name == CockpitGlassMaterial);
            if (glass) outp[ChGlass] = glass;
            return outp;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }

    // Reimporta sozinho quando um .glb/.block.json chega em Art/Generated (adiado para fora do import).
    public class GeneratedBlockPostprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            var glbs = new HashSet<string>();
            foreach (var p in imported)
            {
                if (!p.StartsWith(SourceFolder)) continue;
                if (p.EndsWith(".glb")) glbs.Add(p);
                else if (p.EndsWith(MetaSuffix)) glbs.Add(p.Substring(0, p.Length - MetaSuffix.Length) + ".glb");
            }
            if (glbs.Count == 0 || Application.isBatchMode) return; // testes/batch chamam Import diretamente
            EditorApplication.delayCall += () =>
            {
                foreach (var g in glbs)
                {
                    if (!File.Exists(g) || !File.Exists(GeneratedBlockImporter.MetaPathFor(g))) continue;
                    try { GeneratedBlockImporter.Import(g); }
                    catch (System.Exception e) { Debug.LogError($"SpaceshipMaker: falha ao importar {g}: {e.Message}"); }
                }
            };
        }
    }
}
