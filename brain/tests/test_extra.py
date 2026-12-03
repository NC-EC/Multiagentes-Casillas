"""Pruebas del extra: el ciudadano en casa (computadora B) sincronizado con el servidor de A."""
import sys
from pathlib import Path

from fastapi.testclient import TestClient

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "extra" / "ciudadano"))
import server  # noqa: E402
from ciudadano import Ciudadano, cargar_config  # noqa: E402
from casilla.config import hhmm_a_seg  # noqa: E402


def jornada_con_ciudadano(cambios: dict, semilla: int = 1, paso: int = 60):
    """A avanza de 'paso' en 'paso' segundos (como Unity) y B se sincroniza después de cada avance."""
    a = TestClient(server.app)
    a.post("/reiniciar", json={"semilla": semilla, "sismo": False, "robo": "ninguno"})
    c = Ciudadano(cargar_config(cambios=cambios), a, semilla)
    fase = ""
    while fase != "TERMINADA" and not c.terminado:
        fase = a.post("/avanzar", json={"segundos": paso}).json()["fase"]
        c.tick()
    return a, c


def test_p_salir_baja_con_distancia_lluvia_y_ocupacion():
    c = Ciudadano(cargar_config(cambios={"ciudadano": {"ocupado": [["10:00", "11:00"]]}}), cliente=None, semilla=1)
    nueve, diez = hhmm_a_seg("09:00"), hhmm_a_seg("10:30")
    c.lluvia = {9: False, 10: False}
    base = c.p_salir(nueve)
    assert c.p_salir(diez) < base                    # ocupado
    c.lluvia[9] = True
    assert c.p_salir(nueve) < base                   # lluvia
    c.lluvia[9] = False
    assert c.p_salir(nueve, sismo=True) < base       # ya tembló
    c.cfg["casa"]["distancia_km"] = 8
    assert c.p_salir(nueve) < base                   # lejos


def test_ciudadano_llega_a_la_hora_consistente_y_vota():
    a, c = jornada_con_ciudadano({"decision": {"b0": 10}, "ciudadano": {"ocupado": []}})
    assert c.estado == "SE_FUE" and c.resultado == "VOTO"
    # Llega a la fila de A cuando su reloj marca salida + viaje (A avanza de 60 en 60 s).
    llegada = next(e for e in server.modelo.registro.eventos if e["tipo"] == "LLEGADA_EXTERNA")
    t_llegada_a = hhmm_a_seg(llegada["hora"][:5]) + int(llegada["hora"][6:8])
    assert 0 <= t_llegada_a - c.t_llegada < 60
    assert c.decisiones[0]["sale"]
    el = next(e for e in server.modelo.registro.electores if e["externo_id"] == c.id)
    assert el["sexo"] == "M" and el["edad"] == 34


def test_ciudadano_que_nunca_se_anima_no_va():
    _, c = jornada_con_ciudadano({"decision": {"b0": -50}})
    assert c.estado == "NO_VA"
    assert not any(d["sale"] for d in c.decisiones)


def test_si_llega_despues_del_cierre_no_lo_reciben():
    a = TestClient(server.app)
    a.post("/reiniciar", json={"semilla": 1, "sismo": False, "robo": "ninguno"})
    while a.get("/extra/reloj").json()["hora"] < "18:00":
        a.post("/avanzar", json={"segundos": 600})
    c = Ciudadano(cargar_config(), a, 1)
    c.hora, c.t_llegada, c.estado = "18:05:00", 0, "EN_CAMINO"
    c.llegar()
    assert c.estado == "LLEGO_TARDE"


def test_estado_para_unity():
    a, c = jornada_con_ciudadano({"decision": {"b0": 10}}, paso=30)
    e = c.estado_json()
    assert {"hora", "estado", "estado_casilla", "resultado", "modo", "progreso", "lluvia", "p_salir", "motivo"} <= e.keys()
    assert e["progreso"] == 1.0 and e["modo"] in ("caminar", "camion", "auto")
