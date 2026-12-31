using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Uno de los puntos de un <see cref="NetworkErrand"/>: el reloj de ronda, la caja de empalme, el farol.</summary>
    public sealed class ErrandPoint : NetworkInteractable
    {
        public enum Kind { Clock, Junction, Lantern }

        [SerializeField] private NetworkErrand errand;
        [SerializeField, Min(0)] private int index;
        [SerializeField] private Kind kind;
        [SerializeField] private string prompt = "Usar";
        [Tooltip("El último: no se puede hacer hasta que estén todos los demás.")]
        [SerializeField] private bool needsRest;
        [Tooltip("Lo que dice mientras faltan los demás.")]
        [SerializeField] private string missing = string.Empty;
        [Tooltip("Palanca o llave que gira al hacerlo. Opcional.")]
        [SerializeField] private Transform moving;
        [SerializeField] private Vector3 turned = new(0f, 0f, 90f);
        [SerializeField] private GameObject[] whilePending = System.Array.Empty<GameObject>();
        [SerializeField] private GameObject[] whileDone = System.Array.Empty<GameObject>();
        [Header("Prototipo")]
        [Tooltip("Ruido al equivocarse de orden, sobre el de una máquina.")]
        [SerializeField, Min(0f)] private float tripNoise = 1f;

        private bool shown, known;
        private float turn;

        public bool IsDone => errand != null && errand.IsSpawned && errand.Has(index);
        public override bool IsAvailable => !IsDone;
        /// <summary>Es el último y todavía faltan otros.</summary>
        public bool IsWaiting => needsRest && errand != null && errand.IsSpawned && !IsDone && errand.Done < errand.Total - 1;
        public override string GetPrompt() => IsWaiting ? $"{missing} ({errand.Done} de {errand.Total - 1})" : prompt;

        protected override InteractionResult ServerCanInteract(ulong clientId) => errand == null || IsDone ? InteractionResult.Busy : IsWaiting ? InteractionResult.NotAllowed : InteractionResult.Ok;

        protected override void ServerInteract(ulong clientId)
        {
            if (errand.ServerDo(index)) StimulusService.TryEmit(StimulusType.Switch, transform.position, clientId);
            else
            {
                StimulusService.TryEmit(StimulusType.Machinery, transform.position, clientId, tripNoise);
                TrippedRpc();
            }
        }

        [Unity.Netcode.Rpc(Unity.Netcode.SendTo.ClientsAndHost)]
        private void TrippedRpc()
        {
            PlaySound(ProceduralSounds.Spark);
            PlaySound(ProceduralSounds.PowerDown);
            if (errand != null) PlayerFeedback.ShowInfo(errand.Undone, NoticeTopic.Errand);
            SoundSubtitles.ReportSpatial("Un chispazo", transform.position, audioSource != null ? audioSource.maxDistance : 20f);
        }

        private void Update()
        {
            if (!IsSpawned || errand == null) return;
            bool done = IsDone;
            if (!known || done != shown)
            {
                foreach (var go in whilePending) if (go != null) go.SetActive(!done);
                foreach (var go in whileDone) if (go != null) go.SetActive(done);
                if (known && done) Sound();
                if (!known) turn = done ? 1f : 0f;
                shown = done;
                known = true;
                Pose();
            }
            float goal = done ? 1f : 0f;
            if (Mathf.Approximately(turn, goal)) return;
            turn = Mathf.MoveTowards(turn, goal, Time.deltaTime * 3.5f);
            Pose();
        }

        private void Pose()
        {
            if (moving != null) moving.localRotation = Quaternion.Euler(turned * Mathf.SmoothStep(0f, 1f, turn));
        }

        private void Sound()
        {
            switch (kind)
            {
                case Kind.Clock:
                    PlaySound(ProceduralSounds.ElevatorBell, 0.7f);
                    PlaySound(ProceduralSounds.Click);
                    break;
                case Kind.Junction:
                    PlaySound(ProceduralSounds.Thunk);
                    PlaySound(ProceduralSounds.Spark, 0.5f);
                    break;
                default:
                    PlaySound(ProceduralSounds.FlareIgnite, 0.55f);
                    break;
            }
        }
    }
}
