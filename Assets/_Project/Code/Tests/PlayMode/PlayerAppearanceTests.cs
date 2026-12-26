using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Los seis personajes: cambia el cuerpo, pero se mueve igual que el esqueleto del juego y con los pies en el suelo.</summary>
    public class PlayerAppearanceTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private CharacterSkeleton[] Looks() => player.GetComponentsInChildren<CharacterSkeleton>(true);

        [UnityTest]
        public IEnumerator EveryCharacterFollowsTheGameSkeletonWithFeetOnTheGround()
        {
            yield return WaitGrounded();
            var look = player.GetComponent<PlayerAppearance>();
            var anim = player.GetComponent<CharacterAnimator>();
            var input = player.GetComponent<PlayerInputReader>();
            for (int n = 0; n < PlayerAppearance.Count; n++)
            {
                look.ServerSetLook((PlayerLook)n);
                yield return Frames(3);
                Assert.AreEqual((PlayerLook)n, look.Look);
                var active = Looks().Where(l => l.gameObject.activeSelf).ToArray();
                Assert.AreEqual(1, active.Length, "Solo se ve un cuerpo");
                Assert.AreEqual("Look_" + (PlayerLook)n, active[0].name);
                var body = active[0];
                float lowest = 9f, apart = 0f;
                for (int step = 0; step < 3; step++) // andar, correr y agacharse
                {
                    input.Simulated = new PlayerInputFrame { Move = step == 1 ? Vector2.down : Vector2.up, SprintHeld = step == 1, CrouchHeld = step == 2 };
                    for (int i = 0; i < 25; i++)
                    {
                        yield return null;
                        float ground = player.transform.position.y;
                        lowest = Mathf.Min(lowest, body.Real[(int)CharacterBone.LeftFoot].position.y - ground, body.Real[(int)CharacterBone.RightFoot].position.y - ground);
                        for (int b = 0; b < 17; b++)
                        {
                            if (b >= (int)CharacterBone.LeftLowerArm && b <= (int)CharacterBone.LeftHand || b >= (int)CharacterBone.RightLowerArm && b <= (int)CharacterBone.RightHand) continue; // el agarre recoloca codo y mano
                            apart = Mathf.Max(apart, Vector3.Distance(body.Real[b].position, anim.Bone((CharacterBone)b).position));
                        }
                    }
                }
                input.Simulated = null;
                Assert.Less(apart, 0.01f, $"{body.name}: el cuerpo se separa del esqueleto del juego");
                Assert.Greater(lowest, -0.05f, $"{body.name}: los pies no atraviesan el suelo");
                Assert.Less(lowest, 0.14f, $"{body.name}: los pies tocan el suelo");
            }
        }

        /// <summary>El pelo de Vanesa se queda atrás al girar, vuelve a su sitio y nunca se rompe (usuario, 2026-12-26).</summary>
        [UnityTest]
        public IEnumerator VanesasHairSwingsAndSettles()
        {
            yield return WaitGrounded();
            player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Vigia);
            yield return new WaitForSeconds(1f);
            var hair = Looks().First(l => l.gameObject.activeSelf).GetComponentInChildren<HairSwing>(true);
            Assert.IsNotNull(hair);
            var locals = hair.Bones.Select(b => b.localRotation).ToArray();
            float Apart()
            {
                float most = 0f;
                for (int i = 0; i < hair.Bones.Length; i++)
                {
                    var q = hair.Bones[i].localRotation;
                    Assert.IsFalse(float.IsNaN(q.x + q.y + q.z + q.w), hair.Bones[i].name);
                    most = Mathf.Max(most, Quaternion.Angle(locals[i], q));
                }
                return most;
            }
            float swing = 0f;
            var input = player.GetComponent<PlayerInputReader>();
            input.Simulated = new PlayerInputFrame { Move = Vector2.down, SprintHeld = true };
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { yield return null; swing = Mathf.Max(swing, Apart()); }
            input.Simulated = null;
            Assert.Greater(swing, 4f, "Al correr se mueve");
            yield return new WaitForSeconds(1.8f);
            Assert.Less(Apart(), 20f, "Y al parar vuelve a su sitio: ningún mechón se queda por delante del hombro"); // lo que queda es la brisa
        }

        [Test]
        public void EveryBodyIsTintedWithThePlayerColourAndHiddenFromItsOwner()
        {
            var block = new MaterialPropertyBlock();
            foreach (var l in Looks())
            {
                Assert.AreEqual(1, l.GetComponentsInChildren<LODGroup>(true).Length, $"{l.name}: un solo grupo de niveles de detalle");
                foreach (var r in l.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Assert.IsFalse(r.enabled, $"{l.name}: quien lo lleva no ve su propio cuerpo");
                    Assert.IsTrue(r.sharedMaterials.All(m => m != null), $"{l.name}/{r.name}: le falta un material");
                    if (r.name != "Accent") continue;
                    r.GetPropertyBlock(block);
                    Assert.IsFalse(block.isEmpty, $"{l.name}: lleva el color del jugador");
                }
            }
        }

        [Test]
        public void ChoosingGoesRoundTheSix()
        {
            Assert.AreEqual(PlayerLook.Tecnico, PlayerAppearance.Next(PlayerLook.Vigia, 1));
            Assert.AreEqual(PlayerLook.Vigia, PlayerAppearance.Next(PlayerLook.Tecnico, -1));
            Assert.AreEqual(PlayerAppearance.Count, System.Enum.GetValues(typeof(PlayerLook)).Length);
        }

        /// <summary>La cinemática final copia la figura y borra sus scripts: el cuerpo tiene que seguir moviéndose.</summary>
        [UnityTest]
        public IEnumerator TheCopyInTheEndingAlsoMoves()
        {
            yield return WaitGrounded();
            player.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Medico);
            yield return Frames(2);
            var slot = new GameObject("Hueco").transform;
            slot.position = new Vector3(0f, 50f, 0f);
            var actor = EscapeActor.Create(player.transform, slot, 0);
            yield return null;
            var foot = actor.Root.GetComponentsInChildren<Transform>().First(t => t.name == "SW_LeftFoot");
            var logic = actor.Root.GetComponentsInChildren<Transform>().First(t => t.name == "LeftFoot");
            float min = 9f, max = -9f, apart = 0f;
            for (int i = 0; i < 24; i++)
            {
                actor.Walk(i * 0.05f, i * 0.06f, 1f, 0f, 0f);
                yield return null;
                float z = slot.InverseTransformPoint(foot.position).z;
                min = Mathf.Min(min, z); max = Mathf.Max(max, z);
                apart = Mathf.Max(apart, Vector3.Distance(foot.position, logic.position));
            }
            Assert.Greater(max - min, 0.3f, "El pie da zancadas");
            Assert.Less(apart, 0.01f);
            Object.Destroy(slot.gameObject);
            yield return Frames(3);
            Assert.IsNull(GameObject.Find("Seguidor_Look_Medico"), "El seguidor se va con la copia");
        }
    }
}
