// Lo que se ve cuando ocurre un evento del cerebro: el sismo sacude la cámara y tira cosas, en el
// robo llega una camioneta y se llevan la urna (sin violencia), en un desmayo llega la ambulancia,
// el perifoneo se estaciona enfrente, la combi del grupo deja gente, el coche oficial se lleva el paquete.
using System;
using System.Collections;
using System.Collections.Generic;
using Casilla.Sim;
using UnityEngine;

namespace Casilla.Sim3D
{
    public class Efectos : MonoBehaviour
    {
        SimClient sim;
        Escenario esc;
        Trafico trafico;
        AgentesVista vista;
        CamaraOrbital camara;

        readonly Dictionary<Transform, Quaternion> rotBase = new();
        float temblor, temblorHasta;
        ParticleSystem polvo;
        Transform urnaPadre;
        Vector3 urnaPos;
        Quaternion urnaRot;
        bool mamparaCaida;
        Vehiculo oficialEnRuta;
        Transform extras;                       // encapuchados, paramédicos, vendedor
        readonly List<Ambulancia> ambulancias = new();

        class Ambulancia
        {
            public Vehiculo v;
            public Persona paciente;
            public readonly List<Persona> paramedicos = new();
            public bool llego, yendose;
            public Vector3 puerta;
        }

        float Factor => sim == null ? 1 : Mathf.Clamp(sim.velocidad / 4f, 1f, 14f);

        public void Iniciar(SimClient s, Escenario e, Trafico t, AgentesVista v, CamaraOrbital c)
        {
            sim = s; esc = e; trafico = t; vista = v; camara = c;
            sim.AlOcurrirEvento += AlEvento;
            foreach (var tr in esc.Tambaleables) rotBase[tr] = tr.localRotation;
            urnaPadre = esc.Urna.transform.parent;
            urnaPos = esc.Urna.transform.localPosition;
            urnaRot = esc.Urna.transform.localRotation;
            CrearPolvo();
            Reiniciar();
        }

        void OnDestroy() { if (sim != null) sim.AlOcurrirEvento -= AlEvento; }

        public void Reiniciar()
        {
            StopAllCoroutines();
            if (extras != null) Destroy(extras.gameObject);
            extras = Formas.Vacio("Extras", transform);
            ambulancias.Clear();
            oficialEnRuta = null;
            ReponerUrna();
            mamparaCaida = false;
            foreach (var kv in rotBase) if (kv.Key != null) kv.Key.localRotation = kv.Value;
            PuestoDeTamales();
        }

        // ------------------------------------------------------------------ eventos
        void AlEvento(EventoDTO ev)
        {
            switch (ev.tipo)
            {
                case "SISMO":
                    float amp = ev.intensidad == "fuerte" ? 0.55f : ev.intensidad == "moderado" ? 0.28f : 0.12f;
                    float seg = ev.intensidad == "fuerte" ? 7f : ev.intensidad == "moderado" ? 5f : 3.5f;
                    camara.Sacudir(amp, seg);
                    temblor = amp;
                    temblorHasta = Time.time + seg;
                    polvo.transform.position = esc.CentroSalon + Vector3.up * 2.5f;
                    polvo.Emit(ev.intensidad == "fuerte" ? 500 : ev.intensidad == "moderado" ? 220 : 80);
                    break;
                case "DANO_MATERIALES":
                    StartCoroutine(TirarMampara());
                    break;
                case "PRESIDENTE_REANUDA":
                    ReponerUrna();
                    LevantarMampara();
                    break;
                case "ROBO_URNAS":
                    if (ev.momento == "traslado") StartCoroutine(RoboTraslado());
                    else StartCoroutine(RoboVotacion());
                    break;
                case "DESMAYO":
                    LlamarAmbulancia(ev.elector);
                    break;
                case "PROPAGANDA_ILEGAL":
                    StartCoroutine(Perifoneo(ev.t, ev.atencion_min * 60));
                    break;
                case "LLEGA_GRUPO":
                    vista.EsperarGrupo(ev.n);
                    break;
            }
        }

        void Update()
        {
            // temblor: todo lo "tambaleable" vibra alrededor de su rotación original
            bool tiembla = Time.time < temblorHasta;
            float a = tiembla ? temblor * Mathf.Clamp01((temblorHasta - Time.time) / 2f) * 9f : 0;
            float t = Time.time * 18;
            float viento = Clima() * 3f;
            foreach (var kv in rotBase)
            {
                var tr = kv.Key;
                if (tr == null || (mamparaCaida && tr == esc.Mamparas[1]) || (tr == esc.Urna.transform && tr.parent != urnaPadre)) continue;
                int h = tr.GetInstanceID();
                float ex = Mathf.Sin(t + h) * a + Mathf.Sin(Time.time * 1.3f + h) * viento;
                float ez = Mathf.Cos(t * 1.1f + h * 0.7f) * a;
                tr.localRotation = kv.Value * Quaternion.Euler(ex, 0, ez);
            }
            foreach (var amb in ambulancias) if (amb.v != null) amb.v.Torreta = !amb.yendose || amb.v.Avanzando;
        }

