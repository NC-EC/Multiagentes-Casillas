// Construye todo el lugar con figuras simples: la calle, las casas de enfrente, la escuela con su
// barda, el patio con cancha, el estacionamiento y el salón donde se instala la casilla.
// Guarda referencias a lo que cambia en tiempo real (techos, luces, urna, mamparas, agua...).
using System.Collections.Generic;
using UnityEngine;

namespace Casilla.Sim3D
{
    public class Escenario : MonoBehaviour
    {
        // --- lo que otros componentes animan
        public readonly List<GameObject> Techos = new();
        public readonly List<Light> LucesInterior = new();
        public readonly List<Light> LucesCalle = new();
        public readonly List<Transform> Tambaleables = new();   // tiemblan con el sismo
        public readonly List<Material> Mojables = new();       // brillan cuando llueve
        public Material MatPaneles, MatFocosCalle, MatVentanasCasas, MatVidrioSalon;
        public Transform Agua, AguaSalon, Bandera;
        public GameObject Urna;
        public Transform[] Mamparas = new Transform[5];
        int mamparasVisibles = -1;

        /// <summary>Muestra solo las mamparas que tiene la jornada (casilla.mamparas, de 1 a 5).</summary>
        public void MostrarMamparas(int n)
        {
            if (n <= 0 || n == mamparasVisibles) return;
            mamparasVisibles = n;
            for (int i = 0; i < Mamparas.Length; i++) if (Mamparas[i] != null) Mamparas[i].gameObject.SetActive(i < n);
        }
        public Vector3 CentroSalon => new(Plano.Salon.center.x, 0, Plano.Salon.center.y);

        readonly System.Random azar = new(2024);   // solo decoración: no afecta la simulación
        Transform raiz;

        // --- paleta
        static readonly Color Pasto = Formas.Hex("#6E8B3D"), Tierra = Formas.Hex("#9C8462");
        static readonly Color Asfalto = Formas.Hex("#2E2F33"), Banqueta = Formas.Hex("#B9B5AC"), Concreto = Formas.Hex("#A8A49B");
        static readonly Color MuroEscuela = Formas.Hex("#EFE3C2"), FranjaEscuela = Formas.Hex("#6F8F3A");
        static readonly Color Madera = Formas.Hex("#7A5232"), Metal = Formas.Hex("#5B6168"), Blanco = Formas.Hex("#F4F1EA");
        static readonly string[] ColoresCasa = { "#E8C07D", "#D9776B", "#7FB7BE", "#F2E3C6", "#C9A0DC", "#F4A259", "#9BC1A0", "#E6D36E" };

        public void Construir()
        {
            raiz = Formas.Vacio("Escenario", transform);
            Suelo();
            Calle();
            Casas();
            Escuela();
            Salon();
            Estacionamiento();
            Vegetacion();
            Faroles();
            Horizonte();
        }

        // ================================================================== suelo y calle
        void Suelo()
        {
            var t = Formas.Vacio("Suelo", raiz);
            var pasto = Formas.MatUnico(Pasto, 0.1f);
            Mojables.Add(pasto);
            Formas.Caja(t, new Vector3(0, -0.06f, 0), new Vector3(260, 0.1f, 260), pasto, n: "Pasto", sombras: false);
            // manchas de tierra para que no se vea plano
            for (int i = 0; i < 26; i++)
            {
                float x = (float)(azar.NextDouble() * 200 - 100), z = (float)(azar.NextDouble() * 60 + 35);
                if (azar.NextDouble() < 0.5) z = -z - 10;
                float s = 3 + (float)azar.NextDouble() * 7;
                Formas.Cilindro(t, new Vector3(x, -0.045f, z), new Vector3(s, 0.01f, s * 0.7f), Formas.Mat(Formas.Variar(Tierra, azar, 0.05f), 0.05f), sombras: false);
            }
        }

        void Calle()
        {
            var t = Formas.Vacio("Calle", raiz);
            var asfalto = Formas.MatUnico(Asfalto, 0.18f);
            var banqueta = Formas.MatUnico(Banqueta, 0.15f);
            Mojables.Add(asfalto);
            Mojables.Add(banqueta);
            float L = Plano.LimiteX * 2 + 40;
            Formas.Caja(t, new Vector3(0, -0.01f, Plano.CalleZ), new Vector3(L, 0.06f, 8), asfalto, n: "Asfalto", sombras: false);
            // banquetas con guarnición
            foreach (float z in new[] { -15f, -25f })
            {
                Formas.Caja(t, new Vector3(0, 0.07f, z), new Vector3(L, 0.14f, 2f), banqueta, sombras: false);
                float zg = z > -20 ? z - 1f : z + 1f;
                Formas.Caja(t, new Vector3(0, 0.08f, zg), new Vector3(L, 0.16f, 0.15f), Formas.Mat(Formas.Hex("#D8D3C8")), sombras: false);
            }
            // raya central discontinua
            var amarillo = Formas.Mat(Formas.Hex("#E2B53A"), 0.3f);
            for (float x = -L / 2; x < L / 2; x += 6)
                Formas.Caja(t, new Vector3(x, 0.025f, Plano.CalleZ), new Vector3(3f, 0.01f, 0.15f), amarillo, sombras: false);
            // paso peatonal frente al portón
            var blanco = Formas.Mat(Blanco, 0.3f);
            for (float z = -23.4f; z <= -16.5f; z += 0.9f)
                Formas.Caja(t, new Vector3(2f, 0.025f, z), new Vector3(3.6f, 0.012f, 0.45f), blanco, sombras: false);
            // topes amarillo con negro
            foreach (float x in new[] { -10f, 16f })
                for (int i = 0; i < 8; i++)
                    Formas.Caja(t, new Vector3(x, 0.04f, -23.5f + i), new Vector3(0.7f, 0.1f, 1f),
                        Formas.Mat(i % 2 == 0 ? Formas.Hex("#E2B53A") : Formas.Hex("#222222"), 0.2f), sombras: false);
            // letrero de calle
            var poste = Formas.Mat(Metal, 0.5f, 0.6f);
            Formas.Cilindro(t, new Vector3(-6, 1.3f, -14.3f), new Vector3(0.07f, 1.3f, 0.07f), poste);
            Formas.Caja(t, new Vector3(-6, 2.55f, -14.3f), new Vector3(1.4f, 0.32f, 0.05f), Formas.Mat(Formas.Hex("#1F4E8C")));
            Formas.Letrero(t, "Av. Independencia", new Vector3(-6, 2.55f, -14.33f), Quaternion.identity, 1.6f, Color.white, 1.4f);
        }

