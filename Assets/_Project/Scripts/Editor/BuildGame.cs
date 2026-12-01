using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Gera o jogo para Windows em Builds/PulseFactor_vX (com LEIA-ME para quem vai testar) e um .zip pronto
    // para mandar. Antes, acerta as configuracoes do player e aplica o icone "PF". (Mesmo esquema do Idle Factory.)
    public static class BuildGame
    {
        const string InitialVersion = "0.2.0"; // ALPHA 2 (2026-11-27)
        const string MenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        const string GameScene = "Assets/_Project/Scenes/Slice.unity";

        [MenuItem("PulseFactor/Build/Gerar build (Windows)")]
        public static void Build()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length < 2 || scenes[0] != MenuScene || !scenes.Contains(GameScene))
            {
                EditorUtility.DisplayDialog("Pulse Factor",
                    "O menu principal precisa ser a primeira cena do Build Profiles e a Slice precisa estar na lista.\n" +
                    "Rode PulseFactor > Generate Slice Content e tente de novo.", "OK");
                return;
            }

            // Configuracoes do player.
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion.Count(c => c == '.') < 2)
                PlayerSettings.bundleVersion = InitialVersion;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;   // pausa sozinho em segundo plano
            PlayerSettings.usePlayerLog = true;       // o Player.log e o que os testadores vao mandar
            ProjectSetup.ApplyGameIcon();
            AssetDatabase.SaveAssets();

            string version = PlayerSettings.bundleVersion;
            string folder = Path.Combine("Builds", $"PulseFactor_v{version}");
            string exe = Path.Combine(folder, "PulseFactor.exe");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("Pulse Factor", $"O build falhou ({report.summary.result}). Veja os erros no Console.", "OK");
                return;
            }

            File.WriteAllText(Path.Combine(folder, "LEIA-ME.txt"), ReadMe(version), System.Text.Encoding.UTF8);

            // Pasta de depuracao do Burst nao vai para os testadores.
            foreach (var dir in Directory.GetDirectories(folder, "*DoNotShip*")) Directory.Delete(dir, true);

            string zip = folder + ".zip";
            if (File.Exists(zip)) File.Delete(zip);
            ZipFile.CreateFromDirectory(folder, zip, System.IO.Compression.CompressionLevel.Optimal, true);

            long mb = new FileInfo(zip).Length / (1024 * 1024);
            Debug.Log($"[PulseFactor] Build pronto em {Path.GetFullPath(folder)} — zip: {Path.GetFullPath(zip)} ({mb} MB).");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(zip);
        }

        static string ReadMe(string version)
        {
            string data = $"%USERPROFILE%\\AppData\\LocalLow\\{PlayerSettings.companyName}\\{PlayerSettings.productName}";
            return
$@"PULSE FACTOR - ALPHA 2 ({version})
==========================================

Valeu por testar! Isto e uma versao de desenvolvimento: espere bugs, falhas e tosquices :)

COMO RODAR
  Descompacte a pasta e abra PulseFactor.exe. Se o Windows reclamar (""O Windows protegeu o computador""),
  clique em ""Mais informacoes"" > ""Executar assim mesmo"" (o jogo nao e assinado).

PRIMEIROS PASSOS
  Comece um NOVO JOGO e espere a mensagem da Sable no painel central. Depois disso a nave e sua.
  No jogo, Esc > COMO JOGAR explica o basico e Esc > CONTROLES lista todas as teclas.

CONTROLES PRINCIPAIS
  Mouse ............... mirar / pilotar          |  W / S: acelerar / desacelerar
  A / D ............... strafe lateral           |  Espaco / Ctrl: subir / descer
  Q / E ............... girar                    |  Shift: boost
  C ................... cruzeiro                 |  X: parada total
  T ................... marcar alvo na mira      |  J: dobra guiada (segure J para cancelar)
  L ................... pedir docagem (ate 2 km) |  F: terminal (docado)
  M ................... mapa do sistema          |  V: primeira / terceira pessoa
  U ................... travar / liberar armas   |  Botoes do mouse: grupos de armas
  4 / 5 / 6 ........... telas da nave            |  R: alcance do radar
  Docado: Q / E ....... abas do terminal         |  TAB: minimiza o terminal
  1 / 2 / 3 ........... skills (compre no estaleiro, aba MODULOS)
  =  .................. mostrar / esconder marcacoes do HUD
  Esc ................. menu (manual de voo, controles, configuracoes)

TECLAS DE DESENVOLVIMENTO
  F9 .................. menu de desenvolvimento (creditos, combustivel, nave, reputacao, multas)
  F10 ................. apaga o save e comeca um jogo novo (cuidado!)

ACHOU UM BUG? Mande no Discord ou no Zap:
  1. O que voce estava fazendo (passo a passo, se der).
  2. O que aconteceu e o que voce esperava.
  3. O arquivo Player.log desta pasta (cole no Explorer):
       {data}
     (o Player.log e recriado a cada vez que o jogo abre: copie logo depois do bug)
  4. Se puder, o save.json da mesma pasta e prints.

O jogo salva sozinho ao docar, decolar, trocar de setor, voltar ao menu e sair.
";
        }
    }
}
