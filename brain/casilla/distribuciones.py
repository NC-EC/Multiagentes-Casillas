"""Distribuciones de probabilidad usadas por el modelo. Dueño: Nestor.

Todas reciben un numpy.random.Generator para que la semilla controle toda la corrida.
La justificación de cada elección va en docs/distribuciones.md.
"""
from __future__ import annotations

import math

import numpy as np


def lognormal(rng: np.random.Generator, media: float, desv: float) -> float:
    """Lognormal parametrizada por media y desviación de la variable (no del logaritmo)."""
    s2 = math.log(1 + (desv / media) ** 2)
    return float(rng.lognormal(math.log(media) - s2 / 2, math.sqrt(s2)))


def gamma(rng: np.random.Generator, media: float, cv: float) -> float:
    """Gamma parametrizada por media y coeficiente de variación."""
    k = 1 / cv**2
    return float(rng.gamma(k, media / k))


def weibull(rng: np.random.Generator, forma: float, escala: float) -> float:
    return float(escala * rng.weibull(forma))


def bernoulli(rng: np.random.Generator, p: float) -> bool:
    return bool(rng.random() < p)


def categorica(rng: np.random.Generator, probs: dict[str, float]) -> str:
    claves = list(probs)
    p = np.array([probs[k] for k in claves], dtype=float)
    return claves[int(rng.choice(len(claves), p=p / p.sum()))]


def uniforme(rng: np.random.Generator, a: float, b: float) -> float:
    return float(rng.uniform(a, b))
