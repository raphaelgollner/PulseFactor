using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // "NAVE DESTRUIDA": mostra o seguro e o botao de voltar para a ultima estacao.
    [RequireComponent(typeof(UIDocument))]
    public class DeathScreen : MonoBehaviour
    {
        VisualElement root;
        Label title, info, note;
        Button respawn;
        Action onRespawn;

        public bool IsOpen { get; private set; }

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            var sheet = Resources.Load<StyleSheet>("PulseUI");
            if (sheet) root.styleSheets.Add(sheet);
            UiSounds.Attach(root);
            var overlay = new VisualElement();
            overlay.AddToClassList("death-overlay");
            root.Add(overlay);
            var box = new VisualElement();
            box.AddToClassList("pause-box");
            overlay.Add(box);
            title = Lbl(box, "death-title");
            info = Lbl(box, "pause-confirm");
            note = Lbl(box, "pause-note");
            respawn = new Button(() => onRespawn?.Invoke());
            respawn.AddToClassList("btn");
            respawn.AddToClassList("pause-button");
            box.Add(respawn);
            root.style.display = DisplayStyle.None;
        }

        // infoText: seguro pago ou nave inicial; stationName: para onde volta.
        public void Show(string infoText, string noteText, string stationName, Action respawnAction)
        {
            IsOpen = true;
            onRespawn = () => { Hide(); respawnAction(); };
            title.text = Loc.T("death.title");
            info.text = infoText;
            note.text = noteText;
            respawn.text = Loc.T("death.respawn", stationName);
            root.style.display = DisplayStyle.Flex;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }

        public void Hide()
        {
            IsOpen = false;
            root.style.display = DisplayStyle.None;
        }

        static Label Lbl(VisualElement parent, string cls)
        {
            var l = new Label();
            l.AddToClassList(cls);
            parent.Add(l);
            return l;
        }
    }
}
