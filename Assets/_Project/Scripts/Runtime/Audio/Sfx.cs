using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Efeitos sonoros (Resources/Sfx, gerados por Docs/Audio/make_sfx.py). Tudo por nome; som que nao existe
    // e ignorado. Volumes (geral / efeitos / interface) ficam no PlayerPrefs.
    public static class Sfx
    {
        const string MasterKey = "pulse.vol.master", EffectsKey = "pulse.vol.sfx", UiKey = "pulse.vol.ui";
        const int Voices = 12;
        const float MinRepeat = 0.045f; // o mesmo som nao recomeca antes disso (gatling, raio continuo)

        static readonly Dictionary<string, AudioClip> clips = new();
        static readonly Dictionary<string, float> lastPlayed = new();
        static readonly List<AudioSource> voices = new();
        static AudioSource flat, ui;
        static GameObject host;
        static int next;
        static bool loaded;
        // Padrao (ALPHA 1): efeitos e interface em 75%. O volume geral saiu do menu e fica sempre em 100%.
        static float master = 1f, effects = 0.75f, uiVolume = 0.75f;

        public static float Master { get { Load(); return master; } set { Load(); master = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MasterKey, master); AudioListener.volume = Audible(master); } }
        public static float Effects { get { Load(); return effects; } set { Load(); effects = Mathf.Clamp01(value); PlayerPrefs.SetFloat(EffectsKey, effects); } }
        public static float Interface { get { Load(); return uiVolume; } set { Load(); uiVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(UiKey, uiVolume); } }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            master = 1f; // sem controle no menu: um valor antigo salvo nao pode prender o volume
            effects = PlayerPrefs.GetFloat(EffectsKey, effects);
            uiVolume = PlayerPrefs.GetFloat(UiKey, uiVolume);
            AudioListener.volume = Audible(master);
        }

        // Testes automaticos (Unity em batchmode) rodam sem som: o playtest nao assusta ninguem.
        static float Audible(float volume) => Application.isBatchMode ? 0f : volume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void MuteInBatchMode()
        {
            if (Application.isBatchMode) AudioListener.volume = 0f;
        }

        public static AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var clip)) return clip;
            clip = Resources.Load<AudioClip>("Sfx/" + name);
            clips[name] = clip;
            return clip;
        }

        static bool Ready()
        {
            if (!Application.isPlaying) return false; // testes de EditMode nao criam objetos de audio
            Load();
            if (host) return true;
            host = new GameObject("Sfx");
            Object.DontDestroyOnLoad(host);
            flat = Source("Flat", false);
            ui = Source("Ui", false);
            ui.ignoreListenerPause = true;
            voices.Clear();
            for (int i = 0; i < Voices; i++) voices.Add(Source("Voice" + i, true));
            return true;
        }

        static AudioSource Source(string name, bool spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(host.transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            Configure(s, spatial);
            return s;
        }

        static void Configure(AudioSource s, bool spatial, float maxDistance = 2500f)
        {
            s.spatialBlend = spatial ? 1f : 0f;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 25f;
            s.maxDistance = maxDistance;
        }

        static bool Throttled(string name)
        {
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(name, out float last) && now - last < MinRepeat) return true;
            lastPlayed[name] = now;
            return false;
        }

        // Som de interface (nao pausa com o jogo).
        public static void Ui(string name, float volume = 1f)
        {
            var clip = Clip(name);
            if (!clip || !Ready() || Throttled(name)) return;
            ui.PlayOneShot(clip, volume * uiVolume);
        }

        // Falha de sinal (estacoes piratas, 2026-11-28): sorteia Glitch_01..03.
        public static string GlitchName() => "Glitch_0" + UnityEngine.Random.Range(1, 4);

        // Som "na cabeca" do jogador (a propria nave).
        public static void Play(string name, float volume = 1f, float pitch = 1f)
        {
            var clip = Clip(name);
            if (!clip || !Ready() || Throttled(name)) return;
            if (Mathf.Approximately(pitch, 1f)) { flat.PlayOneShot(clip, volume * effects); return; }
            var v = Voice();
            v.spatialBlend = 0f;
            Fire(v, clip, volume, pitch);
        }

        // Som no mundo (outras naves, explosoes): cai com a distancia ate sumir em maxDistance.
        public static void PlayAt(string name, Vector3 position, float volume = 1f, float pitch = 1f, float maxDistance = 2500f)
        {
            var clip = Clip(name);
            if (!clip || !Ready() || Throttled(name)) return;
            var v = Voice();
            Configure(v, true, maxDistance);
            v.transform.position = position;
            Fire(v, clip, volume, pitch);
        }

        static AudioSource Voice()
        {
            next = (next + 1) % voices.Count;
            return voices[next];
        }

        static void Fire(AudioSource v, AudioClip clip, float volume, float pitch)
        {
            v.Stop();
            v.clip = clip;
            v.pitch = pitch;
            v.volume = volume * effects;
            v.Play();
        }

        // Fonte em loop presa a um objeto (motor, raio); comeca muda e quem criou controla volume e tom.
        public static AudioSource Loop(GameObject owner, string name, bool spatial)
        {
            var clip = Clip(name);
            if (!clip || !Application.isPlaying) return null;
            Load();
            var s = owner.AddComponent<AudioSource>();
            s.playOnAwake = false;
            Configure(s, spatial);
            s.clip = clip;
            s.loop = true;
            s.volume = 0f;
            s.Play();
            return s;
        }

        // Volume de um loop ja multiplicado pelo volume de efeitos.
        public static void SetLoop(AudioSource s, float volume, float pitch = 1f)
        {
            if (!s) return;
            s.volume = volume * effects;
            s.pitch = pitch;
        }
    }
}
