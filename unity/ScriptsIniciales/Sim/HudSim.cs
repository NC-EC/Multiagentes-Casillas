// Panel con reloj, fase y contadores en vivo. Usa TextMeshPro (incluido en Unity 6).
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Casilla.Sim
{
    public class HudSim : MonoBehaviour
    {
        public SimClient sim;
        public TMP_Text reloj;
        public TMP_Text fase;
        public TMP_Text contadores;
        public TMP_Text votos;

        [Header("Reacciones a eventos (conectar efectos en el Inspector)")]
        public UnityEvent alSismo;        // vibración de cámara, sonido, polvo
        public UnityEvent alRoboUrnas;    // camioneta, urnas desaparecen
        public UnityEvent alPrepTransmitido;

        void OnEnable()
        {
            sim.AlRecibirEstado += Pintar;
            sim.AlOcurrirEvento += Reaccionar;
        }

        void OnDisable()
        {
            sim.AlRecibirEstado -= Pintar;
            sim.AlOcurrirEvento -= Reaccionar;
        }

        void Pintar(EstadoSim e)
        {
            reloj.text = e.hora;
            fase.text = e.fase.Replace('_', ' ');
            contadores.text = $"En fila: {e.kpi.en_fila}\nVotaron: {e.kpi.votaron}\nAbandonos: {e.kpi.abandonos}\nEspera prom.: {e.kpi.espera_promedio_min:0.0} min";
            var sb = new StringBuilder();
            if (e.kpi.votos != null)
                foreach (var v in e.kpi.votos) sb.AppendLine($"{v.opcion}: {v.votos}");
            votos.text = sb.ToString();
        }

        void Reaccionar(EventoDTO ev)
        {
            Debug.Log($"[{ev.hora}] {ev.tipo}");
            switch (ev.tipo)
            {
                case "SISMO": alSismo?.Invoke(); break;
                case "ROBO_URNAS": alRoboUrnas?.Invoke(); break;
                case "PREP_TRANSMITIDO": alPrepTransmitido?.Invoke(); break;
            }
        }
    }
}
