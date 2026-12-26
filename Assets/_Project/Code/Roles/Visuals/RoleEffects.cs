using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.Roles
{
    /// <summary>Efecto eléctrico del cortocircuito del Técnico: luz cian parpadeante, rayos dentados y ráfaga de chispas.</summary>
    internal sealed class ShockFlash : MonoBehaviour
    {
        private Light flash;
        private LineRenderer[] arcs;
        private Transform ring;
        private float born, life = 0.72f, maxRadius;
        private float nextJitter;
        private static Material arcMat, sparkMat;

        public static void Spawn(Vector3 at, float radius)
        {
            var go = new GameObject("Chispazo_Tecnico");
            go.transform.position = at + Vector3.up * 1.1f;
            var fx = go.AddComponent<ShockFlash>();
            fx.born = Time.time;
            fx.maxRadius = Mathf.Max(2.5f, radius * 0.75f);

            // Luz eléctrica cian-blanca.
            fx.flash = go.AddComponent<Light>();
            fx.flash.type = LightType.Point;
            fx.flash.color = new Color(0.45f, 0.86f, 1f);
            fx.flash.range = Mathf.Max(7f, radius * 1.8f);
            fx.flash.intensity = 14f;
            fx.flash.shadows = LightShadows.None;

            if (arcMat == null)
            {
                var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                arcMat = new Material(shader) { color = new Color(0.68f, 0.94f, 1f, 1f), hideFlags = HideFlags.HideAndDontSave };
                sparkMat = new Material(shader) { color = new Color(0.85f, 0.97f, 1f, 1f), hideFlags = HideFlags.HideAndDontSave };
            }

            // 8 arcos eléctricos dentados saliendo en abanico alrededor del Técnico.
            const int boltCount = 8;
            fx.arcs = new LineRenderer[boltCount];
            for (int i = 0; i < boltCount; i++)
            {
                var b = new GameObject($"Arco_{i}");
                b.transform.SetParent(go.transform, false);
                var lr = b.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.positionCount = 7;
                lr.startWidth = 0.048f;
                lr.endWidth = 0.010f;
                lr.sharedMaterial = arcMat;
                lr.startColor = new Color(0.95f, 0.99f, 1f, 1f);
                lr.endColor = new Color(0.32f, 0.78f, 1f, 0.25f);
                lr.shadowCastingMode = ShadowCastingMode.Off;
                lr.receiveShadows = false;
                fx.arcs[i] = lr;
            }
            fx.JitterArcs(0.4f);

            // Anillo eléctrico breve que se expande.
            var ringGo = new GameObject("Onda_Chispazo");
            ringGo.transform.SetParent(go.transform, false);
            var rlr = ringGo.AddComponent<LineRenderer>();
            rlr.useWorldSpace = false;
            rlr.loop = true;
            rlr.positionCount = 28;
            rlr.startWidth = rlr.endWidth = 0.04f;
            rlr.sharedMaterial = arcMat;
            rlr.startColor = rlr.endColor = new Color(0.55f, 0.90f, 1f, 0.85f);
            for (int i = 0; i < 28; i++)
            {
                float a = i * Mathf.PI * 2f / 28f;
                rlr.SetPosition(i, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }
            fx.ring = ringGo.transform;
            fx.ring.localScale = Vector3.one * 0.25f;

            // Ráfaga de chispas con partículas físicas.
            var psGo = new GameObject("Chispas_Particulas");
            psGo.transform.SetParent(go.transform, false);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.085f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.99f, 1f), new Color(0.35f, 0.85f, 1f));
            main.gravityModifier = 1.15f;
            main.maxParticles = 64;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 48) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = psGo.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = sparkMat;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.06f;
            renderer.lengthScale = 2.4f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void JitterArcs(float reachScale)
        {
            if (arcs == null) return;
            for (int i = 0; i < arcs.Length; i++)
            {
                var lr = arcs[i];
                if (lr == null) continue;
                float angle = (i * (360f / arcs.Length) + Random.Range(-18f, 18f)) * Mathf.Deg2Rad;
                float pitch = Random.Range(-0.28f, 0.34f);
                Vector3 dir = new Vector3(Mathf.Cos(angle), pitch, Mathf.Sin(angle)).normalized;
                float length = maxRadius * reachScale * Random.Range(0.7f, 1.1f);
                for (int p = 0; p < lr.positionCount; p++)
                {
                    float u = p / (float)(lr.positionCount - 1);
                    Vector3 jitter = p == 0 ? Vector3.zero : Random.insideUnitSphere * (0.28f * u);
                    lr.SetPosition(p, dir * (length * u) + jitter);
                }
            }
        }

        private void Update()
        {
            float t = (Time.time - born) / life;
            if (t >= 1f) { Destroy(gameObject); return; }

            float fade = (1f - t) * (1f - t);
            float flicker = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 58f));
            flash.intensity = 14f * fade * flicker;

            if (ring != null)
            {
                float s = Mathf.Lerp(0.3f, maxRadius * 1.1f, Mathf.Sqrt(t));
                ring.localScale = new Vector3(s, 1f, s);
                var rlr = ring.GetComponent<LineRenderer>();
                if (rlr != null) rlr.startColor = rlr.endColor = new Color(0.55f, 0.90f, 1f, fade * 0.75f);
            }

            if (Time.time >= nextJitter)
            {
                nextJitter = Time.time + 0.045f;
                JitterArcs(Mathf.Lerp(0.5f, 1.05f, Mathf.Min(1f, t * 2.2f)));
            }
            if (arcs != null)
            {
                float a = Mathf.Clamp01(1f - t * 1.45f);
                for (int i = 0; i < arcs.Length; i++)
                {
                    if (arcs[i] == null) continue;
                    arcs[i].startWidth = 0.048f * a;
                    arcs[i].startColor = new Color(0.95f, 0.99f, 1f, a);
                    arcs[i].endColor = new Color(0.32f, 0.78f, 1f, a * 0.35f);
                }
            }
        }
    }

    /// <summary>Señales breves del Detector del Investigador (objetos clave o muestras del 07). Solo en su equipo.</summary>
    public static class SignalPings
    {
        private static readonly List<Vector3> spots = new();
        private static float until;

        public static IReadOnlyList<Vector3> Spots => Time.time < until ? spots : System.Array.Empty<Vector3>();
        public static float Remaining => Mathf.Max(0f, until - Time.time);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { spots.Clear(); until = 0f; }

        public static void Show(Vector3[] found, float seconds)
        {
            spots.Clear();
            if (found != null) spots.AddRange(found);
            until = found != null && found.Length > 0 ? Time.time + seconds : 0f;
        }
    }

    /// <summary>Aviso visual destacado en el HUD cuando un cepo del Guardabosques atrapa a una criatura.</summary>
    public static class TrapAlert
    {
        private static Vector3 at;
        private static float born, until, stunSeconds;

        public static bool IsActive => Time.time < until;
        public static Vector3 Position => at;
        public static float Age => Time.time - born;
        public static float Remaining => Mathf.Max(0f, until - Time.time);
        public static float StunSeconds => stunSeconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { born = until = stunSeconds = 0f; }

        public static void Trigger(Vector3 position, float stun)
        {
            at = position;
            born = Time.time;
            stunSeconds = stun;
            until = Time.time + Mathf.Max(4.5f, stun + 0.8f);
        }
    }

    /// <summary>Pequeña caja táctica abierta que despliega Logística bajo el suministro soltado.</summary>
    internal sealed class SupplyBoxVisual : MonoBehaviour
    {
        private static Material oliveMat, metalMat, stripeMat, interiorMat;

        public static GameObject Create(Vector3 at, float yaw)
        {
            if (oliveMat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material Make(Color c, float smooth, float metal)
                {
                    var m = new Material(shader) { color = c, hideFlags = HideFlags.HideAndDontSave };
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
                    return m;
                }
                oliveMat = Make(new Color(0.18f, 0.23f, 0.16f), 0.35f, 0.25f);
                metalMat = Make(new Color(0.14f, 0.15f, 0.16f), 0.50f, 0.80f);
                stripeMat = Make(new Color(0.86f, 0.58f, 0.14f), 0.40f, 0.10f);
                interiorMat = Make(new Color(0.08f, 0.09f, 0.09f), 0.15f, 0.10f);
            }

            var root = new GameObject("Caja_Logistica");
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));

            void Box(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, Quaternion? rot = null)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = name;
                Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(parent != null ? parent : root.transform, false);
                p.transform.SetLocalPositionAndRotation(pos, rot ?? Quaternion.identity);
                p.transform.localScale = scale;
                var r = p.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Base y paredes de la cajita (0.46 x 0.19 x 0.32 m).
            Box("Base", new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.04f, 0.32f), oliveMat);
            Box("Espuma", new Vector3(0f, 0.06f, 0f), new Vector3(0.40f, 0.05f, 0.26f), interiorMat);
            Box("Pared_F", new Vector3(0f, 0.10f, 0.145f), new Vector3(0.46f, 0.16f, 0.03f), oliveMat);
            Box("Pared_T", new Vector3(0f, 0.10f, -0.145f), new Vector3(0.46f, 0.16f, 0.03f), oliveMat);
            Box("Pared_I", new Vector3(-0.215f, 0.10f, 0f), new Vector3(0.03f, 0.16f, 0.28f), oliveMat);
            Box("Pared_D", new Vector3(0.215f, 0.10f, 0f), new Vector3(0.03f, 0.16f, 0.28f), oliveMat);
            // Franja táctica ámbar y cierres metálicos.
            Box("Franja", new Vector3(0f, 0.105f, 0.162f), new Vector3(0.36f, 0.035f, 0.008f), stripeMat);
            foreach (float sx in new[] { -0.13f, 0.13f })
                Box("Cierre", new Vector3(sx, 0.145f, 0.164f), new Vector3(0.045f, 0.045f, 0.016f), metalMat);
            foreach (float sx in new[] { -0.24f, 0.24f })
                Box("Asa", new Vector3(sx, 0.11f, 0f), new Vector3(0.025f, 0.025f, 0.12f), metalMat);

            // Tapa bisagrada abierta hacia atrás (-115°).
            var lidPivot = new GameObject("Tapa").transform;
            lidPivot.SetParent(root.transform, false);
            lidPivot.localPosition = new Vector3(0f, 0.18f, -0.15f);
            lidPivot.localRotation = Quaternion.Euler(-112f, 0f, 0f);
            Box("Tapa_Panel", new Vector3(0f, 0.02f, 0.15f), new Vector3(0.47f, 0.035f, 0.33f), oliveMat, lidPivot);
            Box("Tapa_Borde", new Vector3(0f, 0.035f, 0.15f), new Vector3(0.38f, 0.015f, 0.24f), metalMat, lidPivot);
            return root;
        }
    }

    /// <summary>Cepo metálico detallado del Guardabosques: aro de hierro forjado, ballestas laterales, cadena con estaca, quijadas dentadas curvas y plato central.</summary>
    internal sealed class BearTrapVisual : MonoBehaviour
    {
        private Transform jawLeft, jawRight;
        private bool sprung;
        private static Material ironMat, steelMat, rustMat, panMat, sparkMat;

        public static BearTrapVisual Create(Vector3 at, float yaw, bool alreadySprung)
        {
            if (ironMat == null)
            {
                var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var unlit = Shader.Find("Sprites/Default") ?? lit;
                Material Make(Color c, float smooth, float metal)
                {
                    var m = new Material(lit) { color = c, hideFlags = HideFlags.HideAndDontSave };
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
                    return m;
                }
                ironMat = Make(new Color(0.13f, 0.14f, 0.15f), 0.42f, 0.85f);
                steelMat = Make(new Color(0.46f, 0.49f, 0.52f), 0.72f, 0.92f);
                rustMat = Make(new Color(0.28f, 0.17f, 0.11f), 0.25f, 0.55f);
                panMat = Make(new Color(0.38f, 0.29f, 0.16f), 0.45f, 0.65f);
                sparkMat = new Material(unlit) { color = new Color(1f, 0.82f, 0.42f, 1f), hideFlags = HideFlags.HideAndDontSave };
            }

            var root = new GameObject("Cepo_Guardabosques");
            root.transform.SetPositionAndRotation(at + Vector3.up * 0.012f, Quaternion.Euler(0f, yaw, 0f));

            void Box(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, Quaternion? rot = null)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = name;
                Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(parent != null ? parent : root.transform, false);
                p.transform.SetLocalPositionAndRotation(pos, rot ?? Quaternion.identity);
                p.transform.localScale = scale;
                var r = p.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            void Cyl(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, Quaternion? rot = null)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                p.name = name;
                Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(parent != null ? parent : root.transform, false);
                p.transform.SetLocalPositionAndRotation(pos, rot ?? Quaternion.identity);
                p.transform.localScale = scale;
                var r = p.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Cruceta estructural y eje de bisagra.
            Box("Barra_Base", new Vector3(0f, 0.014f, 0f), new Vector3(0.56f, 0.022f, 0.055f), ironMat);
            Box("Eje_Bisagra", new Vector3(0f, 0.024f, 0f), new Vector3(0.05f, 0.028f, 0.48f), ironMat);

            // Ballestas en V a izquierda y derecha (muelles metálicos reales de cepo).
            foreach (float s in new[] { -1f, 1f })
            {
                Box("Muelle_Inf", new Vector3(s * 0.30f, 0.018f, 0f), new Vector3(0.18f, 0.018f, 0.07f), rustMat);
                Box("Muelle_Sup", new Vector3(s * 0.29f, 0.055f, 0f), new Vector3(0.17f, 0.016f, 0.065f), rustMat, null, Quaternion.Euler(0f, 0f, s * -16f));
                Cyl("Ojal_Muelle", new Vector3(s * 0.39f, 0.036f, 0f), new Vector3(0.055f, 0.036f, 0.055f), ironMat, null, Quaternion.Euler(90f, 0f, 0f));
            }

            // Plato disparador central con aro de latón oxidado.
            Cyl("Plato_Base", new Vector3(0f, 0.026f, 0f), new Vector3(0.20f, 0.012f, 0.20f), panMat);
            Cyl("Plato_Tornillo", new Vector3(0f, 0.034f, 0f), new Vector3(0.045f, 0.010f, 0.045f), steelMat);
            Box("Gatillo", new Vector3(0f, 0.025f, 0.11f), new Vector3(0.03f, 0.016f, 0.14f), rustMat);

            // Cadena metálica corta + estaca clavada en tierra a un lado.
            for (int i = 0; i < 4; i++)
                Box($"Eslabon_{i}", new Vector3(0.41f + i * 0.048f, 0.016f, 0.03f * (i % 2 == 0 ? 1f : -1f)),
                    new Vector3(0.055f, 0.018f, 0.028f), i % 2 == 0 ? ironMat : rustMat, null, Quaternion.Euler(0f, i * 24f, i % 2 == 0 ? 0f : 35f));
            Cyl("Estaca", new Vector3(0.61f, 0.045f, 0.01f), new Vector3(0.038f, 0.085f, 0.038f), ironMat, null, Quaternion.Euler(0f, 0f, -12f));

            var trap = root.AddComponent<BearTrapVisual>();
            trap.jawLeft = MakeCurvedJaw(root.transform, -1f, Box);
            trap.jawRight = MakeCurvedJaw(root.transform, 1f, Box);
            trap.sprung = alreadySprung;
            trap.ApplyJawPose();
            return trap;
        }

        private static Transform MakeCurvedJaw(Transform parent, float side, System.Action<string, Vector3, Vector3, Material, Transform, Quaternion?> box)
        {
            var pivot = new GameObject(side < 0f ? "Quijada_I" : "Quijada_D").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = new Vector3(0f, 0.032f, 0f);

            // Semicírculo metálico construido en 6 segmentos con 7 dientes metálicos afilados.
            const int segs = 6;
            const float radius = 0.225f;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.Lerp(-86f, 86f, i / (float)segs) * Mathf.Deg2Rad;
                float a1 = Mathf.Lerp(-86f, 86f, (i + 1f) / segs) * Mathf.Deg2Rad;
                Vector3 p0 = new(side * Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = new(side * Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Vector3 mid = (p0 + p1) * 0.5f;
                Vector3 dir = p1 - p0;
                box("Arco", mid, new Vector3(0.034f, 0.028f, dir.magnitude + 0.015f), ironMat, pivot, Quaternion.LookRotation(dir));
            }
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(-68f, 68f, i / 6f) * Mathf.Deg2Rad;
                Vector3 p = new(side * Mathf.Cos(a) * (radius - 0.012f), 0.038f, Mathf.Sin(a) * (radius - 0.012f));
                Quaternion tilt = Quaternion.Euler(0f, -a * Mathf.Rad2Deg * side, side * 14f);
                box("Diente", p, new Vector3(0.016f, 0.062f, 0.024f), steelMat, pivot, tilt);
            }
            return pivot;
        }

        public void SetSprung(bool value)
        {
            if (value == sprung) return;
            sprung = value;
            ApplyJawPose();
            if (sprung) SpawnSnapSparks();
        }

        private void ApplyJawPose()
        {
            float angle = sprung ? 76f : 6f;
            if (jawLeft != null) jawLeft.localRotation = Quaternion.Euler(0f, 0f, -angle);
            if (jawRight != null) jawRight.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void SpawnSnapSparks()
        {
            var go = new GameObject("Chispas_Cepo");
            go.transform.position = transform.position + Vector3.up * 0.14f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.2f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.42f, 0.15f));
            main.gravityModifier = 1.3f;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.16f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = sparkMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Destroy(go, 1.2f);
        }
    }
}
