using UnityEngine;

namespace PulseFactor
{
    // Marca uma peca posta pelos construtores do editor (Ship Builder e Station Builder, 2026-11-25). So existe na
    // area de montagem e nas fontes salvas; sai do prefab final. Fica no runtime porque componente de cena precisa.
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public class BuilderPart : MonoBehaviour
    {
        public string item;            // id da peca na lista do construtor
        public string kind;            // "weapon" (vira encaixe de arma), "engine" (vira propulsor) ou vazio
        public BuilderPart mirrorOf;   // esta peca e o espelho de outra e segue a original
        public bool flipX;             // espelho por escala -1 em X (a peca nao tem par espelhado no pacote)
    }
}
