using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>
    /// Lo que se oye y se ve del Residente en cada equipo. Su zona se anuncia: zumba y le crecen raíces por las paredes.
    /// Los sitios salen del centro de la zona, que se replica; por eso crecen en el mismo lugar para todos.
    /// </summary>
    public sealed class ResidentPresence : MonoBehaviour
    {
        private const int Roots = 16;

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private ResidentAnimator animator;
        [SerializeField] private AudioSource feet;
        [SerializeField] private AudioSource throat;
        [SerializeField] private AudioSource breath;
        [SerializeField] private AudioSource hum;
        [SerializeField] private Mesh growth;
        [SerializeField] private Material[] growthMaterials;

        private readonly List<(Transform body, float size, float distance)> roots = new();
        private Vector3 grownAt = Vector3.positiveInfinity;
        private CreatureEar ear;
        private float nextCreak, nextLook;

        /// <summary>Raíces visibles ahora (pruebas).</summary>
        public int Visible { get; private set; }

        private void Awake()
        {
            ResidentSounds.Prewarm();
            ear = new CreatureEar(0.5f);
            agent.Acted += OnActed;
            agent.DoorHit += OnDoorHit;
            animator.Stepped += OnStepped;
            breath.clip = ResidentSounds.Breath;
            breath.loop = true;
            breath.Play();
            hum.transform.SetParent(null, true); // el zumbido se queda en su zona, no va con él
            hum.clip = ResidentSounds.Hum;
            hum.loop = true;
            hum.volume = 0f;
            hum.Play();
        }

        private void OnDestroy()
        {
            agent.Acted -= OnActed;
            agent.DoorHit -= OnDoorHit;
            animator.Stepped -= OnStepped;
            if (hum != null) Destroy(hum.gameObject);
            foreach (var r in roots) if (r.body != null) Destroy(r.body.gameObject);
        }

        private void Update()
        {
            float dt = Time.deltaTime, clarity = ear.Update(throat.transform.position, dt);
            feet.volume = Mathf.Max(0.45f, clarity); // los golpes viajan por la estructura
            throat.volume = clarity;
            var state = agent.State;
            breath.volume = Mathf.MoveTowards(breath.volume, (state is CreatureState.Chase or CreatureState.Attack or CreatureState.Recover ? 0.9f : 0.5f) * clarity, dt);
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.2f;
                animator.LookAt = state is CreatureState.Listen or CreatureState.Roam or CreatureState.Retreat ? null : Nearest();
            }
            if (Time.time >= nextCreak)
            {
                nextCreak = Time.time + Random.Range(3f, 8f);
                throat.PlayOneShot(ResidentSounds.Creak, 0.5f);
            }
            Zone(dt);
        }

        // ---------------- Su zona ----------------

        private void Zone(float dt)
        {
            Vector4 lair = agent.Lair;
            if (lair.w <= 0f) return;
            Vector3 home = lair;
            if ((home - grownAt).sqrMagnitude > 1f)
            {
                grownAt = home;
                Plant(home);
            }
            hum.maxDistance = lair.w + 4f;
            hum.volume = Mathf.MoveTowards(hum.volume, 0.55f, dt * 0.2f);
            Visible = 0;
            foreach (var (body, size, distance) in roots)
            {
                float target = distance < lair.w ? size : 0f, now = body.localScale.x;
                if (target > 0f) Visible++;
                if (Mathf.Approximately(now, target)) continue;
                now = Mathf.MoveTowards(now, target, dt * 0.12f);
                body.localScale = Vector3.one * now;
                body.gameObject.SetActive(now > 0.02f);
            }
        }

        private void Plant(Vector3 home)
        {
            foreach (var r in roots) Destroy(r.body.gameObject);
            roots.Clear();
            hum.transform.position = home + Vector3.up * 1.6f;
            var random = new System.Random(Mathf.RoundToInt(home.x * 13f) ^ (Mathf.RoundToInt(home.z * 7f) << 8));
            float Next() => (float)random.NextDouble();
            for (int tries = 0; tries < 160 && roots.Count < Roots; tries++)
            {
                float a = Next() * Mathf.PI * 2f, away = 2f + 19f * Mathf.Pow(Next(), 0.8f), b = Next() * Mathf.PI * 2f, up = 0.9f + 1.1f * Next(), turn = Next() * 360f, size = 0.6f + 0.6f * Next();
                Vector3 at = home + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * away;
                if (!NavMesh.SamplePosition(at, out var floor, 1f, NavMesh.AllAreas) || Mathf.Abs(floor.position.y - home.y) > 1f) continue;
                if (!Physics.Raycast(floor.position + Vector3.up * up, new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)), out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                // Solo en paredes: ni puertas, ni muebles con los que se juega, ni personas.
                if (Mathf.Abs(hit.normal.y) > 0.1f || hit.collider is CharacterController || hit.collider.GetComponentInParent<Unity.Netcode.NetworkObject>() != null || hit.collider.bounds.size.y < 2.4f) continue;
                if (roots.Exists(r => (r.body.position - hit.point).sqrMagnitude < 2.2f)) continue;
                var go = new GameObject("Raíz");
                go.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal) * Quaternion.Euler(0f, 0f, turn));
                go.transform.localScale = Vector3.zero;
                go.AddComponent<MeshFilter>().sharedMesh = growth;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = growthMaterials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                roots.Add((go.transform, size, Vector3.Distance(hit.point, home)));
            }
        }

        private Vector3? Nearest()
        {
            Vector3? best = null;
            float near = 10f;
            foreach (var prey in PreyRegistry.All)
            {
                float away = Vector3.Distance(prey.Eyes, transform.position);
                if (!prey.CanBeHunted || prey.IsHidden || away >= near) continue;
                near = away;
                best = prey.Eyes;
            }
            return best;
        }

        private void OnActed(CreatureAction action)
        {
            switch (action)
            {
                case CreatureAction.Screech: throat.PlayOneShot(ResidentSounds.Bellow, 1f); break;
                case CreatureAction.WindUp: throat.PlayOneShot(ResidentSounds.Creak, 1f); break;
                case CreatureAction.Strike: feet.PlayOneShot(ResidentSounds.Slam, 1f); break;
                case CreatureAction.SealDoors: feet.PlayOneShot(ResidentSounds.Seal, 1f); break;
            }
        }

        private void OnDoorHit() => feet.PlayOneShot(ResidentSounds.Slam, 0.7f);

        private void OnStepped(int limb, float speed) => feet.PlayOneShot(limb == 2 ? ResidentSounds.Fist : ResidentSounds.Step, Mathf.Lerp(0.45f, 0.9f, speed / 4f));
    }
}