        // ================================================================== casas
        void Casas()
        {
            var t = Formas.Vacio("Casas", raiz);
            MatVentanasCasas = Formas.MatUnico(Formas.Hex("#2B3A4A"), 0.85f);
            for (int i = 0; i < Plano.CasasX.Length; i++)
            {
                float x = Plano.CasasX[i];
                float ancho = 10 + (float)azar.NextDouble() * 3, fondo = 9;
                bool dosPisos = azar.NextDouble() < 0.45;
                float alto = dosPisos ? 6.0f : 3.2f;
                var c = Formas.Hex(ColoresCasa[i % ColoresCasa.Length]);
                var casa = Formas.Vacio($"Casa_{i}", t, new Vector3(x, 0, -31 - fondo / 2));
                var muro = Formas.Mat(c, 0.12f);
                Formas.Caja(casa, new Vector3(0, alto / 2, 0), new Vector3(ancho, alto, fondo), muro);
                // azotea plana con pretil y tinaco (muy de aquí)
                var pretil = Formas.Mat(Formas.Variar(c, azar, 0.06f) * 0.92f);
                Formas.Caja(casa, new Vector3(0, alto + 0.2f, fondo / 2 - 0.1f), new Vector3(ancho, 0.4f, 0.2f), pretil);
                Formas.Caja(casa, new Vector3(0, alto + 0.2f, -fondo / 2 + 0.1f), new Vector3(ancho, 0.4f, 0.2f), pretil);
                Formas.Caja(casa, new Vector3(ancho / 2 - 0.1f, alto + 0.2f, 0), new Vector3(0.2f, 0.4f, fondo), pretil);
                Formas.Caja(casa, new Vector3(-ancho / 2 + 0.1f, alto + 0.2f, 0), new Vector3(0.2f, 0.4f, fondo), pretil);
                var negro = Formas.Mat(Formas.Hex("#1C1C1C"), 0.35f);
                Formas.Cilindro(casa, new Vector3(ancho / 4, alto + 0.75f, -1.5f), new Vector3(1.1f, 0.6f, 1.1f), negro, n: "Tinaco");
                Formas.Cilindro(casa, new Vector3(ancho / 4, alto + 1.37f, -1.5f), new Vector3(0.7f, 0.04f, 0.7f), negro);
                // zoclo
                Formas.Caja(casa, new Vector3(0, 0.35f, fondo / 2 + 0.02f), new Vector3(ancho, 0.7f, 0.06f), Formas.Mat(c * 0.75f));
                // puerta y ventanas al frente (la fachada ve a la calle: +z)
                float zf = fondo / 2 + 0.04f;
                Formas.Caja(casa, new Vector3(-ancho / 4, 1.05f, zf), new Vector3(1.0f, 2.1f, 0.08f), Formas.Mat(Madera, 0.3f), n: "Puerta");
                Ventana(casa, new Vector3(ancho / 6, 1.6f, zf), 1.6f, 1.1f);
                if (ancho > 11) Ventana(casa, new Vector3(ancho / 2.8f, 1.6f, zf), 1.2f, 1.1f);
                if (dosPisos)
                {
                    Ventana(casa, new Vector3(-ancho / 4, 4.5f, zf), 1.4f, 1.1f);
                    Ventana(casa, new Vector3(ancho / 5, 4.5f, zf), 1.4f, 1.1f);
                    Formas.Caja(casa, new Vector3(-ancho / 4, 3.6f, zf + 0.5f), new Vector3(2.4f, 0.12f, 1f), Formas.Mat(Concreto)); // balcón
                }
                // portón de cochera en algunas
                if (azar.NextDouble() < 0.5)
                    Formas.Caja(casa, new Vector3(ancho / 2 - 1.8f, 1.2f, zf), new Vector3(2.6f, 2.4f, 0.08f), Formas.Mat(Formas.Hex("#4A4F55"), 0.4f, 0.5f));
                // macetas
                for (int k = 0; k < 2; k++)
                {
                    var p = new Vector3(-ancho / 4 + (k == 0 ? -1 : 1), 0, zf + 0.4f);
                    Formas.Cilindro(casa, p + Vector3.up * 0.2f, new Vector3(0.4f, 0.2f, 0.4f), Formas.Mat(Formas.Hex("#B5562F")));
                    Formas.Esfera(casa, p + Vector3.up * 0.6f, Vector3.one * 0.6f, Formas.Mat(Formas.Hex("#3F7A3A")));
                }
            }
            // tiendita de la esquina con toldo de rayas
            var tienda = Formas.Vacio("Abarrotes", t, new Vector3(Plano.CasasX[3], 0, -26.4f));
            for (int i = 0; i < 6; i++)
                Formas.Caja(tienda, new Vector3(-2.5f + i, 2.6f, 0), new Vector3(1f, 0.08f, 1.6f),
                    Formas.Mat(i % 2 == 0 ? Formas.Hex("#C8102E") : Blanco), Quaternion.Euler(-12, 0, 0));
            Formas.Caja(tienda, new Vector3(0, 3.2f, -0.6f), new Vector3(5.4f, 0.7f, 0.1f), Formas.Mat(Formas.Hex("#F2C14E")));
            Formas.Letrero(tienda, "ABARROTES \"LA ESPERANZA\"", new Vector3(0, 3.2f, -0.52f), Quaternion.Euler(0, 180, 0), 2.6f, Formas.Hex("#7A1F1F"), 5.4f);
        }

