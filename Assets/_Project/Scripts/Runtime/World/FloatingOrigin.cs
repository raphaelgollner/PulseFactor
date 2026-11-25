using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Mantem o jogador perto da origem do Unity: quando o foco se afasta demais,
    // move a origem do mundo e reposiciona todos os WorldAnchor.
    [DefaultExecutionOrder(-1000)]
    public class FloatingOrigin : MonoBehaviour
    {
        public static FloatingOrigin Instance { get; private set; }

        public Transform Focus;
        public float rebaseDistance = 2000f;

        public WorldPosition Origin { get; private set; }

        // Deslocamento local aplicado (posicao antiga do foco).
        public event Action<Vector3> Rebased;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void LateUpdate() => CheckRebase();

        public WorldPosition ToWorld(Vector3 local) => WorldPosition.FromLocal(local, Origin);
        public Vector3 ToLocal(WorldPosition world) => world.ToLocal(Origin);

        public void CheckRebase()
        {
            if (Focus && Focus.position.magnitude > rebaseDistance)
                Rebase(ToWorld(Focus.position));
        }

        public void MoveOrigin(double3 delta) => Rebase(Origin + delta);

        // Referencial em orbita (OrbitalMotion): a origem anda junto com a estacao; quem acompanha (riding)
        // fica com a mesma posicao local (a fisica nao percebe), o resto e reposicionado. Sem o evento Rebased:
        // tiros e rastros ficam no lugar local, que e o certo para quem anda junto.
        public void ShiftFrame(double3 delta, HashSet<WorldAnchor> riding)
        {
            var old = Origin;
            foreach (var a in WorldAnchor.All) if (!riding.Contains(a)) a.BeforeRebase(old);
            Origin = old + delta;
            foreach (var a in WorldAnchor.All) if (!riding.Contains(a)) a.Place(Origin);
            Physics.SyncTransforms();
        }

        public void Rebase(WorldPosition newOrigin)
        {
            var old = Origin;
            foreach (var a in WorldAnchor.All) a.BeforeRebase(old);
            Origin = newOrigin;
            foreach (var a in WorldAnchor.All) a.Place(newOrigin);
            Physics.SyncTransforms();
            Rebased?.Invoke((float3)(newOrigin.value - old.value));
        }
    }
}
