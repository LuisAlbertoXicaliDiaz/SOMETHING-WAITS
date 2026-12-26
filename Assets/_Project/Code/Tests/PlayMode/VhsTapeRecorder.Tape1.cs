#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Cinta 1, «Bienvenida»: el personal trabaja, charla y posa a plena luz. Nadie lleva linterna.</summary>
    public sealed partial class VhsTapeRecorder
    {
        private GameObject clipboard, pen;

        /// <summary>La carpeta va en el antebrazo izquierdo y el bolígrafo en la otra mano.</summary>
        private void Clipboard(TapeActor who)
        {
            if (clipboard == null)
            {
                clipboard = new GameObject("Carpeta");
                Material Paint(Color c) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c }; m.SetFloat("_Smoothness", 0.2f); return m; }
                Prop(PrimitiveType.Cube, V(0f, 0f, 0f), V(0.225f, 0.008f, 0.31f), Paint(new Color(0.34f, 0.20f, 0.10f))).transform.SetParent(clipboard.transform, false);
                Prop(PrimitiveType.Cube, V(0f, 0.006f, -0.008f), V(0.205f, 0.004f, 0.275f), Paint(new Color(0.86f, 0.86f, 0.82f))).transform.SetParent(clipboard.transform, false);
                Prop(PrimitiveType.Cube, V(0f, 0.012f, 0.135f), V(0.09f, 0.014f, 0.03f), Paint(new Color(0.6f, 0.6f, 0.6f))).transform.SetParent(clipboard.transform, false);
                pen = Prop(PrimitiveType.Cylinder, Vector3.zero, V(0.009f, 0.068f, 0.009f), Paint(new Color(0.05f, 0.08f, 0.35f)));
            }
            var hold = clipboard.TryGetComponent(out HeldByActor h) ? h : clipboard.AddComponent<HeldByActor>();
            hold.Who = who;
            hold.Pen = pen.transform;
        }

        [DefaultExecutionOrder(300)]
        private sealed class HeldByActor : MonoBehaviour
        {
            public TapeActor Who;
            public Transform Pen;

            private void LateUpdate()
            {
                if (Who == null) return;
                Vector3 wrist = Who.At(CharacterBone.LeftHand), elbow = Who.At(CharacterBone.LeftLowerArm), side = Who.transform.right, ahead = Who.transform.forward;
                Vector3 palm = wrist + (wrist - elbow).normalized * 0.07f;
                transform.SetPositionAndRotation(palm + Vector3.up * 0.045f + ahead * 0.055f - side * 0.01f, Quaternion.LookRotation((ahead + Vector3.up * 0.35f).normalized, (Vector3.up - ahead * 0.35f).normalized));
                Vector3 hand = Who.At(CharacterBone.RightHand), reach = (hand - Who.At(CharacterBone.RightLowerArm)).normalized;
                Pen.SetPositionAndRotation(hand + reach * 0.10f + Vector3.up * 0.005f, Quaternion.LookRotation(side, (Vector3.up * 0.8f - ahead * 0.3f + side * 0.35f).normalized));
            }
        }

        private void NoClipboard() { if (clipboard == null) return; clipboard.GetComponent<HeldByActor>().Who = null; clipboard.transform.position = pen.transform.position = Away; }

        private IEnumerable<Take> FirstTape()
        {
            HideStains();
            Renovate();
            cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = false;
            var warm = new Color(1f, 0.96f, 0.88f);
            var contra = new GameObject("Contraluz").AddComponent<Light>();
            contra.range = 3f;
            contra.intensity = 0f;
            TapeActor boss = Staff("Direccion"), doctor = Staff("Doctora"), intern = Staff("Becaria"), chemist = Staff("Quimico"), helper = Staff("Ayudante"), guard = Staff("Guardia"), worker = Staff("Operario"), desk = Staff("Recepcion");
            Vector3 Eyes(TapeActor a) => a.At(CharacterBone.Head) + Vector3.up * 0.07f;

            foreach (var take in WelcomeRooms(warm)) yield return take;
            yield return new Take
            {
                // La recepcionista saluda a cámara; por la puerta entran dos hablando de lo suyo.
                Name = "recepcion", Seconds = 5.5f, Lead = 1.4f,
                Set = () => { House(1.6f, 0.75f, 0f); desk.Stand(V(-3.0f, 0f, -18.0f), 30f); NoClipboard(); },
                Play = t =>
                {
                    chemist.Go("Andar", 1.25f * (t + 1.4f), V(-0.25f, 0f, -24.4f), V(-0.1f, 0f, -20f), V(1.7f, 0f, -13.6f));
                    helper.Go("Andar", 1.25f * (t + 0.95f), V(0.35f, 0f, -25.0f), V(0.75f, 0f, -20.6f), V(2.8f, 0f, -13.6f));
                    chemist.Arms("Hablar");
                    chemist.Look = Eyes(helper);
                    helper.Look = Eyes(chemist);
                    chemist.Face("Habla", Mathf.PerlinNoise(t * 7f, 1f));
                    helper.Face("Sonrisa", 0.7f);
                    if (t < 1f) desk.Do("Reposo"); else desk.Do("Saludar", 0.3f);
                    desk.Look = t < 0.7f ? Eyes(chemist) : cam.transform.position;
                    desk.Face("Sonrisa", t > 0.9f ? 1f : 0.2f);
                    Eye(V(-1.35f + t * 0.10f, 1.62f, -14.8f), V(-1.75f + t * 0.10f, 1.12f, -20f), 54f, 2.4f, warm);
                },
            };
            yield return new Take
            {
                // El director recorre el pasillo contando cosas; detrás cruza mantenimiento.
                Name = "pasillo", Seconds = 5f, Lead = 1.2f,
                Set = () => { House(1.7f, 0.75f, 0f); NoClipboard(); },
                Play = t =>
                {
                    boss.Go("Andar", 1.15f * (t + 1.2f), V(-0.45f, 0f, -2.2f), V(-0.45f, 0f, -14f));
                    doctor.Go("Andar", 1.15f * (t + 1.2f), V(0.45f, 0f, -2.3f), V(0.45f, 0f, -14f));
                    boss.Arms("Hablar");
                    boss.Look = t < 2.6f ? Eyes(doctor) : cam.transform.position;
                    doctor.Look = Eyes(boss);
                    boss.Face("Habla", Mathf.PerlinNoise(t * 7f, 5f));
                    boss.Face("Sonrisa", 0.4f);
                    doctor.Face("Sonrisa", 0.6f);
                    worker.Go("Andar", 1.05f * (t + 1.2f), V(-1.15f, 0f, -8.6f), V(-1.15f, 0f, 6f));
                    worker.Look = t is > 0.2f and < 1.6f ? Eyes(boss) : null;
                    Eye(V(0.15f, 1.55f, -10.3f - t * 0.55f), V(-0.05f, 1.22f, -3f - t * 0.5f), 48f, 2.6f, warm);
                },
            };
            yield return new Take
            {
                // Ella le enseña la muestra; él apunta.
                Name = "tanques", Seconds = 5.5f, Lead = 1f,
                Set = () => { House(1.6f, 0.65f, 0f); chemist.Stand(V(-16.9f, 0f, 1.35f), -110f); intern.Stand(V(-16.85f, 0f, 0.35f), -62f); Clipboard(intern); },
                Play = t =>
                {
                    chemist.Do("Senalar");
                    intern.Do("Carpeta");
                    chemist.Face("Habla", Mathf.PerlinNoise(t * 7f, 9f));
                    chemist.Look = t < 2.2f ? V(-18.6f, 1.6f, 0.9f) : Eyes(intern);
                    intern.Look = t is > 1.4f and < 2.9f ? V(-18.6f, 1.7f, 0.9f) : null;
                    Eye(V(-14.4f - t * 0.09f, 1.55f, 2.3f - t * 0.22f), V(-18.0f, 1.22f, 0.75f), 50f, 2.6f, warm);
                },
            };
            yield return new Take
            {
                Name = "invernadero", Seconds = 4.5f, Lead = 1f,
                Set = () => { House(1.5f, 0.7f, 0f); Clipboard(helper); },
                Play = t =>
                {
                    worker.Go("Andar", 0.95f * (t + 1f), V(22.1f, 0f, 18.6f), V(21.7f, 0f, 12.4f));
                    worker.Look = t > 2.2f ? cam.transform.position : V(23.4f, 0.9f, 15f);
                    worker.Face("Sonrisa", t > 2.4f ? 0.9f : 0f);
                    helper.Stand(V(21.35f, 0f, 14.6f), -70f);
                    helper.Do("Carpeta");
                    Eye(V(21.6f + t * 0.1f, 1.6f, 10.9f), V(22.3f - t * 0.08f, 1.15f, 20f), 54f, 3f, warm);
                },
            };
            yield return new Take
            {
                Name = "criogenia", Seconds = 7f, Lead = 1f,
                Set = () => { House(1.4f, 0.6f, 0f); doctor.Stand(V(-17.05f, 0f, 14.9f), -30f); Clipboard(doctor); },
                Play = t =>
                {
                    Wake(1, t > 6.55f);
                    doctor.Do("Carpeta");
                    doctor.Look = t is > 0.4f and < 2.2f ? V(-18.9f, 1.6f, 16.7f) : null;
                    float k = Ease(t / 6.5f);
                    Eye(Vector3.Lerp(V(-13.8f, 1.6f, 16.4f), V(-16.5f, 1.45f, 16.75f), k), Vector3.Lerp(V(-18.7f, 1.15f, 15.6f), V(-18.95f, 1.42f, 16.7f), k), 50f, 2.4f);
                },
            };
            yield return new Take
            {
                Name = "contencion", Seconds = 7.5f, Lead = 1.5f,
                Set = () => { NoClipboard(); Wake(1, false); House(1.5f, 0.62f, 0f); guard.Stand(V(-8.35f, 0f, 21.5f), 165f); Stand(Creature("huesped").transform, V(-10.1f, 0.08f, 24.3f), 180f); },
                Play = t =>
                {
                    var c = Creature("huesped");
                    c.State = CreatureState.Alert;
                    c.Look = t < 4.6f ? V(-14f, 1.2f, 20f) : cam.transform.position;
                    if (t > 4.6f) c.transform.position = Vector3.MoveTowards(c.transform.position, V(-9.9f, 0.08f, 23.55f), 0.9f / Fps);
                    guard.Do("Cruzados");
                    guard.Look = t < 4.9f ? cam.transform.position : Eyes2(c);
                    guard.Face("Miedo", t > 5.2f ? 0.6f : 0f);
                    Eye(V(-8.7f - t * 0.05f, 1.6f, 18.7f), V(-9.4f, 1.35f, 23.5f), 50f, 9f, warm);
                    aid.transform.position = V(-3.6f, 2.7f, 20.4f); // muy de lado: su reflejo en el cristal queda fuera del cuadro
                    contra.transform.position = V(-9.6f, 2.3f, 23.5f);
                    contra.intensity = 1.6f;
                },
            };
            yield return new Take
            {
                Name = "grupo", Seconds = 7.5f, Lead = 1f,
                Set = () =>
                {
                    House(1.6f, 0.6f, 0f);
                    var row = new[] { worker, chemist, desk, boss, helper, guard }; // queda un hueco en la fila
                    float[] x = { -1.35f, -0.82f, -0.33f, 0.14f, 1.05f, 1.5f };
                    for (int i = 0; i < row.Length; i++) row[i].Stand(V(x[i], 0f, -4.35f + (i % 2) * 0.28f), 180f - x[i] * 9f);
                },
                Play = t =>
                {
                    foreach (var a in new[] { worker, chemist, desk, boss, helper, guard })
                    {
                        a.Look = cam.transform.position;
                        a.Face("Sonrisa", a == guard ? 0.35f : 0.9f);
                    }
                    worker.Do("Reposo");
                    chemist.Do("Reposo");
                    guard.Do("Cruzados");
                    if (t < 1.2f) desk.Do("Reposo"); else desk.Do("Saludar", 0.3f);
                    if (t < 1.7f) helper.Do("Reposo"); else helper.Do("Saludar", 0.3f);
                    // Detrás hay uno más. Tras el fogonazo está más cerca.
                    var extra = Creature("observador");
                    Stand(extra.transform, t < 5.2f ? V(0.62f, 0f, 1.2f) : V(0.60f, 0f, -3.55f), 180f);
                    extra.State = CreatureState.Alert;
                    extra.Look = cam.transform.position;
                    contra.transform.position = extra.transform.position + V(-0.5f, 1.9f, -1.4f);
                    contra.intensity = t < 5.2f ? 1.6f : 2.2f;
                    Eye(V(0f, 1.6f, -9.4f), V(0f, 1.2f, -3f), 40f, Mathf.Abs(t - 5.16f) < 0.07f ? 60f : 2.6f, warm);
                },
            };
        }

        private static Vector3 Eyes2(TapeCreature c) => c.Head != null ? c.Head.position : c.transform.position + Vector3.up * 1.7f;
    }
}
#endif
