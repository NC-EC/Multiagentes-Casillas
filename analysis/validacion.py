"""Validación del escenario base contra la casilla real. Dueño: Nestor.

  python analysis/validacion.py [--n 30]              # solo compara
  python analysis/validacion.py --calibrar --escribir # ajusta casilla.factor_llegadas y lo guarda en el YAML

Criterio del plan: la participación simulada (media de n réplicas) debe quedar a ±3 puntos de la real.
Llegan más personas de las que votan (abandonos, no estar en la lista, desmayos), así que el número
de llegadas se multiplica por factor_llegadas, que se calibra aquí: f_nuevo = f · real / simulada.

Genera resultados/validacion.csv (participación) y resultados/validacion_votos.csv (porcentaje por opción).
"""
from __future__ import annotations

import argparse
import re

import pandas as pd

from comun import ESCENARIOS, RAIZ, cargar_parametros, correr_replicas, ic95

RUTA_YAML = RAIZ / "brain" / "config" / "parametros.yaml"
TOLERANCIA_PTS = 3.0


def medir(n: int, factor: float) -> tuple[list[dict], float, float, float]:
    rs = correr_replicas(n, ESCENARIOS["base"], cambios={"casilla": {"factor_llegadas": factor}})
    media, lo, hi = ic95([r["participacion"] for r in rs])
    return rs, media, lo, hi


def escribir_factor(factor: float) -> None:
    texto = RUTA_YAML.read_text(encoding="utf-8")
    nuevo, n = re.subn(r"(\n\s*factor_llegadas:\s*)[0-9.]+", rf"\g<1>{factor:.3f}", texto)
    if n != 1:
        raise SystemExit("No encontré casilla.factor_llegadas en parametros.yaml")
    RUTA_YAML.write_text(nuevo, encoding="utf-8")
    print(f"parametros.yaml: casilla.factor_llegadas = {factor:.3f}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--n", type=int, default=30)
    ap.add_argument("--calibrar", action="store_true", help="itera hasta quedar a menos de 0.5 puntos")
    ap.add_argument("--escribir", action="store_true", help="guarda el factor calibrado en parametros.yaml")
    a = ap.parse_args()

    p = cargar_parametros()
    real = p["casilla"]["participacion"]
    factor = p["casilla"].get("factor_llegadas", 1.0)
    rs, media, lo, hi = medir(a.n, factor)
    print(f"factor {factor:.3f}: participación {media:.1%} (IC95 {lo:.1%}–{hi:.1%}), real {real:.1%}")

    if a.calibrar:
        for _ in range(5):
            if abs(media - real) * 100 < 0.5:
                break
            factor *= real / media
            rs, media, lo, hi = medir(a.n, factor)
            print(f"factor {factor:.3f}: participación {media:.1%} (IC95 {lo:.1%}–{hi:.1%})")
        if a.escribir:
            escribir_factor(factor)

    dif = (media - real) * 100
    ok = abs(dif) <= TOLERANCIA_PTS
    salida = RAIZ / "resultados"
    salida.mkdir(exist_ok=True)
    pd.DataFrame([{
        "real": real, "simulada": media, "ic_bajo": lo, "ic_alto": hi, "diferencia_pts": dif,
        "factor_llegadas": factor, "n": a.n, "dentro_tolerancia": ok,
    }]).to_csv(salida / "validacion.csv", index=False)

    # Porcentaje por opción: el simulado debe parecerse al real (las probabilidades del YAML).
    tot = sum(p["partidos"].values())
    filas = []
    for partido, prob in p["partidos"].items():
        pct = []
        for r in rs:
            emitidos = sum(v for k, v in r.items() if k.startswith("votos_") and k != "votos_perdidos_robo")
            pct.append(r.get(f"votos_{partido}", 0) / emitidos * 100 if emitidos else 0)
        m, l, h = ic95(pct)
        real_pct = prob / tot * (1 - p["p_voto_nulo"]) * 100
        filas.append({"opcion": partido, "real_pct": real_pct, "simulado_pct": m, "ic_bajo": l, "ic_alto": h})
    pd.DataFrame(filas).round(2).to_csv(salida / "validacion_votos.csv", index=False)

    print(f"Diferencia: {dif:+.1f} puntos -> {'DENTRO' if ok else 'FUERA'} de ±{TOLERANCIA_PTS:.0f}")


if __name__ == "__main__":
    main()
