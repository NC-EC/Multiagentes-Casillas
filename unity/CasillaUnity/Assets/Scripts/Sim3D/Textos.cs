// Textos en español y colores para fases, estados, opciones y eventos del contrato.
using Casilla.Sim;
using UnityEngine;

namespace Casilla.Sim3D
{
    public static class Textos
    {
        public enum Categoria { Clima, Desastre, Personas, Funcionarios, Escrutinio }

        public static string Fase(string f) => f switch
        {
            "INSTALACION" => "Instalación",
            "VOTACION" => "Votación",
            "SUSPENDIDA" => "Suspendida",
            "CIERRE_FILA" => "Cierre (votan los formados)",
            "ESCRUTINIO" => "Escrutinio",
            "ACTA" => "Llenado del acta",
            "PREP" => "Transmisión PREP",
            "TRASLADO" => "Traslado del paquete",
            "TERMINADA" => "Jornada terminada",
            _ => f ?? "",
        };

        public static Color ColorFase(string f) => f switch
        {
            "INSTALACION" => Formas.Hex("#8E8E93"),
            "VOTACION" => Formas.Hex("#2E9E5B"),
            "SUSPENDIDA" => Formas.Hex("#D64545"),
            "CIERRE_FILA" => Formas.Hex("#E08A1E"),
            "ESCRUTINIO" or "ACTA" => Formas.Hex("#3D7DD8"),
            "PREP" or "TRASLADO" => Formas.Hex("#7B5CD6"),
            "TERMINADA" => Formas.Hex("#4A4A4F"),
            _ => Color.gray,
        };

        public static string Etapa(string e) => e switch
        {
            "CANCELAR_SOBRANTES" => "Cancelando boletas sobrantes",
            "ABRIR_URNA" => "Abriendo la urna",
            "CLASIFICAR" => "Clasificando votos",
            "CONTAR_1" => "Primer conteo",
            "CONTAR_2" => "Segundo conteo",
            "RECONTEO" => "Reconteo",
            _ => "",
        };

        public static string Opcion(string o) => o switch
        {
            "SHEINBAUM" => "Sheinbaum",
            "GALVEZ" => "Gálvez",
            "MAYNEZ" => "Máynez",
            "NO_REGISTRADOS" => "No registrados",
            "NULO" => "Nulos",
            _ => o,
        };

        public static Color ColorOpcion(string o) => o switch
        {
            "SHEINBAUM" => Formas.Hex("#B0305A"),
            "GALVEZ" => Formas.Hex("#3C7AD1"),
            "MAYNEZ" => Formas.Hex("#F58A2E"),
            "NO_REGISTRADOS" => Formas.Hex("#9A9AA0"),
            "NULO" => Formas.Hex("#5E5E66"),
            _ => Color.gray,
        };

        public static string Estado(string e) => e switch
        {
            "EN_FILA" => "Formado en la fila",
            "IDENTIFICANDOSE" => "Entregando su credencial",
            "VOTANDO" => "Marcando su boleta",
            "DEPOSITANDO" => "Depositando el voto y entintando el pulgar",
            "DESMAYADO" => "Desmayado: lo atienden",
            "EVACUANDO" => "Evacuando por el sismo",
            "RESGUARDADO" => "Resguardado",
            "SALIENDO" => "Saliendo de la casilla",
            "INSTALANDO" => "Instalando la casilla",
            "RECIBIENDO" => "Recibiendo credenciales",
            "ESPERANDO" => "Esperando",
            "ATENDIENDO_INCIDENTE" => "Atendiendo un incidente",
            "SUSPENDIDO" => "Casilla suspendida",
            "ESCRUTANDO" => "Dirigiendo el escrutinio",
            "LLENANDO_ACTA" => "Llenando el acta",
            "TRANSMITIENDO_PREP" => "Fotografiando el acta (PREP)",
            "TRASLADANDO" => "Llevando el paquete electoral",
            "TERMINADO" => "Terminó su labor",
            "BUSCANDO_EN_LISTA" => "Buscando en la lista nominal",
            "CANCELANDO_BOLETAS" => "Cancelando boletas sobrantes",
            "CONTANDO" => "Contando votos",
            "ENTINTANDO" => "Entintando pulgares",
            "APOYANDO_MESA" => "Apoyando en la mesa",
            "CLASIFICANDO" => "Clasificando boletas",
            "OBSERVANDO" => "Observando la votación",
            "PROTESTANDO" => "Presentando un escrito de protesta",
            "VIGILANDO_CONTEO" => "Vigilando el conteo",
            _ => e,
        };

        public static string Tipo(string t) => t switch
        {
            "Elector" => "Elector",
            "Presidente" => "Presidente(a) de casilla",
            "Secretario" => "Secretario(a)",
            "Escrutador" => "Escrutador(a)",
            "Representante" => "Representante de partido",
            "Encapuchado" => "Persona encapuchada",
            "Paramedico" => "Paramédico",
            "Vendedor" => "Vendedora de tamales",
            _ => t,
        };

