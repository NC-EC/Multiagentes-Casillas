"""Carga de parámetros y utilidades de tiempo."""
from __future__ import annotations

import copy
from pathlib import Path

import yaml

RUTA_PARAMETROS = Path(__file__).resolve().parent.parent / "config" / "parametros.yaml"


def cargar_parametros(ruta: str | Path | None = None, cambios: dict | None = None) -> dict:
    """Lee el YAML y aplica cambios anidados, p. ej. {"sismo": {"activo": False}}."""
    with open(ruta or RUTA_PARAMETROS, encoding="utf-8") as f:
        p = yaml.safe_load(f)
    if cambios:
        _fusionar(p, copy.deepcopy(cambios))
    return p


def _fusionar(base: dict, cambios: dict) -> None:
    for k, v in cambios.items():
        if isinstance(v, dict) and isinstance(base.get(k), dict):
            _fusionar(base[k], v)
        else:
            base[k] = v


def hhmm_a_seg(hhmm: str) -> int:
    """'08:30' -> segundos desde medianoche."""
    h, m = hhmm.split(":")
    return int(h) * 3600 + int(m) * 60


def seg_a_hhmm(seg: float) -> str:
    seg = int(seg)
    return f"{seg // 3600:02d}:{(seg % 3600) // 60:02d}:{seg % 60:02d}"
