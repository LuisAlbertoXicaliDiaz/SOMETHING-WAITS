using System;
using System.Linq;
using SomethingWaits.Net;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SomethingWaits.World
{
    /// <summary>
    /// Lo que inquieta en el bosque (usuario, 2026-12-24: «haz más tenebroso el bosque»): unos ojos o una silueta que se asoman
    /// tras un pino y se esconden en cuanto se les mira, y pasos a la espalda que siguen un poco después de pararse.
    /// Cada equipo tiene los suyos: no se replican, no hacen daño, no son estímulos y las criaturas no los oyen.
    /// </summary>
    public sealed class ForestDread : MonoBehaviour
    {
        [SerializeField] private Vector2 everySeconds = new(45f, 95f);
        [Tooltip("Ninguno en los primeros segundos de la partida.")]
        [SerializeField, Min(0f)] private float firstAfterSeconds = 60f;
        [Tooltip("Los pasos que siguen, como mucho cada tanto.")]
        [SerializeField, Min(1f)] private float stepsEvery = 80f;
        [SerializeField] private Transform figure;
        [SerializeField] private Transform eyes;

        private const int Solid = ~((1 << 1) | (1 << 2));
        private const string TreeRoot = "Arboles";
        private static readonly Collider[] Near = new Collider[48];
        private Transform[] firs = Array.Empty<Transform>();
        private AudioSource voice;
        private Transform shown;
        private Vector3 aside, lastAt, spot;
        private WatcherPose pose;
        private float next, nextSteps, watched, life, leaving = -1f, walked, blink, soundAt = -1f;
        private int stepsLeft;
        private Vector3 stepsFrom;

        /// <summary>Lo que se asoma ahora mismo, o null.</summary>
        public Transform Shown => shown;

        private void Awake()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 1.5f;
            voice.maxDistance = 30f;
            voice.dopplerLevel = 0f;
            if (figure != null) pose = figure.GetComponent<WatcherPose>();
            Hide();
            var low = GameObject.Find("Sotobosque");
            if (low != null) firs = low.transform.Cast<Transform>().Where(t => t.name.StartsWith("Abeto")).ToArray();
        }

        /// <summary>Los abetos bajos solo tienen sólido el centro: sus ramas taparían lo que se asoma.</summary>
        private bool Covered(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            way.y = 0f;
            float length = way.magnitude;
            way /= Mathf.Max(length, 0.01f);
            foreach (var fir in firs)
            {
                Vector3 off = fir.position - from;
                off.y = 0f;
                float along = Vector3.Dot(off, way);
                if (along > -0.5f && along < length + 0.8f && (off - way * along).sqrMagnitude < 1.3f * 1.3f) return true;
            }
            return false;
        }

        private void Start()
        {
            next = Time.time + firstAfterSeconds + Random.Range(0f, everySeconds.x * 0.5f);
            nextSteps = Time.time + firstAfterSeconds;
        }

        private void Hide()
        {
            shown = null;
            leaving = -1f;
            if (figure != null) figure.gameObject.SetActive(false);
            if (eyes != null) eyes.gameObject.SetActive(false);
        }

        private void Update()
        {
            var cam = ActiveCameraCache.Get();
            if (cam == null) return;
            if (shown != null) Watch(cam);
            Echo(cam.transform);
            if (shown != null || Time.time < next) return;
            next = Time.time + 5f; // se reintenta en un rato
            if (!Calm() || !Outside(cam.transform.position)) return;
            if (TryPeek(Random.value < 0.6f, cam.transform)) next = Time.time + Random.Range(everySeconds.x, everySeconds.y);
        }

        private static bool Calm()
        {
            if (IntroSequence.IsPlaying || ThreatSense.IsScaring || ThreatSense.Level > 0.08f) return false;
            var nm = NetworkManager.Singleton;
            var body = nm != null ? nm.LocalClient?.PlayerObject : null;
            return body != null && !(body.TryGetComponent(out IVitals vitals) && (vitals.IsDowned || vitals.IsDead));
        }

        private static bool Outside(Vector3 at) => !Physics.Raycast(at, Vector3.up, 7f, Solid, QueryTriggerInteraction.Ignore);

        // ---------------- Detrás de un pino ----------------

        /// <summary>Asoma los ojos o la silueta detrás de un tronco que esté a la vista (público para pruebas).</summary>
        public bool TryPeek(bool onlyEyes, Transform view)
        {
            Hide();
            Vector3 eye = view.position;
            for (int k = 0; k < 60; k++)
            {
                // Al borde de la vista, no en el centro: hay que darse cuenta.
                float turn = Random.Range(9f, 32f) * (Random.value < 0.5f ? -1f : 1f), away = onlyEyes ? Random.Range(8.5f, 12.5f) : Random.Range(9f, 13f);
                Vector3 around = eye + Quaternion.Euler(0f, turn, 0f) * Flat(view.forward) * away;
                int n = Physics.OverlapSphereNonAlloc(around, 3f, Near, Solid, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    if (Near[i] is not CapsuleCollider trunk || trunk.transform.parent == null || trunk.transform.parent.name != TreeRoot) continue;
                    Vector3 to = Flat(trunk.transform.position - eye), side = new Vector3(to.z, 0f, -to.x) * (Random.value < 0.5f ? -1f : 1f);
                    float radius = trunk.radius * trunk.transform.lossyScale.x;
                    Vector3 at = trunk.transform.position + side * (radius + (onlyEyes ? 0.08f : 0.16f)) + to * 0.12f;
                    if (!Physics.Raycast(at + Vector3.up * 2.5f, Vector3.down, out var ground, 4f, Solid, QueryTriggerInteraction.Ignore) || ground.point.y - eye.y > 0.2f || eye.y - ground.point.y > 3f) continue;
                    if (Physics.Linecast(eye, ground.point + Vector3.up * 1.75f, Solid, QueryTriggerInteraction.Ignore) || Covered(eye, ground.point) || !Outside(ground.point + Vector3.up * 2.6f)) continue;
                    var what = onlyEyes ? eyes : figure;
                    if (what == null) return false;
                    aside = -side;
                    what.SetPositionAndRotation(ground.point + (onlyEyes ? Vector3.up * Random.Range(1.55f, 2.05f) : Vector3.zero), Quaternion.LookRotation(-to) * Quaternion.Euler(0f, 0f, onlyEyes ? Random.Range(-14f, 14f) : 0f));
                    what.localScale = Vector3.one;
                    what.gameObject.SetActive(true);
                    shown = what;
                    spot = what.position;
                    if (what == figure && pose != null) pose.Peek(Side, 1f, 0f);
                    watched = life = 0f;
                    leaving = -1f;
                    blink = Random.Range(1.5f, 3.5f);
                    return true;
                }
            }
            return false;
        }

        /// <summary>A qué lado de la figura queda el tronco.</summary>
        private float Side => Vector3.Dot(aside, figure.right) > 0f ? 1f : -1f;

        private void Watch(Camera cam)
        {
            float dt = Time.deltaTime;
            Vector3 to = shown.position + (shown == figure ? Vector3.up * 1.8f : Vector3.zero) - cam.transform.position;
            float angle = Vector3.Angle(cam.transform.forward, to);
            life += dt;
            if (leaving < 0f)
            {
                if (angle < 7f) watched += dt;
                if (shown == eyes)
                {
                    // Parpadea alguna vez.
                    float shut = Mathf.Abs(life - blink) < 0.07f ? 0.05f : 1f;
                    if (life > blink + 0.1f) blink = life + Random.Range(2f, 5f);
                    shown.localScale = new Vector3(1f, shut, 1f);
                }
                else if (pose != null)
                {
                    // Sale despacio de detrás del tronco y ahí se queda.
                    float out01 = Mathf.Clamp01(life / 1.4f);
                    shown.position = spot + aside * (0.45f * (1f - Mathf.SmoothStep(0f, 1f, out01)));
                    pose.Peek(Side, out01, life);
                }
                if (watched > 0.8f || to.sqrMagnitude < 64f || !Calm()) leaving = 0f;
                else if (life > 14f && angle > 50f) Hide(); // no la ha visto: se va igual que vino
                if (leaving < 0f) return;
                Play(shown.position, SoundFiles.Get($"bosque_rama_{Random.Range(1, 4)}"), 0.75f, Random.Range(0.8f, 0.95f));
            }
            leaving += dt;
            if (shown == eyes)
            {
                shown.localScale = new Vector3(1f, Mathf.Max(0.02f, 1f - leaving / 0.08f), 1f);
                if (leaving > 0.1f) Hide();
                return;
            }
            // Se mete detrás del tronco, sin prisa al principio.
            shown.position += aside * (dt * Mathf.Lerp(0.4f, 3.2f, leaving / 0.25f));
            if (pose != null) pose.Peek(Side, 1f - leaving / 0.34f, life);
            if (leaving > 0.34f) Hide();
        }

        // ---------------- Pasos que siguen ----------------

        private void Echo(Transform view)
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f), now = Time.time;
            Vector3 moved = view.position - lastAt;
            lastAt = view.position;
            moved.y = 0f;
            float speed = moved.magnitude / dt;
            if (speed > 12f) { walked = 0f; return; } // le han cambiado de sitio
            if (stepsLeft > 0 && now >= soundAt)
            {
                Play(stepsFrom, SoundFiles.Get($"bosque_paso_{Random.Range(1, 7)}"), 0.8f, Random.Range(0.78f, 0.88f));
                stepsLeft--;
                soundAt = now + Random.Range(0.46f, 0.62f);
            }
            if (speed > 1.2f) { walked += dt; return; }
            if (speed > 0.25f) return;
            bool stopped = walked > 5f;
            walked = 0f;
            if (!stopped || now < nextSteps || !Calm() || !Outside(view.position)) return;
            nextSteps = now + stepsEvery * Random.Range(0.8f, 1.6f);
            stepsFrom = view.position - Flat(view.forward) * Random.Range(4f, 6f) + Vector3.down * 1.4f;
            stepsLeft = Random.Range(2, 4);
            soundAt = now + 0.28f;
        }

        private void Play(Vector3 at, AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            transform.position = at;
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-4f ? Vector3.forward : v.normalized;
        }
    }
}