        public static Categoria CategoriaDe(string tipo) => tipo switch
        {
            "LLUVIA" or "LLUVIA_FIN" or "CALOR" or "CALOR_FIN" or "APAGON" or "APAGON_FIN" or "INUNDACION_FIN" => Categoria.Clima,
            "SISMO" or "DANO_MATERIALES" or "CASILLA_REUBICADA" or "ROBO_URNAS" or "INUNDACION" or "PRESIDENTE_CIERRA_CASILLA" => Categoria.Desastre,
            "DESMAYO" or "LLEGA_GRUPO" or "LLEGADA_EXTERNA" or "PROTESTA_REPRESENTANTE" or "PROPAGANDA_ILEGAL" or "REPRESENTANTE_PIDE_RECONTEO" => Categoria.Personas,
            "ETAPA_ESCRUTINIO" or "RECONTEO" or "PREP_TRANSMITIDO" or "PREP_FALLA_SENAL" or "PAQUETE_ENTREGADO" => Categoria.Escrutinio,
            _ => Categoria.Funcionarios,
        };

        public static Color ColorCategoria(Categoria c) => c switch
        {
            Categoria.Clima => Formas.Hex("#4FA3E0"),
            Categoria.Desastre => Formas.Hex("#E5484D"),
            Categoria.Personas => Formas.Hex("#F5B841"),
            Categoria.Escrutinio => Formas.Hex("#46B977"),
            _ => Formas.Hex("#E25FA0"),
        };

        /// <summary>¿Merece aviso grande al centro de la pantalla?</summary>
        public static bool Importante(string tipo) => tipo is "SISMO" or "ROBO_URNAS" or "INUNDACION" or "APAGON" or "LLUVIA" or "CALOR"
            or "DESMAYO" or "PRESIDENTE_REANUDA" or "PRESIDENTE_CIERRA_CASILLA" or "DANO_MATERIALES" or "CASILLA_REUBICADA" or "PROPAGANDA_ILEGAL"
            or "LLEGA_GRUPO" or "FUNCIONARIO_AUSENTE" or "PREP_FALLA_SENAL" or "PREP_TRANSMITIDO" or "PAQUETE_ENTREGADO" or "RECONTEO" or "PROTESTA_REPRESENTANTE";

        public static string Evento(EventoDTO ev)
        {
            switch (ev.tipo)
            {
                case "SISMO": return $"Sismo {ev.intensidad}: se suspende ~{ev.suspension_min:0} min y todos salen al punto de reunión";
                case "DANO_MATERIALES": return "El sismo dañó una mampara: hay que reponer materiales";
                case "CASILLA_REUBICADA": return "El salón no es seguro: la casilla se cambia de lugar";
                case "ROBO_URNAS":
                    return ev.momento == "traslado"
                        ? "Robo del paquete electoral durante el traslado"
                        : $"Robo de urnas: se pierden {ev.votos_perdidos} votos";
                case "DESMAYO": return "Un elector se desmayó: llega una ambulancia";
                case "FUNCIONARIO_AUSENTE": return $"Falta el {Rol(ev.rol)}: entra un suplente de la fila";
                case "PRESIDENTE_REANUDA": return ev.motivo == "ROBO" ? "Se reanuda la votación con una urna nueva" : "Se reanuda la votación";
                case "PRESIDENTE_CIERRA_CASILLA": return "El presidente cierra la casilla";
                case "PREP_FALLA_SENAL": return "PREP: sin señal, se reintenta";
                case "PREP_TRANSMITIDO": return "PREP: acta transmitida";
                case "PAQUETE_ENTREGADO": return "Paquete entregado en el consejo distrital: fin de la jornada";
                case "LLEGADA_EXTERNA": return "Llega el ciudadano de la otra computadora";
                case "PRESIDENTE_PIDE_APOYO": return $"Fila de {ev.en_fila} personas: un escrutador pasa a la mesa";
                case "SECRETARIO_SE_APURA": return "La fila crece: el secretario se apura";
                case "SECRETARIO_RITMO_NORMAL": return "El secretario vuelve a su ritmo normal";
                case "PROTESTA_REPRESENTANTE": return $"Protesta del representante ({Opcion(ev.partido)})";
                case "REPRESENTANTE_PIDE_RECONTEO": return $"El representante de {Opcion(ev.partido)} pide reconteo";
                case "RECONTEO": return ev.motivo == "discrepancia" ? "Los conteos no cuadran: reconteo" : "Reconteo a petición de un representante";
                case "ETAPA_ESCRUTINIO": return Etapa(ev.etapa);
                case "LLUVIA": return $"Empieza a llover ({ev.intensidad}{(ev.tormenta ? ", con tormenta eléctrica" : "")})";
                case "LLUVIA_FIN": return ev.reponen > 0.5f ? $"Deja de llover: ~{ev.reponen:0} personas que esperaban vienen ahora" : "Deja de llover";
                case "INUNDACION": return ev.suspendida ? $"Inundación: entra agua al salón, se suspende ~{ev.suspension_min:0} min" : "Se inunda la calle";
                case "INUNDACION_FIN": return "Baja el agua";
                case "APAGON": return ev.por_tormenta ? "Un rayo provoca un apagón" : "Apagón en la colonia";
                case "APAGON_FIN": return "Regresa la luz";
                case "CALOR": return "Ola de calor: más riesgo de desmayos en la fila";
                case "CALOR_FIN": return ev.motivo == "lluvia" ? "La lluvia refresca la tarde" : "Baja el calor";
                case "PROPAGANDA_ILEGAL": return "Un auto con perifoneo hace propaganda frente a la casilla";
                case "LLEGA_GRUPO": return $"Llega una combi con {ev.n} vecinos a votar";
                default: return ev.tipo.Replace('_', ' ').ToLower();
            }
        }

        static string Rol(string r) => r switch
        {
            "presidente" => "presidente",
            "secretario" => "secretario",
            "escrutador_1" => "primer escrutador",
            "escrutador_2" => "segundo escrutador",
            _ => r,
        };
    }
}
