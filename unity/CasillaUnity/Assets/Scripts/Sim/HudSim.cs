// Panel con reloj, fase, contadores, votos y eventos en vivo. Usa TextMeshPro (incluido en Unity 6).
using System.Collections.Generic;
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

        [Header("Eventos")]
        [Tooltip("Lista de los últimos eventos con su hora")]
        public TMP_Text eventos;
        [Tooltip("Aviso grande al centro de la pantalla")]
        public TMP_Text aviso;
        public int maxEventos = 8;
        [Tooltip("Segundos reales que dura el aviso de un evento")]
        public float duracionAviso = 4f;

        [Header("Reacciones a eventos (conectar efectos en el Inspector)")]
        public UnityEvent alSismo;        // vibración de cámara, sonido, polvo
        public UnityEvent alRoboUrnas;    // camioneta, urnas desaparecen
        public UnityEvent alPrepTransmitido;

        readonly List<string> ultimos = new();
        string motivoSuspension = "";
        float avisoHasta;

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

            // mientras la casilla esté suspendida, el aviso se queda fijo
            if (aviso != null && Time.unscaledTime > avisoHasta)
                aviso.text = e.fase == "SUSPENDIDA" ? $"CASILLA SUSPENDIDA{motivoSuspension}" : "";
        }

        void Reaccionar(EventoDTO ev)
        {
            string texto = Describir(ev);
            Debug.Log($"[{ev.hora}] {ev.tipo}: {texto}");

            ultimos.Insert(0, $"<b>{ev.hora.Substring(0, 5)}</b>  {texto}");
            if (ultimos.Count > maxEventos) ultimos.RemoveAt(ultimos.Count - 1);
            if (eventos != null) eventos.text = string.Join("\n", ultimos);
            if (aviso != null)
            {
                aviso.text = texto;
                avisoHasta = Time.unscaledTime + duracionAviso;
            }

            switch (ev.tipo)
            {
                case "SISMO": alSismo?.Invoke(); break;
                case "ROBO_URNAS": alRoboUrnas?.Invoke(); break;
                case "PREP_TRANSMITIDO": alPrepTransmitido?.Invoke(); break;
            }
        }

        // Texto en español para cada tipo de evento de contrato/CONTRATO.md
        string Describir(EventoDTO ev)
        {
            switch (ev.tipo)
            {
                case "SISMO":
                    motivoSuspension = $"\n<size=60%>por sismo {ev.intensidad}</size>";
                    return $"Sismo {ev.intensidad}: suspensión de ~{ev.suspension_min:0} min";
                case "ROBO_URNAS":
                    motivoSuspension = "\n<size=60%>por robo de urnas</size>";
                    return ev.momento == "traslado"
                        ? "Robo del paquete durante el traslado"
                        : $"Robo de urnas: {ev.votos_perdidos} votos perdidos";
                case "DESMAYO": return "Un elector se desmayó";
                case "FUNCIONARIO_AUSENTE": return $"Falta el {ev.rol}: entra un suplente";
                case "PRESIDENTE_REANUDA": return "Se reanuda la votación";
                case "PRESIDENTE_CIERRA_CASILLA": return "El presidente cierra la casilla";
                case "PREP_FALLA_SENAL": return "PREP: sin señal";
                case "PREP_TRANSMITIDO": return "PREP: acta transmitida";
                case "PAQUETE_ENTREGADO": return "Paquete entregado: fin de la jornada";
                case "LLEGADA_EXTERNA": return "Llega el ciudadano del extra";
                default: return ev.tipo.Replace('_', ' ');
            }
        }
    }
}
