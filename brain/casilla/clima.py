"""Clima y otros eventos aleatorios de la jornada: lluvia, tormenta, inundación, ola de calor,
apagón, propaganda ilegal y llegada de grupos.

Igual que el sismo (eventos.py), todo se sortea al crear el modelo con model.np, así que la misma
semilla con los mismos parámetros da la misma jornada. Al sortear se arma una "agenda" de acciones
con su segundo de inicio; procesar_clima() las ejecuta cuando llega su hora.

Efectos en las reglas de los agentes (cada uno tiene su prueba en tests/test_clima.py):
- lluvia: baja la tasa de llegadas; parte de los que no llegaron vienen al terminar. En el patio
  (fila más allá de fila_interior) la paciencia rinde menos.
- inundación (solo con lluvia fuerte): el presidente suspende la casilla.
- calor: más desmayos y menos paciencia en el patio.
- apagón: identificación y escrutinio más lentos; el PREP falla más.
- propaganda: el presidente deja la mesa para atender el incidente.
- grupo: llegan varios electores juntos; se descuentan de las llegadas que siguen.
"""
from __future__ import annotations

from . import distribuciones as D
from .estados import Fase

ACTIVAS = (Fase.VOTACION, Fase.CIERRE_FILA)
ANTES_DE_ABRIR = (Fase.INSTALACION, Fase.SUSPENDIDA)


def iniciar_estado(m) -> None:
    """Variables de clima del modelo (lo que ve Unity en estado_json()["clima"])."""
    m.lluvia = None            # None | "ligera" | "fuerte"
    m.tormenta = False
    m.calor = False
    m.apagon = False
    m.inundacion = False
    m.agenda: list[dict] = []
    m.deficit_lluvia = 0.0     # llegadas esperadas que la lluvia impidió
    m.tasa_extra = 0.0         # llegadas por segundo de los que reponen tras la lluvia
    m.t_fin_reposicion = -1
    m.credito_llegadas = 0     # electores de un grupo que ya llegaron "por adelantado"


def _agendar(m, t: float, accion: str, **datos) -> None:
    m.agenda.append({"t": int(t), "accion": accion, **datos})


def programar_clima(m, forzar: bool | None = None) -> None:
    """forzar: True/False ignora clima.activo. Propaganda y grupo no son clima: siempre se sortean."""
    p, rng = m.p, m.np
    iniciar_estado(m)
    c = p.get("clima", {})
    activo = c.get("activo", False) if forzar is None else forzar

    if activo:
        # --- lluvia, tormenta e inundación
        ll = c["lluvia"]
        t_lluvia = fin_lluvia = None
        tormenta = False
        if D.bernoulli(rng, ll["probabilidad"]):
            a, b = (m.rel(h) for h in ll["ventana"])
            t_lluvia = D.uniforme(rng, a, b)
            intensidad = D.categorica(rng, ll["intensidad"])
            dur = D.lognormal(rng, **ll["duracion_min"][intensidad]) * 60
            fin_lluvia = t_lluvia + dur
            tormenta = intensidad == "fuerte" and D.bernoulli(rng, ll["p_tormenta_si_fuerte"])
            _agendar(m, t_lluvia, "LLUVIA_INICIO", intensidad=intensidad, tormenta=tormenta, duracion_min=round(dur / 60, 1))
            _agendar(m, fin_lluvia, "LLUVIA_FIN")
            inu = c["inundacion"]
            if intensidad == "fuerte" and D.bernoulli(rng, inu["p_si_lluvia_fuerte"]):
                t_inu = min(t_lluvia + D.lognormal(rng, **inu["retraso_min"]) * 60, fin_lluvia - 60)
                _agendar(m, max(t_inu, t_lluvia + 1), "INUNDACION",
                         suspension_min=round(D.lognormal(rng, **inu["suspension_min"]), 1))

        # --- apagón: al azar o provocado por la tormenta (gana el que ocurra primero)
        ap = c["apagon"]
        candidatos = []  # (segundo, por_tormenta)
        if D.bernoulli(rng, ap["probabilidad"]):
            a, b = (m.rel(h) for h in ap["ventana"])
            candidatos.append((D.uniforme(rng, a, b), False))
        if tormenta and D.bernoulli(rng, ap["p_si_tormenta"]):
            candidatos.append((D.uniforme(rng, t_lluvia, fin_lluvia), True))
        if candidatos:
            t_ap, por_tormenta = min(candidatos)
            dur = D.lognormal(rng, **ap["duracion_min"]) * 60
            _agendar(m, t_ap, "APAGON_INICIO", duracion_min=round(dur / 60, 1), por_tormenta=por_tormenta)
            _agendar(m, t_ap + dur, "APAGON_FIN")

        # --- ola de calor (si empieza a llover, se corta)
        ca = c["calor"]
        if D.bernoulli(rng, ca["probabilidad"]):
            a, b = (m.rel(h) for h in ca["ventana"])
            t_ca = D.uniforme(rng, a, b)
            dur = D.lognormal(rng, **ca["duracion_min"]) * 60
            _agendar(m, t_ca, "CALOR_INICIO", duracion_min=round(dur / 60, 1))
            _agendar(m, t_ca + dur, "CALOR_FIN")

    # --- propaganda ilegal
    pr = p.get("propaganda")
    if pr and D.bernoulli(rng, pr["probabilidad"]):
        a, b = (m.rel(h) for h in pr["ventana"])
        _agendar(m, D.uniforme(rng, a, b), "PROPAGANDA",
                 atencion_min=round(D.lognormal(rng, **pr["atencion_min"]), 1))

    # --- grupo de electores
    g = p.get("grupo")
    if g and D.bernoulli(rng, g["probabilidad"]):
        a, b = (m.rel(h) for h in g["ventana"])
        lo, hi = g["tamano"]
        _agendar(m, D.uniforme(rng, a, b), "GRUPO", n=int(rng.integers(lo, hi + 1)))

    m.agenda.sort(key=lambda x: x["t"])


