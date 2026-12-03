"""Eventos extraordinarios: sismo y robo de urnas. Dueño: Nestor (probabilidades) y Paul (reacción).

Se programan al crear el modelo con la misma semilla, así que una corrida es reproducible.
"""
from __future__ import annotations

from . import distribuciones as D
from .estados import Fase


def programar_eventos(m, forzar_sismo: bool | None = None, forzar_robo: str | None = None) -> None:
    """forzar_sismo: True/False ignora la configuración. forzar_robo: None, 'votacion', 'traslado' o 'ninguno'."""
    p, rng = m.p, m.np

    # --- sismo
    m.t_sismo = None
    m.intensidad_sismo = None
    activo = p["sismo"]["activo"] if forzar_sismo is None else forzar_sismo
    if activo:
        a, b = (m.rel(h) for h in p["sismo"]["ventana"])
        m.t_sismo = int(D.uniforme(rng, a, b))
        m.intensidad_sismo = D.categorica(rng, p["sismo"]["intensidad"])

    # --- robo de urnas
    m.t_robo = None
    m.robo_momento = None
    if forzar_robo is None:
        if D.bernoulli(rng, p["robo_urnas"]["probabilidad"]):
            m.robo_momento = "votacion" if D.bernoulli(rng, p["robo_urnas"]["p_durante_votacion"]) else "traslado"
    elif forzar_robo != "ninguno":
        m.robo_momento = forzar_robo
    if m.robo_momento == "votacion":
        a, b = (m.rel(h) for h in p["robo_urnas"]["ventana"])
        m.t_robo = int(D.uniforme(rng, a, b))


def procesar_eventos(m) -> None:
    p, rng = m.p, m.np

    # --- sismo
    if m.t_sismo is not None and m.t >= m.t_sismo:
        if m.fase in (Fase.VOTACION, Fase.CIERRE_FILA):
            s = p["sismo"]
            dur = D.lognormal(rng, **s["suspension_min"][m.intensidad_sismo]) * 60
            danio = reubicada = False
            if m.intensidad_sismo == "fuerte" and D.bernoulli(rng, s["p_danio_materiales_fuerte"]):
                danio = True
                dur += D.lognormal(rng, **s["reposicion_materiales_min"]) * 60
                if D.bernoulli(rng, s["p_reubicar_si_danio"]):
                    reubicada = True
                    dur += D.lognormal(rng, **s["reubicacion_min"]) * 60
            m.sismo_ocurrio = m.intensidad_sismo
            m.registro.evento(m, "SISMO", intensidad=m.intensidad_sismo, suspension_min=round(dur / 60, 1))
            if danio:
                m.registro.evento(m, "DANO_MATERIALES")
            if reubicada:
                m.registro.evento(m, "CASILLA_REUBICADA")
            m.suspender("SISMO", dur)
            m.t_sismo = None
        elif m.fase in (Fase.INSTALACION, Fase.SUSPENDIDA):
            m.t_sismo += 60  # se recorre: no se encima con otra suspensión
        else:
            m.t_sismo = None  # la casilla ya cerró

    # --- robo durante la votación
    if m.robo_momento == "votacion" and m.t_robo is not None and m.t >= m.t_robo:
        if m.fase == Fase.VOTACION:
            robados = int(sum(m.urna.values()))
            m.votos_perdidos += robados
            m.urna.clear()
            m.boletas_robadas = D.bernoulli(rng, p["robo_urnas"]["p_roban_boletas"])
            dur = D.lognormal(rng, **p["robo_urnas"]["suspension_min"]) * 60
            m.registro.evento(m, "ROBO_URNAS", momento="votacion", votos_perdidos=robados, boletas_robadas=m.boletas_robadas)
            m.suspender("ROBO", dur)
            m.t_robo = None
        elif m.fase in (Fase.INSTALACION, Fase.SUSPENDIDA):
            m.t_robo += 60
        else:
            m.t_robo = None

    # --- robo durante el traslado del paquete
    if m.robo_momento == "traslado" and m.t_robo is not None and m.t >= m.t_robo and m.fase == Fase.TRASLADO:
        m.paquete_robado = True
        m.registro.evento(m, "ROBO_URNAS", momento="traslado", prep_ya_transmitido=m.prep_transmitido)
        m.t_robo = None
