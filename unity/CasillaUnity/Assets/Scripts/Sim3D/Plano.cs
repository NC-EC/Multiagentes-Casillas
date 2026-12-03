// Plano del lugar (metros, Y arriba) y rutas a pie. Una sola fuente de coordenadas para el
// escenario, los personajes y los vehículos.
//
//   z = 30  ┌──────────────── barda de la escuela ─────────────────────────┐
//           │  otros salones        ┌──── SALÓN (casilla) ────┐            │
//           │                       │ mamparas (1 a 5)        │  dirección │
//   z = 8   │                       └──────────────puerta─────┘            │
//           │  cancha / punto de      fila en el patio →       │ estacio-  │
//           │  reunión                                         │ namiento  │
//   z = -14 └──────── portón peatonal ───────────────── portón vehicular ──┘
//   z = -20   ═══════════════════════ calle ═══════════════════════════════
//   z = -36   casas
using System.Collections.Generic;
using UnityEngine;

namespace Casilla.Sim3D
{
    public enum Zona { Calle, Patio, Salon }

    public static class Plano
    {
        // ------------------------------------------------------------------ áreas (x, z, ancho, largo)
        public static readonly Rect Salon = new(-12f, 8f, 24f, 12f);
        public static readonly Rect Escuela = new(-32f, -14f, 90f, 44f);
        public static readonly Rect Estacionamiento = new(32f, -14f, 26f, 26f);
        public const float AltoMuro = 3.4f;
        public const float PuertaX0 = 6.0f, PuertaX1 = 7.8f;   // hueco de la puerta en el muro sur (z = 8)
        public const float PortonPeatonalX0 = 0f, PortonPeatonalX1 = 4f;
        public const float PortonVehicularX0 = 40f, PortonVehicularX1 = 47f;

        // calle: carril hacia +x en z = -18, hacia -x en z = -22
        public const float CalleZ = -20f, CarrilEste = -18f, CarrilOeste = -22f;
        public const float BanquetaNorteZ = -15.4f, BanquetaSurZ = -25f;
        public const float LimiteX = 75f;

        // ------------------------------------------------------------------ puntos de paso
        public static readonly Vector3 PortonFuera = new(2f, 0, -15.3f);
        public static readonly Vector3 PortonDentro = new(2f, 0, -12.4f);
        public static readonly Vector3 PuertaFilaFuera = new(7.3f, 0, 6.6f);   // se entra por el lado este de la puerta
        public static readonly Vector3 PuertaFilaDentro = new(7.3f, 0, 9.1f);
        public static readonly Vector3 PuertaSalidaDentro = new(6.4f, 0, 9.3f); // y se sale por el oeste
        public static readonly Vector3 PuertaSalidaFuera = new(6.4f, 0, 6.6f);
        public static readonly Vector3 PortonVehicular = new(43.5f, 0, -14f);

        // ------------------------------------------------------------------ lugares del contrato
        public static readonly Vector3 MesaElector = new(3.2f, 0, 12.0f);       // el elector frente a la mesa
        public static readonly Vector3 MesaCentro = new(3.2f, 0, 13.0f);
        public static readonly Vector3 PuestoPresidente = new(2.6f, 0, 13.95f);
        public static readonly Vector3 PuestoSecretario = new(3.9f, 0, 13.95f);
        public static readonly Vector3 ApoyoMesa = new(1.2f, 0, 13.9f);          // escrutador que ayuda en la mesa
        public static readonly Vector3[] Mamparas = { new(-1.2f, 0, 17.0f), new(1.2f, 0, 17.0f), new(-3.6f, 0, 17.0f), new(3.6f, 0, 17.0f), new(6.0f, 0, 17.0f) };
        public static Vector3 Mampara1 => Mamparas[0];
        public static Vector3 Mampara2 => Mamparas[1];
        /// <summary>Lugar del elector frente a "mampara_N" (N empieza en 1).</summary>
        public static Vector3 Mampara(int n) => Mamparas[Mathf.Clamp(n - 1, 0, Mamparas.Length - 1)];
        public static readonly Vector3 UrnaElector = new(-4.2f, 0, 11.75f);
        public static readonly Vector3 UrnaMesa = new(-4.2f, 0, 12.5f);
        public static readonly Vector3 Escrutador1 = new(-5.7f, 0, 12.3f);
        public static readonly Vector3 Escrutador2 = new(-5.7f, 0, 13.4f);
        public static readonly Vector3 Representantes = new(9.7f, 0, 13.4f);    // el segundo, 1.2 m al norte
        public static readonly Vector3 ReunionSismo = new(-20f, 0, -3f);        // cancha
        public static readonly Vector3 ReunionRobo = new(9.6f, 0, 18.2f);       // esquina del salón lejos de la urna
        public static readonly Vector3 ReunionInundacion = new(-9.6f, 0, 10.4f);

