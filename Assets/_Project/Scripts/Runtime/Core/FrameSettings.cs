using UnityEngine;

namespace PulseFactor
{
    // Taxa da fisica (60 ou 120 Hz) e limite de quadros (60, 120 ou livre), escolhidos no menu F9 e lembrados.
    public static class FrameSettings
    {
        const string PhysicsKey = "pulse.physics_hz", FpsKey = "pulse.fps_cap";
        public static readonly int[] PhysicsRates = { 60, 120 };
        public static readonly int[] FpsCaps = { 60, 120, 0 }; // 0 = livre

        public static int PhysicsHz
        {
            get => PlayerPrefs.GetInt(PhysicsKey, 60);
            set { PlayerPrefs.SetInt(PhysicsKey, value); Apply(); }
        }

        public static int FpsCap
        {
            get => PlayerPrefs.GetInt(FpsKey, 60);
            set { PlayerPrefs.SetInt(FpsKey, value); Apply(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Apply()
        {
            Time.fixedDeltaTime = 1f / Mathf.Clamp(PhysicsHz, 30, 240);
            int cap = Application.isBatchMode ? 0 : FpsCap; // testes automaticos rodam sem limite
            // Com limite, o vsync sai (senao ele manda); livre: segue o vsync das configuracoes de qualidade.
            if (cap > 0) QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = cap > 0 ? cap : -1;
        }
    }
}
