// Personaje de figuras simples: piernas y brazos articulados (cadera/rodilla, hombro/codo), torso,
// cabeza con pelo y ojos. Se anima por código: caminar, correr, sentarse, agacharse, desmayarse y un
// gesto por estado del contrato (escribir, entregar credencial, contar boletas, tomar foto...).
// La ropa y el físico salen de una semilla, así que la misma persona siempre se ve igual.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casilla.Sim3D
{
    public enum Postura { Parado, Sentado, Agachado, Acostado }
    public enum Gesto { Ninguno, Telefono, Credencial, Escribir, Depositar, Abanicar, Contar, Revisar, Acomodar, Alarma, Foto, Cargar, Papel, ManosCabeza, Entintar, Paraguas }

    public class PerfilPersona
    {
        public string tipo = "Elector";  // Elector, Presidente, Secretario, Escrutador, Representante, Encapuchado, Paramedico, Vendedor
        public bool mujer;
        public int edad = 35;
        public string partido = "";
        public int semilla;
    }

    public class Persona : MonoBehaviour
    {
        // --- datos
        public int Id;
        public PerfilPersona Perfil;
        public string Estado = "";
        public float Factor = 1;          // multiplicador de velocidad según la velocidad de la simulación
        public bool Urgente;              // el cerebro ya lo necesita en otro lugar: apura el paso
        public bool Corriendo;
        public bool Lloviendo, Calor;     // los pone AgentesVista según el clima
        public Postura PosturaFija = Postura.Parado;
        public Gesto GestoFijo = Gesto.Ninguno;
        public bool Moviendose { get; private set; }
        public Vector3 Destino { get; private set; }
        public float Escala { get; private set; } = 1;

        // --- articulaciones
        Transform cuerpo, cadera, torso, cabeza, hombroI, hombroD, codoI, codoD, piernaI, piernaD, rodillaI, rodillaD;
        GameObject telefono, credencial, papel, carga, paraguas, tinta, baston;
        Light linterna;

        // --- movimiento
        List<Vector3> ruta;
        int idxRuta;
        Vector3? mirarFinal;
        Action alLlegar;
        float fase, velActual, tiempo;
        Pose actual, objetivo;

        struct Pose
        {
            public float torso, cabeza, hIx, hIz, cI, hDx, hDz, cD, pI, rI, pD, rD, bajar, acostado;
        }

        // ================================================================== construcción
        static readonly string[] Pieles = { "#8D5A3B", "#A86F4C", "#C68A63", "#D9A27C", "#E8BC98", "#6E4630", "#B97A56" };
        static readonly string[] Pelos = { "#1E1A17", "#2B201A", "#3B2A20", "#5A3E2B", "#1E1A17", "#7A3B2E" };
        static readonly string[] Camisas = { "#E63946", "#F1FAEE", "#A8DADC", "#457B9D", "#1D3557", "#F4A261", "#2A9D8F", "#E9C46A",
                                             "#8E44AD", "#FFFFFF", "#3A3A3A", "#C0392B", "#27AE60", "#F39C12", "#D35400", "#5DADE2" };
        static readonly string[] Pantalones = { "#3B5B8C", "#2B2B2B", "#B59F7A", "#6D6D6D", "#2F4A6D", "#4E342E" };
        static readonly string[] Paraguas = { "#1D3557", "#E63946", "#2A9D8F", "#222222", "#F4A261", "#8E44AD" };

        public static Color ColorPartido(string partido) => partido switch
        {
            "SHEINBAUM" => Formas.Hex("#9D2449"),
            "GALVEZ" => Formas.Hex("#1F5AA6"),
            "MAYNEZ" => Formas.Hex("#F58025"),
            _ => Formas.Hex("#777777"),
        };

        public static Persona Crear(Transform padre, PerfilPersona perfil, Vector3 pos, int id = 0)
        {
            var go = new GameObject($"{perfil.tipo}_{id}");
            go.transform.SetParent(padre, false);
            pos.y = Plano.AlturaPiso(pos);
            go.transform.position = pos;
            var p = go.AddComponent<Persona>();
            p.Id = id;
            p.Perfil = perfil;
            p.Destino = pos;
            p.Construir();
            var col = go.AddComponent<CapsuleCollider>();  // para poder seleccionarla con el mouse
            col.center = new Vector3(0, 0.9f, 0);
            col.height = 1.8f;
            col.radius = 0.3f;
            return p;
        }

        void Construir()
        {
            var r = new System.Random(Perfil.semilla);
            string t = Perfil.tipo;
            bool mayor = Perfil.edad >= 65;
            float s = Escala = (Perfil.mujer ? 0.93f : 1.0f) * (0.93f + (float)r.NextDouble() * 0.12f) * (mayor ? 0.97f : 1f);
            if (t == "Elector" && Perfil.edad < 22) s = Escala *= 0.98f;

            Color piel = Formas.Hex(Pieles[r.Next(Pieles.Length)]);
            Color pelo = mayor ? Formas.Hex(r.NextDouble() < 0.7 ? "#BDB8B0" : "#8C8780") : Formas.Hex(Pelos[r.Next(Pelos.Length)]);
            Color camisa = Formas.Hex(Camisas[r.Next(Camisas.Length)]);
            Color pantalon = Formas.Hex(Pantalones[r.Next(Pantalones.Length)]);
            Color zapato = Formas.Hex(r.NextDouble() < 0.5 ? "#222222" : "#5C4033");
            Color? chaleco = null;
            bool capucha = false;
            if (t is "Presidente" or "Secretario" or "Escrutador") { chaleco = Formas.Hex("#D6006E"); }
            if (t == "Representante") chaleco = ColorPartido(Perfil.partido);
            if (t == "Encapuchado") { camisa = Formas.Hex("#1B1B1F"); pantalon = Formas.Hex("#23232A"); capucha = true; }
            if (t == "Paramedico") { camisa = Color.white; pantalon = Formas.Hex("#1D2A44"); chaleco = Formas.Hex("#E53935"); }
            if (t == "Vendedor") { camisa = Formas.Hex("#F5F5F5"); pantalon = Formas.Hex("#3B5B8C"); }

            var mPiel = Formas.Mat(piel, 0.3f);
            var mCamisa = Formas.Mat(camisa, 0.2f);
            var mPantalon = Formas.Mat(pantalon, 0.15f);
            var mZapato = Formas.Mat(zapato, 0.4f);
            var mPelo = Formas.Mat(pelo, 0.35f);
            bool mangaCorta = r.NextDouble() < 0.5 && t == "Elector";
            bool falda = Perfil.mujer && t == "Elector" && r.NextDouble() < 0.35;

            cuerpo = Formas.Vacio("Cuerpo", transform);
            cadera = Formas.Vacio("Cadera", cuerpo, new Vector3(0, 0.95f * s, 0));
            Formas.Caja(cadera, new Vector3(0, -0.02f * s, 0), new Vector3(0.34f, 0.16f, 0.22f) * s, mPantalon);
            if (falda)
                Formas.Cilindro(cadera, new Vector3(0, -0.2f * s, 0), new Vector3(0.42f, 0.2f, 0.32f) * s, mPantalon);

            Pierna(out piernaI, out rodillaI, -0.1f * s, s, mPantalon, mZapato, falda ? mPiel : mPantalon);
            Pierna(out piernaD, out rodillaD, 0.1f * s, s, mPantalon, mZapato, falda ? mPiel : mPantalon);

            torso = Formas.Vacio("Torso", cadera, new Vector3(0, 0.02f * s, 0));
            Formas.Capsula(torso, new Vector3(0, 0.31f * s, 0), new Vector3(0.38f, 0.3f, 0.24f) * s, mCamisa);
            if (chaleco.HasValue)
            {
                var mCh = Formas.Mat(chaleco.Value, 0.25f);
                Formas.Caja(torso, new Vector3(0, 0.33f * s, 0), new Vector3(0.41f, 0.4f, 0.27f) * s, mCh);
                if (t is "Presidente" or "Secretario" or "Escrutador")  // gafete
                    Formas.Caja(torso, new Vector3(0.09f * s, 0.42f * s, 0.14f * s), new Vector3(0.08f, 0.1f, 0.01f) * s, Formas.Mat(Color.white));
            }
            Formas.Cilindro(torso, new Vector3(0, 0.6f * s, 0), new Vector3(0.1f, 0.05f, 0.1f) * s, mPiel);

            cabeza = Formas.Vacio("Cabeza", torso, new Vector3(0, 0.64f * s, 0));
            Formas.Esfera(cabeza, new Vector3(0, 0.12f * s, 0), Vector3.one * 0.23f * s, capucha ? Formas.Mat(Formas.Hex("#5A4636")) : mPiel);
            if (capucha)
            {
                var negro = Formas.Mat(Formas.Hex("#141418"), 0.2f);
                Formas.Esfera(cabeza, new Vector3(0, 0.13f * s, -0.015f * s), new Vector3(0.27f, 0.28f, 0.27f) * s, negro);
                Formas.Caja(cabeza, new Vector3(0, 0.14f * s, 0.115f * s), new Vector3(0.12f, 0.035f, 0.02f) * s, Formas.Mat(Formas.Hex("#3A2E25")));
            }
            else
            {
                // pelo: casquete y, si es largo, una caída por detrás
                Formas.Esfera(cabeza, new Vector3(0, 0.155f * s, -0.012f * s), new Vector3(0.245f, 0.2f, 0.25f) * s, mPelo);
                bool largo = Perfil.mujer && r.NextDouble() < 0.8;
                if (largo) Formas.Caja(cabeza, new Vector3(0, 0.03f * s, -0.085f * s), new Vector3(0.21f, 0.28f, 0.07f) * s, mPelo);
                var ojos = Formas.Mat(Formas.Hex("#1A1410"), 0.6f);
                Formas.Esfera(cabeza, new Vector3(-0.045f * s, 0.13f * s, 0.105f * s), Vector3.one * 0.028f * s, ojos, sombras: false);
                Formas.Esfera(cabeza, new Vector3(0.045f * s, 0.13f * s, 0.105f * s), Vector3.one * 0.028f * s, ojos, sombras: false);
                if (mayor && r.NextDouble() < 0.6)  // lentes
                    Formas.Caja(cabeza, new Vector3(0, 0.13f * s, 0.118f * s), new Vector3(0.16f, 0.035f, 0.01f) * s, Formas.Mat(Formas.Hex("#333333"), 0.7f), sombras: false);
                if (!Perfil.mujer && t == "Elector" && r.NextDouble() < 0.25)  // gorra
                {
                    var g = Formas.Mat(Formas.Hex(Camisas[r.Next(Camisas.Length)]), 0.2f);
                    Formas.Esfera(cabeza, new Vector3(0, 0.18f * s, 0), new Vector3(0.25f, 0.15f, 0.25f) * s, g);
                    Formas.Caja(cabeza, new Vector3(0, 0.19f * s, 0.14f * s), new Vector3(0.18f, 0.015f, 0.12f) * s, g);
                }
                if (t == "Vendedor")
                    Formas.Cilindro(cabeza, new Vector3(0, 0.26f * s, 0), new Vector3(0.45f, 0.03f, 0.45f) * s, Formas.Mat(Formas.Hex("#D9B26A"))); // sombrero
            }

            var mManga = mCamisa;
            var mAntebrazo = mangaCorta ? mPiel : mCamisa;
            Brazo(out hombroI, out codoI, -0.235f * s, s, mManga, mAntebrazo, mPiel);
            Brazo(out hombroD, out codoD, 0.235f * s, s, mManga, mAntebrazo, mPiel);

            // accesorios (apagados hasta que el gesto los pide)
            var mano = new Vector3(0, -0.3f * s, 0.02f * s);
            telefono = Formas.Caja(codoD, mano + new Vector3(0, 0, 0.04f * s), new Vector3(0.07f, 0.13f, 0.015f) * s, Formas.MatEmisivo(Formas.Hex("#111111"), Formas.Hex("#3A6EA5") * 0.6f));
            credencial = Formas.Caja(codoD, mano + new Vector3(0, -0.04f * s, 0.03f * s), new Vector3(0.08f, 0.01f, 0.055f) * s, Formas.Mat(Formas.Hex("#E9D8E4")));
            papel = Formas.Caja(codoD, mano + new Vector3(0, -0.06f * s, 0.06f * s), new Vector3(0.2f, 0.005f, 0.28f) * s, Formas.Mat(Color.white));
            carga = Formas.Caja(torso, new Vector3(0, 0.22f * s, 0.32f * s), new Vector3(0.48f, 0.3f, 0.34f) * s, Formas.Mat(Formas.Hex("#C2185B"), 0.3f));
            Formas.Caja(carga.transform, new Vector3(0, 0, 0.51f), new Vector3(0.6f, 0.5f, 0.02f), Formas.Mat(Color.white));
            paraguas = new GameObject("Paraguas");
            paraguas.transform.SetParent(torso, false);
            paraguas.transform.localPosition = new Vector3(0.12f * s, 0, 0.12f * s);
            Formas.Cilindro(paraguas.transform, new Vector3(0, 0.75f * s, 0), new Vector3(0.025f, 0.42f, 0.025f) * s, Formas.Mat(Formas.Hex("#333333")));
            Formas.Esfera(paraguas.transform, new Vector3(0, 1.2f * s, 0), new Vector3(1.05f, 0.28f, 1.05f) * s, Formas.Mat(Formas.Hex(Paraguas[r.Next(Paraguas.Length)]), 0.6f));
            tinta = Formas.Esfera(codoD, mano + new Vector3(0.03f * s, 0, 0.03f * s), Vector3.one * 0.035f * s, Formas.Mat(Formas.Hex("#4A148C"), 0.8f), sombras: false);
            if (mayor && t == "Elector" && r.NextDouble() < 0.5)
                baston = Formas.Cilindro(codoI, mano + new Vector3(0, -0.4f * s, 0.05f * s), new Vector3(0.025f, 0.42f, 0.025f) * s, Formas.Mat(Formas.Hex("#5C4033")));
            linterna = new GameObject("Linterna").AddComponent<Light>();
            linterna.transform.SetParent(codoD, false);
            linterna.transform.localPosition = mano + new Vector3(0, 0, 0.08f * s);
            linterna.transform.localRotation = Quaternion.Euler(-30, 0, 0);
            linterna.type = LightType.Spot;
            linterna.spotAngle = 60;
            linterna.range = 6;
            linterna.intensity = 3;
            linterna.color = Formas.Hex("#F5F3EA");
            linterna.enabled = false;
            foreach (var g in new[] { telefono, credencial, papel, carga, paraguas, tinta }) g.SetActive(false);

            // cada quien a su ritmo
            fase = (float)r.NextDouble() * 10;
            tiempo = (float)r.NextDouble() * 10;
        }

        void Pierna(out Transform pivote, out Transform rodilla, float x, float s, Material m, Material mZap, Material mEspinilla)
        {
            pivote = Formas.Vacio("Pierna", cadera, new Vector3(x, -0.03f * s, 0));
            Formas.Capsula(pivote, new Vector3(0, -0.22f * s, 0), new Vector3(0.15f, 0.24f, 0.15f) * s, m);
            rodilla = Formas.Vacio("Rodilla", pivote, new Vector3(0, -0.45f * s, 0));
            Formas.Capsula(rodilla, new Vector3(0, -0.22f * s, 0), new Vector3(0.13f, 0.23f, 0.13f) * s, mEspinilla);
            Formas.Caja(rodilla, new Vector3(0, -0.46f * s, 0.05f * s), new Vector3(0.12f, 0.07f, 0.25f) * s, mZap);
        }

        void Brazo(out Transform hombro, out Transform codo, float x, float s, Material mManga, Material mAnte, Material mPiel)
        {
            hombro = Formas.Vacio("Hombro", torso, new Vector3(x, 0.52f * s, 0));
            Formas.Capsula(hombro, new Vector3(0, -0.14f * s, 0), new Vector3(0.1f, 0.15f, 0.1f) * s, mManga);
            codo = Formas.Vacio("Codo", hombro, new Vector3(0, -0.29f * s, 0));
            Formas.Capsula(codo, new Vector3(0, -0.13f * s, 0), new Vector3(0.085f, 0.14f, 0.085f) * s, mAnte);
            Formas.Esfera(codo, new Vector3(0, -0.29f * s, 0), Vector3.one * 0.085f * s, mPiel);
        }

        // ================================================================== órdenes
        /// <summary>Camina (por el portón y la puerta si hace falta) hasta 'destino' y al final mira hacia 'mirar'.</summary>
        public void IrA(Vector3 destino, Vector3? mirar = null, Action alTerminar = null)
        {
            if (mirar.HasValue) { var m = mirar.Value; m.y = 0; mirar = m; }
            mirarFinal = mirar;
            if (alTerminar != null) alLlegar = alTerminar;
            if (ruta != null && (destino - Destino).sqrMagnitude < 0.0025f) return;
            Destino = destino;
            ruta = Plano.Ruta(transform.position, destino);
            idxRuta = 1;
        }

        public void Teletransportar(Vector3 pos)
        {
            pos.y = Plano.AlturaPiso(pos);
            transform.position = pos;
            Destino = pos;
            ruta = null;
        }

        public bool Llego => ruta == null || idxRuta >= ruta.Count;

        public float Restante()
        {
            if (Llego) return 0;
            float d = Vector3.Distance(transform.position, ruta[idxRuta]);
            for (int i = idxRuta + 1; i < ruta.Count; i++) d += Vector3.Distance(ruta[i - 1], ruta[i]);
            return d;
        }

        public void ConTinta() => tinta.SetActive(true);
        public void Linterna(bool on) { if (linterna.enabled != on) linterna.enabled = on; }
        public Transform Torso => torso;

        /// <summary>Traduce un estado del contrato a postura + gesto.</summary>
        public void PonerEstado(string estado)
        {
            Estado = estado;
            (PosturaFija, GestoFijo) = PoseDe(Perfil.tipo, estado, Perfil.semilla);
        }

        static (Postura, Gesto) PoseDe(string tipo, string e, int semilla)
        {
            switch (e)
            {
                case "EN_FILA": return (Postura.Parado, semilla % 3 == 0 ? Gesto.Telefono : Gesto.Ninguno);
                case "IDENTIFICANDOSE": return (Postura.Parado, Gesto.Credencial);
                case "VOTANDO": return (Postura.Parado, Gesto.Escribir);
                case "DEPOSITANDO": return (Postura.Parado, Gesto.Depositar);
                case "DESMAYADO": return (Postura.Acostado, Gesto.Ninguno);
                case "RESGUARDADO": return (Postura.Agachado, Gesto.ManosCabeza);
                case "INSTALANDO": return (Postura.Parado, Gesto.Acomodar);
                case "RECIBIENDO": case "BUSCANDO_EN_LISTA": return (Postura.Sentado, Gesto.Revisar);
                case "ESPERANDO": case "OBSERVANDO": case "VIGILANDO_CONTEO": return (Postura.Sentado, Gesto.Ninguno);
                case "ATENDIENDO_INCIDENTE": return (Postura.Parado, Gesto.Alarma);
                case "ESCRUTANDO": case "CONTANDO": case "CLASIFICANDO": return (Postura.Sentado, Gesto.Contar);
                case "LLENANDO_ACTA": case "CANCELANDO_BOLETAS": return (Postura.Sentado, Gesto.Escribir);
                case "TRANSMITIENDO_PREP": return (Postura.Parado, Gesto.Foto);
                case "TRASLADANDO": return (Postura.Parado, Gesto.Cargar);
                case "ENTINTANDO": return (Postura.Sentado, Gesto.Entintar);
                case "APOYANDO_MESA": return (Postura.Parado, Gesto.Revisar);
                case "PROTESTANDO": return (Postura.Parado, Gesto.Papel);
                case "CARGANDO": return (Postura.Parado, Gesto.Cargar);
                case "ATENDIENDO": return (Postura.Agachado, Gesto.Revisar);   // paramédico junto al desmayado
                default: return (Postura.Parado, Gesto.Ninguno);
            }
        }

        // ================================================================== ciclo
        void Update()
        {
            float dt = Time.deltaTime;
            tiempo += dt;
            Mover(dt);
            Animar(dt);
        }

        void Mover(float dt)
        {
            Moviendose = false;
            if (Llego)
            {
                velActual = 0;
                if (alLlegar != null) { var a = alLlegar; alLlegar = null; a(); }
                if (mirarFinal.HasValue && mirarFinal.Value.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mirarFinal.Value), dt * 6);
                return;
            }
            float baseV = (Corriendo ? 3.6f : 1.35f) * (Perfil.edad >= 65 ? 0.78f : 1f);
            float v = baseV * Factor;
            if (Urgente) v = Mathf.Max(v, Mathf.Min(Restante() / 1.2f, v * 3f));
            v = Mathf.Min(v, 45f);
            var pos = transform.position;
            float avance = v * dt;
            while (avance > 0 && idxRuta < ruta.Count)
            {
                var obj = ruta[idxRuta];
                var d = obj - pos;
                d.y = 0;
                float dist = d.magnitude;
                if (dist <= avance) { pos = new Vector3(obj.x, pos.y, obj.z); avance -= dist; idxRuta++; }
                else
                {
                    pos += d / dist * avance;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * 10);
                    avance = 0;
                }
            }
            pos.y = Mathf.MoveTowards(pos.y, Plano.AlturaPiso(pos), dt * 2f);  // sube a la banqueta, baja a la calle
            transform.position = pos;
            velActual = v;
            Moviendose = true;
        }

        void Animar(float dt)
        {
            bool afuera = Plano.Afuera(transform.position);
            var postura = Moviendose ? Postura.Parado : PosturaFija;
            var gesto = GestoFijo;
            if (Moviendose && gesto != Gesto.Cargar && gesto != Gesto.Telefono) gesto = Gesto.Ninguno;
            if (afuera && Lloviendo && postura != Postura.Acostado && Perfil.tipo is "Elector" or "Vendedor") gesto = gesto == Gesto.Cargar ? gesto : Gesto.Paraguas;
            else if (afuera && Calor && !Moviendose && gesto == Gesto.Ninguno && Perfil.tipo == "Elector") gesto = Gesto.Abanicar;

            objetivo = new Pose { hIz = -6, hDz = 6, cI = -8, cD = -8 };
            float s = Escala;
            switch (postura)
            {
                case Postura.Sentado:
                    objetivo.pI = objetivo.pD = -88; objetivo.rI = objetivo.rD = 88;
                    objetivo.bajar = 0.95f * s - 0.5f; objetivo.torso = 4;
                    break;
                case Postura.Agachado:
                    objetivo.pI = objetivo.pD = -105; objetivo.rI = objetivo.rD = 135;
                    objetivo.bajar = 0.95f * s - 0.42f; objetivo.torso = 25; objetivo.cabeza = 10;
                    break;
                case Postura.Acostado:
                    objetivo.acostado = 1; objetivo.hIz = -30; objetivo.hDz = 35; objetivo.pD = -8; objetivo.rD = 15;
                    break;
            }

            if (Moviendose)
            {
                float paso = Mathf.Min(velActual, 6f);
                fase += dt * paso * (Corriendo ? 2.0f : 2.6f);
                float a = Corriendo || velActual > 2.5f ? 45 : 28;
                float sn = Mathf.Sin(fase);
                objetivo.pI = -a * sn; objetivo.pD = a * sn;
                objetivo.rI = Mathf.Max(0, sn) * a * 1.2f + 5; objetivo.rD = Mathf.Max(0, -sn) * a * 1.2f + 5;
                objetivo.hIx = a * 0.75f * sn; objetivo.hDx = -a * 0.75f * sn;
                objetivo.cI = objetivo.cD = Corriendo || velActual > 2.5f ? -75 : -15;
                objetivo.torso = Corriendo || velActual > 2.5f ? 12 : 3;
                objetivo.bajar = -Mathf.Abs(Mathf.Cos(fase)) * 0.03f;
                if (Perfil.edad >= 65) objetivo.torso += 8;
            }
            else if (postura == Postura.Parado)
            {
                objetivo.torso = (Perfil.edad >= 65 ? 7 : 0) + Mathf.Sin(tiempo * 1.7f) * 0.8f;  // respirar
                objetivo.cabeza = Mathf.Sin(tiempo * 0.4f + Id) * 4;
            }

            float t = tiempo;
            switch (gesto)
            {
                case Gesto.Telefono: objetivo.hDx = -25; objetivo.cD = -100; objetivo.cabeza = 22; break;
                case Gesto.Credencial: objetivo.hDx = -75; objetivo.cD = -10; break;
                case Gesto.Escribir:
                    objetivo.hIx = objetivo.hDx = -32; objetivo.cI = -70; objetivo.cD = -70 + Mathf.Sin(t * 12) * 6; objetivo.cabeza = 30;
                    if (postura == Postura.Sentado) { objetivo.hIx = objetivo.hDx = -30; objetivo.cI = objetivo.cD = -60 + Mathf.Sin(t * 10) * 5; }
                    break;
                case Gesto.Depositar: objetivo.hDx = -55; objetivo.cD = -25; objetivo.torso += 15; objetivo.cabeza = 25; break;
                case Gesto.Abanicar: objetivo.hDx = -40; objetivo.cD = -120; objetivo.hDz = 6 + Mathf.Sin(t * 9) * 14; break;
                case Gesto.Contar:
                    objetivo.hIx = -35 + Mathf.Sin(t * 7) * 8; objetivo.hDx = -35 - Mathf.Sin(t * 7) * 8;
                    objetivo.cI = objetivo.cD = -62; objetivo.cabeza = 30; break;
                case Gesto.Revisar:
                    objetivo.hIx = objetivo.hDx = -30; objetivo.cI = -60; objetivo.cD = -60 + Mathf.Sin(t * 2.5f) * 10; objetivo.cabeza = 25; break;
                case Gesto.Acomodar:
                    objetivo.hIx = -50 + Mathf.Sin(t * 3) * 15; objetivo.hDx = -50 - Mathf.Sin(t * 3) * 15; objetivo.cI = objetivo.cD = -40; objetivo.torso += 10; break;
                case Gesto.Alarma: objetivo.hDx = -110 + Mathf.Sin(t * 5) * 25; objetivo.cD = -30; objetivo.hIx = -20; objetivo.cabeza = -5; break;
                case Gesto.Foto: objetivo.hIx = objetivo.hDx = -85; objetivo.cI = objetivo.cD = -45; objetivo.hIz = 10; objetivo.hDz = -10; break;
                case Gesto.Cargar: objetivo.hIx = objetivo.hDx = -42; objetivo.cI = objetivo.cD = -55; break;
                case Gesto.Papel: objetivo.hDx = -80; objetivo.cD = -5; break;
                case Gesto.ManosCabeza: objetivo.hIx = objetivo.hDx = -160; objetivo.cI = objetivo.cD = -115; objetivo.hIz = -22; objetivo.hDz = 22; break;
                case Gesto.Entintar: objetivo.hDx = -50; objetivo.cD = -40 + Mathf.Sin(t * 4) * 5; break;
                case Gesto.Paraguas: objetivo.hDx = -28; objetivo.cD = -100; break;
            }

            // mezclar hacia la pose objetivo
            float k = 1 - Mathf.Exp(-dt * (Moviendose ? 18 : 9));
            actual.torso = Mathf.Lerp(actual.torso, objetivo.torso, k);
            actual.cabeza = Mathf.Lerp(actual.cabeza, objetivo.cabeza, k);
            actual.hIx = Mathf.Lerp(actual.hIx, objetivo.hIx, k); actual.hIz = Mathf.Lerp(actual.hIz, objetivo.hIz, k);
            actual.hDx = Mathf.Lerp(actual.hDx, objetivo.hDx, k); actual.hDz = Mathf.Lerp(actual.hDz, objetivo.hDz, k);
            actual.cI = Mathf.Lerp(actual.cI, objetivo.cI, k); actual.cD = Mathf.Lerp(actual.cD, objetivo.cD, k);
            actual.pI = Mathf.Lerp(actual.pI, objetivo.pI, k); actual.pD = Mathf.Lerp(actual.pD, objetivo.pD, k);
            actual.rI = Mathf.Lerp(actual.rI, objetivo.rI, k); actual.rD = Mathf.Lerp(actual.rD, objetivo.rD, k);
            actual.bajar = Mathf.Lerp(actual.bajar, objetivo.bajar, k);
            actual.acostado = Mathf.Lerp(actual.acostado, objetivo.acostado, 1 - Mathf.Exp(-dt * 5));

            torso.localRotation = Quaternion.Euler(actual.torso, 0, 0);
            cabeza.localRotation = Quaternion.Euler(actual.cabeza, 0, 0);
            hombroI.localRotation = Quaternion.Euler(actual.hIx, 0, actual.hIz);
            hombroD.localRotation = Quaternion.Euler(actual.hDx, 0, actual.hDz);
            codoI.localRotation = Quaternion.Euler(actual.cI, 0, 0);
            codoD.localRotation = Quaternion.Euler(actual.cD, 0, 0);
            piernaI.localRotation = Quaternion.Euler(actual.pI, 0, 0);
            piernaD.localRotation = Quaternion.Euler(actual.pD, 0, 0);
            rodillaI.localRotation = Quaternion.Euler(actual.rI, 0, 0);
            rodillaD.localRotation = Quaternion.Euler(actual.rD, 0, 0);
            // acostado: el cuerpo gira 90° y la cadera queda a ras del piso
            cuerpo.localRotation = Quaternion.Euler(-90 * actual.acostado, 0, 0);
            cuerpo.localPosition = new Vector3(0, -actual.bajar * (1 - actual.acostado) + 0.13f * actual.acostado, 0);

            // accesorios según el gesto
            Activar(telefono, gesto is Gesto.Telefono or Gesto.Foto);
            Activar(credencial, gesto == Gesto.Credencial);
            Activar(papel, gesto == Gesto.Papel || (gesto == Gesto.Escribir && postura == Postura.Sentado));
            Activar(carga, gesto == Gesto.Cargar);
            Activar(paraguas, gesto == Gesto.Paraguas);
            if (baston != null) Activar(baston, postura == Postura.Parado);
        }

        static void Activar(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }
    }
}
