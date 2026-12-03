"""The whole day (not just the summary) must be identical for the same seed."""
import pytest

from casilla import CasillaModel
from casilla.estados import Fase

SCENARIOS = [
    dict(sismo=None, robo=None),
    dict(sismo=True, robo="ninguno"),
    dict(sismo=False, robo="votacion"),
    dict(sismo=False, robo="traslado"),
]


def full_day(seed, chunk=None, **kw):
    m = CasillaModel(semilla=seed, **kw)
    if chunk is None:
        m.correr_jornada()
    else:
        while m.fase != Fase.TERMINADA:
            m.avanzar(chunk)
    reg = m.registro
    return {
        "resultados": m.resultados(),
        "eventos": reg.eventos,
        "fases": reg.fases,
        "transiciones": reg.transiciones,
        "electores": reg.electores,
        "muestras": reg.muestras,
        "estado": m.estado_json(),
    }


@pytest.mark.parametrize("scenario", SCENARIOS, ids=lambda s: f"sismo={s['sismo']}-robo={s['robo']}")
def test_same_seed_same_day(scenario):
    assert full_day(7, **scenario) == full_day(7, **scenario)


def test_stepping_in_chunks_matches_batch_run():
    # Unity advances the server a few seconds at a time; that must not change the day.
    assert full_day(11, chunk=7) == full_day(11)


def test_different_seed_different_day():
    assert full_day(1)["transiciones"] != full_day(2)["transiciones"]
