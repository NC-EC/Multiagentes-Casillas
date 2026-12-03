"""Probabilidad de voto según el perfil del elector (sexo y edad). Dueños: Nestor (datos) y Paul (regla).

Cada elector vota con  P(c | sexo, edad) ∝ base_c · afinidad_c(sexo) · afinidad_c(edad).

- afinidad_c(g) = P(g | votante de c) / P(g): qué tanto está sobrerrepresentado el grupo g entre los
  simpatizantes de c (encuesta FES / Ultra-Lab 2024, ver parametros.yaml). Por Bayes, es proporcional a P(c | g).
- base_c se calibra al crear el modelo para que, promediando sobre la población de la casilla
  (sexo y edad de la lista nominal), cada candidatura reciba exactamente su porcentaje real.

Así el resultado agregado sigue siendo el de la casilla, pero un joven y una persona mayor votan distinto.
Opciones sin datos de perfil (p. ej. NO_REGISTRADOS) tienen afinidad 1.
"""
from __future__ import annotations


def _grupo_encuesta(edad: int, grupos: dict) -> str:
    for g in grupos:
        lo, _, hi = g.partition("-")
        lo = int(lo.rstrip("+"))
        hi = int(hi) if hi else 200
        if lo <= edad <= hi:
            return g
    raise ValueError(f"Edad {edad} fuera de los grupos de la encuesta")


def _afinidades(composicion: dict[str, dict[str, float]], peso: dict[str, float]) -> dict[str, dict[str, float]]:
    """composicion[grupo][candidatura] = % de los simpatizantes de esa candidatura que están en el grupo."""
    afin = {}
    for g, por_cand in composicion.items():
        promedio = sum(por_cand[c] * peso[c] for c in peso) / sum(peso.values())  # P(g) en la encuesta
        afin[g] = {c: por_cand[c] / promedio for c in por_cand}
    return afin


class ModeloVoto:
    """Precalcula las probabilidades por perfil. No usa aleatoriedad: el sorteo lo hace el elector."""

    def __init__(self, p: dict, edades_poblacion: list[tuple[str, int, float]]):
        """edades_poblacion: (sexo, edad, peso) de la población de la casilla, para calibrar."""
        self.objetivo = {k: v / sum(p["partidos"].values()) for k, v in p["partidos"].items()}
        cfg = p.get("voto_por_perfil", {})
        self.activo = cfg.get("activo", False)
        self._cache: dict[tuple[str, str], dict[str, float]] = {}
        if not self.activo:
            return
        peso = cfg["propension_encuesta"]
        self.grupos_edad = cfg["composicion_edad"]
        self.af_edad = _afinidades(cfg["composicion_edad"], peso)
        self.af_sexo = _afinidades(cfg["composicion_sexo"], peso)
        self.base = dict(self.objetivo)
        self._calibrar(edades_poblacion, cfg.get("iteraciones", 50))

    def _factor(self, c: str, sexo: str, g_edad: str) -> float:
        return self.af_edad[g_edad].get(c, 1.0) * self.af_sexo[sexo].get(c, 1.0)

    def _probs(self, sexo: str, g_edad: str) -> dict[str, float]:
        w = {c: b * self._factor(c, sexo, g_edad) for c, b in self.base.items()}
        tot = sum(w.values())
        return {c: v / tot for c, v in w.items()}

    def _calibrar(self, poblacion, iteraciones: int) -> None:
        """Ajuste iterativo (raking) de base_c hasta que el promedio poblacional sea el objetivo."""
        celdas: dict[tuple[str, str], float] = {}
        for sexo, edad, w in poblacion:
            clave = (sexo, _grupo_encuesta(edad, self.grupos_edad))
            celdas[clave] = celdas.get(clave, 0.0) + w
        total = sum(celdas.values())
        for _ in range(iteraciones):
            implicito = {c: 0.0 for c in self.base}
            for (sexo, g), w in celdas.items():
                for c, pc in self._probs(sexo, g).items():
                    implicito[c] += pc * w / total
            self.base = {c: self.base[c] * self.objetivo[c] / implicito[c] if implicito[c] > 0 else 0.0
                         for c in self.base}
        self.marginal = implicito

    def probabilidades(self, sexo: str, edad: int) -> dict[str, float]:
        if not self.activo:
            return self.objetivo
        clave = (sexo, _grupo_encuesta(edad, self.grupos_edad))
        if clave not in self._cache:
            self._cache[clave] = self._probs(*clave)
        return self._cache[clave]