        void Ventana(Transform p, Vector3 pos, float ancho, float alto)
        {
            Formas.Caja(p, pos, new Vector3(ancho + 0.16f, alto + 0.16f, 0.06f), Formas.Mat(Blanco));
            var v = Formas.Caja(p, pos + new Vector3(0, 0, 0.02f), new Vector3(ancho, alto, 0.06f), MatVentanasCasas);
            v.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // herrería
            var herreria = Formas.Mat(Formas.Hex("#222222"), 0.4f, 0.4f);
            for (int i = 1; i < 4; i++)
                Formas.Caja(p, pos + new Vector3(-ancho / 2 + ancho * i / 4, 0, 0.06f), new Vector3(0.03f, alto, 0.03f), herreria, sombras: false);
        }

        // ================================================================== escuela
        void Escuela()
        {
            var t = Formas.Vacio("Escuela", raiz);
            var r = Plano.Escuela;
            // patio de concreto y estacionamiento de asfalto
            var patio = Formas.MatUnico(Concreto, 0.2f);
            Mojables.Add(patio);
            Formas.Caja(t, new Vector3((r.xMin + 32) / 2, 0.005f, r.center.y), new Vector3(32 - r.xMin, 0.06f, r.height), patio, n: "Patio", sombras: false);

            // barda con pilares y franja verde
            var muro = Formas.Mat(MuroEscuela, 0.1f);
            var franja = Formas.Mat(FranjaEscuela, 0.15f);
            void Barda(Vector3 a, Vector3 b)
            {
                Formas.Tramo(t, a, b, 1.9f, 0.25f, muro);
                Formas.Tramo(t, a, b, 0.5f, 0.27f, franja);
                float largo = Vector3.Distance(a, b);
                for (float d = 0; d <= largo + 0.01f; d += 4)
                {
                    var p = Vector3.Lerp(a, b, d / largo);
                    Formas.Caja(t, p + Vector3.up * 1.05f, new Vector3(0.45f, 2.1f, 0.45f), franja);
                }
            }
            float zF = r.yMin;
            Barda(new Vector3(r.xMin, 0, zF), new Vector3(Plano.PortonPeatonalX0, 0, zF));
            Barda(new Vector3(Plano.PortonPeatonalX1, 0, zF), new Vector3(Plano.PortonVehicularX0, 0, zF));
            Barda(new Vector3(Plano.PortonVehicularX1, 0, zF), new Vector3(r.xMax, 0, zF));
            Barda(new Vector3(r.xMin, 0, zF), new Vector3(r.xMin, 0, r.yMax));
            Barda(new Vector3(r.xMax, 0, zF), new Vector3(r.xMax, 0, r.yMax));
            Barda(new Vector3(r.xMin, 0, r.yMax), new Vector3(r.xMax, 0, r.yMax));

            // arco del portón peatonal con letreros
            var gris = Formas.Mat(Metal, 0.5f, 0.6f);
            Formas.Caja(t, new Vector3(Plano.PortonPeatonalX0, 1.6f, zF), new Vector3(0.5f, 3.2f, 0.5f), franja);
            Formas.Caja(t, new Vector3(Plano.PortonPeatonalX1, 1.6f, zF), new Vector3(0.5f, 3.2f, 0.5f), franja);
            Formas.Caja(t, new Vector3(2, 3.35f, zF), new Vector3(4.8f, 0.7f, 0.4f), muro);
            Formas.Letrero(t, "ESCUELA PRIMARIA \"JOSEFA ORTIZ\"", new Vector3(2, 3.35f, zF - 0.22f), Quaternion.identity, 2.2f, FranjaEscuela * 0.6f, 4.6f);
            // reja abierta
            Formas.Caja(t, new Vector3(-0.9f, 1.0f, zF + 0.9f), new Vector3(0.05f, 2f, 1.8f), gris, Quaternion.Euler(0, 20, 0));
            // manta de la casilla
            Formas.Caja(t, new Vector3(9f, 1.35f, zF - 0.16f), new Vector3(4.5f, 1.1f, 0.04f), Formas.Mat(Formas.Hex("#D6006E"), 0.3f));
            Formas.Letrero(t, "CASILLA BÁSICA\nSECCIÓN 3021", new Vector3(9f, 1.35f, zF - 0.19f), Quaternion.identity, 2.4f, Color.white, 4.4f);
            // portón vehicular abierto
            Formas.Caja(t, new Vector3(Plano.PortonVehicularX0, 1.3f, zF), new Vector3(0.5f, 2.6f, 0.5f), franja);
            Formas.Caja(t, new Vector3(Plano.PortonVehicularX1, 1.3f, zF), new Vector3(0.5f, 2.6f, 0.5f), franja);

            // otros salones (cerrados) y la dirección
            Edificio(t, Rect.MinMaxRect(-29.5f, 10f, -15.5f, 22f), "Salones 1° a 3°");
            Edificio(t, Rect.MinMaxRect(16f, 18f, 28f, 26f), "Dirección");

            // cancha de básquet = punto de reunión
            var cancha = Formas.Vacio("Cancha", t, new Vector3(Plano.ReunionSismo.x, 0, Plano.ReunionSismo.z));
            Formas.Caja(cancha, new Vector3(0, 0.04f, 0), new Vector3(14, 0.02f, 9), Formas.Mat(Formas.Hex("#4F7F9B"), 0.3f), sombras: false);
            var linea = Formas.Mat(Blanco, 0.3f);
            foreach (var (pos, esc) in new[] { (new Vector3(0, 0.055f, 4.45f), new Vector3(14, 0.01f, 0.1f)), (new Vector3(0, 0.055f, -4.45f), new Vector3(14, 0.01f, 0.1f)),
                         (new Vector3(6.95f, 0.055f, 0), new Vector3(0.1f, 0.01f, 9)), (new Vector3(-6.95f, 0.055f, 0), new Vector3(0.1f, 0.01f, 9)), (new Vector3(0, 0.055f, 0), new Vector3(0.1f, 0.01f, 9)) })
                Formas.Caja(cancha, pos, esc, linea, sombras: false);
            foreach (float x in new[] { -7.6f, 7.6f })
            {
                Formas.Cilindro(cancha, new Vector3(x, 1.6f, 0), new Vector3(0.12f, 1.6f, 0.12f), gris);
                Formas.Caja(cancha, new Vector3(x * 0.95f, 3.2f, 0), new Vector3(0.06f, 1.1f, 1.8f), Formas.Mat(Blanco));
                Formas.Cilindro(cancha, new Vector3(x * 0.9f, 2.95f, 0), new Vector3(0.45f, 0.02f, 0.45f), Formas.Mat(Formas.Hex("#E2552B")));
            }
            // letrero verde de punto de reunión
            Formas.Cilindro(t, new Vector3(-12.5f, 1.2f, -8.2f), new Vector3(0.07f, 1.2f, 0.07f), gris);
            Formas.Caja(t, new Vector3(-12.5f, 2.5f, -8.2f), new Vector3(1.1f, 1.1f, 0.05f), Formas.Mat(Formas.Hex("#0B8A3E")));
            Formas.Letrero(t, "PUNTO DE\nREUNIÓN", new Vector3(-12.5f, 2.5f, -8.23f), Quaternion.identity, 1.6f, Color.white, 1.1f);

            // asta bandera con bandera de tres franjas
            Formas.Cilindro(t, new Vector3(24, 0.3f, -9), new Vector3(1.6f, 0.3f, 1.6f), Formas.Mat(Concreto));
            Formas.Cilindro(t, new Vector3(24, 5.5f, -9), new Vector3(0.1f, 5.5f, 0.1f), gris);
            Bandera = Formas.Vacio("Bandera", t, new Vector3(24, 9.6f, -9));
            string[] franjas = { "#006847", "#FFFFFF", "#CE1126" };
            for (int i = 0; i < 3; i++)
                Formas.Caja(Bandera, new Vector3(0.45f + i * 0.9f, 0, 0), new Vector3(0.9f, 1.6f, 0.03f), Formas.Mat(Formas.Hex(franjas[i]), 0.2f));

            // jardineras y bancas
            foreach (var p in new[] { new Vector3(-4, 0, -8), new Vector3(20, 0, 2), new Vector3(-26, 0, 2) })
            {
                Formas.Caja(t, p + Vector3.up * 0.25f, new Vector3(3, 0.5f, 1.2f), Formas.Mat(Formas.Hex("#B5562F")));
                for (int i = -1; i <= 1; i++) Formas.Esfera(t, p + new Vector3(i * 0.9f, 0.75f, 0), Vector3.one * 0.7f, Formas.Mat(Formas.Hex("#4C8A3F")));
            }
        }