# --------------------------------------------------------------------------- ejecución
def procesar_clima(m) -> None:
    while m.agenda and m.agenda[0]["t"] <= m.t:
        accion = m.agenda.pop(0)
        if _ejecutar(m, accion) == "recorrer":
            accion["t"] = m.t + 60  # se recorre un minuto: no se encima con otra suspensión
            m.agenda.append(accion)
            m.agenda.sort(key=lambda x: x["t"])


def _ejecutar(m, a: dict):
    p = m.p
    tipo = a["accion"]
    if tipo == "LLUVIA_INICIO":
        m.lluvia = a["intensidad"]
        m.tormenta = a["tormenta"]
        m.registro.evento(m, "LLUVIA", intensidad=a["intensidad"], tormenta=a["tormenta"], duracion_min=a["duracion_min"])
        if m.calor:
            m.calor = False
            m.registro.evento(m, "CALOR_FIN", motivo="lluvia")

    elif tipo == "LLUVIA_FIN":
        m.lluvia = None
        m.tormenta = False
        ll = p["clima"]["lluvia"]
        ventana = ll["reposicion_min"] * 60
        pendientes = m.deficit_lluvia * ll["p_reponen"]
        if pendientes > 0 and ventana > 0:
            m.tasa_extra = pendientes / ventana
            m.t_fin_reposicion = m.t + ventana
        m.registro.evento(m, "LLUVIA_FIN", reponen=round(pendientes, 1))
        m.deficit_lluvia = 0.0
        if m.inundacion:
            m.inundacion = False
            m.registro.evento(m, "INUNDACION_FIN")

    elif tipo == "INUNDACION":
        if m.lluvia is None:
            return None  # ya dejó de llover: no hubo inundación
        if m.fase in ACTIVAS:
            m.inundacion = True
            m.registro.evento(m, "INUNDACION", suspension_min=a["suspension_min"], suspendida=True)
            m.suspender("INUNDACION", a["suspension_min"] * 60)
        elif m.fase in ANTES_DE_ABRIR:
            return "recorrer"
        else:  # ya cerraron: se moja la calle pero el escrutinio sigue adentro
            m.inundacion = True
            m.registro.evento(m, "INUNDACION", suspension_min=0, suspendida=False)

    elif tipo == "APAGON_INICIO":
        m.apagon = True
        m.registro.evento(m, "APAGON", duracion_min=a["duracion_min"], por_tormenta=bool(a.get("por_tormenta")))

    elif tipo == "APAGON_FIN":
        if m.apagon:
            m.apagon = False
            m.registro.evento(m, "APAGON_FIN")

    elif tipo == "CALOR_INICIO":
        if m.lluvia is None:
            m.calor = True
            m.registro.evento(m, "CALOR", duracion_min=a["duracion_min"])

    elif tipo == "CALOR_FIN":
        if m.calor:
            m.calor = False
            m.registro.evento(m, "CALOR_FIN", motivo="tiempo")

    elif tipo == "PROPAGANDA":
        if m.fase in ACTIVAS:
            m.enviar(m.presidente, ("incidente", a["atencion_min"] * 60))
            m.registro.evento(m, "PROPAGANDA_ILEGAL", atencion_min=a["atencion_min"])
        elif m.fase in ANTES_DE_ABRIR:
            return "recorrer"

    elif tipo == "GRUPO":
        if m.fase in (Fase.INSTALACION, Fase.VOTACION, Fase.SUSPENDIDA) and m.t < m.t_cierre:
            for _ in range(a["n"]):
                m.nuevo_elector()
            m.credito_llegadas += a["n"]
            m.registro.evento(m, "LLEGA_GRUPO", n=a["n"])
    return None


# --------------------------------------------------------------------------- efectos en las reglas
def factor_llegadas(m) -> float:
    """Multiplica la tasa de llegadas mientras llueve."""
    if m.lluvia is None:
        return 1.0
    return m.p["clima"]["lluvia"]["factor_llegadas"][m.lluvia]


def factor_paciencia_afuera(m) -> float:
    """La paciencia de quien espera en el patio rinde menos con lluvia o calor (1 = sin efecto)."""
    c = m.p.get("clima", {})
    f = 1.0
    if m.lluvia is not None:
        f *= c["lluvia"]["factor_paciencia_afuera"][m.lluvia]
    if m.calor:
        f *= c["calor"]["factor_paciencia_afuera"]
    return f


def p_desmayo(m) -> float:
    p = m.p["eventos"]["p_desmayo"]
    return p * m.p["clima"]["calor"]["factor_desmayo"] if m.calor else p


def factor_identificacion(m) -> float:
    return m.p["clima"]["apagon"]["factor_identificacion"] if m.apagon else 1.0


def factor_escrutinio(m) -> float:
    return m.p["clima"]["apagon"]["factor_escrutinio"] if m.apagon else 1.0


def estado(m) -> dict:
    return {
        "lluvia": m.lluvia or "",
        "tormenta": m.tormenta,
        "calor": m.calor,
        "apagon": m.apagon,
        "inundacion": m.inundacion,
    }
