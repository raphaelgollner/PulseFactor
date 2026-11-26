using UnityEngine;

namespace PulseFactor
{
    // Taxa da fisica (60 ou 120 Hz) e limite de quadros (60, 120 ou livre), escolhidos no menu F9 e lembrados.
    public static class FrameSettings
    {
        const string PhysicsKey = "pulse.physics_hz", FpsKey = "pulse.fps_cap", VSyncKey = "pulse.vsync";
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

        // VSync (configuracoes > grafico, ALPHA 1): ligado, o monitor dita o ritmo e a trava de FPS nao vale.
        public static bool VSync
        {
            get => PlayerPrefs.GetInt(VSyncKey, 0) == 1;
            set { PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0); Apply(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Apply()
        {
            Time.fixedDeltaTime = 1f / Mathf.Clamp(PhysicsHz, 30, 240);
            bool batch = Application.isBatchMode; // testes automaticos rodam sem limite e sem vsync
            int cap = batch ? 0 : FpsCap;
            QualitySettings.vSyncCount = !batch && VSync ? 1 : 0;
            Application.targetFrameRate = cap > 0 ? cap : -1;
        }
    }
}