        // Fila: primero dentro del salón (hasta la puerta) y luego serpentea en el patio.
        public static readonly Vector3[] FilaDentro = { new(3.2f, 0, 11.1f), new(7.3f, 0, 11.1f), new(7.3f, 0, 8.3f) };
        public static readonly Vector3[] FilaFuera =
        {
            new(7.3f, 0, 5.8f), new(-9f, 0, 5.8f), new(-9f, 0, 1.6f), new(15f, 0, 1.6f),
            new(15f, 0, -2.8f), new(-9f, 0, -2.8f), new(-9f, 0, -7.2f), new(15f, 0, -7.2f), new(15f, 0, -11f), new(-9f, 0, -11f)
        };
        public const float SeparacionFila = 0.8f;

        // Estacionamiento: 2 hileras de 7 cajones; el pasillo va en z = 0.
        public const float PasilloZ = 0f;
        public static Vector3 Cajon(int i)
        {
            int fila = i / 7, col = i % 7;
            return new Vector3(35.5f + col * 3.1f, 0, fila == 0 ? -6.5f : 6.5f);
        }
        public const int Cajones = 14;

        // Casas al otro lado de la calle (frente de cada puerta)
        public static readonly float[] CasasX = { -54f, -38f, -22f, -6f, 10f, 26f, 42f, 58f };
        public static Vector3 PuertaCasa(int i) => new(CasasX[i % CasasX.Length] - 2.7f, 0, -30.6f);

        // obstáculos (x0, z0, x1, z1) para rodear con las rutas
        static readonly Rect[] ObstaculosSalon =
        {
            Rect.MinMaxRect(1.4f, 12.4f, 5.0f, 13.6f),     // mesa directiva
            Rect.MinMaxRect(-5.1f, 12.05f, -3.3f, 12.95f), // mesa de la urna
            Rect.MinMaxRect(-4.4f, 17.25f, 6.8f, 18.2f),   // mamparas
            Rect.MinMaxRect(-11.6f, 12.6f, -8.2f, 19.6f),  // pupitres
        };
        static readonly Rect[] ObstaculosPatio =
        {
            Rect.MinMaxRect(-12.6f, 7.4f, 12.6f, 20.6f),   // edificio del salón
            Rect.MinMaxRect(-30f, 9.5f, -15f, 22.5f),      // otros salones
            Rect.MinMaxRect(15.5f, 17.5f, 28.5f, 26.5f),   // dirección
        };

        // ------------------------------------------------------------------ consultas
        public static Zona ZonaDe(Vector3 p)
        {
            if (Salon.Contains(new Vector2(p.x, p.z))) return Zona.Salon;
            if (Escuela.Contains(new Vector2(p.x, p.z))) return Zona.Patio;
            return Zona.Calle;
        }

        public static bool Afuera(Vector3 p) => ZonaDe(p) != Zona.Salon;

