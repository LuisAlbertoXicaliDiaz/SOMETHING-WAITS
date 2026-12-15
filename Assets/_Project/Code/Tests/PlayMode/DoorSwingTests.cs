using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Partida del usuario (2026-12-14): una caja se metía en la hoja de la puerta Observación–Subestación.</summary>
    public class DoorSwingTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public System.Collections.IEnumerator NoDoorSwingsIntoAnything()
        {
            yield return WaitGrounded();
            var problems = new List<string>();
            foreach (var door in NetworkDoor.All.Where(d => d.Hinge != null && d.SwingAngle != 0f))
            {
                var mine = door.GetComponentsInChildren<Collider>(true);
                var root = door.transform;
                float w = door.DoorSize.x - 0.10f, h = door.DoorSize.y;
                var hit = new HashSet<string>();
                for (float f = 0.1f; f <= 1.001f; f += 0.1f)
                {
                    var rot = root.rotation * Quaternion.Euler(0f, door.SwingAngle * f, 0f);
                    Vector3 hingePos = door.Hinge.position;
                    // Hoja algo recortada: sin el marco, el suelo ni el dintel.
                    Vector3 center = hingePos + rot * new Vector3(w * 0.5f + 0.06f, h * 0.5f, 0f);
                    var half = new Vector3(w * 0.5f - 0.12f, h * 0.5f - 0.18f, 0.03f);
                    foreach (var c in Physics.OverlapBox(center, half, rot, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (mine.Contains(c) || c.GetComponentInParent<CharacterController>() != null) continue;
                        hit.Add($"{c.name} ({c.transform.root.name}) al {f * 100f:0}%");
                    }
                }
                if (hit.Count > 0) problems.Add($"{door.name}: " + string.Join(", ", hit.Take(3)));
            }
            Assert.IsEmpty(problems, "Puertas que chocan al abrirse:\n" + string.Join("\n", problems));
        }

        [UnityTest]
        public System.Collections.IEnumerator ServerSetOpenClearsSlowMovement()
        {
            yield return WaitGrounded();
            var door = NetworkDoor.All.First(d => d.CreatureCanPass && !d.IsLocked && !d.IsOpen);
            Vector3 stand = door.DoorwayCenter - door.transform.forward * 1.1f;
            stand.y = door.transform.position.y + 0.05f;
            yield return TeleportLocal(stand);
            var input = player.GetComponent<PlayerInputReader>();
            input.Simulated = new PlayerInputFrame { CrouchHeld = true };
            yield return Frames(5);
            Assert.AreEqual(InteractionResult.Ok, door.ServerTryInteract(LocalClientId));
            input.Simulated = null;
            Assert.IsTrue(door.MovedSlowly, "Agachado mueve la puerta despacio");

            door.ServerSetOpen(false);
            Assert.IsFalse(door.MovedSlowly, "ServerSetOpen debe reiniciar movedSlowly para criaturas y eventos");
        }
    }
}
