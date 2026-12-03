"""Estilo común de las gráficas (matplotlib, PNG para el reporte).

Colores: paleta categórica validada para daltonismo, en orden fijo. El color sigue a la
entidad (cada escenario tiene siempre el mismo color), nunca a su posición en el ranking.
"""
from __future__ import annotations

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402

SUPERFICIE = "#fcfcfb"
TEXTO = "#0b0b0b"
TEXTO_2 = "#52514e"
REJILLA = "#e4e3df"
GRIS = "#9a9893"

# Orden fijo de la paleta categórica (no se cicla: más de 8 series se agrupan en "Otros").
CATEGORICA = ["#2a78d6", "#eb6834", "#1baf7a", "#eda100", "#e87ba4", "#008300", "#6250d6", "#e34948"]
PRINCIPAL = CATEGORICA[0]
OSCURO = "#1c5cab"  # paso más oscuro del azul, para resaltar (p. ej. el ganador)

ESCENARIOS = ["base", "sismo", "robo_votacion", "robo_traslado"]
COLOR_ESCENARIO = dict(zip(ESCENARIOS, CATEGORICA))
NOMBRE_ESCENARIO = {"base": "Base", "sismo": "Sismo", "robo_votacion": "Robo en votación",
                    "robo_traslado": "Robo en traslado"}


def aplicar():
    plt.rcParams.update({
        "figure.facecolor": SUPERFICIE, "axes.facecolor": SUPERFICIE, "savefig.facecolor": SUPERFICIE,
        "axes.edgecolor": REJILLA, "axes.labelcolor": TEXTO_2, "axes.titlecolor": TEXTO,
        "axes.titlesize": 12, "axes.titleweight": "bold", "axes.titlelocation": "left",
        "axes.labelsize": 10, "axes.spines.top": False, "axes.spines.right": False,
        "axes.grid": True, "axes.grid.axis": "y", "grid.color": REJILLA, "grid.linewidth": 0.8,
        "axes.axisbelow": True, "xtick.color": TEXTO_2, "ytick.color": TEXTO_2,
        "xtick.labelsize": 9, "ytick.labelsize": 9, "legend.frameon": False, "legend.fontsize": 9,
        "lines.linewidth": 2, "font.family": "DejaVu Sans", "figure.dpi": 100, "savefig.dpi": 150,
        "savefig.bbox": "tight",
    })


def barras(ax, x, alturas, colores=None, ancho=0.8, **kw):
    """Barras con un hueco de superficie entre ellas (borde del color de fondo)."""
    return ax.bar(x, alturas, width=ancho, color=colores or PRINCIPAL, edgecolor=SUPERFICIE, linewidth=2, **kw)
