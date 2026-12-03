"""Análisis de sensibilidad del escenario base. Dueño: Nestor.

  python analysis/sensibilidad.py [--n 30]
Compara 1, 2 y 3 mamparas, y la participación real contra +10 puntos.
Genera resultados/sensibilidad.csv y resultados/graficas/sensibilidad.png.
"""
from __future__ import annotations

import argparse

import pandas as pd

import estilo
from comun import ESCENARIOS, RAIZ, cargar_parametros, correr_replicas, ic95
from estilo import plt

INDICADORES = {
    "espera_promedio_min": "Espera promedio (min)",
    "espera_p95_min": "Espera p95 (min)",
    "abandonos": "Abandonos",
    "participacion": "Participación",
}


def configuraciones(p: dict) -> dict[str, dict]:
    part = p["casilla"]["participacion"]
    mas10 = min(part + 0.10, 1.0)
    return {
        "1 mampara": {"casilla": {"mamparas": 1}},
        "2 mamparas (real)": {},
        "3 mamparas": {"casilla": {"mamparas": 3}},
        f"Participación +10 pts ({mas10:.0%})": {"casilla": {"participacion": mas10}},
        f"+10 pts y 3 mamparas": {"casilla": {"participacion": mas10, "mamparas": 3}},
    }


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--n", type=int, default=30)
    a = ap.parse_args()
    estilo.aplicar()

    filas = []
    for nombre, cambios in configuraciones(cargar_parametros()).items():
        rs = correr_replicas(a.n, ESCENARIOS["base"], cambios=cambios or None)
        fila = {"configuracion": nombre}
        for ind in INDICADORES:
            m, lo, hi = ic95([r[ind] for r in rs])
            fila |= {ind: m, f"{ind}_ic_bajo": lo, f"{ind}_ic_alto": hi}
        filas.append(fila)
        print(f"{nombre}: espera {fila['espera_promedio_min']:.1f} min, p95 {fila['espera_p95_min']:.1f}, "
              f"abandonos {fila['abandonos']:.1f}")
    df = pd.DataFrame(filas)
    (RAIZ / "resultados").mkdir(exist_ok=True)
    df.round(4).to_csv(RAIZ / "resultados" / "sensibilidad.csv", index=False)

    # Dos medidas de escala distinta -> dos paneles con su propio eje, no un eje doble.
    salida = RAIZ / "resultados" / "graficas"
    salida.mkdir(parents=True, exist_ok=True)
    fig, ejes = plt.subplots(1, 2, figsize=(11, 4))
    y = range(len(df))
    for ax, ind in zip(ejes, ["espera_p95_min", "abandonos"]):
        err = [df[ind] - df[f"{ind}_ic_bajo"], df[f"{ind}_ic_alto"] - df[ind]]
        ax.barh(list(y), df[ind], xerr=err, color=estilo.PRINCIPAL, edgecolor=estilo.SUPERFICIE, linewidth=2,
                error_kw={"ecolor": estilo.TEXTO_2, "elinewidth": 1, "capsize": 3})
        ax.set_yticks(list(y), df["configuracion"] if ax is ejes[0] else [""] * len(df))
        ax.tick_params(axis="y", length=0)
        ax.invert_yaxis()
        ax.grid(axis="x")
        ax.grid(axis="y", visible=False)
        ax.set(title=INDICADORES[ind], xlabel="media de réplicas (barra = IC 95 %)")
    fig.suptitle("Sensibilidad: mamparas y participación", x=0.01, y=1.04, ha="left", fontweight="bold")
    fig.savefig(salida / "sensibilidad.png")
    print(f"Guardado en {RAIZ / 'resultados'}")


if __name__ == "__main__":
    main()