        void Edificio(Transform p, Rect r, string nombre)
        {
            var t = Formas.Vacio(nombre, p, new Vector3(r.center.x, 0, r.center.y));
            var muro = Formas.Mat(MuroEscuela, 0.1f);
            Formas.Caja(t, new Vector3(0, Plano.AltoMuro / 2, 0), new Vector3(r.width, Plano.AltoMuro, r.height), muro);
            Formas.Caja(t, new Vector3(0, 0.5f, -r.height / 2 - 0.01f), new Vector3(r.width, 1f, 0.04f), Formas.Mat(FranjaEscuela));
            Formas.Caja(t, new Vector3(0, Plano.AltoMuro + 0.12f, 0), new Vector3(r.width + 0.6f, 0.25f, r.height + 0.6f), Formas.Mat(Formas.Hex("#8E8A82")));
            for (float x = -r.width / 2 + 1.5f; x < r.width / 2 - 1; x += 3)
            {
                Formas.Caja(t, new Vector3(x, 1.9f, -r.height / 2 - 0.03f), new Vector3(1.8f, 1.2f, 0.05f), Formas.Mat(Formas.Hex("#3A4F63"), 0.85f));
            }
            Formas.Caja(t, new Vector3(r.width / 2 - 1.5f, 1.05f, -r.height / 2 - 0.04f), new Vector3(1.1f, 2.1f, 0.06f), Formas.Mat(Formas.Hex("#3E6B8A")));
            Formas.Letrero(t, nombre, new Vector3(0, 2.95f, -r.height / 2 - 0.06f), Quaternion.identity, 1.8f, FranjaEscuela * 0.6f, r.width);
        }

