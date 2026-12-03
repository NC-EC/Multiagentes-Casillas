"""Servidor HTTP entre el cerebro (Python) y Unity. Dueño: Victor.

Correr:  uvicorn server:app --port 8000 --reload      (desde la carpeta brain/)
Docs interactivas: http://localhost:8000/docs
"""
from __future__ import annotations

from fastapi import FastAPI, HTTPException
from pydantic import BaseModel

from casilla import CasillaModel
from casilla.ajustables import a_cambios, catalogo
from casilla.config import cargar_parametros
from casilla.estados import Fase

app = FastAPI(title="Casilla multiagente")
modelo: CasillaModel | None = None
llegadas_externas: dict[str, int] = {}  # externo_id -> unique_id (extra: ciudadano en casa)


class Ajuste(BaseModel):
    ruta: str                          # p. ej. "clima.lluvia.probabilidad" (ver casilla/ajustables.py)
    valor: float


class Reinicio(BaseModel):
    semilla: int | None = 42
    sismo: bool | None = None          # None = usar parametros.yaml
    robo: str | None = None            # None | "votacion" | "traslado" | "ninguno"
    clima: bool | None = None          # None = usar parametros.yaml
    ajustes: list[Ajuste] = []         # cambios de probabilidades desde el panel de Unity


class Avance(BaseModel):
    segundos: int = 1                  # Unity manda velocidad * deltaTime acumulado
    desde_t: int = -1                  # para recibir solo eventos nuevos


class LlegadaExterna(BaseModel):
    externo_id: str
    sexo: str
    edad: int


def _modelo() -> CasillaModel:
    global modelo
    if modelo is None:
        modelo = CasillaModel(semilla=42)
    return modelo


@app.post("/reiniciar")
def reiniciar(r: Reinicio):
    global modelo
    try:
        cambios = a_cambios([a.model_dump() for a in r.ajustes])
    except ValueError as e:
        raise HTTPException(422, str(e))
    p = cargar_parametros(cambios=cambios)
    modelo = CasillaModel(semilla=r.semilla, parametros=p, sismo=r.sismo, robo=r.robo, clima=r.clima)
    llegadas_externas.clear()
    return modelo.estado_json()


@app.get("/parametros")
def parametros(defecto: bool = False):
    """Parámetros ajustables con el valor de la corrida actual (Unity arma un slider por renglón).
    defecto=true devuelve los valores de parametros.yaml."""
    return {"parametros": catalogo(cargar_parametros() if defecto else _modelo().p)}


@app.get("/series")
def series():
    """Series de tiempo y pronósticos para las gráficas del panel de estadísticas."""
    return _modelo().series_json()


@app.post("/avanzar")
def avanzar(a: Avance):
    m = _modelo()
    m.avanzar(min(a.segundos, 3600))
    return m.estado_json(a.desde_t)


@app.get("/estado")
def estado(desde_t: int = -1):
    return _modelo().estado_json(desde_t)


@app.get("/resultados")
def resultados():
    return _modelo().resultados()


# ---------------------------------------------------------------- extra: computadora B
@app.post("/extra/llegada")
def llegada_externa(ll: LlegadaExterna):
    m = _modelo()
    # Mismas reglas que un elector simulado: se forma aunque no hayan abierto y, si la casilla
    # está suspendida, decide si espera. Después de las 18:00 ya no se recibe a nadie.
    if m.fase not in (Fase.INSTALACION, Fase.VOTACION, Fase.SUSPENDIDA) or m.t >= m.t_cierre:
        raise HTTPException(409, f"La casilla ya no recibe electores ({m.hora()}, fase {m.fase.value})")
    if ll.externo_id in llegadas_externas:
        raise HTTPException(409, "Ese ciudadano ya llegó")
    el = m.nuevo_elector(sexo=ll.sexo, edad=ll.edad, externo_id=ll.externo_id)
    llegadas_externas[ll.externo_id] = el.unique_id
    m.registro.evento(m, "LLEGADA_EXTERNA", externo_id=ll.externo_id)
    return {"t": m.t, "hora": m.hora(), "id": el.unique_id, "estado": el.estado.value}


@app.get("/extra/estado/{externo_id}")
def estado_externo(externo_id: str):
    m = _modelo()
    uid = llegadas_externas.get(externo_id)
    if uid is None:
        raise HTTPException(404, "Ese ciudadano no ha llegado")
    for a in m.agents:
        if a.unique_id == uid:
            return {"hora": m.hora(), "estado": a.estado.value, "fase": m.fase.value}
    salida = next((e for e in m.registro.electores if e["externo_id"] == externo_id), None)
    return {"hora": m.hora(), "estado": "SE_FUE", "resultado": salida and salida["resultado"], "fase": m.fase.value}


@app.get("/extra/reloj")
def reloj():
    """La computadora B se sincroniza con este reloj (A es el dueño del tiempo)."""
    m = _modelo()
    return {"t": m.t, "hora": m.hora(), "fase": m.fase.value, "sismo": m.sismo_ocurrio, "lluvia": m.lluvia or ""}
