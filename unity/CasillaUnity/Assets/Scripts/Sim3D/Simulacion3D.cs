// Arranque de la escena Simulacion3D: arma el escenario, el clima, el tráfico, los personajes, los
// efectos, la cámara y la interfaz, y los conecta con el cerebro en Python (SimClient).
// La escena solo necesita una cámara, una luz direccional y un GameObject con este componente.
//
// Requiere el servidor:  cd brain && uvicorn server:app --port 8000
using Casilla.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Casilla.Sim3D
{
    [DefaultExecutionOrder(-100)]
    public class Simulacion3D : MonoBehaviour
    {
        [Header("Servidor")]
        public string url = "http://localhost:8000";
        public int semilla = 42;
        [Range(1, 600)] public float velocidad = 10f;

        SimClient sim;
        Trafico trafico;
        Efectos efectos;
        Clima3D clima;
        Escenario esc;

        float sombrasAntes = -1;

        void Awake()
        {
            Application.targetFrameRate = 60;
            // sombras hasta 130 m para la vista exterior; se restaura al salir de Play (el asset es compartido)
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                sombrasAntes = urp.shadowDistance;
                urp.shadowDistance = 130;
            }

            if (!TryGetComponent(out sim)) sim = gameObject.AddComponent<SimClient>();
            sim.url = url;
            sim.semilla = semilla;
            sim.velocidad = velocidad;
            sim.reiniciarAlIniciar = true;

            var cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                cam.tag = "MainCamera";
            }
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 50;

            Light sol = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sol = l; break; }
            if (sol == null)
            {
                sol = new GameObject("Sol").AddComponent<Light>();
                sol.type = LightType.Directional;
            }

            esc = new GameObject("Escenario").AddComponent<Escenario>();
            esc.Construir();

            trafico = new GameObject("Trafico").AddComponent<Trafico>();
            trafico.Reiniciar();

            var camara = cam.gameObject.AddComponent<CamaraOrbital>();
            camara.esc = esc;

            efectos = new GameObject("Efectos").AddComponent<Efectos>();
            var vista = new GameObject("Personas").AddComponent<AgentesVista>();
            vista.Iniciar(sim, trafico, efectos);
            efectos.Iniciar(sim, esc, trafico, vista, camara);

            clima = new GameObject("Clima").AddComponent<Clima3D>();
            clima.sim = sim;
            clima.esc = esc;
            clima.trafico = trafico;
            clima.sol = sol;
            clima.Iniciar(cam);

            var ui = new GameObject("UI").AddComponent<InterfazSim>();
            ui.Iniciar(sim, vista, camara, clima);

            sim.AlReiniciar += () =>
            {
                trafico.Reiniciar();
                efectos.Reiniciar();
            };
        }

        void OnDestroy()
        {
            if (sombrasAntes >= 0 && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                urp.shadowDistance = sombrasAntes;
        }

        void Update()
        {
            float factor = Mathf.Clamp(sim.velocidad / 10f, 1f, 12f);
            trafico.Factor = factor;
            if (sim.Estado != null) esc.MostrarMamparas(sim.Estado.mamparas > 0 ? sim.Estado.mamparas : 2);
            var c = sim.Estado?.clima;
            trafico.Densidad = c == null ? 1 : c.inundacion ? 0.2f : c.lluvia == "fuerte" ? 0.5f : 1f;
        }
    }
}
