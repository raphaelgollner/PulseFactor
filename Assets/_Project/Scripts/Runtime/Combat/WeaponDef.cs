using UnityEngine;
using UnityEngine.Localization;

namespace PulseFactor
{
    // Arma: energia (gasta a carga do anel) ou balistica (municao). Projetil ou raio continuo.
    [CreateAssetMenu(menuName = "PulseFactor/Weapon")]
    public class WeaponDef : ScriptableObject
    {
        public string id;
        public WeaponKind kind;
        public LocalizedString displayName;

        [Header("Disparo")]
        public bool beam;                 // raio continuo: dano e energia sao por segundo
        public float damage = 10f;        // por tiro (ou por segundo no raio)
        public float fireRate = 5f;       // tiros por segundo
        public float energyPerShot;       // 0 = balistica (ou por segundo no raio)
        public int ammoCapacity;          // 0 = nao usa municao
        public float projectileSpeed = 1000f;
        public float range = 1500f;
        public float spreadDeg;           // dispersao (gatling)
        public Color color = new(1f, 0.6f, 0.2f);

        [Header("Visual")]
        public GameObject visualPrefab;   // modelo 3D montado no encaixe

        [Header("Loja")]
        public int price = 3000;
        public int ammoPrice = 2;         // por unidade

        public bool UsesEnergy => energyPerShot > 0f;
        public bool UsesAmmo => ammoCapacity > 0;
        public DamageType DamageType => UsesEnergy ? DamageType.Energy : DamageType.Ballistic;
        public float Lifetime => projectileSpeed > 0 ? range / projectileSpeed : 1f;
    }
}