        // ================================================================== salón de la casilla
        void Salon()
        {
            var r = Plano.Salon;
            var t = Formas.Vacio("Salon", raiz);
            float h = Plano.AltoMuro, g = 0.25f;
            var muroExt = Formas.Mat(MuroEscuela, 0.1f);
            var franja = Formas.Mat(FranjaEscuela, 0.15f);
            var muroInt = Formas.Mat(Formas.Hex("#F6F0E2"), 0.1f);

            // piso de mosaico (dos tonos)
            var piso = Formas.Vacio("Piso", t);
            var m1 = Formas.Mat(Formas.Hex("#D9D2C3"), 0.45f);
            var m2 = Formas.Mat(Formas.Hex("#C9BFAC"), 0.45f);
            for (float x = r.xMin; x < r.xMax; x += 2)
                for (float z = r.yMin; z < r.yMax; z += 2)
                    Formas.Caja(piso, new Vector3(x + 1, 0.04f, z + 1), new Vector3(2, 0.02f, 2), ((int)((x - r.xMin) / 2 + (z - r.yMin) / 2) % 2 == 0) ? m1 : m2, sombras: false);
            AguaSalon = Formas.Caja(t, new Vector3(r.center.x, -0.2f, r.center.y), new Vector3(r.width, 0.02f, r.height),
                Formas.MatTransparente(new Color(0.35f, 0.42f, 0.38f, 0.55f), 0.95f), n: "AguaSalon", sombras: false).transform;

            // muros norte, este y oeste
            Formas.Caja(t, new Vector3(r.center.x, h / 2, r.yMax), new Vector3(r.width + g, h, g), muroExt);
            Formas.Caja(t, new Vector3(r.xMin, h / 2, r.center.y), new Vector3(g, h, r.height), muroExt);
            Formas.Caja(t, new Vector3(r.xMax, h / 2, r.center.y), new Vector3(g, h, r.height), muroExt);
            Formas.Caja(t, new Vector3(r.center.x, h / 2, r.yMax - 0.14f), new Vector3(r.width - 0.2f, h, 0.02f), muroInt, sombras: false);
            // ventanas altas al norte
            for (float x = r.xMin + 2.5f; x < r.xMax - 1; x += 4)
                Formas.Caja(t, new Vector3(x, 2.6f, r.yMax + 0.13f), new Vector3(2.2f, 0.8f, 0.04f), Formas.Mat(Formas.Hex("#3A4F63"), 0.85f));

            // muro sur: zoclo, ventanales de vidrio, dintel y la puerta
            MatVidrioSalon = Formas.MatTransparente(new Color(0.65f, 0.8f, 0.9f, 0.22f), 0.95f, compartido: false);
            float zs = r.yMin;
            void TramoSur(float x0, float x1, bool conVentana)
            {
                float cx = (x0 + x1) / 2, w = x1 - x0;
                if (conVentana)
                {
                    Formas.Caja(t, new Vector3(cx, 0.5f, zs), new Vector3(w, 1f, g), muroExt);
                    Formas.Caja(t, new Vector3(cx, 0.3f, zs - 0.13f), new Vector3(w, 0.6f, 0.02f), franja, sombras: false);
                    var v = Formas.Caja(t, new Vector3(cx, 1.8f, zs), new Vector3(w, 1.6f, 0.05f), MatVidrioSalon, sombras: false);
                    for (float x = x0; x <= x1 + 0.01f; x += Mathf.Max(w / Mathf.Round(w / 2f), 0.5f))
                        Formas.Caja(t, new Vector3(x, 1.8f, zs), new Vector3(0.08f, 1.6f, 0.1f), Formas.Mat(Metal, 0.4f, 0.5f));
                }
                Formas.Caja(t, new Vector3(cx, (h + 2.6f) / 2, zs), new Vector3(w, h - 2.6f, g), muroExt);
            }
            TramoSur(r.xMin, Plano.PuertaX0, true);
            TramoSur(Plano.PuertaX1, r.xMax, true);
            TramoSur(Plano.PuertaX0, Plano.PuertaX1, false);  // dintel sobre la puerta
            Formas.Letrero(t, "CASILLA", new Vector3((Plano.PuertaX0 + Plano.PuertaX1) / 2, 3.0f, zs - 0.15f), Quaternion.identity, 2.2f, Formas.Hex("#D6006E"), 2f);
            // puerta abierta hacia adentro
            Formas.Caja(t, new Vector3(Plano.PuertaX0 + 0.05f, 1.05f, zs + 0.9f), new Vector3(0.06f, 2.1f, 1.7f), Formas.Mat(Formas.Hex("#3E6B8A")));

            // corredor techado frente al salón
            var corredor = Formas.Vacio("Corredor", t);
            for (float x = r.xMin; x <= r.xMax + 0.01f; x += 4)
                Formas.Cilindro(corredor, new Vector3(x, 1.6f, zs - 1.9f), new Vector3(0.22f, 1.6f, 0.22f), franja);
            Techos.Add(Formas.Caja(corredor, new Vector3(r.center.x, 3.25f, zs - 1.0f), new Vector3(r.width + 0.4f, 0.12f, 2.2f), Formas.Mat(Formas.Hex("#8E8A82"))));

            // techo (se oculta para ver adentro)
            var techo = Formas.Caja(t, new Vector3(r.center.x, h + 0.12f, r.center.y), new Vector3(r.width + 0.6f, 0.25f, r.height + 0.6f), Formas.Mat(Formas.Hex("#8E8A82")), n: "Techo");
            Techos.Add(techo);

            Mobiliario(t);
            Iluminacion(t);
        }

