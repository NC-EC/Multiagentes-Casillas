"""Utilidades compartidas por los scripts de análisis: correr réplicas en paralelo e intervalos de confianza.

Cada réplica es una jornada completa con su propia semilla (0..n-1), así que los
resultados son reproducibles aunque se corran en paralelo.
"""
from __future__ import annotations

import math
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np

RAIZ = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(RAIZ / "brain"))
from casilla import CasillaModel  # noqa: E402
from casilla.config import cargar_parametros  # noqa: E402

ESCENARIOS = {
    "base": dict(sismo=False, robo="ninguno"),
    "sismo": dict(sismo=True, robo="ninguno"),
    "robo_votacion": dict(sismo=False, robo="votacion"),
    "robo_traslado": dict(sismo=False, robo="traslado"),
}


def correr(semilla: int, kw: dict, cambios: dict | None = None, completo: bool = False) -> dict:
    """Una jornada. Devuelve el resumen; con completo=True también los registros detallados."""
    p = cargar_parametros(cambios=cambios) if cambios else None
    m = CasillaModel(semilla=semilla, parametros=p, **kw)
    m.correr_jornada()
    r = m.resultados()
    for partido, votos in (r.pop("resultados") or {}).items():
        r[f"votos_{partido}"] = votos
    if not completo:
        return r
    reg = m.registro
    return {"resumen": r, "muestras": reg.muestras, "electores": reg.electores,
            "fases": reg.fases, "eventos": reg.eventos, "transiciones": reg.transiciones}


def _correr_tupla(args):
    return correr(*args)


def correr_replicas(n: int, kw: dict, cambios: dict | None = None, completo: bool = False,
                    procesos: int | None = None) -> list[dict]:
    """n réplicas (semillas 0..n-1) en paralelo, en el orden de las semillas."""
    trabajos = [(s, kw, cambios, completo) for s in range(n)]
    procesos = procesos or os.cpu_count() or 1
    if procesos == 1 or n == 1:
        return [_correr_tupla(t) for t in trabajos]
    with ProcessPoolExecutor(procesos) as ex:
        return list(ex.map(_correr_tupla, trabajos))


# t de Student, cuantil 0.975, por grados de libertad (para no depender de scipy).
_T975 = {1: 12.706, 2: 4.303, 3: 3.182, 4: 2.776, 5: 2.571, 6: 2.447, 7: 2.365, 8: 2.306, 9: 2.262,
         10: 2.228, 12: 2.179, 15: 2.131, 20: 2.086, 25: 2.060, 29: 2.045, 30: 2.042, 40: 2.021,
         60: 2.000, 120: 1.980}


def t975(gl: int) -> float:
    claves = sorted(_T975)
    if gl > claves[-1]:
        return 1.96
    return _T975[max(k for k in claves if k <= gl)]  # conservador: gl tabulado anterior = t más grande


def ic95(valores) -> tuple[float, float, float]:
    """Media e intervalo de confianza al 95 % con t de Student (n réplicas independientes)."""
    x = np.asarray([v for v in valores if v is not None and not (isinstance(v, float) and math.isnan(v))], dtype=float)
    if len(x) == 0:
        return (math.nan, math.nan, math.nan)
    media = float(x.mean())
    if len(x) < 2:
        return (media, media, media)
    h = t975(len(x) - 1) * float(x.std(ddof=1)) / math.sqrt(len(x))
    return (media, media - h, media + h)
