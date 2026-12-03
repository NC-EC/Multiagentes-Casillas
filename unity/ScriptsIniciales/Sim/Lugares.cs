// Traduce los "lugares" del contrato a posiciones en la escena.
// En la escena: un GameObject vacío por lugar, arrastrado a la lista con el mismo nombre que en el contrato.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casilla.Sim
{
    public class Lugares : MonoBehaviour
    {
        [Serializable]
        public struct Lugar
        {
            public string nombre;
            public Transform punto;
        }

        public List<Lugar> lugares = new();

        [Header("Fila")]
        [Tooltip("Hacia dónde crece la fila desde el punto 'fila' (normalmente hacia la puerta)")]
        public Vector3 direccionFila = Vector3.back;
        public float separacion = 0.8f;
        [Tooltip("Dispersión en el punto de reunión para que no se encimen")]
        public float radioReunion = 3f;

        readonly Dictionary<string, Transform> mapa = new();

        void Awake()
        {
            foreach (var l in lugares) mapa[l.nombre] = l.punto;
        }

        public Vector3 Posicion(AgenteDTO a)
        {
            if (!mapa.TryGetValue(a.lugar, out var t))
            {
                Debug.LogWarning($"[Lugares] Falta el lugar '{a.lugar}' en la escena");
                return Vector3.zero;
            }
            if (a.lugar == "fila" && a.idx >= 0)
                return t.position + direccionFila.normalized * separacion * a.idx;
            if (a.lugar == "punto_reunion")
            {
                var r = new System.Random(a.id);
                return t.position + new Vector3((float)r.NextDouble() - .5f, 0, (float)r.NextDouble() - .5f) * radioReunion * 2;
            }
            return t.position;
        }
    }
}
