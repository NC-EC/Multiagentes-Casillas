"""Histograma de cada distribución del modelo, muestreada con las mismas funciones que usa el cerebro.
Dueño: Nestor.

  python analysis/distribuciones.py [--n 20000]
Genera resultados/graficas/distribuciones/*.png y resultados/distribuciones.csv
(media, desviación y percentiles de cada una, para docs/distribuciones.md).
"""
from __future__ import annotations

import argparse

import numpy as np
import pandas as pd

import estilo
from estilo import plt
from comun import RAIZ, cargar_parametros
from casilla import distribuciones as D  # noqa: E402  (comun agrega brain/ al path)

SALIDA = RAIZ / "resultados" / "graficas" / "distribuciones"


def continuas(p: dict) -> list[tuple[str, str, str, callable]]:
    """(clave, título, unidad, muestreador) para cada proceso continuo."""
    t, ev, s, r = p["tiempos"], p["eventos"], p["sismo"], p["robo_urnas"]
    rep = p["representantes"]
    e = p["escrutinio"]
    salida = [
        ("identificacion", "Identificación en la mesa (lognormal)", "s", lambda g: D.lognormal(g, **t["identificacion"])),
        ("mampara", "Tiempo en la mampara, menor de 65 (gamma)", "s",
         lambda g: D.gamma(g, t["mampara"]["media"], t["mampara"]["cv"])),
        ("mampara_65", "Tiempo en la mampara, 65 o más (gamma × factor)", "s",
         lambda g: D.gamma(g, t["mampara"]["media"], t["mampara"]["cv"]) * t["mampara"]["factor_65mas"]),
        ("urna_y_tinta", "Depositar y entintar (lognormal)", "s", lambda g: D.lognormal(g, **t["urna_y_tinta"])),
        ("paciencia", "Paciencia en la fila (Weibull)", "min", lambda g: D.weibull(g, **p["paciencia_min"])),
        ("retraso_suplente", "Retraso por funcionario ausente (lognormal)", "min",
         lambda g: D.lognormal(g, **t["retraso_suplente"]) / 60),
        ("desmayo", "Atención de un desmayo (lognormal)", "min", lambda g: D.lognormal(g, **ev["desmayo_atencion_min"])),
        ("protesta", "Atención de una protesta (lognormal)", "min", lambda g: D.lognormal(g, **rep["protesta_min"])),
        ("robo_suspension", "Suspensión por robo (lognormal)", "min", lambda g: D.lognormal(g, **r["suspension_min"])),
        ("abrir_urna", "Abrir la urna (lognormal)", "min", lambda g: D.lognormal(g, **e["abrir_urna_min"])),
        ("acta", "Llenar el acta (lognormal)", "min", lambda g: D.lognormal(g, **p["acta_min"])),
        ("prep_captura", "Captura PREP (lognormal)", "min", lambda g: D.lognormal(g, **p["prep"]["captura_min"])),
        ("traslado", "Traslado del paquete (lognormal)", "min", lambda g: D.lognormal(g, **p["traslado_min"])),
    ]
    for nivel in ("leve", "moderado", "fuerte"):
        salida.append((f"sismo_{nivel}", f"Suspensión por sismo {nivel} (lognormal)", "min",
                       lambda g, nivel=nivel: D.lognormal(g, **s["suspension_min"][nivel])))
    return salida


def histograma(clave, titulo, unidad, muestras):
    fig, ax = plt.subplots(figsize=(6, 3.4))
    ax.hist(muestras, bins=60, color=estilo.PRINCIPAL, edgecolor=estilo.SUPERFICIE, linewidth=0.6)
    media = float(np.mean(muestras))
    ax.axvline(media, color=estilo.TEXTO_2, linewidth=1, linestyle="--")
    ax.annotate(f"media {media:.1f} {unidad}", (media, ax.get_ylim()[1] * 0.92), xytext=(5, 0),
                textcoords="offset points", color=estilo.TEXTO_2, fontsize=9)
    ax.set(title=titulo, xlabel=unidad, ylabel="Frecuencia")
    fig.savefig(SALIDA / f"{clave}.png")
    plt.close(fig)


def llegadas(p):
    """Tasa esperada por hora del Poisson no homogéneo (antes de calibrar abandonos)."""
    c = p["casilla"]
    perfil = np.array(p["perfil_llegadas"], dtype=float)
    total = c["lista_nominal"] * c["participacion"] * c.get("factor_llegadas", 1.0)
    h0 = int(c["apertura"].split(":")[0])
    horas = [f"{h0 + i}:00" for i in range(len(perfil))]
    fig, ax = plt.subplots(figsize=(6, 3.4))
    estilo.barras(ax, horas, total * perfil / perfil.sum())
    ax.set(title="Llegadas esperadas por hora (Poisson no homogéneo)", ylabel="Electores por hora")
    ax.tick_params(axis="x", rotation=45)
    fig.savefig(SALIDA / "llegadas.png")
    plt.close(fig)


def categoricas(p):
    for clave, titulo, probs in [
        ("partidos", "Opción de voto (categórica)", p["partidos"]),
        ("grupos_edad", "Grupo de edad del elector (categórica)", p["poblacion"]["grupos_edad"]),
        ("intensidad_sismo", "Intensidad del sismo (categórica)", p["sismo"]["intensidad"]),
    ]:
        tot = sum(probs.values())
        orden = sorted(probs, key=probs.get, reverse=True) if clave == "partidos" else list(probs)
        fig, ax = plt.subplots(figsize=(6, 3.4))
        barras = estilo.barras(ax, orden, [probs[k] / tot * 100 for k in orden])
        ax.bar_label(barras, fmt="%.0f %%", color=estilo.TEXTO_2, fontsize=9, padding=2)
        ax.set(title=titulo, ylabel="Probabilidad (%)")
        fig.savefig(SALIDA / f"{clave}.png")
        plt.close(fig)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--n", type=int, default=20_000)
    a = ap.parse_args()
    estilo.aplicar()
    SALIDA.mkdir(parents=True, exist_ok=True)
    p = cargar_parametros()
    g = np.random.default_rng(0)

    filas = []
    for clave, titulo, unidad, f in continuas(p):
        x = np.array([f(g) for _ in range(a.n)])
        histograma(clave, titulo, unidad, x)
        filas.append({"proceso": clave, "unidad": unidad, "media": x.mean(), "desv": x.std(),
                      "p5": np.percentile(x, 5), "p50": np.percentile(x, 50), "p95": np.percentile(x, 95)})
    llegadas(p)
    categoricas(p)
    tabla = pd.DataFrame(filas).round(2)
    tabla.to_csv(RAIZ / "resultados" / "distribuciones.csv", index=False)
    print(tabla.to_string(index=False))
    print(f"Histogramas en {SALIDA}")


if __name__ == "__main__":
    main()
