// Un personaje por cada agente que manda el cerebro. Unity solo dibuja: el lugar y el estado vienen
// del JSON; aquí se decide únicamente CÓMO se ve (de dónde llega caminando, por dónde entra, cómo se va).
using System.Collections.Generic;
using Casilla.Sim;
using UnityEngine;

namespace Casilla.Sim3D
{
    public class AgentesVista : MonoBehaviour
    {
        public SimClient sim;
        public Trafico trafico;
        public Efectos efectos;

        enum Origen { Puesto, Oeste, Este, Casa, Auto, Grupo }

        class Ficha
        {
            public Persona p;
            public AgenteDTO dato;
            public int tLlegada;
            public Origen origen;
            public int casa;
            public int cajon = -1;
            public bool visible = true;
            public bool saliendo;
            public bool enTraslado;
            public bool fueDesmayado;
            public Vector3 bajada;  // dónde aparece al bajar del coche o la combi
        }

        readonly Dictionary<int, Ficha> vivos = new();
        readonly HashSet<int> vistos = new();
        readonly List<int> repsOrden = new();
        int grupoPendiente;
        Vector3? grupoBajada;
        readonly List<Ficha> grupoEsperando = new();
        EstadoSim ultimo;

        public EstadoSim Ultimo => ultimo;
        public IEnumerable<Persona> Personas { get { foreach (var f in vivos.Values) if (f.p != null) yield return f.p; } }

        public void Iniciar(SimClient s, Trafico t, Efectos ef)
        {
            sim = s;
            trafico = t;
            efectos = ef;
            sim.AlRecibirEstado += Aplicar;
            sim.AlReiniciar += Limpiar;
        }

        void OnDestroy()
        {
            if (sim == null) return;
            sim.AlRecibirEstado -= Aplicar;
            sim.AlReiniciar -= Limpiar;
        }

        public void Limpiar()
        {
            foreach (Transform h in transform) Destroy(h.gameObject);
            vivos.Clear();
            grupoPendiente = 0;
            grupoBajada = null;
            grupoEsperando.Clear();
        }

        public Persona Buscar(int id) => vivos.TryGetValue(id, out var f) && f.visible ? f.p : null;
        public AgenteDTO Datos(int id) => vivos.TryGetValue(id, out var f) ? f.dato : null;
        public int Llegada(int id) => vivos.TryGetValue(id, out var f) ? f.tLlegada : 0;

        // ------------------------------------------------------------------ grupo en combi
        /// <summary>Los próximos n electores nuevos bajan de una combi (evento LLEGA_GRUPO).</summary>
        public void EsperarGrupo(int n)
        {
            grupoPendiente = n;
            grupoBajada = null;
            efectos.CombiGrupo(bajada =>
            {
                grupoBajada = bajada;
                int i = 0;
                foreach (var f in grupoEsperando) Mostrar(f, bajada + new Vector3((i++ % 3) * 0.7f - 0.7f, 0, -(i / 3) * 0.7f));
                grupoEsperando.Clear();
            });
        }

        // ------------------------------------------------------------------ estado
        void Aplicar(EstadoSim e)
        {
            ultimo = e;
            vistos.Clear();
            float factor = Mathf.Clamp(sim.velocidad / 4f, 1f, 14f);
            int interior = e.fila_interior > 0 ? e.fila_interior : 2;
            bool lluvia = e.clima != null && !string.IsNullOrEmpty(e.clima.lluvia);
            bool calor = e.clima != null && e.clima.calor;
            bool apagon = e.clima != null && e.clima.apagon;

            repsOrden.Clear();
            foreach (var a in e.agentes) if (a.tipo == "Representante") repsOrden.Add(a.id);
            repsOrden.Sort();

            foreach (var a in e.agentes)
            {
                vistos.Add(a.id);
                if (!vivos.TryGetValue(a.id, out var f))
                {
                    f = Crear(a, e);
                    vivos[a.id] = f;
                }
                string previo = f.dato?.estado;
                f.dato = a;
                var p = f.p;
                p.Factor = factor;
                p.Lloviendo = lluvia;
                p.Calor = calor;
                if (a.estado == "DESMAYADO") f.fueDesmayado = true;
                if (previo == "DEPOSITANDO" && a.estado == "SALIENDO") p.ConTinta();
                bool funcionario = a.tipo is "Presidente" or "Secretario" or "Escrutador";
                p.Linterna(apagon && funcionario && f.visible && Plano.ZonaDe(p.transform.position) == Zona.Salon);
                if (f.saliendo || !f.visible) { p.PonerEstado(a.estado); continue; }

                if (a.lugar == "salida") { Salir(f); continue; }
                if (a.tipo == "Presidente" && (a.estado == "TRASLADANDO" || f.enTraslado)) { Traslado(f, a); continue; }

                var destino = Destino(a, e, interior, out var mirar);
                p.Urgente = a.tipo != "Elector" || a.estado is "IDENTIFICANDOSE" or "VOTANDO" or "DEPOSITANDO" or "DESMAYADO";
                p.Corriendo = a.estado is "EVACUANDO" or "RESGUARDADO";
                p.PonerEstado(a.estado);
                p.IrA(destino, mirar);
            }

            // los que ya no vienen en el JSON se fueron de la casilla
            var ids = new List<int>(vivos.Keys);
            foreach (var id in ids)
            {
                if (vistos.Contains(id)) continue;
                var f = vivos[id];
                vivos.Remove(id);
                if (f.p == null) continue;
                if (f.dato != null && f.dato.tipo == "Presidente" && f.enTraslado) { Destroy(f.p.gameObject); continue; }
                Salir(f);
            }
        }

