using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Players;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Fotos de los seis personajes juntos en cada postura, y su brazo en primera persona (BuildLogs/Captures/seis_*.png). Solo con -Graphics.</summary>
    public class CharacterLineupCaptureTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private static readonly Vector3 Stage = new Vector3(0f, 60f, 0f);
        private readonly GameObject[] all = new GameObject[PlayerAppearance.Count];
        private Camera cam;
        private RenderTexture target;

        [UnityTest]
        public IEnumerator CaptureTheSixInEveryPosture()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return SetStage();
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                yield return Pose("frente", 0f, 0f, 50);
                yield return Pose("espalda", 180f, 0f, 30);
                foreach (var g in all) g.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
                yield return Pose("linterna", 30f, 0f, 60);
                yield return Pose("andar", 90f, 3.2f, 45);
                yield return Pose("correr", 40f, 5.2f, 44);
                for (int i = 0; i < all.Length; i++) yield return Close(i);
                foreach (var g in all) g.GetComponent<PlayerVitals>().ServerHit(Vector3.zero);
                yield return Pose("caido", 90f, 0f, 90);
            }
            finally
            {
                Time.captureDeltaTime = 0f;
            }
            foreach (var g in all) g.GetComponent<NetworkObject>().Despawn();

            // El propio jugador: agachado visto desde fuera y sus brazos en primera persona.
            var look = player.GetComponent<PlayerAppearance>();
            var input = player.GetComponent<PlayerInputReader>();
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            for (int i = 0; i < all.Length; i++)
            {
                look.ServerSetLook((PlayerLook)i);
                input.Simulated = new PlayerInputFrame { CrouchHeld = false };
                yield return new WaitForSeconds(0.4f);
                own.targetTexture = target;
                Shot(own, "seis_mano_" + (PlayerLook)i);
                own.targetTexture = null;
                input.Simulated = new PlayerInputFrame { CrouchHeld = true };
                yield return new WaitForSeconds(0.6f);
                var skins = player.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (var r in skins) r.enabled = true;
                var arms = own.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
                foreach (var r in arms) r.enabled = false;
                cam.transform.position = player.transform.position + player.transform.forward * 3.4f + player.transform.right * 1.5f + Vector3.up * 0.9f;
                cam.transform.LookAt(player.transform.position + Vector3.up * 0.55f);
                Shot(cam, "seis_agachado_" + (PlayerLook)i);
                foreach (var r in skins) r.enabled = false;
                foreach (var r in arms) r.enabled = true;
            }
            input.Simulated = null;
        }

        private IEnumerator SetStage()
        {
            yield return WaitGrounded();
            target = new RenderTexture(1920, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam = new GameObject("Externa").AddComponent<Camera>();
            cam.targetTexture = target;
            cam.fieldOfView = 24f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.17f, 0.18f);
            foreach (var (yaw, power) in new[] { (150f, 1.7f), (-130f, 0.7f), (10f, 0.8f) })
            {
                var sun = new GameObject("Luz").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = power;
                sun.shadows = yaw > 100f ? LightShadows.Soft : LightShadows.None;
                sun.transform.rotation = Quaternion.Euler(35f, yaw, 0f);
            }
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = Stage + Vector3.down * 0.05f;
            floor.transform.localScale = new Vector3(70f, 0.1f, 70f);
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, Spot(i), Quaternion.identity);
                all[i].GetComponent<NetworkObject>().SpawnWithOwnership((ulong)(90 + i), destroyWithScene: true);
                all[i].GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
                all[i].GetComponent<PlayerAppearance>().ServerSetLook((PlayerLook)i);
                all[i].GetComponent<CharacterAnimator>().GestureForTests = IdleGesture.None;
            }
        }

        /// <summary>Cada gesto en reposo, los seis a la vez (gesto_*.png).</summary>
        [UnityTest]
        public IEnumerator CaptureTheIdleGestures()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return SetStage();
            foreach (var g in all) g.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                yield return Pose("quietos", 20f, 0f, 60);
                foreach (IdleGesture g in System.Enum.GetValues(typeof(IdleGesture)))
                {
                    if (g == IdleGesture.None) continue;
                    foreach (var a in all) a.GetComponent<CharacterAnimator>().GestureForTests = g;
                    yield return Pose("gesto_" + g, 20f, 0f, 75);
                    foreach (var a in all)
                    {
                        Assert.AreEqual(g, a.GetComponent<CharacterAnimator>().Doing);
                        a.GetComponent<CharacterAnimator>().GestureForTests = IdleGesture.None;
                    }
                    // Andar lo corta.
                    for (int f = 0; f < 30; f++)
                    {
                        for (int i = 0; i < all.Length; i++) all[i].transform.position += Vector3.forward * 0.04f;
                        yield return null;
                    }
                    Assert.IsTrue(all.All(a => a.GetComponent<CharacterAnimator>().Doing == IdleGesture.None), "Al andar se corta " + g);
                }
            }
            finally { Time.captureDeltaTime = 0f; }
        }

        /// <summary>
        /// Un recorrido completo (parado, andar, correr, frenar, girar, de lado, hacia atrás, en diagonal y agachado): los pies que pisan
        /// no patinan y ningún hueso da un salto. Con SW_VIDEO=1 guarda los fotogramas (BuildLogs/Captures/mov/).
        /// </summary>
        [UnityTest]
        public IEnumerator TheyMoveFluentlyWithoutSlidingOrJumping()
        {
            yield return SetStage();
            bool film = System.Environment.GetEnvironmentVariable("SW_VIDEO") == "1" && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            if (film) Directory.CreateDirectory("BuildLogs/Captures/mov");
            for (int i = 0; i < 70; i++) // rayas en el suelo: se ve si un pie resbala
            {
                var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(line.GetComponent<Collider>());
                line.transform.position = Stage + new Vector3(3f, 0.001f, -20f + i * 0.75f);
                line.transform.localScale = new Vector3(26f, 0.004f, 0.03f);
                line.GetComponent<Renderer>().material.color = new Color(0.25f, 0.27f, 0.3f);
            }
            target = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            var legs = new (float until, float yaw, Vector3 way, float speed, bool low, string name)[]
            {
                (1.5f, 0f, Vector3.zero, 0f, false, "parado"), (3.6f, 0f, Vector3.forward, 3.2f, false, "andar"), (5.2f, 0f, Vector3.forward, 5.2f, false, "correr"), (6.4f, 0f, Vector3.zero, 0f, false, "frenar"),
                (7.4f, 130f, Vector3.zero, 0f, false, "girar"), (8.8f, 0f, Vector3.right, 3.2f, false, "derecha"), (10.2f, 0f, Vector3.left, 3.2f, false, "izquierda"), (11.6f, 0f, Vector3.back, 3.2f, false, "atrás"),
                (13f, 0f, new Vector3(0.7f, 0f, 0.7f), 3.2f, false, "diagonal"), (14f, 0f, Vector3.zero, 0f, false, "parar"), (16f, 0f, Vector3.forward, 1.8f, true, "agachado"), (17f, 0f, Vector3.zero, 0f, true, "agachado quieto"), (18f, 0f, Vector3.zero, 0f, false, "levantarse"),
            };
            int[] order = { 1, 4, 0, 3, 2, 5 };
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var crouch = typeof(PlayerMotor).GetField("crouching", hidden);
            var value = typeof(NetworkVariable<bool>).GetField("m_InternalValue", hidden);
            var changed = typeof(PlayerMotor).GetMethod("OnCrouchChanged", hidden);
            bool wasLow = false;
            foreach (var g in all) g.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            var at = new Vector3[6];
            for (int i = 0; i < 6; i++) at[order[i]] = Stage + new Vector3(i * 1.7f, 0f, -8f);
            const int bones = 17;
            var turns = new Quaternion[6, bones]; var steps = new Vector3[6, bones]; var balls = new Vector3[6, 2]; var downs = new bool[6, 2];
            var slides = new System.Collections.Generic.List<float>();
            var jumps = new System.Collections.Generic.List<(float size, string what)>();
            var skin = all.Select(g => g.GetComponentsInChildren<CharacterSkeleton>().First(l => l.gameObject.activeInHierarchy)).ToArray();
            float yaw = 0f; Vector3 velocity = Vector3.zero, eye = at[1];
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                for (int f = 0; f < 18 * 60; f++)
                {
                    float t = f / 60f;
                    var leg = legs.First(l => t < l.until);
                    yaw += (leg.yaw != 0f ? leg.yaw : 0f) / 60f;
                    velocity = Vector3.MoveTowards(velocity, Quaternion.Euler(0f, yaw, 0f) * leg.way * leg.speed, 14f / 60f);
                    for (int i = 0; i < 6; i++)
                    {
                        at[i] += velocity / 60f;
                        all[i].transform.SetPositionAndRotation(at[i], Quaternion.Euler(0f, yaw, 0f));
                        if (leg.low == wasLow) continue;
                        // Agacharse lo escribe su dueño, que aquí no existe: se cambia por dentro.
                        var motor = all[i].GetComponent<PlayerMotor>();
                        value.SetValue(crouch.GetValue(motor), leg.low);
                        changed.Invoke(motor, new object[] { wasLow, leg.low });
                    }
                    wasLow = leg.low;
                    yield return null;
                    for (int i = 0; i < 6; i++)
                    {
                        var a = all[i].GetComponent<CharacterAnimator>();
                        for (int s = 0; s < 2; s++)
                        {
                            var foot = a.Bone(s == 0 ? CharacterBone.LeftFoot : CharacterBone.RightFoot);
                            Vector3 ball = foot.position + foot.rotation * new Vector3(0f, -0.10f, 0.13f); ball.y = 0f;
                            bool down = a.FootDown(s);
                            if (f > 30 && down && downs[i, s]) { float v = Vector3.Distance(ball, balls[i, s]) * 60f; slides.Add(v); if (v > 0.8f && i == 1) Debug.Log($"[PATINA] {t:0.00}s {leg.name} pie {s}: {v:0.00} m/s"); }
                            balls[i, s] = ball; downs[i, s] = down;
                        }
                        for (int b = 0; b < bones; b++)
                        {
                            Quaternion now = Quaternion.Inverse(all[i].transform.rotation) * skin[i].Real[b].rotation, change = now * Quaternion.Inverse(turns[i, b]);
                            if (change.w < 0f) change = new Quaternion(-change.x, -change.y, -change.z, -change.w);
                            Vector3 step = new Vector3(change.x, change.y, change.z) * 2f * Mathf.Rad2Deg;
                            if (f > 30) jumps.Add(((step - steps[i, b]).magnitude, $"{t:0.00}s {leg.name} {(PlayerLook)i} {(CharacterBone)b}"));
                            turns[i, b] = now; steps[i, b] = step;
                        }
                    }
                    if (!film || f % 3 != 0) continue;
                    eye = Vector3.Lerp(eye, at[1], 0.35f);
                    cam.fieldOfView = 34f;
                    cam.transform.position = eye + new Vector3(-3.9f, 1.25f, 1.3f);
                    cam.transform.LookAt(eye + new Vector3(0.6f, 0.86f, 0.1f));
                    Shot(cam, $"mov/{f / 3:0000}");
                }
            }
            finally { Time.captureDeltaTime = 0f; }
            slides.Sort();
            jumps.Sort((x, y) => y.size.CompareTo(x.size));
            float typical = slides[(int)(slides.Count * 0.95f)], worst = slides[slides.Count - 1], sharp = jumps[jumps.Count / 1000].size;
            Debug.Log($"[FLUIDEZ] pie apoyado: 95 % por debajo de {typical:0.000} m/s, peor {worst:0.00}; cambios de giro: 99,9 % por debajo de {sharp:0.0}°, peor {jumps[0].size:0.0}°");
            foreach (var j in jumps.Where(j => j.size > 6f).GroupBy(j => j.what.Substring(j.what.IndexOf(' ') + 1)).Take(16)) Debug.Log($"[SALTO] {j.First().size:0.0}° {j.First().what} (x{j.Count()})");
            Assert.Less(typical, 0.10f, "Los pies patinan");
            Assert.Less(jumps[0].size, 16f, "Salto brusco: " + jumps[0].what);
        }

        /// <summary>
        /// Los ocho se agachan y se levantan quietos, a medias, andando y corriendo (usuario, 2026-12-31: «más naturales»): el cuerpo baja de verdad,
        /// cabe en los conductos, no salta y los pies que pisan no patinan. Con -Graphics guarda los fotogramas (BuildLogs/Captures/agachado/).
        /// </summary>
        [UnityTest]
        public IEnumerator CrouchingIsNaturalAndNeverJumps()
        {
            yield return SetStage();
            bool film = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            if (film) Directory.CreateDirectory("BuildLogs/Captures/agachado");
            target = new RenderTexture(540, 600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            cam.fieldOfView = 24f;
            var legs = new (float until, Vector3 way, float speed, bool low, string name)[]
            {
                (0.6f, Vector3.zero, 0f, false, "de pie"), (1.8f, Vector3.zero, 0f, true, "agacharse"), (2.6f, Vector3.zero, 0f, false, "levantarse"),
                (2.8f, Vector3.zero, 0f, true, "a medias"), (3.6f, Vector3.zero, 0f, false, "arrepentirse"), (4.4f, Vector3.zero, 0f, true, "agacharse otra vez"),
                (6.4f, Vector3.forward, 1.8f, true, "andar agachado"), (7.4f, Vector3.right, 1.8f, true, "de lado"), (8.4f, Vector3.back, 1.8f, true, "hacia atrás"), (9f, Vector3.zero, 0f, true, "parar agachado"),
                (9.8f, Vector3.forward, 1.8f, true, "salir"), (10.8f, Vector3.forward, 3.2f, false, "levantarse andando"), (11.8f, Vector3.forward, 5.2f, false, "correr"), (12.8f, Vector3.forward, 1.8f, true, "agacharse corriendo"), (13.4f, Vector3.zero, 0f, true, "final"),
            };
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var crouch = typeof(PlayerMotor).GetField("crouching", hidden);
            var value = typeof(NetworkVariable<bool>).GetField("m_InternalValue", hidden);
            int n = all.Length;
            for (int i = 1; i < n; i += 2) all[i].GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            var turns = new Quaternion[n, 17]; var steps = new Vector3[n, 17]; var balls = new Vector3[n, 2]; var downs = new bool[n, 2]; var tall = new float[n];
            var slides = new System.Collections.Generic.List<float>();
            var jumps = new System.Collections.Generic.List<(float size, string what)>();
            float highest = 0f, lowest = 9f, deepest = 9f;
            Vector3 velocity = Vector3.zero, moved = Vector3.zero;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                for (int f = 0; f < 13.4f * 60; f++)
                {
                    float t = f / 60f;
                    var leg = legs.First(l => t < l.until);
                    velocity = Vector3.MoveTowards(velocity, leg.way * leg.speed, 14f / 60f);
                    moved += velocity / 60f;
                    for (int i = 0; i < n; i++)
                    {
                        all[i].transform.SetPositionAndRotation(Spot(i) + Vector3.left * 3f * (i % 2) + moved, Quaternion.identity);
                        value.SetValue(crouch.GetValue(all[i].GetComponent<PlayerMotor>()), leg.low); // lo escribe su dueño, que aquí no existe
                    }
                    yield return null;
                    for (int i = 0; i < n; i++)
                    {
                        var a = all[i].GetComponent<CharacterAnimator>();
                        float ground = all[i].transform.position.y, head = a.Bone(CharacterBone.Head).position.y - ground;
                        if (f == 30) tall[i] = head;
                        // Ya asentado, agachado: la cabeza queda baja (en el conducto caben 1,40 m).
                        if (leg.low && t > (leg.name == "agacharse corriendo" ? 12.4f : legs[System.Array.IndexOf(legs, leg) - 1].until + 0.55f)) highest = Mathf.Max(highest, head);
                        if (leg.name == "agacharse") lowest = Mathf.Min(lowest, head / tall[i]);
                        for (int s = 0; s < 2; s++)
                        {
                            var foot = a.Bone(s == 0 ? CharacterBone.LeftFoot : CharacterBone.RightFoot);
                            Vector3 ball = foot.position + foot.rotation * new Vector3(0f, -0.10f, 0.13f);
                            deepest = Mathf.Min(deepest, a.Bone(s == 0 ? CharacterBone.LeftLowerLeg : CharacterBone.RightLowerLeg).position.y - ground);
                            ball.y = 0f;
                            bool down = a.FootDown(s);
                            if (f > 30 && down && downs[i, s]) slides.Add(Vector3.Distance(ball, balls[i, s]) * 60f);
                            balls[i, s] = ball; downs[i, s] = down;
                        }
                        for (int b = 0; b < 17; b++)
                        {
                            Quaternion now = a.Bone((CharacterBone)b).rotation, change = now * Quaternion.Inverse(turns[i, b]);
                            if (change.w < 0f) change = new Quaternion(-change.x, -change.y, -change.z, -change.w);
                            Vector3 step = new Vector3(change.x, change.y, change.z) * 2f * Mathf.Rad2Deg;
                            if (f > 30) jumps.Add(((step - steps[i, b]).magnitude, $"{t:0.00}s {leg.name} {(PlayerLook)i} {(CharacterBone)b}"));
                            turns[i, b] = now; steps[i, b] = step;
                        }
                    }
                    if (!film || f % 4 != 0) continue;
                    foreach (int i in new[] { 0, 1, 7 })
                    {
                        Vector3 at = all[i].transform.position;
                        for (int o = 0; o < n; o++) if (o != i) all[o].transform.position += Vector3.down * 50f; // solo él en la foto
                        cam.transform.position = at + (i == 0 ? new Vector3(4.9f, 1.1f, 0.4f) : new Vector3(2.6f, 1.25f, 4.1f));
                        cam.transform.LookAt(at + Vector3.up * 0.86f);
                        Shot(cam, $"agachado/{(PlayerLook)i}_{f / 4:000}");
                        for (int o = 0; o < n; o++) if (o != i) all[o].transform.position += Vector3.up * 50f;
                    }
                }
            }
            finally { Time.captureDeltaTime = 0f; }
            slides.Sort();
            jumps.Sort((x, y) => y.size.CompareTo(x.size));
            float typical = slides[(int)(slides.Count * 0.95f)];
            Debug.Log($"[AGACHADO] cabeza: como mucho a {highest:0.00} m, baja hasta el {lowest * 100f:0} %; rodilla más baja a {deepest:0.00} m; pies: 95 % por debajo de {typical:0.000} m/s; peor cambio de giro {jumps[0].size:0.0}°");
            foreach (var j in jumps.Where(j => j.size > 6f).GroupBy(j => j.what.Substring(j.what.IndexOf(' ') + 1)).Take(16)) Debug.Log($"[SALTO] {j.First().size:0.0}° {j.First().what} (x{j.Count()})");
            Assert.Less(highest, 1.16f, "Agachado, la cabeza queda demasiado alta para un conducto");
            Assert.Less(lowest, 0.76f, "Casi no se agacha");
            Assert.Greater(deepest, 0.07f, "La rodilla se mete en el suelo");
            Assert.Less(typical, 0.10f, "Los pies patinan");
            Assert.Less(jumps[0].size, 16f, "Salto brusco: " + jumps[0].what);
        }

        /// <summary>
        /// Los ocho saltan parados, andando, corriendo y de lado (usuario, 2026-12-31): despegan, recogen las piernas, caen y se asientan sin tirones,
        /// con los pies por encima del suelo. Con -Graphics guarda los fotogramas (BuildLogs/Captures/saltar/).
        /// </summary>
        [UnityTest]
        public IEnumerator JumpingIsNaturalInEveryDirection()
        {
            yield return SetStage();
            bool film = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            if (film) Directory.CreateDirectory("BuildLogs/Captures/saltar");
            target = new RenderTexture(540, 600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            cam.fieldOfView = 27f;
            var legs = new (float until, Vector3 way, float speed, string name)[]
            {
                (1.6f, Vector3.zero, 0f, "parado"), (3.2f, Vector3.forward, 3.2f, "andando"), (5.2f, Vector3.forward, 5.2f, "corriendo"), (6.6f, Vector3.right, 3.2f, "de lado"), (8.4f, Vector3.zero, 0f, "al parar"),
            };
            var leaps = new[] { 0.6f, 2.3f, 4.1f, 5.8f, 7.2f };
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var count = typeof(PlayerMotor).GetField("leaps", hidden);
            var value = typeof(NetworkVariable<byte>).GetField("m_InternalValue", hidden);
            int n = all.Length, done = 0, seen = 0;
            for (int i = 1; i < n; i += 2) all[i].GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            var settings = all[0].GetComponent<PlayerMotor>().Settings;
            var turns = new Quaternion[n, 17]; var steps = new Vector3[n, 17];
            var jumps = new System.Collections.Generic.List<(float size, string what)>();
            float deepest = 9f, up = 0f, rise = 0f;
            Vector3 velocity = Vector3.zero, moved = Vector3.zero;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                for (int f = 0; f < 8.4f * 60; f++)
                {
                    float t = f / 60f;
                    var leg = legs.First(l => t < l.until);
                    bool off = done < leaps.Length && t >= leaps[done];
                    if (off) { done++; rise = JumpModel.LaunchSpeed(settings.JumpHeight, settings.Gravity); }
                    if (rise != 0f || up > 0f)
                    {
                        up += rise / 60f;
                        rise += settings.Gravity / 60f;
                        if (up <= 0f) up = rise = 0f;
                    }
                    velocity = Vector3.MoveTowards(velocity, leg.way * leg.speed, 14f / 60f * (up > 0f ? settings.AirControl : 1f));
                    moved += velocity / 60f;
                    for (int i = 0; i < n; i++)
                    {
                        all[i].transform.SetPositionAndRotation(Spot(i) + Vector3.left * 3f * (i % 2) + moved + Vector3.up * up, Quaternion.identity);
                        if (off) value.SetValue(count.GetValue(all[i].GetComponent<PlayerMotor>()), (byte)done);
                    }
                    Physics.SyncTransforms();
                    yield return null;
                    for (int i = 0; i < n; i++)
                    {
                        var a = all[i].GetComponent<CharacterAnimator>();
                        if (i == 0 && a.InAir && !wasUp) seen++;
                        if (i == 0) wasUp = a.InAir;
                        foreach (var foot in new[] { a.Bone(CharacterBone.LeftFoot), a.Bone(CharacterBone.RightFoot) })
                            deepest = Mathf.Min(deepest, (foot.position + foot.rotation * new Vector3(0f, -0.10f, 0.10f)).y - Stage.y);
                        for (int b = 0; b < 17; b++)
                        {
                            Quaternion now = a.Bone((CharacterBone)b).rotation, change = now * Quaternion.Inverse(turns[i, b]);
                            if (change.w < 0f) change = new Quaternion(-change.x, -change.y, -change.z, -change.w);
                            Vector3 step = new Vector3(change.x, change.y, change.z) * 2f * Mathf.Rad2Deg;
                            if (f > 30) jumps.Add(((step - steps[i, b]).magnitude, $"{t:0.00}s {leg.name} {(PlayerLook)i} {(CharacterBone)b}"));
                            turns[i, b] = now; steps[i, b] = step;
                        }
                    }
                    if (!film || f % 3 != 0) continue;
                    foreach (int i in new[] { 0, 7 })
                    {
                        Vector3 at = all[i].transform.position, eye = at; eye.y = Stage.y;
                        for (int o = 0; o < n; o++) if (o != i) all[o].transform.position += Vector3.down * 50f;
                        cam.transform.position = eye + (i == 0 ? new Vector3(4.9f, 1.2f, 0.4f) : new Vector3(2.6f, 1.35f, 4.1f));
                        cam.transform.LookAt(eye + Vector3.up * 1.12f);
                        Shot(cam, $"saltar/{(PlayerLook)i}_{f / 3:000}");
                        for (int o = 0; o < n; o++) if (o != i) all[o].transform.position += Vector3.up * 50f;
                    }
                }
            }
            finally { Time.captureDeltaTime = 0f; }
            jumps.Sort((x, y) => y.size.CompareTo(x.size));
            Debug.Log($"[SALTAR] vistos {seen} de {leaps.Length}; suela más baja {deepest:0.000} m; peor cambio de giro {jumps[0].size:0.0}°");
            foreach (var j in jumps.Where(j => j.size > 8f).GroupBy(j => j.what.Substring(j.what.IndexOf(' ') + 1)).Take(16)) Debug.Log($"[SALTO] {j.First().size:0.0}° {j.First().what} (x{j.Count()})");
            Assert.AreEqual(leaps.Length, seen, "Todos los saltos se ven");
            Assert.Greater(deepest, -0.06f, "Los pies se meten en el suelo");
            Assert.Less(jumps[0].size, 26f, "Salto brusco: " + jumps[0].what); // despegar y caer son golpes de verdad: más margen que al andar
        }

        private bool wasUp;

        /// <summary>Andar, ir de lado, en diagonal y hacia atrás con la linterna en la mano, vistos de frente y de perfil (SW_VIDEO=1; BuildLogs/Captures/paso/).</summary>
        [UnityTest]
        public IEnumerator FilmWalkingAndStrafing()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || System.Environment.GetEnvironmentVariable("SW_VIDEO") != "1") Assert.Ignore("Solo para grabar (SW_VIDEO=1 y -Graphics).");
            yield return SetStage();
            Directory.CreateDirectory("BuildLogs/Captures/paso");
            target = new RenderTexture(480, 600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            cam.fieldOfView = 26f;
            for (int i = 0; i < 90; i++) // cuadrícula: se ve si un pie resbala
                foreach (bool wide in new[] { true, false })
                {
                    var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.Destroy(line.GetComponent<Collider>());
                    line.transform.position = Stage + (wide ? new Vector3(0f, 0.001f, -30f + i * 0.75f) : new Vector3(-30f + i * 0.75f, 0.001f, 0f));
                    line.transform.localScale = wide ? new Vector3(66f, 0.004f, 0.02f) : new Vector3(0.02f, 0.004f, 66f);
                    line.GetComponent<Renderer>().material.color = new Color(0.25f, 0.27f, 0.3f);
                }
            foreach (var g in all) g.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            var ways = new (string name, Vector3 way, float speed)[]
            {
                ("andar", Vector3.forward, 3.2f), ("derecha", Vector3.right, 3.2f), ("izquierda", Vector3.left, 3.2f),
                ("diagonal", new Vector3(-0.7f, 0f, 0.7f), 3.2f), ("atras", Vector3.back, 3.2f), ("despacio", Vector3.forward, 1.5f),
            };
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                foreach (int who in new[] { 0, 1 })
                {
                    Vector3 at = Stage + new Vector3(-12f + who * 24f, 0f, 0f), velocity = Vector3.zero;
                    for (int i = 0; i < 6; i++) if (i != who) all[i].transform.position = Stage + new Vector3(i * 2f, 0f, -34f);
                    foreach (var (name, way, speed) in ways)
                        for (int f = 0; f < 96; f++)
                        {
                            velocity = Vector3.MoveTowards(velocity, way * speed, 14f / 60f);
                            at += velocity / 60f;
                            all[who].transform.SetPositionAndRotation(at, Quaternion.identity);
                            yield return null;
                            if (f % 2 != 0) continue;
                            foreach (bool front in new[] { true, false })
                            {
                                cam.transform.position = at + (front ? new Vector3(1.0f, 1.15f, 4.6f) : new Vector3(4.6f, 1.15f, 0.6f));
                                cam.transform.LookAt(at + Vector3.up * 0.88f);
                                Shot(cam, $"paso/{who}_{name}_{(front ? "f" : "p")}_{f / 2:00}");
                            }
                        }
                }
            }
            finally { Time.captureDeltaTime = 0f; }
        }

        /// <summary>Los seis hacen cada gesto entero, lo cortan a medias echando a andar, usan algo, cambian la batería y se arrastran: ningún brazo salta.</summary>
        [UnityTest]
        public IEnumerator GesturesFlowAndCanBeCut()
        {
            yield return SetStage();
            bool film = System.Environment.GetEnvironmentVariable("SW_VIDEO") == "1" && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            if (film) Directory.CreateDirectory("BuildLogs/Captures/ges");
            target = new RenderTexture(1280, 480, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            var bodies = all.Select(g => g.GetComponent<CharacterAnimator>()).ToArray();
            var skin = all.Select(g => g.GetComponentsInChildren<CharacterSkeleton>().First(l => l.gameObject.activeInHierarchy)).ToArray();
            var turns = new Quaternion[6, 17]; var steps = new Vector3[6, 17];
            float worst = 0f; string where = ""; int frame = 0;
            var found = new System.Collections.Generic.Dictionary<string, float>();
            var facing = Quaternion.Euler(0f, 20f, 0f);
            IEnumerator Run(string name, float seconds, float speed)
            {
                int first = frame;
                for (; frame < first + Mathf.RoundToInt(seconds * 60f); frame++)
                {
                    foreach (var g in all) g.transform.position += facing * Vector3.forward * (speed / 60f);
                    yield return null;
                    for (int i = 0; i < 6; i++)
                        for (int b = 0; b < 17; b++)
                        {
                            Quaternion now = Quaternion.Inverse(all[i].transform.rotation) * skin[i].Real[b].rotation, change = now * Quaternion.Inverse(turns[i, b]);
                            if (change.w < 0f) change = new Quaternion(-change.x, -change.y, -change.z, -change.w);
                            Vector3 step = new Vector3(change.x, change.y, change.z) * 2f * Mathf.Rad2Deg;
                            float jump = (step - steps[i, b]).magnitude;
                            turns[i, b] = now; steps[i, b] = step;
                            if (frame < 30) continue;
                            string key = $"{name} {(PlayerLook)i} {(CharacterBone)b}";
                            if (jump > 5f && (!found.TryGetValue(key, out float old) || jump > old)) found[key] = jump;
                            if (jump > worst) { worst = jump; where = key + $" a {(frame - first) / 60f:0.00}s"; }
                        }
                    if (!film || frame % 6 != 0) continue;
                    Vector3 middle = all.Aggregate(Vector3.zero, (sum, g) => sum + g.transform.position) / 6f;
                    cam.fieldOfView = 24f;
                    cam.transform.position = middle + new Vector3(0f, 1.15f, 8.6f);
                    cam.transform.LookAt(middle + Vector3.up * 0.9f);
                    Shot(cam, $"ges/{frame / 6:0000}");
                }
                Debug.Log($"[TRAMO] {name} {frame / 60f:0.0}");
            }
            for (int i = 0; i < 6; i++) all[i].transform.SetPositionAndRotation(Spot(i), facing);
            foreach (var g in all) g.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                yield return Run("reposo", 1f, 0f);
                foreach (IdleGesture g in System.Enum.GetValues(typeof(IdleGesture)))
                {
                    if (g == IdleGesture.None) continue;
                    foreach (var b in bodies) b.GestureForTests = g;
                    yield return Run(g.ToString(), 0.1f, 0f);
                    foreach (var b in bodies) b.GestureForTests = IdleGesture.None;
                    Assert.IsTrue(bodies.All(b => b.Doing == g), "No empieza " + g);
                    for (int k = 0; k < 20 && bodies.Any(b => b.Doing != IdleGesture.None); k++) yield return Run(g.ToString(), 0.4f, 0f);
                }
                foreach (var b in bodies) b.GestureForTests = IdleGesture.RubNeck;
                yield return Run("cortado", 1f, 0f);
                foreach (var b in bodies) b.GestureForTests = IdleGesture.None;
                yield return Run("cortado andando", 0.8f, 1.5f);
                foreach (var b in bodies) b.PlayUse();
                yield return Run("usar andando", 0.5f, 1.5f);
                yield return Run("parar", 0.8f, 0f);
                foreach (var b in bodies) b.PlayUse();
                yield return Run("usar", 1.2f, 0f);
                var left = typeof(PlayerFlashlight).GetField("rechargeRemaining", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                foreach (var g in all) ((NetworkVariable<float>)left.GetValue(g.GetComponent<PlayerFlashlight>())).Value = 3f;
                yield return Run("batería", 3.6f, 0f);
                foreach (var g in all) g.GetComponent<PlayerVitals>().ServerHit(Vector3.zero);
                yield return Run("caer", 1.2f, 0f);
                yield return Run("arrastrarse", 2.4f, 0.8f);
            }
            finally { Time.captureDeltaTime = 0f; }
            Debug.Log($"[FLUIDEZ] gestos: peor cambio de giro {worst:0.0}° ({where})");
            foreach (var j in found.OrderByDescending(j => j.Value).Take(24)) Debug.Log($"[SALTO] {j.Value:0.0}° {j.Key}");
            Assert.Less(worst, 16f, "Salto brusco: " + where);
        }

        /// <summary>Las melenas a la luz de la linterna del juego, por delante, de lado y por detrás (pelo_*.png).</summary>
        [UnityTest]
        public IEnumerator CaptureTheLongHairUnderTheTorch()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return SetStage();
            foreach (var l in Object.FindObjectsByType<Light>().Where(l => l.name == "Luz")) l.intensity *= 0.04f;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.025f);
            var lamp = Object.Instantiate(player.GetComponent<PlayerFlashlight>().Beam.gameObject).GetComponent<Light>();
            foreach (var b in lamp.GetComponents<MonoBehaviour>()) if (b is not UnityEngine.Rendering.Universal.UniversalAdditionalLightData) Object.Destroy(b); // ahí va su margen de sombra
            foreach (Transform c in lamp.transform) c.gameObject.SetActive(false);
            lamp.enabled = true;
            for (int i = 0; i < all.Length; i++)
                foreach (float yaw in new[] { 15f, 100f, 180f })
                {
                    all[i].transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    for (int f = 0; f < 20; f++) yield return null;
                    var head = all[i].GetComponent<CharacterAnimator>().Bone(CharacterBone.Head).position;
                    cam.fieldOfView = 24f;
                    cam.transform.position = head + new Vector3(0.1f, 0.12f, 1.7f);
                    cam.transform.LookAt(head + Vector3.down * 0.04f);
                    lamp.transform.position = cam.transform.position + new Vector3(-0.22f, -0.2f, 0f);
                    lamp.transform.LookAt(head + Vector3.up * 0.05f);
                    if (yaw == 15f) yield return new WaitForSeconds(2f); // las texturas terminan de subir a la tarjeta: antes sale la cara con manchas
                    Shot(cam, $"pelo_{(PlayerLook)i}_{yaw:0}");
                }
        }

        private static Vector3 Spot(int i) => Stage + new Vector3(0.6f * (PlayerAppearance.Count - 1) - 1.2f * i, 0.02f, 0f);

        private IEnumerator Pose(string name, float yaw, float speed, int frames)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            for (int f = 0; f < frames; f++)
            {
                for (int i = 0; i < all.Length; i++) all[i].transform.SetPositionAndRotation(Spot(i) - rotation * Vector3.forward * ((frames - 1 - f) / 60f * speed), rotation);
                yield return null;
            }
            cam.fieldOfView = 24f;
            cam.transform.position = Stage + new Vector3(0f, 1.15f, 11.2f);
            cam.transform.LookAt(Stage + Vector3.up * 0.9f);
            Shot(cam, "seis_" + name);
        }

        private IEnumerator Close(int i)
        {
            yield return null;
            var head = all[i].GetComponent<CharacterAnimator>().Bone(CharacterBone.Head).position;
            cam.transform.position = head + all[i].transform.forward * 1.5f + all[i].transform.right * 0.5f;
            cam.transform.LookAt(head + Vector3.down * 0.15f);
            Shot(cam, "seis_cerca_" + (PlayerLook)i);
        }

        private void Shot(Camera from, string name)
        {
            from.Render();
            var before = RenderTexture.active;
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = before;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            Assert.Greater(tex.GetPixels32().Max(c => c.g), 40, "Imagen negra en " + name);
            Object.Destroy(tex);
        }
    }
}
