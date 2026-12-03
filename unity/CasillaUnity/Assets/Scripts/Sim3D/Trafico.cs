// Tráfico de la calle y estacionamiento de la escuela. Es pura ambientación: los electores que
// "llegan en coche" siguen siendo los mismos agentes del cerebro; aquí solo se dibuja el coche.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casilla.Sim3D
{
    public class Trafico : MonoBehaviour
    {
        public float Factor = 1;          // lo pone el arranque según la velocidad de la simulación
        public bool DeNoche;
        public float Densidad = 1;        // baja con lluvia fuerte o inundación

        readonly System.Random azar = new(77);
        readonly Vehiculo[] cajones = new Vehiculo[Plano.Cajones];
        readonly bool[] reservado = new bool[Plano.Cajones];
        readonly List<Vehiculo> todos = new();
        Transform raiz;
        float siguienteAuto;
        public Vehiculo Oficial { get; private set; }

        public const int CajonOficial = 0;

        void Awake() => raiz = Formas.Vacio("Vehiculos", transform);

        /// <summary>Coches estacionados desde temprano: el de los funcionarios (oficial) y un par más.</summary>
        public void Reiniciar()
        {
            foreach (var v in todos) if (v != null) Destroy(v.gameObject);
            todos.Clear();
            for (int i = 0; i < Plano.Cajones; i++) { cajones[i] = null; reservado[i] = false; }
            Oficial = Estacionar(CajonOficial, TipoVehiculo.Oficial, Color.white);
            foreach (int i in new[] { 7, 8, 2 }) Estacionar(i, azar.NextDouble() < 0.5 ? TipoVehiculo.Sedan : TipoVehiculo.Pickup, Vehiculo.ColorAzar(azar));
            siguienteAuto = 0;
        }

        Vehiculo Estacionar(int i, TipoVehiculo tipo, Color c)
        {
            var p = Plano.Cajon(i);
            var v = Vehiculo.Crear(raiz, tipo, c, p, Quaternion.LookRotation(p.z < 0 ? Vector3.back : Vector3.forward));
            cajones[i] = v;
            reservado[i] = true;
            todos.Add(v);
            return v;
        }

        void Update()
        {
            foreach (var v in todos) if (v != null) { v.Factor = Mathf.Min(Factor, 4f); }
            // tráfico de paso: menos de noche y con mal clima
            siguienteAuto -= Time.deltaTime * Mathf.Min(Factor, 3f) * Densidad * (DeNoche ? 0.4f : 1f);
            if (siguienteAuto <= 0)
            {
                siguienteAuto = 3f + (float)azar.NextDouble() * 6f;
                DePaso();
            }
            if (Time.frameCount % 30 == 0) todos.RemoveAll(v => v == null);
        }

        void DePaso()
        {
            bool haciaEste = azar.NextDouble() < 0.5;
            float z = haciaEste ? Plano.CarrilEste : Plano.CarrilOeste;
            float x0 = haciaEste ? -Plano.LimiteX : Plano.LimiteX;
            var tipos = new[] { TipoVehiculo.Sedan, TipoVehiculo.Sedan, TipoVehiculo.Pickup, TipoVehiculo.Camioneta, TipoVehiculo.Combi };
            var v = Vehiculo.Crear(raiz, tipos[azar.Next(tipos.Length)], Vehiculo.ColorAzar(azar), new Vector3(x0, 0, z),
                Quaternion.LookRotation(haciaEste ? Vector3.right : Vector3.left));
            v.Luces(DeNoche);
            v.Factor = Mathf.Min(Factor, 4f);
            todos.Add(v);
            v.Conducir(new List<Vector3> { new(-x0, 0, z) }, 9f + (float)azar.NextDouble() * 4, () => Destroy(v.gameObject));
        }

        // ------------------------------------------------------------------ rutas
        static float CarrilDesde(bool desdeOeste) => desdeOeste ? Plano.CarrilEste : Plano.CarrilOeste;

        /// <summary>Ruta de la calle al estacionamiento (entra por el portón vehicular).</summary>
        public static List<Vector3> RutaEntrada(bool desdeOeste, Vector3 destino, bool aCajon)
        {
            float z = CarrilDesde(desdeOeste), gx = Plano.PortonVehicular.x;
            var r = new List<Vector3> { new(gx + (desdeOeste ? -6 : 6), 0, z), new(gx, 0, z), new(gx, 0, -11), new(gx, 0, Plano.PasilloZ) };
            if (aCajon) r.Add(new Vector3(destino.x, 0, Plano.PasilloZ));
            r.Add(destino);
            return r;
        }

        public static List<Vector3> RutaSalida(Vector3 desde, bool haciaEste, bool desdeCajon)
        {
            float z = haciaEste ? Plano.CarrilEste : Plano.CarrilOeste, gx = Plano.PortonVehicular.x;
            var r = new List<Vector3>();
            if (desdeCajon) r.Add(new Vector3(desde.x, 0, Plano.PasilloZ));
            r.Add(new Vector3(gx, 0, Plano.PasilloZ));
            r.Add(new Vector3(gx, 0, -11));
            r.Add(new Vector3(gx, 0, z));
            r.Add(new Vector3(haciaEste ? Plano.LimiteX : -Plano.LimiteX, 0, z));
            return r;
        }

        public static Vector3 PuertaDe(Vector3 cajon) => cajon + new Vector3(-1.3f, 0, cajon.z > 0 ? -1.2f : 1.2f);

        // ------------------------------------------------------------------ elector que llega en coche
        public bool HayCajon()
        {
            for (int i = 1; i < Plano.Cajones; i++) if (!reservado[i]) return true;
            return false;
        }

        /// <summary>Un coche entra, se estaciona y avisa dónde baja el elector. Devuelve el cajón o -1.</summary>
        public int LlegadaAuto(int semilla, Action<Vector3> alEstacionar)
        {
            var r = new System.Random(semilla);
            int libre = -1;
            for (int k = 0; k < Plano.Cajones; k++)
            {
                int i = 1 + (k + r.Next(Plano.Cajones)) % (Plano.Cajones - 1);
                if (!reservado[i]) { libre = i; break; }
            }
            if (libre < 0) return -1;
            reservado[libre] = true;
            bool desdeOeste = r.NextDouble() < 0.5;
            var cajon = Plano.Cajon(libre);
            var tipo = r.NextDouble() < 0.6 ? TipoVehiculo.Sedan : (r.NextDouble() < 0.5 ? TipoVehiculo.Pickup : TipoVehiculo.Camioneta);
            var v = Vehiculo.Crear(raiz, tipo, Vehiculo.ColorAzar(r), new Vector3(desdeOeste ? -Plano.LimiteX : Plano.LimiteX, 0, CarrilDesde(desdeOeste)),
                Quaternion.LookRotation(desdeOeste ? Vector3.right : Vector3.left));
            v.Luces(DeNoche);
            v.Factor = Mathf.Min(Factor, 4f);
            todos.Add(v);
            cajones[libre] = v;
            int idx = libre;
            v.Conducir(RutaEntrada(desdeOeste, cajon, true), 10f, () =>
            {
                v.Luces(false);
                alEstacionar?.Invoke(PuertaDe(cajon));
            });
            return idx;
        }

        public Vector3 PuertaCajon(int i) => PuertaDe(Plano.Cajon(i));

        /// <summary>El elector regresó a su coche: se va y libera el cajón.</summary>
        public void SalirCajon(int i)
        {
            if (i < 0 || i >= Plano.Cajones) return;
            var v = cajones[i];
            cajones[i] = null;
            if (v == null) { reservado[i] = false; return; }
            v.Luces(DeNoche);
            int idx = i;
            v.Conducir(RutaSalida(v.transform.position, azar.NextDouble() < 0.5, true), 9f, () =>
            {
                Destroy(v.gameObject);
                reservado[idx] = false;
            });
        }

        // ------------------------------------------------------------------ vehículos de eventos
        /// <summary>Crea un vehículo en un extremo de la calle y lo manda por la ruta dada.</summary>
        public Vehiculo Especial(TipoVehiculo tipo, Color color, bool desdeOeste, List<Vector3> ruta, float vel, Action alLlegar = null)
        {
            var v = Vehiculo.Crear(raiz, tipo, color, new Vector3(desdeOeste ? -Plano.LimiteX : Plano.LimiteX, 0, CarrilDesde(desdeOeste)),
                Quaternion.LookRotation(desdeOeste ? Vector3.right : Vector3.left));
            v.Luces(DeNoche || tipo == TipoVehiculo.Ambulancia);
            v.Factor = Mathf.Min(Factor, 4f);
            todos.Add(v);
            v.Conducir(ruta, vel, alLlegar);
            return v;
        }

        public void Retirar(Vehiculo v, bool desdeCajon = false, Action alSalir = null)
        {
            if (v == null) return;
            v.Luces(DeNoche || v.Tipo == TipoVehiculo.Ambulancia);
            v.Conducir(RutaSalida(v.transform.position, azar.NextDouble() < 0.5, desdeCajon), 10f, () =>
            {
                alSalir?.Invoke();
                Destroy(v.gameObject);
            });
        }

        /// <summary>El presidente se sube con el paquete y el coche oficial sale hacia el consejo distrital.</summary>
        public void ArrancarOficial(Action alSalir = null)
        {
            if (Oficial == null) return;
            var v = Oficial;
            cajones[CajonOficial] = null;
            v.Luces(DeNoche);
            v.Conducir(RutaSalida(v.transform.position, true, true), 9f, () => { alSalir?.Invoke(); Destroy(v.gameObject); });
        }

        public void LucesTodos(bool noche)
        {
            if (noche == DeNoche) return;
            DeNoche = noche;
            foreach (var v in todos) if (v != null && v.Avanzando) v.Luces(noche);
        }
    }
}
