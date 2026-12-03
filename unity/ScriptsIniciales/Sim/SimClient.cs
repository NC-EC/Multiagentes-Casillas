// Habla con el cerebro en Python. Pon este componente en un GameObject vacío "Simulacion".
// Requiere el servidor corriendo:  cd brain && uvicorn server:app --port 8000
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Casilla.Sim
{
    public class SimClient : MonoBehaviour
    {
        [Header("Servidor")]
        public string url = "http://localhost:8000";
        public int semilla = 42;
        [Tooltip("Reinicia la jornada en el servidor al dar Play")]
        public bool reiniciarAlIniciar = true;

        [Header("Velocidad: segundos simulados por segundo real")]
        [Range(1, 600)] public float velocidad = 60f;
        public bool pausado;
        [Tooltip("Cada cuánto se pide un nuevo estado (segundos reales)")]
        public float intervalo = 0.1f;

        public EstadoSim Estado { get; private set; }
        public bool Conectado { get; private set; }
        public string UltimoError { get; private set; } = "";
        public event Action<EstadoSim> AlRecibirEstado;
        public event Action<EventoDTO> AlOcurrirEvento;
        /// <summary>Se dispara justo antes de aplicar el primer estado de una jornada nueva.</summary>
        public event Action AlReiniciar;

        float acumulado;
        int ultimoT = -1;
        bool esperando;
        bool reiniciando;
        int generacion;   // cambia en cada reinicio: descarta respuestas de la jornada anterior

        IEnumerator Start()
        {
            if (reiniciarAlIniciar)
                yield return EnviarReinicio(new PeticionReinicio { semilla = semilla });
            StartCoroutine(Ciclo());
        }

        /// <summary>Empieza una jornada nueva con otra semilla y, opcionalmente, probabilidades ajustadas.</summary>
        public void Reiniciar(int nuevaSemilla, AjusteDTO[] ajustes = null)
        {
            semilla = nuevaSemilla;
            StartCoroutine(EnviarReinicio(new PeticionReinicio { semilla = nuevaSemilla, ajustes = ajustes ?? new AjusteDTO[0] }));
        }

        IEnumerator EnviarReinicio(PeticionReinicio peticion)
        {
            reiniciando = true;
            generacion++;
            acumulado = 0;
            ultimoT = -1;
            yield return Post("/reiniciar", JsonUtility.ToJson(peticion), true);
            reiniciando = false;
        }

        IEnumerator Ciclo()
        {
            var espera = new WaitForSeconds(intervalo);
            while (true)
            {
                if (!pausado && !reiniciando) acumulado += velocidad * intervalo;
                int segundos = Mathf.FloorToInt(acumulado);
                if (segundos > 0 && !esperando && !reiniciando)
                {
                    acumulado -= segundos;
                    var cuerpo = JsonUtility.ToJson(new PeticionAvance { segundos = segundos, desde_t = ultimoT });
                    yield return Post("/avanzar", cuerpo);
                }
                yield return espera;
            }
        }

        IEnumerator Post(string ruta, string json, bool esReinicio = false)
        {
            int gen = generacion;
            esperando = true;
            using var req = new UnityWebRequest(url + ruta, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer()
            };
            req.SetRequestHeader("Content-Type", "application/json");
            // sin tope, una respuesta perdida deja "esperando" en true y la simulación se congela
            req.timeout = 5;
            yield return req.SendWebRequest();
            esperando = false;

            if (req.result != UnityWebRequest.Result.Success)
            {
                Conectado = false;
                UltimoError = req.error;
                Debug.LogWarning($"[SimClient] {ruta}: {req.error}. ¿Está corriendo el servidor de Python?");
                yield break;
            }
            Conectado = true;
            UltimoError = "";
            if (gen != generacion) yield break;  // respuesta de una jornada que ya se reinició
            var estado = JsonUtility.FromJson<EstadoSim>(req.downloadHandler.text);
            if (esReinicio) AlReiniciar?.Invoke();
            Estado = estado;
            if (Estado.eventos != null)
                foreach (var e in Estado.eventos)
                    if (e.t > ultimoT) AlOcurrirEvento?.Invoke(e);
            ultimoT = Estado.t;
            AlRecibirEstado?.Invoke(Estado);
        }

        /// <summary>GET de solo lectura (series, parámetros, resultados). El callback recibe el JSON o null si falló.</summary>
        public void Get(string ruta, Action<string> alTerminar) => StartCoroutine(GetCo(ruta, alTerminar));

        IEnumerator GetCo(string ruta, Action<string> alTerminar)
        {
            using var req = UnityWebRequest.Get(url + ruta);
            req.timeout = 5;
            yield return req.SendWebRequest();
            alTerminar?.Invoke(req.result == UnityWebRequest.Result.Success ? req.downloadHandler.text : null);
        }
    }
}
