using System.Collections;
using NUnit.Framework;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Técnico o técnica: cambia el cuerpo y su talla, pero se sigue animando igual y con los pies en el suelo.</summary>
    public class PlayerAppearanceTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator SwitchingBodiesKeepsFeetOnTheGround()
        {
            yield return WaitGrounded();
            var look = player.GetComponent<PlayerAppearance>();
            var anim = player.GetComponent<CharacterAnimator>();
            var male = player.transform.Find("Character/Tecnico").gameObject;
            var female = player.transform.Find("Character/Tecnica").gameObject;
            look.ServerSetLook(PlayerLook.Tecnico); // este equipo puede tener guardada la técnica
            yield return null;
            Assert.AreEqual(PlayerLook.Tecnico, look.Look);
            Assert.IsTrue(male.activeSelf && !female.activeSelf);
            yield return null;
            float maleHead = anim.Bone(CharacterBone.Head).position.y - player.transform.position.y;

            look.ServerSetLook(PlayerLook.Tecnica);
            yield return null;
            Assert.IsTrue(!male.activeSelf && female.activeSelf, "Se ve la técnica y no el técnico");
            var input = player.GetComponent<PlayerInputReader>();
            input.Simulated = new PlayerInputFrame { Move = Vector2.up, SprintHeld = true };
            float lowestFoot = 9f, highestHead = 0f;
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                float y0 = player.transform.position.y;
                lowestFoot = Mathf.Min(lowestFoot, anim.Bone(CharacterBone.LeftFoot).position.y - y0, anim.Bone(CharacterBone.RightFoot).position.y - y0);
                highestHead = Mathf.Max(highestHead, anim.Bone(CharacterBone.Head).position.y - y0);
            }
            input.Simulated = null;
            Assert.Less(lowestFoot, 0.14f, "Corriendo, los pies tocan el suelo");
            Assert.Greater(lowestFoot, -0.05f, "Y no lo atraviesan");
            Assert.Less(highestHead, maleHead - 0.05f, "La técnica es más baja");
            Assert.Greater(highestHead, maleHead * 0.9f);

            look.ServerSetLook(PlayerLook.Tecnico);
            yield return Frames(30);
            Assert.IsTrue(male.activeSelf && !female.activeSelf);
            Assert.AreEqual(maleHead, anim.Bone(CharacterBone.Head).position.y - player.transform.position.y, 0.03f, "Vuelve a su talla");
        }

        [Test]
        public void HerBodyIsTintedWithThePlayerColourAndHiddenFromHerself()
        {
            var accent = player.transform.Find("Character/Tecnica/AccentFemale").GetComponent<SkinnedMeshRenderer>();
            var body = player.transform.Find("Character/Tecnica/BodyFemale").GetComponent<SkinnedMeshRenderer>();
            Assert.IsFalse(body.enabled, "Quien la lleva no ve su propio cuerpo");
            var block = new MaterialPropertyBlock();
            accent.GetPropertyBlock(block);
            Assert.IsFalse(block.isEmpty, "Lleva el color del jugador");
        }
    }
}
