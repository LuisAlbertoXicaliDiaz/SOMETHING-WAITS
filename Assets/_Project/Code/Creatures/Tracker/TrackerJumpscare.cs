using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>
    /// Susto al atrapar al jugador local: durante un instante, y solo en su pantalla, la criatura se le echa a la cara
    /// y grita. Es presentación: el derribo ya lo ha decidido el host y para los demás no se mueve de su sitio.
    /// </summary>
    [DefaultExecutionOrder(110)] // después de TrackerAnimator
    public sealed class TrackerJumpscare : MonoBehaviour
    {
        public const float Seconds = 1.25f;
        private const float FaceDistance = 0.62f; // del ojo a la base del cráneo: el hocico sobresale

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private TrackerAnimator animator;
        [SerializeField] private SkinnedMeshRenderer body;

        private AudioSource scream;
        private Light glare;
        private Camera view;
        private Light[] lights;
        private float clock = -1f, baseFov, struckAt = -10f, fellAt = -10f;
        private bool wasDowned;

        public bool IsPlaying => clock >= 0f;

        private void Awake()
        {
            scream = gameObject.AddComponent<AudioSource>();
            scream.playOnAwake = false;
            scream.spatialBlend = 0f;
            scream.priority = 0;
            if (agent != null) agent.Acted += OnActed;
        }

        private void OnDestroy()
        {
            if (agent != null) agent.Acted -= OnActed;
            Stop();
        }

        private void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Strike) struckAt = Time.time;
        }

        private void Update()
        {
            var nm = NetworkManager.Singleton;
            var local = nm != null ? nm.LocalClient?.PlayerObject : null;
            if (local == null || !local.TryGetComponent(out IVitals vitals)) return;
            if (vitals.IsDowned && !wasDowned) fellAt = Time.time;
            wasDowned = vitals.IsDowned;
            // El golpe y el derribo llegan por canales distintos: en un cliente puede adelantarse cualquiera de los dos.
            if (IsPlaying || Mathf.Abs(struckAt - fellAt) > 0.6f || Time.time - Mathf.Max(struckAt, fellAt) > 0.6f) return;
            struckAt = fellAt = -10f;
            fellAt = -20f;
            Play(local.GetComponentInChildren<Camera>());
        }

        /// <summary>Público para pruebas y capturas.</summary>
        public void Play(Camera camera)
        {
            if (camera == null || IsPlaying) return;
            view = camera;
            baseFov = camera.fieldOfView;
            clock = 0f;
            ThreatSense.IsScaring = true;
            lights = camera.GetComponentsInChildren<Light>();
            body.updateWhenOffscreen = true;
            scream.PlayOneShot(TrackerSounds.Scare, 0.75f);
            glare = new GameObject("Destello").AddComponent<Light>();
            glare.type = LightType.Point;
            glare.range = 2.4f;
            glare.color = new Color(1f, 0.80f, 0.68f);
            glare.shadows = LightShadows.None;
        }

        private void Stop()
        {
            if (!IsPlaying) return;
            clock = -1f;
            ThreatSense.IsScaring = false;
            if (view != null) view.fieldOfView = baseFov;
            if (body != null) body.updateWhenOffscreen = false;
            if (glare != null) Destroy(glare.gameObject);
        }

        private void LateUpdate()
        {
            if (!IsPlaying) return;
            clock += Time.deltaTime;
            if (clock >= Seconds || view == null)
            {
                Stop();
                return;
            }
            var eye = view.transform;
            // A esta distancia su propia linterna lo quemaría todo: se atenúa, solo aquí y ahora.
            foreach (var l in lights) if (l != null) l.intensity *= 0.05f;
            float rush = 1f - Mathf.Pow(1f - Mathf.Clamp01(clock / 0.13f), 3f);
            float press = Mathf.Clamp01((clock - 0.13f) / (Seconds - 0.13f));
            float t = clock * 47f, shake = Mathf.Lerp(0.030f, 0.012f, press);
            Vector3 jitter = new Vector3(Mathf.Sin(t * 1.7f), Mathf.Sin(t * 2.3f + 1f), Mathf.Sin(t * 1.3f + 2f)) * shake;

            // La cabeza se planta delante de los ojos; el resto del cuerpo la acompaña.
            Transform hips = animator.Bone(TrackerBone.Hips), head = animator.Bone(TrackerBone.Head), jaw = animator.Bone(TrackerBone.Jaw);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(-6f + jitter.y * 160f, jitter.x * 150f, 9f * Mathf.Sin(clock * 21f));
            Vector3 place = eye.position + eye.forward * (Mathf.Lerp(2.2f, FaceDistance, rush) - 0.10f * press) + eye.up * 0.03f + eye.rotation * jitter;
            Quaternion turn = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(place + turn * (hips.position - head.position), turn * hips.rotation);
            jaw.rotation = head.rotation * Quaternion.Euler(44f + 12f * Mathf.Sin(clock * 58f), 0f, 0f);

            glare.transform.position = eye.position + eye.up * -0.30f + eye.right * 0.16f + eye.forward * 0.12f;
            glare.intensity = 0.75f * (Mathf.PerlinNoise(clock * 26f, 3f) > 0.34f ? 1f : 0.15f);
            view.fieldOfView = baseFov - 9f * rush + 4f * press;
        }
    }
}
