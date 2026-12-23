using System.Linq;
using SomethingWaits.Players;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.PrototypeSkeleton
{
    /// <summary>
    /// Viste en partida a un jugador ya creado con un maniquí, sin tocar Player.prefab. Solo para la prueba técnica.
    /// </summary>
    [DefaultExecutionOrder(99)] // antes del animador: la pose de reposo del modelo debe estar puesta
    public sealed class DressedPlayer : MonoBehaviour
    {
        public SkeletonAdapter Adapter { get; private set; }
        public CharacterAnimator Animator { get; private set; }
        /// <summary>Enseña el cuerpo también a su dueño (cámara externa).</summary>
        public bool ShowToOwner;
        private Renderer[] originals, mine;
        private bool[] wasEnabled;
        private Renderer accentFrom, accentTo;
        private MaterialPropertyBlock block;
        private PlayerAppearance appearance;
        private PlayerLook look;
        private NetworkObject net;

        public static DressedPlayer Dress(GameObject player, GameObject mannequin, bool showToOwner = false)
        {
            var d = player.AddComponent<DressedPlayer>();
            d.ShowToOwner = showToOwner;
            d.net = player.GetComponent<NetworkObject>();
            d.Animator = player.GetComponent<CharacterAnimator>();
            d.appearance = player.GetComponent<PlayerAppearance>();
            var character = player.transform.Find("Character");
            d.originals = character.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            d.wasEnabled = d.originals.Select(r => r.enabled).ToArray();
            d.accentFrom = d.originals.First(r => r.name == "Accent");
            var model = Instantiate(mannequin, character, false);
            model.name = "Look_Prueba";
            d.mine = model.GetComponentsInChildren<Renderer>(true);
            d.accentTo = d.mine.First(r => r.name == "Accent");
            d.Adapter = model.GetComponent<SkeletonAdapter>();
            d.Adapter.Connect(Logic(d.Animator), player.GetComponent<HandRig>());
            d.Apply();
            return d;
        }

        public static Transform[] Logic(CharacterAnimator a) => Enumerable.Range(0, 17).Select(i => a.Bone((CharacterBone)i)).ToArray();

        public void Undress()
        {
            for (int i = 0; i < originals.Length; i++) originals[i].enabled = wasEnabled[i];
            if (Adapter != null) Destroy(Adapter.gameObject);
            Destroy(this);
        }

        private void Apply()
        {
            look = appearance.Look;
            Animator.SetRestPose(Adapter.RestPose);
        }

        private void LateUpdate()
        {
            if (appearance.Look != look) Apply(); // PlayerAppearance vuelve a poner la suya al cambiar
            bool visible = !net.IsOwner || ShowToOwner;
            foreach (var r in originals) r.enabled = false;
            foreach (var r in mine) r.enabled = visible;
            block ??= new MaterialPropertyBlock();
            accentFrom.GetPropertyBlock(block);
            accentTo.SetPropertyBlock(block);
        }
    }
}