        Ficha Crear(AgenteDTO a, EstadoSim e)
        {
            var r = new System.Random(a.id * 7919 + 13);
            var perfil = new PerfilPersona { tipo = a.tipo, mujer = a.sexo == "M" || (a.tipo != "Elector" && r.NextDouble() < 0.5), edad = a.edad > 0 ? a.edad : 30 + r.Next(30), partido = a.partido, semilla = a.id * 31 + 7 };
            var f = new Ficha { dato = a, tLlegada = e.t };
            Vector3 inicio;
            if (a.tipo != "Elector")
            {
                f.origen = Origen.Puesto;
                inicio = Destino(a, e, e.fila_interior > 0 ? e.fila_interior : 2, out _);
            }
            else
            {
                double d = r.NextDouble();
                if (grupoPendiente > 0) { f.origen = Origen.Grupo; grupoPendiente--; }
                else if (d < 0.3 && trafico.HayCajon()) f.origen = Origen.Auto;
                else if (d < 0.55) f.origen = Origen.Oeste;
                else if (d < 0.8) f.origen = Origen.Este;
                else { f.origen = Origen.Casa; f.casa = 2 + r.Next(4); }   // las casas frente a la escuela
                inicio = f.origen switch
                {
                    Origen.Oeste => new Vector3(-12 - (float)r.NextDouble() * 25, 0, Plano.BanquetaNorteZ + (float)(r.NextDouble() - 0.5) * 0.6f),
                    Origen.Este => new Vector3(14 + (float)r.NextDouble() * 22, 0, Plano.BanquetaNorteZ + (float)(r.NextDouble() - 0.5) * 0.6f),
                    Origen.Casa => Plano.PuertaCasa(f.casa),
                    _ => Plano.PortonDentro,
                };
            }
            f.p = Persona.Crear(transform, perfil, inicio, a.id);
            f.p.transform.rotation = Quaternion.LookRotation(Vector3.forward);

            if (f.origen == Origen.Auto)
            {
                Ocultar(f);
                f.cajon = trafico.LlegadaAuto(a.id, puerta => { if (f.p != null && !f.saliendo) Mostrar(f, puerta); else if (f.saliendo) trafico.SalirCajon(f.cajon); });
                if (f.cajon < 0) { f.origen = Origen.Oeste; Mostrar(f, new Vector3(-Plano.LimiteX, 0, Plano.BanquetaNorteZ)); }
            }
            else if (f.origen == Origen.Grupo)
            {
                if (grupoBajada.HasValue) f.p.Teletransportar(grupoBajada.Value);
                else { Ocultar(f); grupoEsperando.Add(f); }
            }
            return f;
        }

        void Ocultar(Ficha f)
        {
            f.visible = false;
            f.p.gameObject.SetActive(false);
        }

        void Mostrar(Ficha f, Vector3 pos)
        {
            if (f.p == null) return;
            f.bajada = pos;
            f.visible = true;
            f.p.gameObject.SetActive(true);
            f.p.Teletransportar(pos);
            if (f.saliendo) { f.saliendo = false; Salir(f); }
        }

