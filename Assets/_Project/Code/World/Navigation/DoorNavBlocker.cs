using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.World
{
    /// <summary>
    /// Recorta la navegación en las puertas que una criatura no puede abrir (con llave, sin energía o remotas).
    /// Las cerradas normales no se recortan: la criatura llega hasta ellas y las fuerza.
    /// </summary>
    [RequireComponent(typeof(NetworkDoor), typeof(NavMeshObstacle))]
    public sealed class DoorNavBlocker : MonoBehaviour
    {
        [Tooltip("Hojas batientes: solo estorban abiertas (la criatura no debe atravesarlas).")]
        [SerializeField] private NavMeshObstacle[] openLeaves = new NavMeshObstacle[0];

        private NetworkDoor door;
        private NavMeshObstacle obstacle;

        private void Awake()
        {
            door = GetComponent<NetworkDoor>();
            obstacle = GetComponent<NavMeshObstacle>();
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(door.DoorSize.x * 0.5f, 1f, 0f);
            obstacle.size = new Vector3(door.DoorSize.x + 0.3f, 2f, 0.5f);
        }

        private void Update()
        {
            bool block = door.IsSpawned && !door.CreatureCanPass;
            if (obstacle.enabled != block) obstacle.enabled = block;
            // Solo con la hoja quieta: si se activa al empezar a girar, recorta el hueco entero como si siguiera cerrada.
            foreach (var leaf in openLeaves) if (leaf.enabled != door.IsFullyOpen) leaf.enabled = door.IsFullyOpen;
        }
    }
}
