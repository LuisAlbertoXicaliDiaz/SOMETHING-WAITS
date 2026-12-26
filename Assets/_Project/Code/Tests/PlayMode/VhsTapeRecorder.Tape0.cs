#if UNITY_EDITOR
using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Casting: no es una cinta. Sirve para mirar de cerca a los actores, las caídas y a las criaturas antes de rodar (SW_CINTAS=0).</summary>
    public sealed partial class VhsTapeRecorder
    {
        private IEnumerable<Take> Casting()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.position = V(0f, -40f, 0f);
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40f, 25f, 0f);
            RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = RenderSettings.ambientGroundColor = Color.grey;
            string[] who = { "Direccion", "Doctora", "Becaria", "Quimico", "Ayudante", "Guardia", "Operario", "Recepcion" };
            string[][] sets =
            {
                new[] { "Reposo", "Hablar", "Carpeta", "Senalar" }, new[] { "Saludar", "Teclear", "Cruzados", "Susto" },
                new[] { "Proteger", "Aporrear", "Colgado", "Recular" }, new[] { "Arrastrado", "Arrastrarse", "Correr", "Andar" },
            };
            for (int s = 0; s < sets.Length; s++)
            {
                int n = s;
                yield return new Take
                {
                    Name = "actos" + n, Seconds = 2.4f, Lead = 0.4f,
                    Play = t =>
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            var a = Staff(who[(i + n * 4) % 8]);
                            a.Stand(V(-1.8f + i * 1.2f, -40f, 0f), 180f + (n == 3 ? 50f : 25f));
                            a.Do(sets[n][i]);
                            if (n == 2) a.Face("Grito", 1f);
                        }
                        Eye(V(0f, -38.7f, -4.4f), V(0f, -39.05f, 0f), 46f, 6f);
                    },
                };
            }
            yield return new Take
            {
                Name = "caida", Seconds = 3f, Lead = 0.4f,
                Play = t =>
                {
                    var a = Staff("Doctora");
                    var b = Staff("Guardia");
                    if (t < 0.4f) { a.Stand(V(-1f, -40f, 0f), 160f); b.Stand(V(1f, -40f, 0f), 200f); a.Do("Susto"); b.Do("Colgado"); return; }
                    if (Once("caer"))
                    {
                        a.Drop(V(0f, 0f, 1f), a.At(CharacterBone.Chest), V(-20f, 30f, 90f));
                        a.Wound(0f, 1.35f, 0.12f, 0.14f);
                        blood.Burst(a.At(CharacterBone.Chest), V(0f, 0.4f, -1f), 60, 3.5f);
                        blood.Pool(V(-1f, -40f, 1f), 1.3f, 2.5f);
                        b.Drop(Vector3.zero);
                        b.Wound(0.05f, 1.55f, 0.06f, 0.12f);
                        b.Hook(CharacterBone.Head, () => V(1f + Mathf.Sin(Time.time * 3f) * 0.6f, -37.8f, 0f));
                        blood.Trail(() => b.At(CharacterBone.LeftFoot), 0.3f);
                    }
                    Eye(V(0f, -38.4f, -4.6f), V(0f, -39.2f, 0.3f), 55f, 1.5f);
                },
            };
            foreach (string id in new[] { "rastreador", "trepador", "huesped", "observador", "cabrio" })
            {
                string c = id;
                yield return new Take
                {
                    Name = "ficha_" + c, Seconds = 3f, Lead = 1.2f,
                    Play = t =>
                    {
                        var k = Creature(c);
                        k.transform.SetPositionAndRotation(V(0f, -40f, 0f), Quaternion.Euler(0f, 120f, 0f));
                        k.State = t < 0.6f ? CreatureState.Chase : t < 1.4f ? CreatureState.Stalk : CreatureState.Alert;
                        var a = Staff("Ayudante");
                        a.Stand(V(0.95f, -40f, -0.55f), -60f);
                        a.Do("Proteger");
                        if (t > 2.2f) for (int i = 0; i < 2; i++) { Vector3 h = a.At(CharacterBone.Chest); k.Hand[i] = new Vector4(h.x, h.y, h.z, 1f); }
                        Eye(V(1f, -38.6f, -4.2f), V(0.4f, -39f, 0f), 55f, 1.5f);
                    },
                };
            }
        }
    }
}
#endif
