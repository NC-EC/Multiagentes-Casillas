// Crea, actualiza y destruye un GameObject por cada agente que manda el cerebro.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casilla.Sim
{
    public class AgentRegistry : MonoBehaviour
    {
        [Serializable]
        public struct PrefabPorTipo
        {
            public string tipo;          // Elector, Presidente, Secretario, Escrutador
            public AgentView prefab;
            public AgentView prefabMujer; // opcional, solo para Elector
        }

        public SimClient sim;
        public Lugares lugares;
        public List<PrefabPorTipo> prefabs = new();

        [Tooltip("Velocidad de simulación a la que las cápsulas caminan a velocidad real (x1)")]
        public float velocidadReferencia = 10f;
        [Tooltip("Tope del multiplicador para que no se vean teletransportándose")]
        public float factorMaximo = 10f;

        readonly Dictionary<int, AgentView> vivos = new();
        readonly HashSet<int> vistos = new();

        void OnEnable() => sim.AlRecibirEstado += Aplicar;
        void OnDisable() => sim.AlRecibirEstado -= Aplicar;

        void Aplicar(EstadoSim estado)
        {
            vistos.Clear();
            // a mayor velocidad de simulación, más rápido caminan (si no, el elector termina
            // de votar en el cerebro antes de que su cápsula llegue a la mesa)
            float factor = Mathf.Clamp(sim.velocidad / velocidadReferencia, 1f, factorMaximo);
            foreach (var a in estado.agentes)
            {
                vistos.Add(a.id);
                if (!vivos.TryGetValue(a.id, out var vista))
                {
                    vista = Crear(a);
                    if (vista == null) continue;
                    vivos[a.id] = vista;
                }
                vista.factorVelocidad = factor;
                vista.Aplicar(a, lugares.Posicion(a));
            }
            // los que ya no vienen en el JSON se fueron de la casilla: caminan a la salida
            var salida = lugares.Posicion(new AgenteDTO { lugar = "salida", idx = -1 });
            var idsVivos = new List<int>(vivos.Keys);
            foreach (var id in idsVivos)
            {
                if (vistos.Contains(id)) continue;
                if (vivos[id] != null) vivos[id].Retirar(salida);
                vivos.Remove(id);
            }
        }

        AgentView Crear(AgenteDTO a)
        {
            foreach (var p in prefabs)
            {
                if (p.tipo != a.tipo) continue;
                var prefab = a.sexo == "M" && p.prefabMujer != null ? p.prefabMujer : p.prefab;
                var pos = lugares.Posicion(new AgenteDTO { lugar = "entrada", idx = -1, id = a.id });
                if (a.tipo != "Elector") pos = lugares.Posicion(a);
                var v = Instantiate(prefab, pos, Quaternion.identity, transform);
                v.name = $"{a.tipo}_{a.id}";
                return v;
            }
            Debug.LogWarning($"[AgentRegistry] No hay prefab para el tipo {a.tipo}");
            return null;
        }
    }
}
