// Vehículo de figuras simples (carrocería, cabina, llantas, faros) que sigue una ruta de puntos.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casilla.Sim3D
{
    public enum TipoVehiculo { Sedan, Pickup, Combi, Ambulancia, Camioneta, Perifoneo, Oficial }

    public class Vehiculo : MonoBehaviour
    {
        public TipoVehiculo Tipo;
        public float Factor = 1;
        public bool Torreta;              // luces rojas/azules (ambulancia)
        public float Rebote;              // bocinas del perifoneo
        public bool Avanzando => ruta != null && idx < ruta.Count;

        readonly List<Transform> ruedas = new();
        Material faros, calaveras, torretaRoja, torretaAzul;
        Light luzFaros;
        Transform bocinas;
        List<Vector3> ruta;
        int idx;
        float vel, velActual;
        Action alLlegar;

        static readonly string[] Colores = { "#C0392B", "#F4F4F4", "#2C3E50", "#7F8C8D", "#1F618D", "#D4AC0D", "#117A65", "#6C3483", "#BDC3C7", "#212121" };

        public static Color ColorAzar(System.Random r) => Formas.Hex(Colores[r.Next(Colores.Length)]);

        public static Vehiculo Crear(Transform padre, TipoVehiculo tipo, Color color, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject(tipo.ToString());
            go.transform.SetParent(padre, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var v = go.AddComponent<Vehiculo>();
            v.Tipo = tipo;
            v.Construir(color);
            return v;
        }

        void Construir(Color color)
        {
            var t = transform;
            var pintura = Formas.Mat(color, 0.75f, 0.3f);
            var vidrio = Formas.Mat(Formas.Hex("#1E2A33"), 0.95f, 0.1f);
            var negro = Formas.Mat(Formas.Hex("#1A1A1A"), 0.3f);
            faros = Formas.MatEmisivo(Formas.Hex("#FFFBE6"), Color.black, compartido: false);
            calaveras = Formas.MatEmisivo(Formas.Hex("#7A0A0A"), Formas.Hex("#FF2020") * 0.4f, compartido: false);
            float largo = 4.4f, ancho = 1.8f;

            switch (Tipo)
            {
                case TipoVehiculo.Combi:
                case TipoVehiculo.Ambulancia:
                    largo = 4.9f; ancho = 1.95f;
                    Formas.Caja(t, new Vector3(0, 1.2f, 0), new Vector3(ancho, 1.7f, largo), pintura);
                    Formas.Caja(t, new Vector3(0, 1.55f, 0.25f), new Vector3(ancho + 0.02f, 0.5f, largo - 1.2f), vidrio);
                    Formas.Caja(t, new Vector3(0, 1.5f, largo / 2 - 0.05f), new Vector3(ancho - 0.2f, 0.6f, 0.12f), vidrio);
                    if (Tipo == TipoVehiculo.Ambulancia)
                    {
                        var rojo = Formas.Mat(Formas.Hex("#D32F2F"), 0.5f);
                        Formas.Caja(t, new Vector3(0, 0.95f, 0), new Vector3(ancho + 0.03f, 0.22f, largo + 0.02f), rojo);
                        Formas.Caja(t, new Vector3(0.99f, 1.25f, -0.9f), new Vector3(0.02f, 0.6f, 0.18f), rojo);
                        Formas.Caja(t, new Vector3(0.99f, 1.25f, -0.9f), new Vector3(0.02f, 0.18f, 0.6f), rojo);
                        torretaRoja = Formas.MatEmisivo(Formas.Hex("#B71C1C"), Color.black, compartido: false);
                        torretaAzul = Formas.MatEmisivo(Formas.Hex("#0D47A1"), Color.black, compartido: false);
                        Formas.Caja(t, new Vector3(-0.4f, 2.12f, 1.6f), new Vector3(0.6f, 0.14f, 0.25f), torretaRoja);
                        Formas.Caja(t, new Vector3(0.4f, 2.12f, 1.6f), new Vector3(0.6f, 0.14f, 0.25f), torretaAzul);
                        Formas.Letrero(t, "AMBULANCIA", new Vector3(0, 1.1f, largo / 2 + 0.02f), Quaternion.Euler(0, 180, 0), 2.2f, Formas.Hex("#D32F2F"), 1.8f);
                    }
                    break;
                case TipoVehiculo.Pickup:
                case TipoVehiculo.Oficial:
                    largo = 5.0f;
                    Formas.Caja(t, new Vector3(0, 0.7f, 0), new Vector3(ancho, 0.6f, largo), pintura);
                    Formas.Caja(t, new Vector3(0, 1.3f, 0.6f), new Vector3(ancho - 0.1f, 0.65f, 1.6f), vidrio);
                    Formas.Caja(t, new Vector3(0, 1.66f, 0.6f), new Vector3(ancho - 0.08f, 0.08f, 1.5f), pintura);
                    foreach (float x in new[] { -ancho / 2 + 0.05f, ancho / 2 - 0.05f })
                        Formas.Caja(t, new Vector3(x, 1.15f, -1.3f), new Vector3(0.08f, 0.35f, 2.2f), pintura);
                    Formas.Caja(t, new Vector3(0, 1.15f, -largo / 2 + 0.05f), new Vector3(ancho, 0.35f, 0.08f), pintura);
                    if (Tipo == TipoVehiculo.Oficial)
                        Formas.Caja(t, new Vector3(0.91f, 0.75f, 0.2f), new Vector3(0.02f, 0.3f, 1.2f), Formas.Mat(Formas.Hex("#D6006E")));
                    break;
                case TipoVehiculo.Camioneta:
                    largo = 4.7f; ancho = 1.9f;
                    Formas.Caja(t, new Vector3(0, 0.85f, 0), new Vector3(ancho, 0.8f, largo), pintura);
                    Formas.Caja(t, new Vector3(0, 1.55f, -0.3f), new Vector3(ancho - 0.1f, 0.65f, 3.2f), vidrio);
                    Formas.Caja(t, new Vector3(0, 1.91f, -0.3f), new Vector3(ancho - 0.08f, 0.08f, 3.1f), pintura);
                    break;
                default: // Sedan, Perifoneo
                    Formas.Caja(t, new Vector3(0, 0.62f, 0), new Vector3(ancho, 0.55f, largo), pintura);
                    Formas.Caja(t, new Vector3(0, 1.12f, -0.25f), new Vector3(ancho - 0.18f, 0.5f, 2.2f), vidrio);
                    Formas.Caja(t, new Vector3(0, 1.4f, -0.25f), new Vector3(ancho - 0.16f, 0.07f, 2.0f), pintura);
                    if (Tipo == TipoVehiculo.Perifoneo)
                    {
                        bocinas = Formas.Vacio("Bocinas", t, new Vector3(0, 1.5f, -0.2f));
                        var gris = Formas.Mat(Formas.Hex("#CFCFCF"), 0.6f, 0.4f);
                        Formas.Caja(bocinas, new Vector3(0, 0, 0), new Vector3(1.2f, 0.06f, 1.4f), Formas.Mat(Formas.Hex("#333333")));
                        Formas.Cilindro(bocinas, new Vector3(-0.35f, 0.18f, 0.3f), new Vector3(0.32f, 0.22f, 0.32f), gris, Quaternion.Euler(80, 0, 0));
                        Formas.Cilindro(bocinas, new Vector3(0.35f, 0.18f, -0.3f), new Vector3(0.32f, 0.22f, 0.32f), gris, Quaternion.Euler(-80, 0, 0));
                        Formas.Caja(bocinas, new Vector3(0, 0.45f, 0), new Vector3(0.05f, 0.6f, 1.6f), Formas.Mat(Formas.Hex("#F2C14E")));
                        Formas.Letrero(bocinas, "¡VOTA!", new Vector3(0.04f, 0.45f, 0), Quaternion.Euler(0, -90, 0), 2.6f, Formas.Hex("#7A1F1F"), 1.6f);
                        Formas.Letrero(bocinas, "¡VOTA!", new Vector3(-0.04f, 0.45f, 0), Quaternion.Euler(0, 90, 0), 2.6f, Formas.Hex("#7A1F1F"), 1.6f);
                    }
                    break;
            }
            // defensas, faros, calaveras
            Formas.Caja(t, new Vector3(0, 0.42f, largo / 2), new Vector3(ancho, 0.18f, 0.12f), negro);
            Formas.Caja(t, new Vector3(0, 0.42f, -largo / 2), new Vector3(ancho, 0.18f, 0.12f), negro);
            foreach (float x in new[] { -ancho / 2 + 0.3f, ancho / 2 - 0.3f })
            {
                Formas.Caja(t, new Vector3(x, 0.72f, largo / 2 + 0.01f), new Vector3(0.36f, 0.14f, 0.04f), faros, sombras: false);
                Formas.Caja(t, new Vector3(x, 0.75f, -largo / 2 - 0.01f), new Vector3(0.3f, 0.14f, 0.04f), calaveras, sombras: false);
            }
            // llantas con rin
            var rin = Formas.Mat(Formas.Hex("#B0B0B0"), 0.7f, 0.8f);
            foreach (float x in new[] { -ancho / 2 + 0.05f, ancho / 2 - 0.05f })
                foreach (float z in new[] { largo / 2 - 0.95f, -largo / 2 + 0.95f })
                {
                    var eje = Formas.Vacio("Rueda", t, new Vector3(x, 0.34f, z));
                    Formas.Cilindro(eje, Vector3.zero, new Vector3(0.68f, 0.12f, 0.68f), negro, Quaternion.Euler(0, 0, 90));
                    Formas.Cilindro(eje, new Vector3(Mathf.Sign(x) * 0.02f, 0, 0), new Vector3(0.36f, 0.122f, 0.36f), rin, Quaternion.Euler(0, 0, 90));
                    Formas.Caja(eje, new Vector3(Mathf.Sign(x) * 0.125f, 0, 0), new Vector3(0.01f, 0.5f, 0.08f), negro, sombras: false); // para ver que gira
                    ruedas.Add(eje);
                }
            luzFaros = new GameObject("Faros").AddComponent<Light>();
            luzFaros.transform.SetParent(t, false);
            luzFaros.transform.localPosition = new Vector3(0, 0.8f, largo / 2 + 0.3f);
            luzFaros.transform.localRotation = Quaternion.Euler(12, 0, 0);
            luzFaros.type = LightType.Spot;
            luzFaros.spotAngle = 70;
            luzFaros.range = 18;
            luzFaros.intensity = 0;
            luzFaros.color = Formas.Hex("#FFF4D6");
        }

        public void Luces(bool encendidas)
        {
            Formas.PonerEmision(faros, encendidas ? Formas.Hex("#FFF4D6") * 3f : Color.black);
            Formas.PonerEmision(calaveras, Formas.Hex("#FF2020") * (encendidas ? 1.6f : 0.4f));
            luzFaros.intensity = encendidas ? 6 : 0;
        }

        /// <summary>Sigue los puntos a 'velocidad' m/s (por el factor de la simulación) y llama a alTerminar al llegar.</summary>
        public void Conducir(List<Vector3> puntos, float velocidad, Action alTerminar = null)
        {
            ruta = puntos;
            idx = 0;
            vel = velocidad;
            alLlegar = alTerminar;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Torreta && torretaRoja != null)
            {
                bool f = Mathf.Repeat(Time.time * 3, 1) < 0.5f;
                Formas.PonerEmision(torretaRoja, f ? Formas.Hex("#FF1A1A") * 6 : Color.black);
                Formas.PonerEmision(torretaAzul, f ? Color.black : Formas.Hex("#1A6BFF") * 6);
            }
            if (bocinas != null) bocinas.localScale = Vector3.one * (1 + Mathf.Abs(Mathf.Sin(Time.time * 12)) * 0.06f * Rebote);

            velActual = 0;
            if (Avanzando)
            {
                var pos = transform.position;
                var obj = ruta[idx];
                var d = obj - pos;
                d.y = 0;
                float dist = d.magnitude;
                float restante = dist;
                for (int i = idx + 1; i < ruta.Count; i++) restante += Vector3.Distance(ruta[i - 1], ruta[i]);
                float v = Mathf.Min(vel * Factor, 4 + restante * 1.5f);  // frena al llegar
                if (idx + 1 < ruta.Count && dist < 6)
                {
                    // frena en las vueltas
                    var siguiente = ruta[idx + 1] - obj;
                    float ang = Vector3.Angle(d, siguiente);
                    v = Mathf.Min(v, Mathf.Lerp(vel * Factor, 3.5f * Mathf.Sqrt(Factor), ang / 90f));
                }
                float paso = v * dt;
                if (dist <= paso || dist < 0.05f)
                {
                    transform.position = new Vector3(obj.x, pos.y, obj.z);
                    idx++;
                    if (!Avanzando && alLlegar != null) { var a = alLlegar; alLlegar = null; a(); }
                }
                else
                {
                    transform.position = pos + d / dist * paso;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * Mathf.Clamp(v * 0.9f, 2, 10));
                }
                velActual = v;
            }
            foreach (var r in ruedas) r.Rotate(Vector3.right, velActual * dt / 0.34f * Mathf.Rad2Deg, Space.Self);
        }
    }
}
