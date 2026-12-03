"""Contrato de estados. Fuente de verdad: contrato/CONTRATO.md.

Si agregas o renombras un estado aquí, actualiza el contrato y avisa a Nicole:
cada valor se mapea a una animación en Unity.
"""
from enum import Enum


class Fase(str, Enum):
    INSTALACION = "INSTALACION"
    VOTACION = "VOTACION"
    SUSPENDIDA = "SUSPENDIDA"
    CIERRE_FILA = "CIERRE_FILA"      # ya son las 18:00, votan solo los formados
    ESCRUTINIO = "ESCRUTINIO"
    ACTA = "ACTA"
    PREP = "PREP"
    TRASLADO = "TRASLADO"
    TERMINADA = "TERMINADA"


class EstadoElector(str, Enum):
    EN_CAMINO = "EN_CAMINO"          # solo para el ciudadano del extra
    EN_FILA = "EN_FILA"
    IDENTIFICANDOSE = "IDENTIFICANDOSE"
    VOTANDO = "VOTANDO"
    DEPOSITANDO = "DEPOSITANDO"      # urna + tinta en el pulgar
    DESMAYADO = "DESMAYADO"
    EVACUANDO = "EVACUANDO"          # sismo
    RESGUARDADO = "RESGUARDADO"      # robo de urnas
    SALIENDO = "SALIENDO"


class EstadoPresidente(str, Enum):
    INSTALANDO = "INSTALANDO"
    RECIBIENDO = "RECIBIENDO"
    ESPERANDO = "ESPERANDO"          # mesa vacía: nadie en la fila
    ATENDIENDO_INCIDENTE = "ATENDIENDO_INCIDENTE"
    SUSPENDIDO = "SUSPENDIDO"
    ESCRUTANDO = "ESCRUTANDO"
    LLENANDO_ACTA = "LLENANDO_ACTA"
    TRANSMITIENDO_PREP = "TRANSMITIENDO_PREP"
    TRASLADANDO = "TRASLADANDO"
    TERMINADO = "TERMINADO"


class EstadoSecretario(str, Enum):
    INSTALANDO = "INSTALANDO"
    ESPERANDO = "ESPERANDO"
    BUSCANDO_EN_LISTA = "BUSCANDO_EN_LISTA"
    SUSPENDIDO = "SUSPENDIDO"
    CANCELANDO_BOLETAS = "CANCELANDO_BOLETAS"  # escrutinio: raya las boletas sobrantes
    CONTANDO = "CONTANDO"
    LLENANDO_ACTA = "LLENANDO_ACTA"
    TERMINADO = "TERMINADO"


class EstadoEscrutador(str, Enum):
    INSTALANDO = "INSTALANDO"
    ESPERANDO = "ESPERANDO"
    ENTINTANDO = "ENTINTANDO"
    APOYANDO_MESA = "APOYANDO_MESA"   # el presidente lo mandó a la mesa porque la fila creció
    SUSPENDIDO = "SUSPENDIDO"
    CLASIFICANDO = "CLASIFICANDO"     # escrutinio: separa boletas por opción
    CONTANDO = "CONTANDO"
    TERMINADO = "TERMINADO"


class EstadoRepresentante(str, Enum):
    OBSERVANDO = "OBSERVANDO"
    PROTESTANDO = "PROTESTANDO"       # presenta un escrito de protesta al presidente
    SUSPENDIDO = "SUSPENDIDO"
    VIGILANDO_CONTEO = "VIGILANDO_CONTEO"
    TERMINADO = "TERMINADO"


class EtapaEscrutinio(str, Enum):
    """Subetapas de la fase ESCRUTINIO (campo "etapa" del JSON)."""
    CANCELAR_SOBRANTES = "CANCELAR_SOBRANTES"
    ABRIR_URNA = "ABRIR_URNA"
    CLASIFICAR = "CLASIFICAR"
    CONTAR_1 = "CONTAR_1"
    CONTAR_2 = "CONTAR_2"
    RECONTEO = "RECONTEO"             # los dos conteos no cuadraron o un representante lo pidió


# Lugares con nombre. Unity tiene un Transform por cada uno (ver unity/README.md).
LUGARES = [
    "entrada", "fila", "mesa", "mampara_1", "mampara_2", "urna",
    "salida", "punto_reunion",
    "puesto_presidente", "puesto_secretario", "puesto_escrutador_1", "puesto_escrutador_2",
    "puesto_representantes",
]
