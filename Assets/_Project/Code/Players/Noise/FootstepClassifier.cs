using SomethingWaits.World;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Clasifica el ruido de pasos a partir de lo que el host OBSERVA (velocidad horizontal y agachado),
    /// no de lo que declara el cliente. Ir agachado más rápido de lo permitido cuenta como caminar o correr.
    /// </summary>
    public static class FootstepClassifier
    {
        /// <summary>Tipo de paso o null si no hay paso (quieto o casi).</summary>
        public static StimulusType? Classify(float horizontalSpeed, bool crouching, float minStepSpeed,
            float crouchSpeed, float walkSpeed, float runSpeed, float crouchTolerance = 1.35f)
        {
            if (horizontalSpeed < minStepSpeed) return null;
            if (crouching && horizontalSpeed <= crouchSpeed * crouchTolerance) return StimulusType.Crouch;
            float runThreshold = (walkSpeed + runSpeed) * 0.5f;
            return horizontalSpeed > runThreshold ? StimulusType.Run : StimulusType.Walk;
        }

        public static StimulusType? Classify(float horizontalSpeed, bool crouching, MovementSettings movement, StimulusSettings stimuli) =>
            Classify(horizontalSpeed, crouching, stimuli.MinStepSpeed, movement.CrouchSpeed, movement.WalkSpeed, movement.RunSpeed);

        public static float IntervalOf(StimulusType type, StimulusSettings stimuli) => type switch
        {
            StimulusType.Run => stimuli.RunStepInterval,
            StimulusType.Crouch => stimuli.CrouchStepInterval,
            _ => stimuli.WalkStepInterval,
        };
    }
}
