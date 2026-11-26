using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace PulseFactor
{
    // Onde cada musica toca, pelo nome do arquivo: "13. Echoes from the Station - Aster" toca em Aster;
    // "30. Stellar Rift - Cinturao - Centaurus - Venera" em tres setores; "- Menu" e a do menu principal.
    public static class MusicTags
    {
        // Etiquetas depois do titulo, sem acento e em minusculas.
        public static List<string> Of(string clipName)
        {
            var parts = (clipName ?? "").Split(new[] { " - " }, System.StringSplitOptions.RemoveEmptyEntries);
            var tags = new List<string>();
            for (int i = 1; i < parts.Length; i++) tags.Add(Plain(parts[i]));
            return tags;
        }

        public static bool IsMenu(string clipName) => Of(clipName).Contains("menu");

        // "Glacius" do nome do arquivo vale para o setor "glacio": compara as 5 primeiras letras.
        public static bool PlaysIn(string clipName, string sectorId)
        {
            if (string.IsNullOrEmpty(sectorId)) return false;
            var id = Plain(sectorId);
            foreach (var t in Of(clipName))
                if (t == id || (t.Length >= 5 && id.Length >= 5 && string.CompareOrdinal(t, 0, id, 0, 5) == 0)) return true;
            return false;
        }

        static string Plain(string s)
        {
            var sb = new StringBuilder();
            foreach (var c in s.Trim().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }
    }

    // Musica (Resources/Music, faixas em loop). No menu: a faixa "- Menu", em loop. No jogo: as faixas do setor
    // atual em ordem embaralhada, cada uma 1 ou 2 voltas completas, com transicao suave; trocar de setor troca a
    // lista (com transicao). Setor sem faixa propria usa todas as do jogo. Sobrevive a troca de cena e toca na pausa.
    public class MusicPlayer : MonoBehaviour
    {
        const float FadeSeconds = 5f;
        const string VolumeKey = "pulse.vol.music";

        public enum Mode { None, Menu, Game }

        static MusicPlayer instance;
        static float volume = -1f;

        AudioSource[] sources;
        int active;
        float fade = 1f;          // 0..1 da transicao atual
        Mode mode;
        string sector;
        AudioClip[] playlist;
        int index = -1;
        double trackEnd;          // dspTime em que a faixa atual comeca a sair
        readonly System.Random rng = new();

        // Volume da musica (0..1), salvo nas preferencias; multiplica o volume geral do jogo.
        public static float Volume
        {
            get { if (volume < 0f) volume = PlayerPrefs.GetFloat(VolumeKey, 0.3f) /* musica em 30% por padrao (ALPHA 1) */; return volume; }
            set { volume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(VolumeKey, volume); }
        }

        public static void Play(Mode mode) => Instance()?.SetMode(mode, null);

        // Jogo: lista do setor (chamado a cada setor carregado).
        public static void PlaySector(string sectorId) => Instance()?.SetMode(Mode.Game, sectorId);

        static MusicPlayer Instance()
        {
            if (!Application.isPlaying) return null;
            if (!instance)
            {
                var go = new GameObject("Music");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<MusicPlayer>();
            }
            return instance;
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

        void SetMode(Mode m, string sectorId)
        {
            if (m == mode && (m != Mode.Game || sectorId == null || sectorId == sector)) return;
            mode = m;
            var all = Resources.LoadAll<AudioClip>("Music");
            if (all.Length == 0) return;
            if (m == Mode.Menu)
            {
                sector = null;
                var menu = System.Array.Find(all, c => MusicTags.IsMenu(c.name)) ?? all[0];
                StartTrack(menu, loop: true);
                return;
            }
            if (sectorId != null) sector = sectorId;
            var game = new List<AudioClip>();
            var here = new List<AudioClip>();
            foreach (var c in all)
            {
                if (MusicTags.IsMenu(c.name)) continue;
                game.Add(c);
                if (MusicTags.PlaysIn(c.name, sector)) here.Add(c);
            }
            var list = here.Count > 0 ? here : game;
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
            // Nao repete a faixa que esta tocando (lista nova de outro setor pode comecar por ela).
            if (playlist.Length > 1 && sources[active].isPlaying && playlist[index] == sources[active].clip)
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