        float Clima() => sim?.Estado?.clima != null && sim.Estado.clima.lluvia == "fuerte" ? 1f : sim?.Estado?.clima != null && sim.Estado.clima.lluvia == "ligera" ? 0.4f : 0.1f;

        void CrearPolvo()
        {
            var go = new GameObject("Polvo");
            go.transform.SetParent(transform, false);
            polvo = go.AddComponent<ParticleSystem>();
            polvo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = polvo.main;
            m.loop = false;
            m.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            m.gravityModifier = 0.02f;
            m.maxParticles = 1500;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new Color(0.75f, 0.7f, 0.62f, 0.35f);
            var sh = polvo.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(22, 2, 11);
            var em = polvo.emission;
            em.rateOverTime = 0;
            var col = polvo.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) });
            col.color = g;
            go.GetComponent<ParticleSystemRenderer>().material = Formas.MatParticula(new Color(0.8f, 0.75f, 0.66f, 0.4f));
            polvo.Play();
        }

        // ------------------------------------------------------------------ sismo: mampara caída
        IEnumerator TirarMampara()
        {
            mamparaCaida = true;
            var m = esc.Mamparas[1];
            var inicio = rotBase[m];
            var fin = inicio * Quaternion.Euler(80, 0, 0);
            for (float k = 0; k < 1; k += Time.deltaTime * 2.5f)
            {
                m.localRotation = Quaternion.Slerp(inicio, fin, k * k);
                yield return null;
            }
            m.localRotation = fin;
        }

        void LevantarMampara()
        {
            if (!mamparaCaida) return;
            mamparaCaida = false;
            esc.Mamparas[1].localRotation = rotBase[esc.Mamparas[1]];
        }

        void ReponerUrna()
        {
            var u = esc.Urna.transform;
            u.SetParent(urnaPadre, false);
            u.localPosition = urnaPos;
            u.localRotation = urnaRot;
            esc.Urna.SetActive(true);
        }

        // ------------------------------------------------------------------ robo de urnas
        IEnumerator RoboVotacion()
        {
            bool llego = false;
            var parada = new Vector3(-1.5f, 0, -17.1f);
            var van = trafico.Especial(TipoVehiculo.Camioneta, Formas.Hex("#16181C"), true,
                new List<Vector3> { new(-12, 0, Plano.CarrilEste), parada }, 16f, () => llego = true);
            while (!llego && van != null) yield return null;
            if (van == null) yield break;

            var ladrones = new List<Persona>();
            for (int i = 0; i < 2; i++)
            {
                var p = Persona.Crear(extras, new PerfilPersona { tipo = "Encapuchado", semilla = 900 + i, edad = 30 }, parada + new Vector3(i * 0.8f, 0, 1.4f), -1);
                p.Corriendo = true;
                p.Factor = Factor;
                p.IrA(Plano.UrnaElector + new Vector3(i * 0.7f, 0, -0.2f), Vector3.forward);
                ladrones.Add(p);
            }
            while (ladrones[0] != null && !ladrones[0].Llego) { ladrones[0].Factor = Factor; ladrones[1].Factor = Factor; yield return null; }
            if (ladrones[0] == null) yield break;
            yield return new WaitForSeconds(0.6f);

            // se llevan la urna: la carga el primero
            var u = esc.Urna.transform;
            u.SetParent(ladrones[0].Torso, false);
            u.localPosition = new Vector3(0, 0.05f, 0.35f);
            u.localRotation = Quaternion.identity;
            ladrones[0].PonerEstado("CARGANDO");
            int regresaron = 0;
            foreach (var l in ladrones) l.IrA(parada + new Vector3(0, 0, 1.2f), null, () => regresaron++);
            while (regresaron < 2 && ladrones[0] != null) yield return null;
            if (ladrones[0] == null) yield break;
            u.SetParent(urnaPadre, false);
            esc.Urna.SetActive(false);   // se fue con la camioneta; regresa una de reemplazo si el presidente reanuda
            foreach (var l in ladrones) Destroy(l.gameObject);
            if (van != null)
                van.Conducir(new List<Vector3> { new(Plano.LimiteX, 0, Plano.CarrilEste) }, 20f, () => Destroy(van.gameObject));
        }

        IEnumerator RoboTraslado()
        {
            var objetivo = oficialEnRuta;
            bool desdeOeste = objetivo == null || objetivo.transform.position.x > 0;
            var destino = objetivo != null ? objetivo.transform.position : new Vector3(30, 0, Plano.CarrilEste);
            bool llego = false;
            var van = trafico.Especial(TipoVehiculo.Camioneta, Formas.Hex("#16181C"), desdeOeste,
                new List<Vector3> { new(destino.x + (desdeOeste ? -6 : 6), 0, Plano.CarrilEste) }, 22f, () => llego = true);
            if (objetivo != null) objetivo.Conducir(new List<Vector3> { objetivo.transform.position }, 1);  // lo cierran: se detiene
            float limite = Time.time + 12;
            while (!llego && van != null && Time.time < limite) yield return null;
            if (van == null) yield break;
            var p = Persona.Crear(extras, new PerfilPersona { tipo = "Encapuchado", semilla = 950, edad = 30 }, van.transform.position + new Vector3(0, 0, 1.5f), -1);
            p.PonerEstado("CARGANDO");
            yield return new WaitForSeconds(1.5f);
            Destroy(p.gameObject);
            van.Conducir(new List<Vector3> { new(desdeOeste ? -Plano.LimiteX : Plano.LimiteX, 0, Plano.CarrilEste) }, 22f, () => Destroy(van.gameObject));
            if (objetivo != null)
                objetivo.Conducir(new List<Vector3> { new(Plano.LimiteX, 0, Plano.CarrilEste) }, 9f, () => Destroy(objetivo.gameObject));
        }

        public void TrasladoEnCurso(Vehiculo v) => oficialEnRuta = v;

        // ------------------------------------------------------------------ ambulancia
        void LlamarAmbulancia(int electorId)
        {
            var amb = new Ambulancia { paciente = vista.Buscar(electorId) };
            ambulancias.Add(amb);
            bool desdeOeste = electorId % 2 == 0;
            var parada = new Vector3(17f + ambulancias.Count % 2 * 2.5f, 0, 3.6f);
            amb.puerta = parada + new Vector3(-1.5f, 0, 0);
            amb.v = trafico.Especial(TipoVehiculo.Ambulancia, Color.white, desdeOeste, Trafico.RutaEntrada(desdeOeste, parada, false), 15f, () =>
            {
                amb.llego = true;
                for (int i = 0; i < 2; i++)
                {
                    var p = Persona.Crear(extras, new PerfilPersona { tipo = "Paramedico", semilla = 700 + electorId * 3 + i, edad = 30 }, amb.puerta + new Vector3(0, 0, i), -1);
                    p.Factor = Factor;
                    p.Urgente = true;
                    amb.paramedicos.Add(p);
                    var junto = amb.paciente != null ? amb.paciente.transform.position + new Vector3(i == 0 ? 0.7f : -0.7f, 0, -0.6f) : Plano.Mampara1 + new Vector3(0, 0, -1);
                    var pac = amb.paciente;
                    p.IrA(junto, pac != null ? pac.transform.position - junto : Vector3.forward, () => { if (!amb.yendose) p.PonerEstado("ATENDIENDO"); });
                }
                if (amb.yendose) Subir(amb);
            });
            amb.v.Torreta = true;
        }

        /// <summary>El elector desmayado se va en la ambulancia (si hay una para él). Devuelve false si no hay.</summary>
        public bool LlevarAmbulancia(Persona p)
        {
            var amb = ambulancias.Find(a => a.paciente == p && !a.yendose);
            if (amb == null || amb.v == null) return false;
            amb.yendose = true;
            p.Urgente = false;
            p.IrA(amb.puerta, null, () => { if (p != null) p.gameObject.SetActive(false); });
            if (amb.llego) Subir(amb);
            return true;
        }

        void Subir(Ambulancia amb)
        {
            int listos = 0;
            int total = amb.paramedicos.Count;
            foreach (var pm in amb.paramedicos)
            {
                pm.PonerEstado("");
                pm.Urgente = false;
                var pmLocal = pm;
                pm.IrA(amb.puerta, null, () => { listos++; if (pmLocal != null) Destroy(pmLocal.gameObject); });
            }
            StartCoroutine(Partir(amb, () => listos >= total));
        }

        IEnumerator Partir(Ambulancia amb, Func<bool> listos)
        {
            float limite = Time.time + 20;
            while (!listos() && Time.time < limite) yield return null;
            while (amb.paciente != null && amb.paciente.gameObject.activeSelf && Time.time < limite) yield return null;
            if (amb.paciente != null) Destroy(amb.paciente.gameObject);
            if (amb.v != null) trafico.Retirar(amb.v);
            ambulancias.Remove(amb);
        }

        // ------------------------------------------------------------------ perifoneo
        IEnumerator Perifoneo(int t0, float duracionSim)
        {
            bool llego = false;
            var parada = new Vector3(5f, 0, -17.1f);
            var auto = trafico.Especial(TipoVehiculo.Perifoneo, Formas.Hex("#F2F2F2"), false,
                new List<Vector3> { new(Plano.LimiteX - 10, 0, Plano.CarrilOeste), new(14, 0, Plano.CarrilOeste), new(10, 0, Plano.CarrilEste), parada }, 7f, () => llego = true);
            auto.Rebote = 1;
            while (!llego && auto != null) yield return null;
            // se queda hasta que el presidente lo atiende (tiempo simulado)
            while (auto != null && sim.Estado != null && sim.Estado.t < t0 + duracionSim) yield return null;
            if (auto == null) yield break;
            auto.Rebote = 0;
            auto.Conducir(new List<Vector3> { new(-Plano.LimiteX, 0, Plano.CarrilEste) }, 9f, () => Destroy(auto.gameObject));
        }

        // ------------------------------------------------------------------ combi del grupo
        public void CombiGrupo(Action<Vector3> alBajar)
        {
            bool desdeOeste = UnityEngine.Random.value < 0.5f;
            var parada = new Vector3(37f, 0, -2.5f);
            Vehiculo combi = null;
            combi = trafico.Especial(TipoVehiculo.Combi, Formas.Hex("#E9E2CF"), desdeOeste, Trafico.RutaEntrada(desdeOeste, parada, false), 10f, () =>
            {
                alBajar?.Invoke(parada + new Vector3(-1.6f, 0, 0.4f));
                StartCoroutine(Esperar(3f, () => trafico.Retirar(combi)));
            });
        }

        IEnumerator Esperar(float s, Action a)
        {
            yield return new WaitForSeconds(s);
            a();
        }

        // ------------------------------------------------------------------ ambientación
        void PuestoDeTamales()
        {
            var t = Formas.Vacio("Tamales", extras, new Vector3(-4.5f, 0.14f, -14.62f));
            Formas.Caja(t, new Vector3(0, 0.55f, 0), new Vector3(1.4f, 0.7f, 0.8f), Formas.Mat(Formas.Hex("#9FB7C9"), 0.5f, 0.6f));
            Formas.Cilindro(t, new Vector3(-0.3f, 1.15f, 0), new Vector3(0.5f, 0.25f, 0.5f), Formas.Mat(Formas.Hex("#B0B0B0"), 0.7f, 0.9f));
            Formas.Cilindro(t, new Vector3(0.6f, 1.6f, 0), new Vector3(0.04f, 0.9f, 0.04f), Formas.Mat(Formas.Hex("#555555")));
            var colores = new[] { "#E63946", "#F1FAEE", "#2A9D8F", "#E9C46A" };
            for (int i = 0; i < 4; i++)
                Formas.Caja(t, new Vector3(0.6f, 2.45f, 0), new Vector3(2.2f, 0.04f, 0.5f), Formas.Mat(Formas.Hex(colores[i])), Quaternion.Euler(0, i * 45, 0));
            foreach (float x in new[] { -0.5f, 0.5f })
                Formas.Cilindro(t, new Vector3(x, 0.15f, 0.42f), new Vector3(0.3f, 0.04f, 0.3f), Formas.Mat(Formas.Hex("#222222")), Quaternion.Euler(90, 0, 0));
            Formas.Letrero(t, "TAMALES\ny ATOLE", new Vector3(0, 0.6f, -0.42f), Quaternion.identity, 1.4f, Formas.Hex("#7A1F1F"), 1.3f);
            var vendedor = Persona.Crear(extras, new PerfilPersona { tipo = "Vendedor", semilla = 4242, edad = 52, mujer = true }, new Vector3(-3.3f, 0.14f, -14.5f), -1);
            vendedor.transform.rotation = Quaternion.LookRotation(Vector3.back);
            vendedor.PonerEstado("ESPERANDO_VENTA");
            StartCoroutine(VendedorClima(vendedor));
        }

        IEnumerator VendedorClima(Persona v)
        {
            while (v != null)
            {
                v.Lloviendo = sim?.Estado?.clima != null && !string.IsNullOrEmpty(sim.Estado.clima.lluvia);
                yield return new WaitForSeconds(0.5f);
            }
        }
    }
}
