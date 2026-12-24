using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Entrar, estar y salir de un escondite, visto por los demás. Las posturas de dentro van respecto al mueble, no al jugador:
    /// así caben siempre, mire donde mire. Solo dibujo: ni la cápsula, ni la vista propia, ni lo que perciben las criaturas cambian.
    /// </summary>
    public sealed partial class CharacterAnimator
    {
        private readonly Quaternion[] outside = new Quaternion[17];
        private Quaternion spotFront; // el frente del mueble, respecto a la raíz
        private Transform spotRoot;

        /// <summary>Punto del mueble visto por quien está dentro mirando hacia fuera: x a su derecha, z hacia la sala.</summary>
        private Vector3 InSpot(float x, float y, float z) => transform.InverseTransformPoint(spotRoot.TransformPoint(new Vector3(-x, y, -z)));

        private void PoseHiding(HidingSpot spot, float depth)
        {
            spotRoot = spot.transform;
            spotFront = Quaternion.Inverse(transform.rotation) * spotRoot.rotation * Quaternion.Euler(0f, 180f, 0f);
            if (spot.Kind != HidingKind.Bed) PoseEntering(spot.Kind == HidingKind.Bin, depth);
            float settled = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 1f, depth));
            if (settled <= 0f)
            {
                if (spot.Kind == HidingKind.Bin) KeepFeetIn();
                return;
            }

            Vector3 hips = Local(CharacterBone.Hips);
            for (int i = 0; i < outside.Length; i++) outside[i] = bones[i].rotation;
            // Mira por la rendija: hasta donde deja el escondite.
            float yaw = Mathf.Clamp(Mathf.DeltaAngle(spotRoot.eulerAngles.y + 180f, transform.eulerAngles.y), -48f, 48f) * settled;
            var look = Quaternion.Euler(Mathf.Clamp(motor.AimPitch, -26f, 26f), yaw, 0f);
            float breath = Mathf.Sin(Time.time * 1.9f);
            if (spot.Kind == HidingKind.Locker) InLocker(look, breath);
            else if (spot.Kind == HidingKind.Bin) InBin(look, breath);
            else UnderBed(look, breath);
            if (settled >= 1f) return; // las posturas de dentro ya caben
            bones[0].position = transform.TransformPoint(Vector3.Lerp(hips, Local(CharacterBone.Hips), settled));
            for (int i = 0; i < outside.Length; i++) outside[i] = Quaternion.Slerp(outside[i], bones[i].rotation, settled);
            for (int i = 0; i < outside.Length; i++) bones[i].rotation = outside[i]; // de la cadera hacia fuera: cada hueso arrastra a los suyos
            if (spot.Kind == HidingKind.Bin) KeepFeetIn();
        }

        /// <summary>Con la cadera ya dentro del contenedor, los pies no atraviesan el frente: se recogen y pasan por encima del borde.</summary>
        private void KeepFeetIn()
        {
            const float wall = 0.06f, rim = 1.0f; // el tobillo: la bota sobresale unos 20 cm
            float inside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.26f, FromSpot(CharacterBone.Hips).z));
            if (inside <= 0f) return;
            for (int i = 0; i < 2; i++)
            {
                var leg = i == 0 ? CharacterBone.LeftUpperLeg : CharacterBone.RightUpperLeg;
                Vector3 foot = FromSpot(leg + 2);
                if (foot.z <= wall || foot.y >= rim) continue;
                foot.z = Mathf.Lerp(foot.z, wall, inside);
                foot.y = Mathf.Max(foot.y, 0.24f);
                Solve(leg, InSpot(foot.x, foot.y, foot.z), spotFront * new Vector3(Sides[i] * 0.4f, 1f, 0.1f));
            }
        }

        /// <summary>Lo contrario de <see cref="InSpot"/>: dónde está un hueso, visto desde dentro del mueble.</summary>
        private Vector3 FromSpot(CharacterBone bone)
        {
            Vector3 at = spotRoot.InverseTransformPoint(bones[(int)bone].position);
            return new Vector3(-at.x, at.y, -at.z);
        }

        /// <summary>De pie, pegado al fondo, con una mano en el canto de la puerta entornada y la otra contra el pecho.</summary>
        private void InLocker(Quaternion look, float breath)
        {
            const float floor = 0.05f;
            Set(CharacterBone.Hips, InSpot(0f, rest[0].y + floor - 0.03f, -0.07f), spotFront * Quaternion.Euler(3f, 0f, 0f));
            Rotate(CharacterBone.Spine, spotFront * Quaternion.Euler(5f, 0f, 0f));
            Rotate(CharacterBone.Chest, spotFront * Quaternion.Euler(9f + breath, 0f, 0f));
            Rotate(CharacterBone.Neck, spotFront * Quaternion.Slerp(Quaternion.Euler(8f, 0f, 0f), look, 0.5f));
            Rotate(CharacterBone.Head, spotFront * look * Quaternion.Euler(3f, 0f, 4f));
            float chest = Local(CharacterBone.Chest).y;
            Reach(CharacterBone.LeftUpperArm, InSpot(-0.30f, chest - 0.06f, 0.24f), new Vector3(-0.6f, -1f, -0.2f));
            Reach(CharacterBone.RightUpperArm, InSpot(0.03f, chest + 0.05f + breath * 0.004f, 0.17f), new Vector3(0.7f, -1f, 0f));
            for (int i = 0; i < 2; i++) Step(i, InSpot(Sides[i] * 0.12f, rest[(int)CharacterBone.LeftFoot].y + floor, -0.05f), new Vector3(Sides[i] * 0.1f, 0f, 1f));
        }

        /// <summary>En cuclillas, con los dedos en el borde y los ojos en la rendija bajo la tapa.</summary>
        private void InBin(Quaternion look, float breath)
        {
            const float floor = 0.15f, headAt = 0.875f;
            for (int pass = 0; pass < 2; pass++) // la altura sale de la cabeza: así asoma igual con cualquier personaje
            {
                float y = pass == 0 ? 0.40f : Local(CharacterBone.Hips).y + InSpot(0f, headAt + breath * 0.004f, 0f).y - Local(CharacterBone.Head).y;
                Vector3 at = InSpot(0f, 0f, -0.16f);
                Set(CharacterBone.Hips, new Vector3(at.x, y, at.z), spotFront * Quaternion.Euler(12f, 0f, 0f));
                Rotate(CharacterBone.Spine, spotFront * Quaternion.Euler(26f, 0f, 0f));
                Rotate(CharacterBone.Chest, spotFront * Quaternion.Euler(32f + breath, 0f, 0f));
                Rotate(CharacterBone.Neck, spotFront * Quaternion.Slerp(Quaternion.Euler(24f, 0f, 0f), look, 0.5f));
                Rotate(CharacterBone.Head, spotFront * look);
            }
            for (int i = 0; i < 2; i++)
            {
                float s = Sides[i];
                Step(i, InSpot(s * 0.17f, rest[(int)CharacterBone.LeftFoot].y + floor, 0.14f), new Vector3(s * 0.75f, 0.8f, 0.5f));
                Reach(i == 0 ? CharacterBone.LeftUpperArm : CharacterBone.RightUpperArm, InSpot(s * 0.27f, 0.955f, 0.31f), new Vector3(s, -0.7f, -0.2f));
            }
        }

        /// <summary>Tumbado a lo largo de la cama, medio de lado, con la cara hacia la sala.</summary>
        private void UnderBed(Quaternion look, float breath)
        {
            Vector3 along = Vector3.right; // hacia la almohada
            Quaternion lying = Quaternion.LookRotation(new Vector3(0f, -0.76f, 0.65f), along);
            Set(CharacterBone.Hips, InSpot(-0.10f, 0.125f, -0.02f), spotFront * lying);
            Rotate(CharacterBone.Spine, spotFront * lying * Quaternion.Euler(-4f, 0f, 0f));
            Rotate(CharacterBone.Chest, spotFront * lying * Quaternion.Euler(-9f + breath, 0f, 0f));
            Quaternion head = Quaternion.LookRotation(look * Vector3.forward, new Vector3(0.80f, 0.60f, 0f));
            Rotate(CharacterBone.Neck, spotFront * Quaternion.Slerp(lying, head, 0.55f));
            Rotate(CharacterBone.Head, spotFront * head);
            Reach(CharacterBone.LeftUpperArm, InSpot(0.40f, 0.035f, 0.33f), new Vector3(-0.8f, 0.35f, 0.5f));
            Reach(CharacterBone.RightUpperArm, InSpot(0.60f, 0.03f, 0.27f), new Vector3(-0.6f, 0f, 0.8f));
            Step(0, InSpot(-0.80f, 0.125f, -0.02f), new Vector3(0f, 0.15f, 1f));
            Step(1, InSpot(-0.86f, 0.055f, -0.16f), new Vector3(0f, 0.05f, 1f));
        }

        private void Reach(CharacterBone upper, Vector3 hand, Vector3 elbow) => Solve(upper, hand, spotFront * elbow);
        private void Step(int side, Vector3 foot, Vector3 knee)
        {
            var upper = side == 0 ? CharacterBone.LeftUpperLeg : CharacterBone.RightUpperLeg;
            Solve(upper, foot, spotFront * knee);
            if (Vector3.Dot(spotFront * Vector3.up, Local(CharacterBone.Chest) - Local(CharacterBone.Hips)) > 0.2f) Rotate(upper + 2, spotFront); // en el suelo del mueble
        }

        /// <summary>Tira de la puerta y pasa. En el contenedor se apoya en el borde y pasa una pierna y después la otra. Al salir, al revés.</summary>
        private void PoseEntering(bool bin, float depth)
        {
            float pull = Mathf.Sin(Mathf.Clamp01(depth / 0.42f) * Mathf.PI), tuck = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 0.85f, depth));
            Vector3 chest = Local(CharacterBone.Chest), right = Local(CharacterBone.RightHand), left = Local(CharacterBone.LeftHand);
            if (!bin)
            {
                // Al pasar se encoge de hombros: la taquilla es estrecha.
                right = Vector3.Lerp(right, InSpot(-0.26f, 1.1f, 0.40f), pull);
                right = Vector3.Lerp(right, chest + new Vector3(0.10f, -0.06f, 0.24f), tuck * (1f - armed));
                left = Vector3.Lerp(left, chest + new Vector3(-0.10f, -0.02f, 0.24f), tuck);
                Solve(CharacterBone.RightUpperArm, right, new Vector3(0.7f, -0.8f, -0.55f));
                Solve(CharacterBone.LeftUpperArm, left, new Vector3(-0.7f, -0.55f, -0.8f));
                return;
            }
            float over = Mathf.Sin(Mathf.Clamp01(depth) * Mathf.PI);
            for (int b = (int)CharacterBone.Spine; b <= (int)CharacterBone.Neck; b++) // el tronco se echa adelante sobre el borde
                bones[b].rotation = Quaternion.AngleAxis(9f * over, transform.right) * bones[b].rotation;
            // Las manos en el borde mientras pasa el cuerpo; el borde queda a los lados, no detrás.
            float hold = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.26f, depth));
            chest = Local(CharacterBone.Chest);
            Vector3 rim = transform.InverseTransformPoint(spotRoot.TransformPoint(new Vector3(0f, 0.94f, -0.36f)));
            for (int i = 0; i < 2; i++)
            {
                float s = Sides[i];
                var arm = i == 0 ? CharacterBone.LeftUpperArm : CharacterBone.RightUpperArm;
                Vector3 grip = new Vector3(s * 0.30f, rim.y, Mathf.Clamp(rim.z, chest.z - 0.05f, chest.z + 0.45f));
                Solve(arm, Vector3.Lerp(Local(arm + 2), grip, hold), new Vector3(s * 0.8f, -0.5f, -0.6f));
                // Primero la derecha, luego la izquierda: rodilla arriba, pasa el borde y baja.
                float lift = Mathf.Sin(Mathf.Clamp01((depth - (i == 1 ? 0.06f : 0.28f)) / 0.62f) * Mathf.PI);
                var leg = i == 0 ? CharacterBone.LeftUpperLeg : CharacterBone.RightUpperLeg;
                Vector3 raised = Local(CharacterBone.Hips) + new Vector3(s * 0.16f, -0.40f, 0.26f);
                Solve(leg, Vector3.Lerp(Local(leg + 2), raised, Mathf.SmoothStep(0f, 1f, lift)), new Vector3(s * 0.25f, 0.2f, 1f));
            }
        }
    }
}
