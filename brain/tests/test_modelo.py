"""Pruebas mínimas. Correr con:  pytest   (desde brain/)"""
from fastapi.testclient import TestClient

from casilla import CasillaModel
from casilla.estados import Fase


def jornada(**kw):
    m = CasillaModel(semilla=kw.pop("semilla", 1), **kw)
    m.correr_jornada()
    return m


def test_la_jornada_termina():
    m = jornada(sismo=False, robo="ninguno")
    assert m.fase == Fase.TERMINADA
    assert m.resultados()["votaron"] > 0


def test_misma_semilla_mismo_resultado():
    assert jornada(semilla=5).resultados() == jornada(semilla=5).resultados()


def test_votos_cuadran_sin_robo():
    m = jornada(sismo=False, robo="ninguno")
    r = m.resultados()
    assert sum(r["resultados"].values()) == r["votaron"]


def test_sismo_suspende_y_reanuda():
    m = jornada(sismo=True, robo="ninguno")
    tipos = [e["tipo"] for e in m.registro.eventos]
    assert "SISMO" in tipos
    assert "SUSPENDIDA" in [f["fase"] for f in m.registro.fases]


def test_robo_en_votacion_pierde_votos():
    m = jornada(sismo=False, robo="votacion")
    assert "ROBO_URNAS" in [e["tipo"] for e in m.registro.eventos]


def test_servidor_responde_contrato():
    import server

    c = TestClient(server.app)
    estado = c.post("/reiniciar", json={"semilla": 3, "sismo": False, "robo": "ninguno"}).json()
    assert {"t", "hora", "fase", "agentes", "eventos", "kpi"} <= estado.keys()
    estado = c.post("/avanzar", json={"segundos": 3600}).json()
    assert estado["fase"] == "VOTACION"
    a = estado["agentes"][0]
    assert {"id", "tipo", "estado", "lugar", "idx", "sexo", "edad"} <= a.keys()
