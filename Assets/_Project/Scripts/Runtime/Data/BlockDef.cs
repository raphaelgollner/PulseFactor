using UnityEngine;

namespace PulseFactor
{
    [CreateAssetMenu(menuName = "PulseFactor/Block")]
    public class BlockDef : ScriptableObject
    {
        public string id;
        public BlockType type;
        public ManufacturerDef manufacturer;
        public ShipClass originClass;
        public bool multiclass;
        public DockSize size = DockSize.P;   // peca M so monta em corpo M
        public int price;                    // 0 = preco padrao (ShipPricing)
        public bool wholeShip;               // corpo = nave inteira (prefab em Prefabs/Ships); sem outras pecas
        public int hardpoints;               // encaixes de arma da nave inteira (marcadores Hardpoint*)
        public DockSize[] hardpointSizes;    // tamanho de cada encaixe (2026-11-27; vazio = pelo tamanho da nave)
        public GameObject prefab;
        [Tooltip("Somente corpos: define a classe e os atributos da nave.")]
        public ShipClassDef classDef;

        // Modelo de origem ("cruise_wing" -> "cruise"), para o nome da peca.
        public string ModelId => string.IsNullOrEmpty(id) || id.LastIndexOf('_') < 0 ? id : id.Substring(0, id.LastIndexOf('_'));
    }
}
