using UnityEngine;

namespace PulseFactor
{
    // Luz de navegacao na ponta da asa (pedido do autor, 2026-11-26): a cada 3 s da um lampejo, alternando
    // vermelho e amarelo; as duas asas ficam sempre com cores trocadas. Brilho + luz pontual curta.
    public class NavLight : MonoBehaviour
    {
        public const float Period = 3f, Flash = 0.35f;
        static readonly Color Red = new(1f, 0.12f, 0.08f), Yellow = new(1f, 0.75f, 0.1f);
        static readonly int ColorId = Shader.PropertyToID("_Color"), CoreId = Shader.PropertyToID("_Core"),
            IntensityId = Shader.PropertyToID("_Intensity");
        static Material material;

        public int Index; // 0 e 1: comecam com cores opostas
        float offset;
        MeshRenderer glow;
        Light lamp;
        MaterialPropertyBlock mpb;

        public static NavLight Add(Transform marker, int index)
        {
            var nav = marker.gameObject.AddComponent<NavLight>();
            nav.Index = index;
            return nav;
        }

        void Start()
        {
            offset = (transform.root.GetInstanceID() & 0xff) / 255f * Period; // naves diferentes nao piscam juntas
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediate(quad.GetComponent<Collider>()); // colisor concavo sob corpo dinamico da erro no mesmo quadro
            quad.name = "NavGlow";
            quad.layer = gameObject.layer; // no palco do estaleiro fica na camada dele
            quad.transform.SetParent(transform, false);
            quad.transform.localScale = Vector3.one * 1.6f;
            glow = quad.GetComponent<MeshRenderer>();
            glow.sharedMaterial = Material();
            glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow.receiveShadows = false;
            lamp = gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 6f;
            lamp.shadows = LightShadows.None;
            mpb = new MaterialPropertyBlock();
        }

        void Update()
        {
            if (!glow) return;
            float t = Time.time + offset;
            int cycle = Mathf.FloorToInt(t / Period);
            float phase = t - cycle * Period;
            float k = phase < Flash ? Mathf.Sin(phase / Flash * Mathf.PI) : 0f;
            var color = (cycle + Index) % 2 == 0 ? Red : Yellow;
            glow.enabled = k > 0.001f;
            lamp.enabled = glow.enabled;
            if (!glow.enabled) return;
            mpb.SetColor(ColorId, color);
            mpb.SetColor(CoreId, Color.Lerp(color, Color.white, 0.6f));
            mpb.SetFloat(IntensityId, 2.5f * k);
            glow.SetPropertyBlock(mpb);
            lamp.color = color;
            lamp.intensity = 2f * k;
        }

        static Material Material()
        {
            if (material) return material;
            var shader = Resources.Load<Shader>("ThrusterGlow");
            material = new Material(shader ? shader : Shader.Find("Sprites/Default"));
            material.SetFloat("_Rays", 0f);
            material.SetFloat("_Facing", 0f);
            return material;
        }
    }
}
