using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Decorados y objetos de las cinemáticas: prefabs de Resources/Cine (los crea PrototypeAssetBuilder.Cine).</summary>
    public static class FilmProps
    {
        public static Transform Make(string name, Transform parent)
        {
            var prefab = Resources.Load<GameObject>("Cine/" + name);
            if (prefab == null)
            {
                Debug.LogError($"[Cine] Falta Resources/Cine/{name}: menú «Crear los decorados de las cinemáticas».");
                return null;
            }
            var made = Object.Instantiate(prefab, parent, false).transform;
            made.name = name;
            return made;
        }

        public static void Show(Transform t, bool on)
        {
            if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
        }
    }

    /// <summary>La mesa puesta, con la silla de la cabecera y un sitio por cada uno; dentro de su habitación sin puerta («Sala») o sola («Mesa»).</summary>
    public sealed class FilmTable
    {
        private readonly Transform[] seats = new Transform[7];
        private readonly Vector3[] seatAt = new Vector3[7];
        private readonly Transform chair, lamp;
        private readonly Quaternion chairTurn;
        private readonly Vector3 chairAt;
        private readonly Light[] lights;
        private readonly float[] full;
        private readonly Renderer bulb;

        public Transform Root { get; }

        public FilmTable(string prefab, Transform parent)
        {
            Root = FilmProps.Make(prefab, parent);
            if (Root == null) return;
            foreach (var t in Root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Sitio_") && int.TryParse(t.name.Substring(6), out int i) && i < seats.Length) (seats[i], seatAt[i]) = (t, t.localPosition);
                else if (t.name == "Lampara" && t.parent == Root) lamp = t;
                else if (t.name == "Bombilla") bulb = t.GetComponent<Renderer>();
            }
            chair = seats[0].Find("Silla");
            (chairAt, chairTurn) = (chair.localPosition, chair.localRotation);
            lights = Root.GetComponentsInChildren<Light>(true);
            full = System.Array.ConvertAll(lights, l => l.intensity);
        }

        /// <param name="guests">Cuántos sitios hay además de la cabecera.</param>
        public void Lay(int guests)
        {
            for (int i = 1; i < seats.Length; i++) FilmProps.Show(seats[i], i <= guests);
        }

        /// <summary>La silla de la cabecera, echada hacia atrás: alguien se ha levantado.</summary>
        public void Pull(float metres, float turn)
        {
            chair.localPosition = chairAt + Vector3.back * metres;
            chair.localRotation = Quaternion.Euler(0f, turn, 0f) * chairTurn;
        }

        /// <param name="power">0 apagada, 1 encendida.</param>
        public void Lamp(float t, float swing, float power)
        {
            if (lamp != null) lamp.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.55f) * swing, 0f, Mathf.Sin(t * 1.55f + 0.9f) * swing * 0.6f);
            for (int i = 0; i < lights.Length; i++) lights[i].intensity = full[i] * power;
            if (bulb != null) bulb.enabled = power > 0.2f;
        }
    }

    /// <summary>La cifra de siete trazos que dice cuántos van en la cabina.</summary>
    public sealed class FilmCounter
    {
        // De arriba abajo y en el orden del prefab: arriba, derecha arriba, derecha abajo, abajo, izquierda abajo, izquierda arriba, centro.
        private static readonly int[] Digits = { 0b0111111, 0b0000110, 0b1011011, 0b1001111, 0b1100110, 0b1101101, 0b1111101, 0b0000111, 0b1111111, 0b1101111 };
        private readonly GameObject[] bars = new GameObject[7];

        public Transform Root { get; }

        public FilmCounter(Transform parent)
        {
            Root = FilmProps.Make("Contador", parent);
            for (int i = 0; Root != null && i < bars.Length; i++) bars[i] = Root.Find("Trazo_" + i).gameObject;
        }

        /// <param name="count">−1, apagado.</param>
        public void Show(int count)
        {
            int lit = count < 0 ? 0 : Digits[Mathf.Clamp(count, 0, 9)];
            for (int i = 0; i < bars.Length; i++)
            {
                bool on = (lit & 1 << i) != 0;
                if (bars[i] != null && bars[i].activeSelf != on) bars[i].SetActive(on);
            }
        }
    }

    /// <summary>Pisadas descalzas de polvo de ladrillo que van apareciendo, una detrás de otra, sin nadie encima.</summary>
    public sealed class FilmPrints
    {
        private readonly Transform[] prints;
        private readonly Transform root;

        public int Count => prints.Length;

        /// <param name="path">Por dónde va, en metros de <paramref name="parent"/>.</param>
        public FilmPrints(Transform parent, int count, float stride, System.Func<float, Vector3> path)
        {
            root = new GameObject("Pisadas").transform;
            root.SetParent(parent, false);
            prints = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var p = prints[i] = FilmProps.Make("Huella", root);
                if (p == null) continue;
                float u = i * stride;
                Vector3 at = path(u), ahead = path(u + 0.05f) - path(u - 0.05f);
                var turn = Quaternion.LookRotation(new Vector3(ahead.x, 0f, ahead.z));
                float side = i % 2 == 0 ? -1f : 1f; // la imagen es de un pie izquierdo
                p.localPosition = at + turn * new Vector3(side * 0.085f, 0f, 0f) + Vector3.up * (0.006f + 0.0006f * i);
                p.localRotation = turn * Quaternion.Euler(0f, side * 7f, 0f);
                p.localScale = new Vector3(-side, 1f, 1f);
            }
            Show(0);
        }

        public void Discard()
        {
            if (root != null) Object.Destroy(root.gameObject);
        }

        public void Show(int count)
        {
            FilmProps.Show(root, count > 0);
            for (int i = 0; i < prints.Length; i++) FilmProps.Show(prints[i], i < count);
        }
    }
}
