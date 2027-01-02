using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Fotos de cualquier rincón de un mapa, sin escribir una prueba para cada uno: BuildLogs/Captures/salas.
    /// SW_PHOTO = «nombre;x,y,z;giro,inclinación;campo;linterna» separadas por «|» (linterna: 1 lleva luz propia, 0 no, 2 luz de trabajo). SW_PHOTO_POWER=1, con la luz devuelta.
    /// </summary>
    public abstract class RoomPhotoTests : HostSceneFixture
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator Photos()
        {
            string asked = Environment.GetEnvironmentVariable("SW_PHOTO");
            if (string.IsNullOrEmpty(asked) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Sin encargo (SW_PHOTO) o sin tarjeta gráfica.");
            yield return WaitGrounded();
            if (Environment.GetEnvironmentVariable("SW_PHOTO_POWER") == "1") { LabMission.Instance.ServerForcePower(); yield return Frames(30); }
            Directory.CreateDirectory("BuildLogs/Captures/salas");
            foreach (string one in asked.Split('|'))
            {
                string[] p = one.Split(';');
                float[] N(string s) => s.Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
                float[] at = N(p[1]), turn = N(p[2]);
                Vector3 eye = new(at[0], at[1], at[2]);
                // El jugador va detrás: luces, criaturas y detalle se apagan lejos de él.
                Vector3 back = Quaternion.Euler(0f, turn[0], 0f) * Vector3.back;
                yield return TeleportLocal(eye + Vector3.down * 1.5f + back * 0.35f);
                player.transform.rotation = Quaternion.LookRotation(back); // de espaldas: su brazo no sale
                string light = p.Length < 5 ? "1" : p[4];
                Light bulb = null;
                if (light == "2") // luz de trabajo, para ver los modelos y no el ambiente
                {
                    bulb = new GameObject("Luz_Trabajo").AddComponent<Light>();
                    (bulb.type, bulb.range, bulb.intensity, bulb.shadows) = (LightType.Point, 16f, 26f, LightShadows.Soft);
                    bulb.transform.position = eye + Vector3.up * 0.9f - back * 1.2f;
                }
                yield return Frames(6);
                SurpriseTests.Shoot($"BuildLogs/Captures/salas/{p[0]}.png", eye, Quaternion.Euler(turn[1], turn[0], 0f), flashlight: light == "1", fov: p.Length > 3 ? N(p[3])[0] : 70f);
                if (bulb != null) Object.Destroy(bulb.gameObject);
            }
        }
    }

    public class RoomPhotoLabTests : RoomPhotoTests { protected override string SceneToLoad => LabCaptureTests.LabScene; }
    public class RoomPhotoForestTests : RoomPhotoTests { protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity"; }
}
