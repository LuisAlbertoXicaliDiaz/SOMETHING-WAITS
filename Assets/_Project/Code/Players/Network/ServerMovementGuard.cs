using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Validación del host sobre el movimiento con autoridad del propietario.
    /// Si un cliente se desplaza más rápido de lo legal, el host le ordena volver a la última
    /// posición válida. Protege el criterio "un cliente no modifica estados autoritativos".
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class ServerMovementGuard : NetworkBehaviour
    {
        private PlayerMotor motor;
        private IVitals vitals;
        private Vector3 lastValidPosition;
        private float timer;
        private bool awaitingCorrection;
        private float glideLeft;

        /// <summary>Correcciones aplicadas a este jugador (depuración y pruebas).</summary>
        public int Violations { get; private set; }

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            vitals = GetComponent<IVitals>();
        }

        public override void OnNetworkSpawn()
        {
            lastValidPosition = transform.position;
            timer = 0f;
        }

        /// <summary>
        /// Solo host: acepta un desplazamiento legítimo (reaparición, evento de misión, pruebas)
        /// para que no se trate como movimiento imposible.
        /// </summary>
        public void ServerAcceptTeleport(Vector3 position)
        {
            if (!IsServer) return;
            lastValidPosition = position;
            timer = 0f;
            glideLeft = 0f;
            awaitingCorrection = false;
        }

        /// <summary>Solo host: coloca al jugador (entrar o salir de un escondite). Insiste hasta que el propietario lo aplica.</summary>
        public void ServerMove(Vector3 position)
        {
            if (!IsServer) return;
            lastValidPosition = position;
            awaitingCorrection = true;
            timer = 0f;
            CorrectPositionRpc(position);
        }

        /// <summary>Solo host: lo lleva hasta ahí poco a poco (meterse en un escondite o salir). Si no llega, lo coloca.</summary>
        public void ServerGlide(Vector3 position, float seconds)
        {
            if (!IsServer) return;
            lastValidPosition = position;
            awaitingCorrection = true;
            glideLeft = seconds + 0.6f;
            timer = 0f;
            GlideRpc(position, seconds);
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer) return;
            if (glideLeft > 0f)
            {
                glideLeft -= Time.deltaTime;
                if ((transform.position - lastValidPosition).sqrMagnitude > 0.0025f) return;
                glideLeft = 0f;
                timer = 0f;
            }

            var settings = motor.Settings;
            timer += Time.deltaTime;
            // Se comprueba en cada fotograma: si no, quien echa a correr nada más llegar volvería atrás.
            if (awaitingCorrection && (transform.position - lastValidPosition).sqrMagnitude < 0.25f) awaitingCorrection = false;
            if (timer < settings.ServerCheckInterval) return;

            Vector3 current = transform.position;
            float maxSpeed = vitals != null && vitals.IsDarted ? 0f : MovementModel.MaxLegalSpeed(settings);

            if (awaitingCorrection)
            {
                // Esperamos a que el propietario aplique la corrección antes de volver a evaluar.
                if ((current - lastValidPosition).sqrMagnitude < 0.25f)
                {
                    awaitingCorrection = false;
                }
                else
                {
                    // Sin confirmar todavía: reenviamos la corrección tras unos intervalos.
                    if (timer >= settings.ServerCheckInterval * 4f)
                    {
                        CorrectPositionRpc(lastValidPosition);
                        timer = 0f;
                    }
                    return;
                }
            }

            if (MovementValidator.IsPlausible(lastValidPosition, current, timer, maxSpeed, settings.ServerSpeedTolerance))
            {
                lastValidPosition = current;
            }
            else
            {
                Violations++;
                awaitingCorrection = true;
                Debug.LogWarning($"[ServerMovementGuard] Movimiento inválido de cliente {OwnerClientId}: corrigiendo.");
                CorrectPositionRpc(lastValidPosition);
            }

            timer = 0f;
        }

        [Rpc(SendTo.Owner)]
        private void GlideRpc(Vector3 position, float seconds) => motor.GlideOwner(position, seconds);

        [Rpc(SendTo.Owner)]
        private void CorrectPositionRpc(Vector3 position)
        {
            motor.TeleportOwner(position);
        }
    }
}