        /// <summary>Altura de la superficie donde se para alguien (banqueta, piso del salón, patio, calle).</summary>
        public static float AlturaPiso(Vector3 p)
        {
            if ((p.z > -16f && p.z < -14.1f) || (p.z > -26f && p.z < -24f)) return 0.14f;
            switch (ZonaDe(p))
            {
                case Zona.Salon: return 0.05f;
                case Zona.Patio: return 0.035f;
                default: return p.z > -24f && p.z < -16f ? 0.02f : -0.01f;
            }
        }

        /// <summary>Lugar en la fila. Los primeros 'interior' caben en el salón, repartidos a lo largo del tramo interior.</summary>
        public static Vector3 PosicionFila(int idx, int interior, out Vector3 mirarHacia)
        {
            interior = Mathf.Max(interior, 1);
            if (idx < interior)
            {
                float paso = Mathf.Min(Largo(FilaDentro) / interior, SeparacionFila + 0.1f);
                return SobrePolilinea(FilaDentro, idx * paso, out mirarHacia);
            }
            return SobrePolilinea(FilaFuera, (idx - interior) * SeparacionFila, out mirarHacia);
        }

        static float Largo(Vector3[] pts)
        {
            float l = 0;
            for (int i = 1; i < pts.Length; i++) l += Vector3.Distance(pts[i - 1], pts[i]);
            return l;
        }

        static Vector3 SobrePolilinea(Vector3[] pts, float d, out Vector3 mirarHacia)
        {
            for (int i = 1; i < pts.Length; i++)
            {
                float l = Vector3.Distance(pts[i - 1], pts[i]);
                if (d <= l)
                {
                    mirarHacia = (pts[i - 1] - pts[i]).normalized;  // de cara al frente de la fila
                    return Vector3.Lerp(pts[i - 1], pts[i], d / l);
                }
                d -= l;
            }
            int n = pts.Length;
            mirarHacia = (pts[n - 2] - pts[n - 1]).normalized;
            return pts[n - 1] + (pts[n - 1] - pts[n - 2]).normalized * d;
        }

        /// <summary>Ruta a pie de 'a' a 'b' pasando por el portón y la puerta, rodeando muebles y edificios.</summary>
        public static List<Vector3> Ruta(Vector3 a, Vector3 b)
        {
            var pts = new List<Vector3> { a };
            Zona za = ZonaDe(a), zb = ZonaDe(b);
            bool aSur = a.z < -23.5f, bSur = b.z < -23.5f;

            if (za == Zona.Salon && zb != Zona.Salon)
            {
                pts.Add(PuertaSalidaDentro); pts.Add(PuertaSalidaFuera);
                za = Zona.Patio;
            }
            if (za == Zona.Calle && zb != Zona.Calle)
            {
                if (aSur) { pts.Add(new Vector3(a.x, 0, BanquetaSurZ)); pts.Add(new Vector3(a.x, 0, BanquetaNorteZ)); }
                else if (a.z > BanquetaNorteZ + 0.6f || a.z < BanquetaNorteZ - 0.6f) pts.Add(new Vector3(a.x, 0, BanquetaNorteZ));
                pts.Add(PortonFuera); pts.Add(PortonDentro);
                za = Zona.Patio;
            }
            if (za == Zona.Patio && zb == Zona.Calle)
            {
                pts.Add(PortonDentro); pts.Add(PortonFuera);
                if (bSur) { pts.Add(new Vector3(b.x, 0, BanquetaNorteZ)); pts.Add(new Vector3(b.x, 0, BanquetaSurZ)); }
                else pts.Add(new Vector3(b.x, 0, BanquetaNorteZ));
            }
            else if (za == Zona.Patio && zb == Zona.Salon)
            {
                pts.Add(PuertaFilaFuera); pts.Add(PuertaFilaDentro);
            }
            else if (za == Zona.Calle && zb == Zona.Calle && aSur != bSur)
            {
                pts.Add(new Vector3(a.x, 0, aSur ? BanquetaSurZ : BanquetaNorteZ));
                pts.Add(new Vector3(a.x, 0, aSur ? BanquetaNorteZ : BanquetaSurZ));
            }
            pts.Add(b);

            // rodear obstáculos tramo por tramo
            var final = new List<Vector3> { pts[0] };
            for (int i = 1; i < pts.Count; i++) Rodear(final, pts[i - 1], pts[i], 0);
            return final;
        }

