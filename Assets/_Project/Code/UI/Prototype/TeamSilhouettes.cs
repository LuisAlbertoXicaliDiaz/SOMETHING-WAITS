using System.Collections.Generic;
using SomethingWaits.Players;
using SomethingWaits.Roles;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Durante la llamada de la Comunicadora, el contorno de cada compañero se ve a través de las paredes: ámbar, o rojo si está caído.
    /// Solo dibujo en este equipo; no crea objetos ni cambia los cuerpos.
    /// </summary>
    internal static class TeamSilhouettes
    {
        private const float FadeIn = 0.35f, FadeOut = 1.5f;
        private static readonly int Tint = Shader.PropertyToID("_Tint"), Look = Shader.PropertyToID("_Look");
        private static readonly List<(Renderer Body, bool Down)> bodies = new();
        private static readonly List<LODGroup> groups = new(), forced = new();
        private static Material standing, down, compose;
        private static OutlinePass pass;
        private static Camera target;
        private static float strength;
        private static int askedAt;

        /// <summary>Cuántas piezas de compañeros se están perfilando (para pruebas).</summary>
        public static int Shown => Time.frameCount - askedAt <= 1 ? bodies.Count : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            bodies.Clear();
            forced.Clear();
            standing = down = compose = null;
            pass = null;
            target = null;
            strength = 0f;
            askedAt = -10;
            RenderPipelineManager.beginCameraRendering -= OnCamera;
            RenderPipelineManager.beginCameraRendering += OnCamera;
        }

        /// <summary>Una vez por fotograma mientras dure la llamada.</summary>
        public static void Request(PlayerRole me, Camera view)
        {
            if (view == null || !Prepare()) return;
            if (Time.frameCount - askedAt > 1) strength = 0f;
            askedAt = Time.frameCount;
            target = view;
            float left = PlayerRole.TeamCallLeft;
            strength = Mathf.Min(Mathf.MoveTowards(strength, 1f, Time.unscaledDeltaTime / FadeIn), Mathf.Clamp01(left / FadeOut));
            bodies.Clear();
            foreach (var other in PlayerRole.All)
            {
                if (other == me || other.Vitals == null || other.Vitals.IsDead || !other.TryGetComponent(out PlayerAppearance look)) continue;
                // El cuerpo lleva tres versiones según la distancia y Unity solo mueve los huesos de la que enseña: las otras dos se
                // quedan en otra postura. Perfilar las tres sacaba de cuatro a seis pies. Mientras dure la llamada, solo la primera.
                look.CollectBody(groups);
                foreach (var g in groups)
                {
                    if (!forced.Contains(g)) { g.ForceLOD(0); forced.Add(g); }
                    foreach (var r in g.GetLODs()[0].renderers)
                    {
                        if (r == null) continue;
                        r.allowOcclusionWhenDynamic = false; // tapado por una pared también hay que tenerlo dibujado
                        bodies.Add((r, other.Vitals.IsDowned));
                    }
                }
            }
        }

        private static bool Prepare()
        {
            if (compose != null) return true;
            var shader = Resources.Load<Shader>("Shaders/TeamOutline");
            if (shader == null) return false;
            Material Make(Color c)
            {
                var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                m.SetColor(Tint, c);
                return m;
            }
            standing = Make(HudSkin.Accent);
            down = Make(HudSkin.Danger);
            compose = Make(Color.white);
            pass = new OutlinePass();
            return true;
        }

        private static void OnCamera(ScriptableRenderContext context, Camera camera)
        {
            if (forced.Count > 0 && Time.frameCount - askedAt > 1)
            {
                foreach (var g in forced) if (g != null) g.ForceLOD(-1);
                forced.Clear();
            }
            if (camera != target || camera == null || pass == null || bodies.Count == 0 || strength <= 0f || Time.frameCount - askedAt > 1) return;
            camera.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        private sealed class OutlinePass : ScriptableRenderPass
        {
            private sealed class MaskData { }
            private sealed class ComposeData { public TextureHandle Mask; }

            public OutlinePass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                var size = frame.Get<UniversalCameraData>().cameraTargetDescriptor;
                var mask = graph.CreateTexture(new TextureDesc(size.width, size.height)
                {
                    name = "_SiluetasEquipo", format = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,
                    clearBuffer = true, clearColor = Color.clear, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                });
                float px = size.height / 1080f; // el trazo mide lo mismo en cualquier resolución
                compose.SetVector(Look, new Vector4(px / size.width, px / size.height, strength, World.AccessibilityPreferences.ReduceFlicker ? 0f : Time.time % 1000f));

                using (var b = graph.AddRasterRenderPass<MaskData>("Siluetas: cuerpos", out _))
                {
                    b.SetRenderAttachment(mask, 0);
                    b.AllowPassCulling(false);
                    b.SetRenderFunc(static (MaskData _, RasterGraphContext c) =>
                    {
                        foreach (var (body, isDown) in bodies)
                        {
                            if (body == null || !body.enabled) continue;
                            for (int i = 0, n = SubMeshes(body); i < n; i++) c.cmd.DrawRenderer(body, isDown ? down : standing, i, 0);
                        }
                    });
                }
                using (var b = graph.AddRasterRenderPass<ComposeData>("Siluetas: contorno", out var data))
                {
                    data.Mask = mask;
                    b.UseTexture(mask);
                    b.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    b.AllowPassCulling(false);
                    b.SetRenderFunc(static (ComposeData d, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, d.Mask, new Vector4(1f, 1f, 0f, 0f), compose, 1));
                }
            }

            private static int SubMeshes(Renderer r)
            {
                var mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
                return mesh != null ? mesh.subMeshCount : 0;
            }
        }
    }
}
