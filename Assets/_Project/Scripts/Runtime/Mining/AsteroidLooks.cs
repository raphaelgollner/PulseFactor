using UnityEngine;

namespace PulseFactor
{
    // Visual dos asteroides: malha do kit em niveis de detalhe (perto -> longe) e material com GPU instancing.
    // Sem malhas (testes, kit ausente), os campos voltam para a esfera simples.
    public static class AsteroidLooks
    {
        public static Mesh[] Lods;          // do mais detalhado para o mais leve
        public static Material Material;

        // Altura na tela (fracao) abaixo da qual cada nivel cede para o proximo; o ultimo vira "sumido".
        static readonly float[] Transitions = { 0.09f, 0.025f, 0.003f };

        public static bool Ready => Lods != null && Lods.Length > 0 && Material;

        // Normaliza a malha: centro no pivo e diametro 1 (como a esfera primitiva).
        public static (Vector3 offset, float scale) Fit(Mesh mesh)
        {
            var b = mesh.bounds;
            float s = 1f / Mathf.Max(1e-3f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            return (-b.center * s, s);
        }

        // Filhos com cada nivel e um LODGroup na raiz (Unity escolhe o nivel e some com os pequenos).
        public static void Dress(GameObject root, bool shadows)
        {
            int n = Mathf.Min(Lods.Length, Transitions.Length);
            var lods = new LOD[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("LOD" + i);
                go.transform.SetParent(root.transform, false);
                var (offset, scale) = Fit(Lods[i]);
                go.transform.localPosition = offset;
                go.transform.localScale = Vector3.one * scale;
                go.AddComponent<MeshFilter>().sharedMesh = Lods[i];
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Material;
                r.shadowCastingMode = shadows && i == 0 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                lods[i] = new LOD(Transitions[i], new Renderer[] { r });
            }
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }
    }
}
