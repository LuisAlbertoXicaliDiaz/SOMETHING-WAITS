using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using Object = UnityEngine.Object;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>Lo común a las misiones sorpresa: buscar paredes y suelos libres, sitios de piezas y chispas.</summary>
    public static partial class PrototypeAssetBuilder
    {
        // ---------------- Huecos libres ----------------

        /// <summary>Lo que ocupa algo colgado o apoyado en una pared, visto de frente: izquierda y derecha del centro, abajo, arriba y fondo.</summary>
        private readonly struct WallNeed
        {
            public readonly float Left, Right, Bottom, Top, Depth;
            public WallNeed(float left, float right, float bottom, float top, float depth) => (Left, Right, Bottom, Top, Depth) = (left, right, bottom, top, depth);
        }

        /// <summary>
        /// La pared libre más cercana a <paramref name="hint"/>. Devuelve el punto del suelo en la cara de la pared y el giro con el que −Z mira a la sala.
        /// Necesita las sondas (<see cref="BuildProbes"/>). Con <paramref name="outside"/>, las caras de fuera del rectángulo.
        /// </summary>
        private static bool FindWall(string what, Rect area, float floor, Vector3 hint, WallNeed need, out Vector3 at, out float yaw, bool outside = false)
        {
            var sides = new List<(Vector3 wall, float yaw, float far)>();
            for (int side = 0; side < 4; side++)
            {
                float turn = side * 90f;
                Vector3 back = Quaternion.Euler(0f, turn, 0f) * Vector3.forward, along = new(back.z, 0f, -back.x);
                var center = new Vector3(area.center.x, floor, area.center.y);
                float length = Mathf.Abs(Vector3.Dot(along, new Vector3(area.width, 0f, area.height))) * 0.5f, depth = Mathf.Abs(Vector3.Dot(back, new Vector3(area.width, 0f, area.height))) * 0.5f;
                for (float t = -length + 0.3f; t <= length - 0.3f; t += 0.1f)
                {
                    Vector3 wall = center + along * t + back * (outside ? -depth : depth);
                    sides.Add((wall, turn, Flat(wall - hint)));
                }
            }
            var doors = Object.FindObjectsByType<NetworkDoor>().Select(d => d.transform.position).ToArray();
            var hides = Object.FindObjectsByType<HidingSpot>().Select(h => h.transform.position).ToArray();
            foreach (var (wall, turn, far) in sides.OrderBy(s => s.far))
                if (WallIsFree(wall, turn, need, doors, hides, outside, out at))
                {
                    yaw = turn;
                    Debug.Log($"[PrototypeAssetBuilder] {what} en {at} giro {yaw:0}, a {far:0.0} m de lo pensado");
                    return true;
                }
            Debug.LogError($"[PrototypeAssetBuilder] Ninguna pared libre para {what}");
            at = hint;
            yaw = 0f;
            return false;
        }

        private static bool WallIsFree(Vector3 wall, float yaw, WallNeed need, Vector3[] doors, Vector3[] hides, bool outside, out Vector3 at)
        {
            const int probe = 1 << ProbeLayer;
            at = default;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 back = turn * Vector3.forward, side = turn * Vector3.right;
            if (outside) wall.y = GroundHeight(wall.x - back.x, wall.z - back.z);
            float face = 0f;
            for (int i = 0; i < 30; i++)
            {
                float across = Mathf.Lerp(need.Left, need.Right, i % 5 / 4f), up = Mathf.Lerp(Mathf.Max(0.25f, need.Bottom), need.Top, i / 5 / 5f);
                if (!Physics.Raycast(wall - back * 1.1f + side * across + Vector3.up * up, back, out var hit, 1.45f, probe) || Vector3.Dot(hit.normal, -back) < 0.98f) return false;
                if (i == 0)
                {
                    face = hit.distance;
                    if (Mathf.Abs(face - 1.1f) > 0.3f) return false; // es la trasera de un mueble, no la pared
                }
                else if (Mathf.Abs(hit.distance - face) > 0.02f) return false; // ni huecos, ni marcos, ni carteles, ni tuberías
            }
            at = wall - back * (1.1f - face);
            float middle = (need.Left + need.Right) * 0.5f, half = (need.Right - need.Left) * 0.5f;
            bool Hit(Vector3 center, Vector3 size) => Physics.CheckBox(center, size, turn, ~0, QueryTriggerInteraction.Collide);
            float low = Mathf.Max(need.Bottom, outside ? 0.25f : 0.06f);
            if (Hit(at + side * middle - back * (need.Depth * 0.5f + 0.03f) + Vector3.up * (low + need.Top) * 0.5f, new Vector3(half + 0.12f, (need.Top - low) * 0.5f, need.Depth * 0.5f))) return false;
            float foot = outside ? 0.35f : 0.1f;
            Vector3 stand = at + side * middle - back * (need.Depth + 0.45f);
            if (Hit(stand + Vector3.up * (foot + 1.8f) * 0.5f, new Vector3(Mathf.Max(0.35f, half * 0.7f), (1.8f - foot) * 0.5f, 0.4f))) return false;
            if (!NavMesh.SamplePosition(stand, out var near, 0.45f, NavMesh.AllAreas) || Mathf.Abs(near.position.y - at.y) > 0.3f) return false;
            Vector3 here = at;
            bool Close(Vector3 p, float reach) => Mathf.Abs(p.y - here.y) < 2f && Flat(p - here) < reach + half;
            return !doors.Any(d => Close(d, 1.6f)) && !hides.Any(h => Close(h, 1.0f));
        }

        /// <summary>Un trozo de suelo libre y pegado a algo, lejos de las puertas y al que se llega andando desde <paramref name="start"/>.</summary>
        private static bool FindFloor(string zone, Rect area, float floor, Vector3 start, out Vector3 at)
        {
            var doors = Object.FindObjectsByType<NetworkDoor>().Select(d => d.transform.position).ToArray();
            var hides = Object.FindObjectsByType<HidingSpot>().Select(h => h.transform.position).ToArray();
            at = default;
            float best = -1f;
            var path = new NavMeshPath();
            for (float x = area.xMin + 0.3f; x < area.xMax; x += 0.25f)
                for (float z = area.yMin + 0.3f; z < area.yMax; z += 0.25f)
                {
                    if (Carved(zone, x, z) || !NavMesh.SamplePosition(new Vector3(x, floor, z), out var near, 0.15f, NavMesh.AllAreas) || Mathf.Abs(near.position.y - floor) > 0.12f) continue;
                    if (!NavMesh.FindClosestEdge(near.position, out var edge, NavMesh.AllAreas) || edge.distance > 0.35f) continue;
                    var here = new Vector3(near.position.x, floor, near.position.z);
                    float door = doors.Where(d => Mathf.Abs(d.y - floor) < 2f).Select(d => Flat(d - here)).DefaultIfEmpty(9f).Min();
                    if (door < 1.8f || hides.Any(h => Mathf.Abs(h.y - floor) < 2f && Flat(h - here) < 1.3f)) continue;
                    float score = Mathf.Min(door, 6f) - edge.distance;
                    if (score <= best) continue;
                    if (Physics.CheckBox(here + Vector3.up * 0.38f, new Vector3(0.27f, 0.33f, 0.27f), Quaternion.identity, ~0, QueryTriggerInteraction.Collide)) continue;
                    if (!NavMesh.CalculatePath(start, near.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    best = score;
                    at = here;
                }
            if (best < 0f) Debug.LogError($"[PrototypeAssetBuilder] Ningún suelo libre para una pieza en {zone}");
            return best >= 0f;
        }

        // ---------------- Piezas ----------------

        /// <summary>Un sitio con los modelos de todas las piezas que pueden salir en este mapa; cada uno se ve solo cuando toca.</summary>
        private static PieceSpot BuildPieceSpot(string zone, string name, Vector3 at, float yaw, params (MissionPieceId piece, Func<Transform, GameObject> make)[] kinds)
        {
            var root = Interactive("Pieza_" + name, at, yaw, out var audio);
            audio.maxDistance = 14f;
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = V(0f, 0.28f, 0f);
            box.size = V(0.56f, 0.58f, 0.56f);
            var looks = new Object[kinds.Max(k => (int)k.piece) + 1];
            foreach (var (piece, make) in kinds)
            {
                var look = make(root.transform);
                look.SetActive(false);
                looks[(int)piece] = look;
            }
            var spot = root.AddComponent<PieceSpot>();
            SetRef(spot, "audioSource", audio);
            SetString(spot, "zone", zone);
            SetArray(spot, "looks", looks);
            return spot;
        }

        private const float SmallCrate = 0.34f;

        /// <summary>Una pieza pequeña, encima de una caja: en el suelo no se vería.</summary>
        private static GameObject OnCrate(Transform root, string name, Action<Transform> piece)
        {
            var m = new PropMesh();
            P.Crate(m, SmallCrate);
            var crate = m.Build(name, root, labMeshes, isStatic: false);
            var top = new GameObject("Encima").transform;
            top.SetParent(crate.transform, false);
            top.localPosition = V(0f, SmallCrate, 0f);
            piece(top);
            return crate;
        }

        // ---------------- Otros ----------------

        private static BoxCollider AddBox(GameObject go, Vector3 center, Vector3 size, bool trigger)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            box.isTrigger = trigger;
            return box;
        }

        private static GameObject Holder(string name, Transform parent, Vector3 at = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            return go;
        }

        /// <summary>Un cuerpo que solo está algunas partidas: las criaturas lo rodean cuando está.</summary>
        private static void Blocks(GameObject body, Vector3 center, Vector3 size)
        {
            AddBox(body, center, size, trigger: false);
            var o = body.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box;
            o.center = center;
            o.size = size;
            o.carving = true;
            o.carvingTimeToStationary = 0.2f;
        }

        private static ParticleSystem BuildSparks(GameObject go)
        {
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
            main.startColor = new Color(1f, 0.76f, 0.34f, 0.9f);
            main.gravityModifier = 0.65f;
            main.maxParticles = 24;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.04f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = M.Dust;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }
    }
}
