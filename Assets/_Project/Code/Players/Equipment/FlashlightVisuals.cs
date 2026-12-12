using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Parte visible de la linterna para los DEMÁS jugadores: cuerpo, lente encendida, halo al mirarla de
    /// frente y haz en el aire. Un foco solo ilumina superficies: sin esto, la linterna ajena no se ve salvo
    /// en las paredes. Solo presentación: lee el estado replicado de <see cref="PlayerFlashlight"/>.
    /// El propietario no la ve (taparía su cámara).
    /// </summary>
    [RequireComponent(typeof(PlayerFlashlight))]
    public sealed class FlashlightVisuals : NetworkBehaviour
    {
        private const float BeamLength = 7f;
        private const float BeamHalfAngle = 17f;
        private const int Segments = 32;

        private static readonly int Strength = Shader.PropertyToID("_Strength");
        private static Mesh beamMesh;

        [SerializeField] private GameObject model;
        [SerializeField] private Renderer lens;
        [SerializeField] private Renderer halo;
        [SerializeField] private MeshFilter beam;
        [SerializeField, Min(0f)] private float haloStrength = 1.6f;
        [SerializeField, Min(0f)] private float beamStrength = 0.35f;

        private PlayerFlashlight flashlight;
        private Renderer beamRenderer;
        private MaterialPropertyBlock block;

        private void Awake()
        {
            flashlight = GetComponent<PlayerFlashlight>();
            block = new MaterialPropertyBlock();
            if (beamMesh == null) beamMesh = BuildBeam();
            beam.sharedMesh = beamMesh;
            beamRenderer = beam.GetComponent<Renderer>();
            Show(false, false);
        }

        private void LateUpdate()
        {
            bool visible = IsSpawned && !IsOwner && flashlight.IsEquipped;
            bool lit = visible && flashlight.Beam.enabled;
            Show(visible, lit);
            if (!lit) return;

            float power = flashlight.Power01;

            // El haz se acorta al chocar para no atravesar paredes.
            Transform t = beam.transform;
            float length = BeamLength;
            if (Physics.Raycast(t.position, t.forward, out var hit, BeamLength, ~0, QueryTriggerInteraction.Ignore)) length = hit.distance;
            t.localScale = Vector3.one * Mathf.Max(0.01f, length / BeamLength);

            var cam = LocalCamera();
            if (cam == null)
            {
                halo.enabled = beamRenderer.enabled = false;
                return;
            }
            Vector3 toCamera = cam.transform.position - halo.transform.position;
            if (toCamera.sqrMagnitude < 1e-4f) return;
            halo.transform.rotation = Quaternion.LookRotation(-toCamera, cam.transform.up);
            float facing = Mathf.Clamp01(Vector3.Dot(flashlight.Beam.transform.forward, toCamera.normalized));
            // De frente, la cámara queda dentro del haz: se apaga para no velar la pantalla; manda el halo.
            SetStrength(beamRenderer, beamStrength * power * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 0.96f, facing))));
            SetStrength(halo, haloStrength * power * Mathf.Lerp(0.12f, 1f, facing * facing));
        }

        private void Show(bool visible, bool lit)
        {
            if (model.activeSelf != visible) model.SetActive(visible);
            lens.enabled = halo.enabled = beamRenderer.enabled = lit;
        }

        private void SetStrength(Renderer target, float value)
        {
            block.SetFloat(Strength, value);
            target.SetPropertyBlock(block);
        }

        private Camera LocalCamera()
        {
            var local = NetworkManager.LocalClient?.PlayerObject;
            return local != null && local.TryGetComponent(out PlayerCameraRig rig) ? rig.PlayerCamera : null;
        }

        /// <summary>Cono abierto a lo largo de +Z; uv.y va de 0 (lente) a 1 (final).</summary>
        private static Mesh BuildBeam()
        {
            const float startRadius = 0.05f;
            float endRadius = startRadius + BeamLength * Mathf.Tan(BeamHalfAngle * Mathf.Deg2Rad);
            float slope = (endRadius - startRadius) / BeamLength;
            var vertices = new Vector3[(Segments + 1) * 2];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[Segments * 6];
            for (int i = 0; i <= Segments; i++)
            {
                float u = (float)i / Segments, a = u * Mathf.PI * 2f;
                var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                int v = i * 2;
                vertices[v] = radial * startRadius;
                vertices[v + 1] = radial * endRadius + Vector3.forward * BeamLength;
                normals[v] = normals[v + 1] = (radial - Vector3.forward * slope).normalized;
                uvs[v] = new Vector2(u, 0f);
                uvs[v + 1] = new Vector2(u, 1f);
                if (i == Segments) continue;
                int q = i * 6;
                triangles[q] = v; triangles[q + 1] = v + 1; triangles[q + 2] = v + 2;
                triangles[q + 3] = v + 2; triangles[q + 4] = v + 1; triangles[q + 5] = v + 3;
            }
            var mesh = new Mesh { name = "FlashlightBeam", hideFlags = HideFlags.DontSave, vertices = vertices, normals = normals, uv = uvs, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