        void Mobiliario(Transform t)
        {
            var madera = Formas.Mat(Formas.Hex("#9A6B43"), 0.35f);
            var metal = Formas.Mat(Metal, 0.5f, 0.6f);
            var blanco = Formas.Mat(Blanco, 0.3f);

            // mesa directiva con mantel
            Mesa(t, Plano.MesaCentro, new Vector3(3.0f, 0.75f, 0.9f), madera, metal);
            Formas.Caja(t, Plano.MesaCentro + new Vector3(0, 0.6f, -0.46f), new Vector3(3.02f, 0.32f, 0.02f), Formas.Mat(Formas.Hex("#D6006E"), 0.2f)); // faldón
            Formas.Caja(t, Plano.MesaCentro + new Vector3(-0.6f, 0.8f, 0.1f), new Vector3(0.4f, 0.06f, 0.3f), blanco, n: "ListaNominal");
            Formas.Caja(t, Plano.MesaCentro + new Vector3(0.7f, 0.82f, 0.05f), new Vector3(0.3f, 0.1f, 0.22f), Formas.Mat(Formas.Hex("#C8E6C9")), n: "Boletas");
            Formas.Cilindro(t, Plano.MesaCentro + new Vector3(1.2f, 0.82f, -0.1f), new Vector3(0.07f, 0.05f, 0.07f), Formas.Mat(Formas.Hex("#4A148C")), n: "Tinta");
            foreach (var p in new[] { Plano.PuestoPresidente, Plano.PuestoSecretario }) Silla(t, p, 180);
            Silla(t, Plano.Escrutador1, 90);
            Silla(t, Plano.Escrutador2, 90);
            Silla(t, Plano.Representantes, -90);
            Silla(t, Plano.Representantes + new Vector3(0, 0, 1.2f), -90);

            // mamparas: mesita + mampara de cartón con tres paneles
            for (int i = 0; i < Plano.Mamparas.Length; i++)
            {
                var p = Plano.Mamparas[i] + new Vector3(0, 0, 0.6f);
                var m = Formas.Vacio($"Mampara_{i + 1}", t, p);
                Mesa(m, Vector3.zero, new Vector3(0.95f, 0.75f, 0.6f), metal, metal);
                var carton = Formas.Mat(Formas.Hex("#E9E4DA"), 0.15f);
                var rosa = Formas.Mat(Formas.Hex("#D6006E"), 0.2f);
                Formas.Caja(m, new Vector3(0, 1.08f, 0.29f), new Vector3(0.95f, 0.62f, 0.02f), carton);
                Formas.Caja(m, new Vector3(-0.47f, 1.08f, 0.02f), new Vector3(0.02f, 0.62f, 0.55f), carton);
                Formas.Caja(m, new Vector3(0.47f, 1.08f, 0.02f), new Vector3(0.02f, 0.62f, 0.55f), carton);
                Formas.Caja(m, new Vector3(0, 1.36f, 0.3f), new Vector3(0.95f, 0.06f, 0.025f), rosa);
                Mamparas[i] = m;
                Tambaleables.Add(m);
            }

            // urna transparente sobre su mesa
            Mesa(t, Plano.UrnaMesa, new Vector3(1.4f, 0.75f, 0.7f), madera, metal);
            Urna = new GameObject("Urna");
            Urna.transform.SetParent(t, false);
            Urna.transform.localPosition = Plano.UrnaMesa + new Vector3(0, 0.78f, 0);
            ConstruirUrna(Urna.transform);
            Tambaleables.Add(Urna.transform);


            // pupitres apilados a un lado
            var pupitre = Formas.Mat(Formas.Hex("#C9A86A"), 0.3f);
            for (int fx = 0; fx < 3; fx++)
                for (int fz = 0; fz < 5; fz++)
                {
                    var p = new Vector3(-11f + fx * 1.1f, 0, 13.4f + fz * 1.2f);
                    Formas.Caja(t, p + Vector3.up * 0.7f, new Vector3(0.7f, 0.04f, 0.5f), pupitre);
                    Formas.Caja(t, p + new Vector3(0, 0.35f, 0.2f), new Vector3(0.05f, 0.7f, 0.05f), metal);
                    Formas.Caja(t, p + new Vector3(0, 0.42f, -0.35f), new Vector3(0.5f, 0.04f, 0.4f), pupitre);
                }
            // bote de basura y garrafón
            Formas.Cilindro(t, new Vector3(-6.5f, 0.3f, 9.0f), new Vector3(0.4f, 0.3f, 0.4f), Formas.Mat(Formas.Hex("#2E7D32")));
            Formas.Cilindro(t, new Vector3(11.2f, 0.95f, 9.0f), new Vector3(0.3f, 0.25f, 0.3f), Formas.MatTransparente(new Color(0.5f, 0.75f, 1f, 0.5f)));
            Formas.Caja(t, new Vector3(11.2f, 0.35f, 9.0f), new Vector3(0.4f, 0.7f, 0.4f), metal);
        }

