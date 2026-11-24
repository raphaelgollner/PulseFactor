using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PulseFactor
{
    // Conversa no painel central do cockpit (no lugar do radar enquanto ativa). Futuro: chat da historia.
    public class CommsFeed
    {
        public bool Active;
        public bool ShowHeader;                 // "MENSAGEM RECEBIDA" em verde
        public readonly List<string> Lines = new();

        public void Clear()
        {
            Active = ShowHeader = false;
            Lines.Clear();
        }
    }

    // Abertura de um jogo novo: o jogador comeca parado perto da Gollner (fora do bloqueio de massa), sem controle.
    // O radar apaga, chega a mensagem da Sable linha por linha (~5,7 s cada), mais ~5,7 s, entram os 1.000 cr,
    // o radar volta e a tela de controles abre; ao fechar, o jogador recebe o controle da nave.
    public class IntroSequence : MonoBehaviour
    {
        public const float LineSeconds = 10f / 1.75f; // 75% mais rapido que os 10 s iniciais (~5,7 s por linha)
        public const float HeaderSeconds = 4f;
        public const int StartingGift = 1000;

        static readonly string[] Lines =
        {
            "intro.l1", "intro.l2", "intro.l3", "intro.l4", "intro.l5", "intro.l6", "intro.l7", "intro.l8",
        };

        public PlayerContext Player;
        public CockpitPanels Panels;
        public PauseMenu Pause;
        public Action Finished;

        public bool Running { get; private set; }

        public void Begin()
        {
            Running = true;
            Player.Ship.ControlsLocked = true;
            Player.Ship.Stop();
            Player.Input.Controls.Flight.Disable(); // sem comandos de voo; o Esc e tratado aqui
            Player.CameraRig.SetMode(CameraRig.Mode.Cockpit); // a conversa aparece no painel do cockpit
            UnityEngine.Cursor.lockState = CursorLockMode.Locked;
            UnityEngine.Cursor.visible = false;
            StartCoroutine(Run());
        }

        void Update()
        {
            if (!Running || Pause == null) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Pause.Toggle();
        }

        IEnumerator Run()
        {
            var comms = Panels.Comms;
            yield return new WaitForSeconds(2f);

            comms.Clear();
            comms.Active = true;
            comms.ShowHeader = true;
            Panels.SetOpen(CockpitPanels.Side.Center); // a camera vai ate a tela da conversa
            yield return new WaitForSeconds(HeaderSeconds);
            comms.ShowHeader = false;

            foreach (var key in Lines)
            {
                comms.Lines.Add(Loc.T(key));
                yield return new WaitForSeconds(LineSeconds);
            }
            yield return new WaitForSeconds(LineSeconds);

            Player.Wallet.Add(StartingGift);
            GameMessages.Post("msg.credits_received", StartingGift.ToString("N0"));
            comms.Clear(); // o radar volta
            Panels.Close(); // a camera volta ao olho do piloto

            // Tela de controles; ao fechar, a nave e do jogador.
            Pause.OpenAt(PauseMenu.Page.Controls);
            while (Pause.IsOpen) yield return null;

            Player.Input.Controls.Flight.Enable();
            Player.Ship.ControlsLocked = false;
            Running = false;
            Finished?.Invoke();
        }
    }
}