        // ------------------------------------------------------------------ lugares
        Vector3 Destino(AgenteDTO a, EstadoSim e, int interior, out Vector3 mirar)
        {
            mirar = Vector3.forward;
            switch (a.lugar)
            {
                case "fila":
                    return Plano.PosicionFila(Mathf.Max(a.idx, 0), interior, out mirar);
                case "mesa":
                    if (a.tipo == "Elector") return Plano.MesaElector;
                    mirar = Vector3.back;
                    return Plano.ApoyoMesa;
                case var l when l != null && l.StartsWith("mampara_"):
                    int.TryParse(l.Substring(8), out int num);
                    var m = Plano.Mampara(num);
                    return a.estado == "DESMAYADO" ? m + new Vector3(0, 0, -0.1f) : m;
                case "urna":
                    return Plano.UrnaElector;
                case "punto_reunion":
                    return Reunion(a.id, e.motivo_suspension, out mirar);
                case "puesto_presidente": mirar = Vector3.back; return Plano.PuestoPresidente;
                case "puesto_secretario": mirar = Vector3.back; return Plano.PuestoSecretario;
                case "puesto_escrutador_1": mirar = Vector3.right; return Plano.Escrutador1;
                case "puesto_escrutador_2": mirar = Vector3.right; return Plano.Escrutador2;
                case "puesto_representantes":
                    mirar = Vector3.left;
                    return Plano.Representantes + new Vector3(0, 0, 1.2f * Mathf.Max(repsOrden.IndexOf(a.id), 0));
                case "entrada":
                    return Plano.PortonDentro;
                default:
                    return Plano.PortonDentro;
            }
        }

        static Vector3 Reunion(int id, string motivo, out Vector3 mirar)
        {
            Vector3 c; float radio;
            switch (motivo)
            {
                case "ROBO": c = Plano.ReunionRobo; radio = 1.7f; break;
                case "INUNDACION": c = Plano.ReunionInundacion; radio = 1.5f; break;
                default: c = Plano.ReunionSismo; radio = 5.5f; break;
            }
            // reparto en espiral (ángulo áureo) para que no se encimen
            float u = Mathf.Repeat(id * 0.6180339f, 1f);
            float ang = id * 2.39996f;
            var pos = c + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * radio * Mathf.Sqrt(u);
            mirar = (motivo == "ROBO" || motivo == "INUNDACION") ? (c - pos).normalized : Vector3.forward;
            if (mirar.sqrMagnitude < 0.01f) mirar = Vector3.forward;
            return pos;
        }

        // ------------------------------------------------------------------ salida
        void Salir(Ficha f)
        {
            if (f.saliendo || f.p == null) return;
            f.saliendo = true;
            var p = f.p;
            p.Urgente = false;
            p.Corriendo = false;
            p.PonerEstado("SALIENDO");
            if (!f.visible)
            {
                // ni siquiera alcanzó a bajarse del coche: el coche se va
                if (f.origen == Origen.Auto && f.cajon >= 0) trafico.SalirCajon(f.cajon);
                grupoEsperando.Remove(f);
                Destroy(p.gameObject);
                return;
            }
            if (f.fueDesmayado && efectos.LlevarAmbulancia(p)) return;

            Vector3 meta = f.origen switch
            {
                Origen.Auto when f.cajon >= 0 => trafico.PuertaCajon(f.cajon),
                Origen.Este => new Vector3(Plano.LimiteX + 3, 0, Plano.BanquetaNorteZ),
                Origen.Casa => Plano.PuertaCasa(f.casa),
                Origen.Puesto => new Vector3(Plano.LimiteX + 3, 0, Plano.BanquetaNorteZ),
                _ => new Vector3(-Plano.LimiteX - 3, 0, Plano.BanquetaNorteZ),
            };
            int cajon = f.origen == Origen.Auto ? f.cajon : -1;
            p.IrA(meta, null, () =>
            {
                if (cajon >= 0) trafico.SalirCajon(cajon);
                if (p != null) Destroy(p.gameObject);
            });
        }

        // ------------------------------------------------------------------ traslado del paquete
        void Traslado(Ficha f, AgenteDTO a)
        {
            var p = f.p;
            p.PonerEstado("TRASLADANDO");
            if (f.enTraslado) return;
            if (trafico.Oficial == null) { p.IrA(Plano.PortonFuera); return; }
            f.enTraslado = true;
            p.Urgente = false;
            p.IrA(Trafico.PuertaDe(Plano.Cajon(Trafico.CajonOficial)), null, () =>
            {
                Ocultar(f);
                efectos.TrasladoEnCurso(trafico.Oficial);
                trafico.ArrancarOficial();
            });
        }
    }
}
