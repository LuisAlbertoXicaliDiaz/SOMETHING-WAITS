using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// La cápsula de «El traslado» en brazos. Para los demás va en las manos del cuerpo, con la postura hecha en Blender (CharacterSkeleton);
    /// quien la lleva la ve abajo, con sus dos antebrazos: las mismas manos, recortadas de ese cuerpo en el editor.
    /// </summary>
    public sealed partial class HandRig : ICapsuleCarrier
    {
        [Header("La cápsula de «El traslado»")]
        [Tooltip("Los dos antebrazos de la vista propia, colgados de la cámara.")]
        [SerializeField] private MeshFilter capsuleArms;
        [Tooltip("Uno por personaje, en el orden de PlayerLook, con el centro de la cápsula en el origen.")]
        [SerializeField] private Mesh[] capsuleArmMeshes = System.Array.Empty<Mesh>();
        [SerializeField] private PlayerAppearance.ArmMaterials[] capsuleArmSkins = System.Array.Empty<PlayerAppearance.ArmMaterials>();
        private PlayerAppearance look;

        /// <summary>Lo llama el editor al montar el jugador.</summary>
        public void SetCapsuleArms(MeshFilter arms, Mesh[] meshes, PlayerAppearance.ArmMaterials[] skins) => (capsuleArms, capsuleArmMeshes, capsuleArmSkins) = (arms, meshes, skins);

        private static readonly Vector3 CapsuleAt = new(0f, -0.47f, 0.56f);
        private const float CapsuleTilt = 14f, LiftSeconds = 0.45f; // vuelta un poco hacia los ojos
        private float capsuleUp;

        /// <summary>Lleva la cápsula ahora mismo, en todos los equipos.</summary>
        public bool HoldsCapsule => IsSpawned && TransferMission.IsCarrying(OwnerClientId);
        /// <summary>Dónde la tiene el cuerpo, visto desde fuera. Lo pone CharacterSkeleton en cada fotograma.</summary>
        public Pose? CapsuleOutside { get; set; }

        public bool TryGetCapsule(out Pose at)
        {
            bool own = IsOwner && !fromOutside && !outside && capsuleArms != null;
            if (own) at = new Pose(capsuleArms.transform.position, capsuleArms.transform.rotation);
            else at = CapsuleOutside ?? default;
            return own || CapsuleOutside.HasValue;
        }

        private void MoveCapsule(float dt, Vector2 drift, float breath, float beat, float amount)
        {
            if (capsuleArms == null) return;
            capsuleUp = HoldsCapsule ? Mathf.MoveTowards(capsuleUp, 1f, dt / LiftSeconds) : 0f;
            ShowCapsuleArms();
            if (capsuleUp <= 0f) return;
            float low = 1f - Mathf.SmoothStep(0f, 1f, capsuleUp);
            // Pesa: se mece despacio, una vez por paso, y baja si no hay sitio delante.
            Vector3 at = CapsuleAt + new Vector3(Mathf.Sin(beat * 0.5f) * amount * 1.4f - drift.x * 0.6f, breath * 1.5f - Mathf.Abs(Mathf.Cos(beat * 0.5f)) * amount + drift.y * 0.6f, 0f);
            at += new Vector3(0f, -0.10f, -0.14f) * Mathf.Clamp01(retract / 0.5f) + new Vector3(0f, -0.35f, -0.05f) * low;
            capsuleArms.transform.SetPositionAndRotation(pivot.TransformPoint(at), pivot.rotation * Quaternion.Euler(-CapsuleTilt, 180f, Mathf.Sin(beat * 0.5f) * amount * 60f));
        }

        private void ShowCapsuleArms()
        {
            if (capsuleArms == null) return;
            bool on = capsuleUp > 0f && IsOwner && !fromOutside && !outside;
            if (on && look == null) look = GetComponent<PlayerAppearance>();
            if (on && look != null && (int)look.Look < capsuleArmMeshes.Length && capsuleArms.sharedMesh != capsuleArmMeshes[(int)look.Look])
            {
                capsuleArms.sharedMesh = capsuleArmMeshes[(int)look.Look];
                capsuleArms.GetComponent<MeshRenderer>().sharedMaterials = capsuleArmSkins[(int)look.Look].Materials;
            }
            if (capsuleArms.gameObject.activeSelf != on) capsuleArms.gameObject.SetActive(on);
        }
    }
}
