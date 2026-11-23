using System;

namespace PulseFactor.EditorTools
{
    // Espelho do <id>.block.json gerado pelo SpaceshipMaker (lido com JsonUtility).
    [Serializable]
    public class GeneratedBlockMeta
    {
        public string id;
        public string type;          // Cockpit | Body | Tail | Wing
        public string size;          // P | M | G | C
        public string originClass;   // Scout | Cargo | Assault
        public bool multiclass;
        public string manufacturer;
        public int hardpoints;
        public string toolVersion;

        public bool IsCapital => size == "C";

        public BlockType BlockType => (BlockType)Enum.Parse(typeof(BlockType), type);
        public ShipClass ShipClass => (ShipClass)Enum.Parse(typeof(ShipClass), originClass);
        public DockSize DockSize => (DockSize)Enum.Parse(typeof(DockSize), size);
    }
}
