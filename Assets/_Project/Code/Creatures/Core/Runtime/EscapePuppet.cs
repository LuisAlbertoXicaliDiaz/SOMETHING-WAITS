using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Animador que sabe moverse sin criatura en red, solo con lo que se le diga.</summary>
    public interface IPuppetAnimator
    {
        void Puppet(CreatureState state, Vector3 look);
        /// <summary>Golpe contra una puerta, sin agente.</summary>
        void PuppetSlam();
    }

    /// <summary>
    /// Copia visual de una criatura en la cinemática final: el animador de siempre la mueve y aquí, justo después,
    /// se llevan las manos a la rendija o a las hojas de la puerta y la cabeza hacia lo que mira.
    /// </summary>
    [DefaultExecutionOrder(102)] // después de los animadores
    public sealed class EscapePuppet : MonoBehaviour, IEscapeFigure
    {
        [Tooltip("Hombro, codo y muñeca.")]
        [SerializeField] private Transform[] rightArm = new Transform[3];
        [SerializeField] private Transform[] leftArm = new Transform[3];
        [SerializeField] private Transform head;
        [Tooltip("Cuánto puede girar además la cabeza hacia lo que mira; 0 si su animador ya lo hace.")]
        [SerializeField, Range(0f, 90f)] private float extraLook;

        private IPuppetAnimator body;
        private EscapeAct act;
        private bool started;
        private Vector3 look;
        private Vector4 right, left;

        public float ShoulderHeight => rightArm[0] != null ? transform.InverseTransformPoint(rightArm[0].position).y : 1.4f;

        private void OnEnable() => started = false;

        public void Show(EscapeAct next, Vector3 lookAt, Vector4 rightHand, Vector4 leftHand)
        {
            body ??= GetComponent<IPuppetAnimator>();
            look = lookAt;
            right = rightHand;
            left = leftHand;
            body?.Puppet(next switch { EscapeAct.Run => CreatureState.Chase, EscapeAct.Watch => CreatureState.Alert, _ => CreatureState.Chase }, lookAt);
            if (next == EscapeAct.Slam && (!started || act != next)) body?.PuppetSlam();
            act = next;
            started = true;
        }

        private void LateUpdate()
        {
            if (!started) return;
            Reach(rightArm, right, 1f);
            Reach(leftArm, left, -1f);
            if (head == null || extraLook <= 0f || act != EscapeAct.Watch) return;
            head.rotation = Quaternion.RotateTowards(head.rotation, Quaternion.LookRotation(look - head.position, transform.up), extraLook);
        }

        private void Reach(Transform[] arm, Vector4 hand, float side) =>
            TwoBone.Solve(arm[0], arm[1], arm[2], hand, transform.TransformDirection(new Vector3(side * 0.8f, -0.5f, -0.4f)), hand.w);
    }
}