        static void Rodear(List<Vector3> salida, Vector3 p, Vector3 q, int profundidad)
        {
            var obstaculos = ZonaDe((p + q) / 2) == Zona.Salon ? ObstaculosSalon : ObstaculosPatio;
            foreach (var r0 in obstaculos)
            {
                var r = Rect.MinMaxRect(r0.xMin - 0.35f, r0.yMin - 0.35f, r0.xMax + 0.35f, r0.yMax + 0.35f);
                if (profundidad > 2 || Dentro(r, p) || Dentro(r, q) || !Cruza(r, p, q)) continue;
                // la esquina que deja libres ambos tramos y da el camino más corto
                Vector3 mejor = Vector3.zero;
                float mejorLargo = float.MaxValue;
                foreach (var c in Esquinas(r, p.y))
                {
                    if (Cruza(r, p, c) || Cruza(r, c, q)) continue;
                    float l = Vector3.Distance(p, c) + Vector3.Distance(c, q);
                    if (l < mejorLargo) { mejorLargo = l; mejor = c; }
                }
                if (mejorLargo == float.MaxValue)
                {
                    // ninguna esquina sola sirve: dos esquinas contiguas
                    var es = Esquinas(r, p.y);
                    for (int i = 0; i < 4; i++)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var c1 = es[i];
                            var c2 = es[(i + s + 4) % 4];
                            if (Cruza(r, p, c1) || Cruza(r, c2, q)) continue;
                            float l = Vector3.Distance(p, c1) + Vector3.Distance(c1, c2) + Vector3.Distance(c2, q);
                            if (l < mejorLargo) { mejorLargo = l; mejor = c1; }
                        }
                    if (mejorLargo == float.MaxValue) continue;
                }
                Rodear(salida, p, mejor, profundidad + 1);
                Rodear(salida, mejor, q, profundidad + 1);
                return;
            }
            salida.Add(q);
        }

        static bool Dentro(Rect r, Vector3 p) => r.Contains(new Vector2(p.x, p.z));

        static Vector3[] Esquinas(Rect r, float y) => new[]
        {
            new Vector3(r.xMin - 0.05f, y, r.yMin - 0.05f), new Vector3(r.xMax + 0.05f, y, r.yMin - 0.05f),
            new Vector3(r.xMax + 0.05f, y, r.yMax + 0.05f), new Vector3(r.xMin - 0.05f, y, r.yMax + 0.05f),
        };

        /// <summary>¿El segmento p-q atraviesa el rectángulo? (recorte de Liang-Barsky en XZ)</summary>
        static bool Cruza(Rect r, Vector3 p, Vector3 q)
        {
            float t0 = 0, t1 = 1, dx = q.x - p.x, dz = q.z - p.z;
            bool Recorta(float den, float num)
            {
                if (Mathf.Abs(den) < 1e-6f) return num >= 0;
                float t = num / den;
                if (den < 0) { if (t > t1) return false; if (t > t0) t0 = t; }
                else { if (t < t0) return false; if (t < t1) t1 = t; }
                return true;
            }
            if (!Recorta(-dx, p.x - r.xMin)) return false;
            if (!Recorta(dx, r.xMax - p.x)) return false;
            if (!Recorta(-dz, p.z - r.yMin)) return false;
            if (!Recorta(dz, r.yMax - p.z)) return false;
            return t1 - t0 > 1e-4f;
        }
    }
}