        void ConstruirUrna(Transform u)
        {
            var vidrio = Formas.MatTransparente(new Color(0.85f, 0.9f, 0.95f, 0.35f));
            Formas.Caja(u, new Vector3(0, 0.25f, 0), new Vector3(0.5f, 0.5f, 0.5f), vidrio, sombras: false);
            Formas.Caja(u, new Vector3(0, 0.51f, 0), new Vector3(0.52f, 0.04f, 0.52f), Formas.Mat(Formas.Hex("#5E5E5E")));
            Formas.Caja(u, new Vector3(0, 0.535f, 0), new Vector3(0.25f, 0.01f, 0.04f), Formas.Mat(Color.black));
            Formas.Caja(u, new Vector3(0, 0.15f, 0), new Vector3(0.42f, 0.25f, 0.42f), Formas.Mat(Formas.Hex("#E8F5E9")), n: "Boletas"); // votos adentro
            Formas.Caja(u, new Vector3(0, 0.3f, 0.252f), new Vector3(0.3f, 0.12f, 0.005f), Formas.Mat(Formas.Hex("#D6006E")), sombras: false);
        }

        void Mesa(Transform p, Vector3 centro, Vector3 tam, Material cubierta, Material patas)
        {
            Formas.Caja(p, centro + new Vector3(0, tam.y, 0), new Vector3(tam.x, 0.05f, tam.z), cubierta);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Formas.Caja(p, centro + new Vector3(sx * (tam.x / 2 - 0.06f), tam.y / 2, sz * (tam.z / 2 - 0.06f)), new Vector3(0.05f, tam.y, 0.05f), patas);
        }

        void Silla(Transform p, Vector3 pos, float rotY)
        {
            var s = Formas.Vacio("Silla", p, pos);
            s.localRotation = Quaternion.Euler(0, rotY, 0);
            var plastico = Formas.Mat(Formas.Hex("#3D5A80"), 0.4f);
            var metal = Formas.Mat(Metal, 0.5f, 0.6f);
            Formas.Caja(s, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.04f, 0.42f), plastico);
            Formas.Caja(s, new Vector3(0, 0.75f, -0.2f), new Vector3(0.45f, 0.5f, 0.04f), plastico);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Formas.Caja(s, new Vector3(sx * 0.19f, 0.22f, sz * 0.18f), new Vector3(0.03f, 0.45f, 0.03f), metal);
        }

        void Iluminacion(Transform t)
        {
            MatPaneles = Formas.MatEmisivo(Color.white, Color.white * 2.2f, compartido: false);
            var r = Plano.Salon;
            for (int i = 0; i < 3; i++)
            {
                float x = r.xMin + r.width * (i + 0.5f) / 3;
                for (int k = 0; k < 2; k++)
                {
                    float z = r.yMin + r.height * (k + 0.5f) / 2;
                    Formas.Caja(t, new Vector3(x, h() - 0.05f, z), new Vector3(1.2f, 0.05f, 0.3f), MatPaneles, sombras: false);
                }
                var luz = new GameObject("LuzSalon").AddComponent<Light>();
                luz.transform.SetParent(t, false);
                luz.transform.localPosition = new Vector3(x, h() - 0.4f, r.center.y);
                luz.type = LightType.Point;
                luz.range = 11;
                luz.intensity = 3.5f;
                luz.color = Formas.Hex("#FFF4E0");
                luz.shadows = i == 1 ? LightShadows.Soft : LightShadows.None;
                LucesInterior.Add(luz);
            }
            static float h() => Plano.AltoMuro;
        }

        // ================================================================== estacionamiento
        void Estacionamiento()
        {
            var t = Formas.Vacio("Estacionamiento", raiz);
            var r = Plano.Estacionamiento;
            var asfalto = Formas.MatUnico(Formas.Hex("#3A3B3F"), 0.18f);
            Mojables.Add(asfalto);
            Formas.Caja(t, new Vector3(r.center.x, 0.006f, r.center.y), new Vector3(r.width, 0.06f, r.height), asfalto, sombras: false);
            var blanco = Formas.Mat(Blanco, 0.3f);
            for (int i = 0; i <= 7; i++)
            {
                float x = 35.5f - 1.55f + i * 3.1f;
                Formas.Caja(t, new Vector3(x, 0.04f, -6.5f), new Vector3(0.1f, 0.01f, 5f), blanco, sombras: false);
                Formas.Caja(t, new Vector3(x, 0.04f, 6.5f), new Vector3(0.1f, 0.01f, 5f), blanco, sombras: false);
            }
            // topes de llanta
            for (int i = 0; i < Plano.Cajones; i++)
            {
                var c = Plano.Cajon(i);
                Formas.Caja(t, c + new Vector3(0, 0.07f, c.z > 0 ? 2.2f : -2.2f), new Vector3(1.6f, 0.14f, 0.2f), Formas.Mat(Formas.Hex("#E2B53A")));
            }
            Formas.Letrero(t, "E", new Vector3(36, 0.06f, 0), Quaternion.Euler(90, 0, 0), 12, new Color(1, 1, 1, 0.8f), 3);
        }

