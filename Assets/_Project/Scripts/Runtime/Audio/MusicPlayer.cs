using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Musica (Resources/Music, faixas em loop). No menu: uma faixa so, em loop. No jogo: as outras em ordem
    // embaralhada, cada uma tocando 1 ou 2 voltas completas antes de passar para a proxima, com transicao
    // suave (uma sai enquanto a outra entra). Sobrevive a troca de cena e continua tocando no menu de pausa.
    public class MusicPlayer : MonoBehaviour
    {
        public const string MenuTrack = "10. Edge of the Galaxy (Loop)";
        const float FadeSeconds = 5f;
        const string VolumeKey = "pulse.vol.music";

        public enum Mode { None, Menu, Game }

        static MusicPlayer instance;
        static float volume = -1f;

        AudioSource[] sources;
        int active;
        float fade = 1f;          // 0..1 da transicao atual
        Mode mode;
        AudioClip[] playlist;
        int index = -1;
        double trackEnd;          // dspTime em que a faixa atual comeca a sair
        readonly System.Random rng = new();

        // Volume da musica (0..1), salvo nas preferencias; multiplica o volume geral do jogo.
        public static float Volume
        {
            get { if (volume < 0f) volume = PlayerPrefs.GetFloat(VolumeKey, 0.55f); return volume; }
            set { volume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(VolumeKey, volume); }
        }

        public static void Play(Mode mode)
        {
            if (!Application.isPlaying) return;
            if (!instance)
            {
                var go = new GameObject("Music");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<MusicPlayer>();
            }
            instance.SetMode(mode);
        }

        void Awake()
        {
            sources = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.ignoreListenerPause = true; // continua no menu de pausa
                s.volume = 0f;
                sources[i] = s;
            }
        }

        void SetMode(Mode m)
        {
            if (m == mode) return;
            mode = m;
            var all = Resources.LoadAll<AudioClip>("Music");
            if (all.Length == 0) return;
            if (m == Mode.Menu)
            {
                var menu = System.Array.Find(all, c => c.name == MenuTrack) ?? all[0];
                StartTrack(menu, loop: true);
                return;
            }
            // Jogo: todas menos a do menu, embaralhadas.
            var list = new List<AudioClip>();
            foreach (var c in all) if (c.name != MenuTrack) list.Add(c);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            playlist = list.Count > 0 ? list.ToArray() : all;
            index = -1;
            NextTrack();
        }

        void NextTrack()
        {
            index = (index + 1) % playlist.Length;
            StartTrack(playlist[index], loop: false);
        }

        // A faixa nova entra na outra fonte; a atual sai durante o mesmo tempo.
        void StartTrack(AudioClip clip, bool loop)
        {
            if (!clip) return;
            active = 1 - active;
            var s = sources[active];
            s.clip = clip;
            s.loop = true; // loop sempre: a troca e feita pelo tempo, nao pelo fim do clipe
            s.volume = 0f;
            s.Play();
            fade = 0f;
            int laps = loop ? int.MaxValue : 1 + rng.Next(2); // 1 ou 2 voltas
            trackEnd = loop ? double.MaxValue : AudioSettings.dspTime + clip.length * laps - FadeSeconds;
        }

        void Update()
        {
            if (sources == null) return;
            fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeSeconds);
            float k = Mathf.SmoothStep(0f, 1f, fade);
            float v = Volume;
            sources[active].volume = v * k;
            var old = sources[1 - active];
            old.volume = v * (1f - k);
            if (fade >= 1f && old.isPlaying) old.Stop();
            if (mode == Mode.Game && playlist != null && AudioSettings.dspTime >= trackEnd) NextTrack();
        }
    }
}
