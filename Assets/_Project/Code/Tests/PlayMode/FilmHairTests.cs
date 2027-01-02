using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Cada corte de plano coloca a los actores de golpe: la melena no puede recibir un latigazo (se rasgaba por la espalda, usuario 2027-01-01).</summary>
    public class FilmHairTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator ACutDoesNotWhipTheHair()
        {
            yield return WaitGrounded();
            FilmCast.Preview = new[] { "Vigia" };
            EscapeCamera.PreviewTime = 0f;
            EscapeSequence.Instance.ServerPlay(new[] { LocalClientId }, forcedCreatureIndex: 0, totalPlayersOverride: 1);
            yield return Frames(3);
            Time.captureDeltaTime = 1f / 60f;
            foreach (float at in new[] { 3.9f, 9.2f, 12.6f, 46.0f, 60.0f, 74.0f })
            {
                EscapeCamera.PreviewTime = at;
                yield return null;
                yield return null;
                var hair = Object.FindObjectsByType<HairSwing>().First(h => h.name == "Seguidor_Pelo_Look_Vigia" && h.Head != null && h.Head.gameObject.activeInHierarchy && h.Head.position.x > 200f);
                Vector3[] Tips() => Enumerable.Range(0, hair.Bones.Length / HairSwing.Joints).Select(c => hair.Bones[c * HairSwing.Joints + HairSwing.Joints - 1].TransformPoint(hair.Tips[c])).ToArray();
                var first = Tips();
                for (int i = 0; i < 90; i++) yield return null; // parada en ese instante, hasta que se asienta
                var still = Tips();
                float worst = first.Select((p, c) => Vector3.Distance(p, still[c])).Max();
                Assert.Less(worst, 0.07f, $"En {at} s el pelo llega sacudido: una punta está a {worst * 100f:0.0} cm de donde se queda");
            }
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.captureDeltaTime = 0f;
            FilmCast.Preview = null;
            EscapeCamera.PreviewTime = null;
            yield return null;
        }
    }
}
