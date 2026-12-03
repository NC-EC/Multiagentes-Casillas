// Clases que reflejan el JSON del cerebro (contrato/CONTRATO.md).
// JsonUtility ignora los campos que no estén aquí, así que agregar campos en Python no rompe Unity.
using System;

namespace Casilla.Sim
{
    [Serializable]
    public class EstadoSim
    {
        public int t;
        public string hora;
        public string fase;
        public string etapa;   // counting sub-stage while fase == ESCRUTINIO (CANCELAR_SOBRANTES, ABRIR_URNA, CLASIFICAR, CONTAR_1, CONTAR_2, RECONTEO), "" otherwise
        public string motivo_suspension;  // SISMO | ROBO | INUNDACION mientras fase == SUSPENDIDA, "" si no
        public int fila_interior;         // los primeros N de la fila están dentro del salón; el resto en el patio
        public int mamparas;              // cuántas mamparas tiene la casilla (lugares mampara_1 ... mampara_N)
        public ClimaDTO clima;
        public AgenteDTO[] agentes;
        public EventoDTO[] eventos;
        public KpiDTO kpi;
    }

    [Serializable]
    public class ClimaDTO
    {
        public string lluvia;   // "" | ligera | fuerte
        public bool tormenta;   // lluvia fuerte con rayos
        public bool calor;      // ola de calor
        public bool apagon;
        public bool inundacion;
    }

    [Serializable]
    public class AgenteDTO
    {
        public int id;
        public string tipo;    // Elector | Presidente | Secretario | Escrutador | Representante
        public string estado;  // ver contrato: cada estado = un estado del Animator con el mismo nombre
        public string lugar;   // entrada | fila | mesa | mampara_1 | mampara_2 | urna | salida | punto_reunion | puesto_presidente | puesto_secretario | puesto_escrutador_1 | puesto_escrutador_2 | puesto_representantes
        public int idx;        // posición en la fila, -1 si no está formado
        public string sexo;    // M | H
        public int edad;
        public string partido; // solo Representante
    }

    [Serializable]
    public class EventoDTO
    {
        public int t;
        public string hora;
        public string tipo;    // SISMO | ROBO_URNAS | DESMAYO | PREP_TRANSMITIDO | LLUVIA | APAGON | ...
        public string intensidad;      // SISMO: leve | moderado | fuerte; LLUVIA: ligera | fuerte
        public float suspension_min;   // SISMO, INUNDACION
        public string momento;         // ROBO_URNAS: votacion | traslado
        public int votos_perdidos;     // ROBO_URNAS
        public string rol;             // FUNCIONARIO_AUSENTE
        public string motivo;          // PRESIDENTE_REANUDA, RECONTEO, CALOR_FIN
        public int elector;            // DESMAYO
        public string etapa;           // ETAPA_ESCRUTINIO
        public string partido;         // PROTESTA_REPRESENTANTE, REPRESENTANTE_PIDE_RECONTEO
        public bool tormenta;          // LLUVIA
        public float duracion_min;     // LLUVIA, APAGON, CALOR
        public bool suspendida;        // INUNDACION
        public bool por_tormenta;      // APAGON
        public float atencion_min;     // PROPAGANDA_ILEGAL
        public int n;                  // LLEGA_GRUPO
        public float reponen;          // LLUVIA_FIN
        public int en_fila;            // PRESIDENTE_PIDE_APOYO, SECRETARIO_SE_APURA
    }

    [Serializable]
    public class VotoDTO
    {
        public string opcion;
        public int votos;
    }

    [Serializable]
    public class KpiDTO
    {
        public int en_fila;
        public int votaron;
        public int abandonos;
        public float espera_promedio_min;
        public VotoDTO[] votos;
        public bool prep_transmitido;
        public float participacion;
        public int lista_nominal;
        public int no_en_lista;
        public int desmayos;
        public int no_regresaron;
        public int incidentes;
        public float espera_p95_min;
        public int votos_perdidos_robo;
    }

    // ------------------------------------------------------------------ GET /series
    [Serializable]
    public class SeriesDTO
    {
        public int t;
        public string hora;
        public string[] opciones;          // orden de MuestraDTO.votos
        public MuestraDTO[] muestras;      // una por minuto simulado
        public float intervalo_min;
        public int k;
        public float alfa;
        public IntervaloDTO[] intervalos;  // votos por intervalo y pronóstico de cada método (-1 = sin dato)
        public PronosticoDTO siguiente;    // pronóstico del siguiente intervalo
        public PronosticoDTO mae;          // error absoluto medio de cada método
        public float proyeccion_cierre;
        public int lista_nominal;
    }

    [Serializable]
    public class MuestraDTO
    {
        public int t;
        public int en_fila;
        public int votaron;
        public int[] votos;
    }

    [Serializable]
    public class IntervaloDTO
    {
        public string hora;
        public float real;
        public float tendencia;
        public float promedio_simple;
        public float promedio_movil;
        public float suavizacion;
    }

    [Serializable]
    public class PronosticoDTO
    {
        public float tendencia;
        public float promedio_simple;
        public float promedio_movil;
        public float suavizacion;
    }

    // ------------------------------------------------------------------ GET /resultados
    [Serializable]
    public class ResultadosDTO
    {
        public int votaron;
        public int abandonos;
        public int no_en_lista;
        public int desmayos;
        public int no_regresaron;
        public int no_esperaron;
        public int protestas;
        public bool reconteo;
        public int incidentes;
        public float participacion;
        public float espera_promedio_min;
        public float espera_p95_min;
        public int votos_perdidos_robo;
        public string ganador;
        public string sismo;
        public string robo;
        public bool paquete_robado;
        public string lluvia;
        public bool calor;
        public bool apagon;
        public bool inundacion;
        public bool propaganda;
        public int grupos;
        public string hora_fin;
    }

    // ------------------------------------------------------------------ GET /parametros
    [Serializable]
    public class ParametrosDTO
    {
        public ParametroDTO[] parametros;
    }

    [Serializable]
    public class ParametroDTO
    {
        public string ruta;
        public string etiqueta;
        public string grupo;
        public float min;
        public float max;
        public bool entero;
        public float valor;
    }

    [Serializable]
    public class AjusteDTO
    {
        public string ruta;
        public float valor;
    }

    // ------------------------------------------------------------------ peticiones
    [Serializable]
    public class PeticionAvance
    {
        public int segundos;
        public int desde_t;
    }

    [Serializable]
    public class PeticionReinicio
    {
        public int semilla = 42;
        public AjusteDTO[] ajustes = new AjusteDTO[0];  // cambios de probabilidades (casilla/ajustables.py)
    }
}