        // ================================================================== vegetación, faroles, horizonte
        void Vegetacion()
        {
            var t = Formas.Vacio("Arboles", raiz);
            var lugares = new List<Vector3>();
            for (float x = -66; x <= 66; x += 11) { lugares.Add(new Vector3(x + 3, 0, -13.4f + (x > 30 ? 0 : 0))); lugares.Add(new Vector3(x - 2, 0, -27.0f)); }
            lugares.AddRange(new[] { new Vector3(-24, 0, -10), new Vector3(-28, 0, 26), new Vector3(-6, 0, 26), new Vector3(12, 0, 26),
                                     new Vector3(30, 0, 22), new Vector3(52, 0, 22), new Vector3(52, 0, -11), new Vector3(28, 0, -3) });
            for (int i = 0; i < 40; i++)
                lugares.Add(new Vector3((float)(azar.NextDouble() * 200 - 100), 0, i % 2 == 0 ? 36 + (float)azar.NextDouble() * 40 : -46 - (float)azar.NextDouble() * 40));
            foreach (var p in lugares)
            {
                // no plantar en el portón, el paso peatonal ni frente al portón vehicular
                if (p.z < -12 && p.z > -14.5f && (Mathf.Abs(p.x - 2) < 4 || Mathf.Abs(p.x - 43.5f) < 6)) continue;
                if (p.z < -26 && p.z > -28 && Mathf.Abs(p.x - 2) < 4) continue;
                Arbol(t, p, 0.8f + (float)azar.NextDouble() * 0.6f);
            }
        }

        void Arbol(Transform p, Vector3 pos, float s)
        {
            var a = Formas.Vacio("Arbol", p, pos);
            Formas.Cilindro(a, new Vector3(0, 1.4f * s, 0), new Vector3(0.28f, 1.4f, 0.28f) * s, Formas.Mat(Formas.Hex("#6B4A2F"), 0.1f));
            var copa = Formas.Vacio("Copa", a, new Vector3(0, 3.2f * s, 0));
            var verde = Formas.Variar(Formas.Hex("#4E7D3A"), azar, 0.07f);
            for (int i = 0; i < 4; i++)
            {
                var off = new Vector3((float)azar.NextDouble() - 0.5f, (float)azar.NextDouble() * 0.8f, (float)azar.NextDouble() - 0.5f) * 1.6f * s;
                Formas.Esfera(copa, off, Vector3.one * (2.0f + (float)azar.NextDouble()) * s, Formas.Mat(Formas.Variar(verde, azar, 0.04f), 0.05f));
            }
            Tambaleables.Add(copa);
        }

        void Faroles()
        {
            var t = Formas.Vacio("Faroles", raiz);
            MatFocosCalle = Formas.MatEmisivo(Formas.Hex("#FFE7B0"), Color.black, compartido: false);
            var poste = Formas.Mat(Formas.Hex("#4A4F55"), 0.4f, 0.6f);
            void Farol(Vector3 pos, float rotY, float alto)
            {
                var f = Formas.Vacio("Farol", t, pos);
                f.localRotation = Quaternion.Euler(0, rotY, 0);
                Formas.Cilindro(f, new Vector3(0, alto / 2, 0), new Vector3(0.12f, alto / 2, 0.12f), poste);
                Formas.Caja(f, new Vector3(0, alto, 0.7f), new Vector3(0.08f, 0.08f, 1.4f), poste);
                Formas.Caja(f, new Vector3(0, alto - 0.08f, 1.35f), new Vector3(0.35f, 0.1f, 0.5f), MatFocosCalle, sombras: false);
                var l = new GameObject("Luz").AddComponent<Light>();
                l.transform.SetParent(f, false);
                l.transform.localPosition = new Vector3(0, alto - 0.3f, 1.35f);
                l.type = LightType.Point;
                l.range = 16;
                l.intensity = 0;
                l.color = Formas.Hex("#FFD89A");
                LucesCalle.Add(l);
                Tambaleables.Add(f);
            }
            for (float x = -60; x <= 60; x += 20) Farol(new Vector3(x, 0, -15.6f), 180, 6.5f);
            for (float x = -50; x <= 60; x += 25) Farol(new Vector3(x, 0, -24.4f), 0, 6.5f);
            Farol(new Vector3(-6, 0, 3.5f), 90, 5f);
            Farol(new Vector3(30, 0, 0), -90, 5f);
        }

        void Horizonte()
        {
            // cerros lejanos (Guadalajara está rodeada de sierras)
            var t = Formas.Vacio("Horizonte", raiz);
            for (int i = 0; i < 14; i++)
            {
                float ang = i / 14f * Mathf.PI * 2;
                var p = new Vector3(Mathf.Cos(ang) * 210, -8, Mathf.Sin(ang) * 210);
                float s = 60 + (float)azar.NextDouble() * 60;
                Formas.Esfera(t, p, new Vector3(s, s * 0.35f, s * 0.6f), Formas.Mat(Formas.Variar(Formas.Hex("#5F7A5A"), azar, 0.05f), 0.02f),
                    Quaternion.Euler(0, -ang * Mathf.Rad2Deg, 0), sombras: false);
            }
            // agua de la inundación (calle, banquetas y patio); queda escondida bajo el piso
            Agua = Formas.Caja(t, new Vector3(5, -0.3f, -14), new Vector3(160, 0.02f, 34),
                Formas.MatTransparente(new Color(0.33f, 0.4f, 0.36f, 0.6f), 0.97f), n: "Inundacion", sombras: false).transform;
        }
    }
}
