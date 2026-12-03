"""Gráficas e indicadores a partir de resultados/replicas. Dueño: Victor.

  python analysis/graficas.py        (replicas.py ya lo llama al terminar)
Genera en resultados/:
  graficas/01..11_*.png      las 10 gráficas del plan + voto por edad
  indicadores.csv / .md      cada indicador por escenario con media e IC 95 % entre réplicas
  reporte.html               tablero con todo, para la presentación
"""
from __future__ import annotations

import html
from pathlib import Path

import numpy as np
import pandas as pd

import estilo
from comun import RAIZ, cargar_parametros, ic95
from estilo import COLOR_ESCENARIO, ESCENARIOS, NOMBRE_ESCENARIO, plt

ENTRADA = RAIZ / "resultados" / "replicas"
RESULTADOS = RAIZ / "resultados"
SALIDA = RESULTADOS / "graficas"
P = cargar_parametros()
H0 = int(P["casilla"]["inicio_sim"][:2]) + int(P["casilla"]["inicio_sim"][3:]) / 60  # 7.5


NOMBRE_OPCION = {"SHEINBAUM": "Sheinbaum", "GALVEZ": "Gálvez", "MAYNEZ": "Máynez",
                 "NO_REGISTRADOS": "No registrados", "NULO": "Nulo"}


def nombre_opcion(clave: str) -> str:
    return NOMBRE_OPCION.get(clave, clave.replace("_", " ").title())


def hora(t):
    return t / 3600 + H0


def fmt_hora(h: float) -> str:
    return f"{int(h):02d}:{int(round((h % 1) * 60)) % 60:02d}"


def guardar(fig, nombre: str):
    fig.savefig(SALIDA / f"{nombre}.png")
    plt.close(fig)


def errores(df, col="media"):
    return [df[col] - df["bajo"], df["alto"] - df[col]]


def ic_por_grupo(df: pd.DataFrame, grupo: list[str], col: str) -> pd.DataFrame:
    filas = []
    for k, g in df.groupby(grupo):
        m, lo, hi = ic95(g[col])
        lo = max(lo, 0.0)  # todos los indicadores graficados son no negativos
        filas.append({**dict(zip(grupo, k if isinstance(k, tuple) else (k,))), "media": m, "bajo": lo, "alto": hi})
    return pd.DataFrame(filas)


# --------------------------------------------------------------------------- 1. espera por hora
def espera_por_hora(electores: pd.DataFrame):
    e = electores[(electores["escenario"] == "base") & electores["espera_s"].notna()].copy()
    e["hora"] = hora(e["t_llegada"]).astype(int)
    e["espera_min"] = e["espera_s"] / 60
    por_rep = e.groupby(["hora", "semilla"])["espera_min"].agg(media="mean", p95=lambda x: np.percentile(x, 95)).reset_index()
    fig, ax = plt.subplots(figsize=(8, 4))
    for col, nombre, color in [("media", "Media", estilo.CATEGORICA[0]), ("p95", "Percentil 95", estilo.CATEGORICA[1])]:
        t = ic_por_grupo(por_rep, ["hora"], col)
        ax.plot(t["hora"], t["media"], marker="o", markersize=5, color=color, label=nombre)
        ax.fill_between(t["hora"], t["bajo"], t["alto"], color=color, alpha=0.15, linewidth=0)
        ax.annotate(nombre, (t["hora"].iloc[-1], t["media"].iloc[-1]), xytext=(6, 0), textcoords="offset points",
                    color=estilo.TEXTO_2, fontsize=9, va="center")
    ax.set_xticks(sorted(e["hora"].unique()), [f"{h}:00" for h in sorted(e["hora"].unique())])
    ax.set(title="Espera en la fila por hora de llegada (escenario base)", xlabel="Hora de llegada",
           ylabel="Minutos (banda = IC 95 %)")
    ax.legend(loc="upper right")
    ax.set_ylim(bottom=0)
    guardar(fig, "01_espera_por_hora")


# --------------------------------------------------------------------------- 2. fila en el tiempo
def fila_en_el_tiempo(muestras: pd.DataFrame):
    # Robo en traslado es idéntico a base durante la votación (el robo ocurre después), así que no se dibuja.
    fig, ax = plt.subplots(figsize=(9, 4))
    for esc in ["base", "sismo", "robo_votacion"]:
        df = muestras[(muestras["escenario"] == esc) & (hora(muestras["t"]) <= 18.5)].copy()
        df["bloque"] = (df["t"] // 600) * 600  # promedio por bloques de 10 minutos
        por_rep = df.groupby(["bloque", "semilla"])["en_fila"].mean().reset_index()
        t = ic_por_grupo(por_rep, ["bloque"], "en_fila")
        x = hora(t["bloque"] + 300)
        ax.plot(x, t["media"], color=COLOR_ESCENARIO[esc], label=NOMBRE_ESCENARIO[esc])
        ax.fill_between(x, t["bajo"], t["alto"], color=COLOR_ESCENARIO[esc], alpha=0.12, linewidth=0)
    ax.set_xticks(range(8, 19), [f"{h}:00" for h in range(8, 19)])
    ax.set(title="Longitud de la fila durante la jornada", xlabel="Hora (bloques de 10 min; robo en traslado = base)",
           ylabel="Personas en fila (banda = IC 95 %)")
    ax.legend(ncols=4, loc="upper left")
    ax.set_ylim(bottom=0)
    guardar(fig, "02_fila_en_el_tiempo")


# --------------------------------------------------------------------------- 3. atendidos por hora
def atendidos_por_hora(electores: pd.DataFrame):
    v = electores[(electores["escenario"] == "base") & (electores["resultado"] == "VOTO")].copy()
    v["hora"] = hora(v["t_salida"]).astype(int)
    semillas = electores["semilla"].unique()
    horas = range(8, 19)
    conteo = (v.groupby(["hora", "semilla"]).size()
              .reindex(pd.MultiIndex.from_product([horas, semillas], names=["hora", "semilla"]), fill_value=0)
              .rename("n").reset_index())
    t = ic_por_grupo(conteo, ["hora"], "n")
    fig, ax = plt.subplots(figsize=(8, 4))
    estilo.barras(ax, [f"{h}:00" for h in t["hora"]], t["media"], yerr=errores(t),
                  error_kw={"ecolor": estilo.TEXTO_2, "elinewidth": 1, "capsize": 3})
    ax.set(title="Electores que votaron por hora (escenario base)", xlabel="Hora",
           ylabel="Votantes (barra de error = IC 95 %)")
    guardar(fig, "03_atendidos_por_hora")


# --------------------------------------------------------------------------- 4. abandonos
MOTIVOS = {"ABANDONO": "Abandonó la fila", "NO_REGRESO": "No regresó tras suspensión",
           "NO_ESPERO": "Llegó suspendida y se fue", "CASILLA_CERRADA": "Casilla cerrada", "NO_EN_LISTA": "No está en la lista"}


def abandonos(electores: pd.DataFrame):
    n_rep = electores.groupby("escenario")["semilla"].nunique()
    tabla = (electores[electores["resultado"].isin(MOTIVOS)].groupby(["escenario", "resultado"]).size()
             .unstack(fill_value=0).reindex(index=ESCENARIOS, columns=list(MOTIVOS), fill_value=0))
    tabla = tabla.div(n_rep.reindex(ESCENARIOS), axis=0)
    fig, ax = plt.subplots(figsize=(9, 4))
    izquierda = np.zeros(len(tabla))
    y = [NOMBRE_ESCENARIO[e] for e in tabla.index]
    for i, motivo in enumerate(MOTIVOS):
        ax.barh(y, tabla[motivo], left=izquierda, color=estilo.CATEGORICA[i], edgecolor=estilo.SUPERFICIE,
                linewidth=2, label=MOTIVOS[motivo])
        izquierda += tabla[motivo].values
    for yi, total in zip(y, izquierda):
        ax.annotate(f"{total:.1f}", (total, yi), xytext=(4, 0), textcoords="offset points", va="center",
                    color=estilo.TEXTO_2, fontsize=9)
    ax.invert_yaxis()
    ax.grid(axis="x")
    ax.grid(axis="y", visible=False)
    ax.tick_params(axis="y", length=0)
    ax.set(title="Electores que llegaron y no votaron, por motivo", xlabel="Personas por jornada (media de réplicas)")
    ax.legend(ncols=3, loc="upper center", bbox_to_anchor=(0.5, -0.18))
    guardar(fig, "04_abandonos")


# --------------------------------------------------------------------------- 5. duración de etapas (Gantt)
ETAPAS = ["INSTALACION", "VOTACION", "CIERRE_FILA", "ESCRUTINIO", "ACTA", "PREP", "TRASLADO"]
NOMBRE_ETAPA = {"INSTALACION": "Instalación", "VOTACION": "Votación", "SUSPENDIDA": "Suspendida",
                "CIERRE_FILA": "Cierre de fila", "ESCRUTINIO": "Escrutinio", "ACTA": "Acta",
                "PREP": "Captura PREP", "TRASLADO": "Traslado"}


def duraciones_por_replica(fases: pd.DataFrame) -> pd.DataFrame:
    """Inicio y duración total (sumando tramos) de cada fase en cada réplica."""
    filas = []
    for (esc, sem), f in fases.groupby(["escenario", "semilla"]):
        f = f.sort_values("t")
        ts = f["t"].tolist() + [None]
        for i, (_, r) in enumerate(f.iterrows()):
            if ts[i + 1] is None:
                continue
            filas.append({"escenario": esc, "semilla": sem, "fase": r["fase"], "inicio": r["t"],
                          "fin": ts[i + 1], "dur": ts[i + 1] - r["t"]})
    d = pd.DataFrame(filas)
    return (d.groupby(["escenario", "semilla", "fase"])
            .agg(inicio=("inicio", "min"), fin=("fin", "max"), dur=("dur", "sum")).reset_index())


def duracion_etapas(fases: pd.DataFrame):
    d = duraciones_por_replica(fases)
    fig, ejes = plt.subplots(2, 1, figsize=(9, 6), sharex=True)
    for ax, esc in zip(ejes, ["base", "sismo"]):
        b = d[d["escenario"] == esc]
        orden = [f for f in ETAPAS if f in set(b["fase"])]
        if "SUSPENDIDA" in set(b["fase"]):
            orden.insert(2, "SUSPENDIDA")
        for i, f in enumerate(orden):
            g = b[b["fase"] == f]
            ini, fin, dur = hora(g["inicio"].mean()), hora(g["fin"].mean()), g["dur"].mean() / 3600
            color = estilo.CATEGORICA[7] if f == "SUSPENDIDA" else estilo.PRINCIPAL
            ax.barh(i, fin - ini, left=ini, color=color, edgecolor=estilo.SUPERFICIE, linewidth=2, height=0.7)
            efectivos = " efectivos" if f == "VOTACION" and esc != "base" else ""
            ax.annotate(f"{dur * 60:.0f} min{efectivos}", (fin, i), xytext=(4, 0), textcoords="offset points",
                        va="center", fontsize=8, color=estilo.TEXTO_2)
        ax.set_yticks(range(len(orden)), [NOMBRE_ETAPA[f] for f in orden])
        ax.tick_params(axis="y", length=0)
        ax.invert_yaxis()
        ax.grid(axis="x")
        ax.grid(axis="y", visible=False)
        ax.set_title(f"Escenario {NOMBRE_ESCENARIO[esc].lower()}", fontsize=10)
    ejes[-1].set_xticks(range(8, 22), [f"{h}:00" for h in range(8, 22)])
    ejes[-1].set_xlabel("Hora (inicio y fin medios de cada etapa; etiqueta = minutos efectivos)")
    fig.suptitle("Duración de las etapas de la jornada", x=0.01, ha="left", fontweight="bold")
    guardar(fig, "05_duracion_etapas")
    tabla = d.groupby(["escenario", "fase"])["dur"].mean().div(60).unstack().round(1)
    tabla.to_csv(RESULTADOS / "duracion_etapas_min.csv")


# --------------------------------------------------------------------------- 6. ocupación de funcionarios
CATEGORIAS_OCUPACION = ["Instalación", "Atendiendo electores", "Esperando", "Incidentes y suspensiones",
                        "Escrutinio, acta y traslado"]


def ocupacion_funcionarios(ocupacion: pd.DataFrame):
    o = ocupacion[ocupacion["escenario"] == "base"]
    t = o.groupby(["rol", "categoria"])["segundos"].sum().unstack(fill_value=0)
    t = t.reindex(columns=CATEGORIAS_OCUPACION, fill_value=0)
    t = t.div(t.sum(axis=1), axis=0) * 100
    t = t.reindex(["Presidente", "Secretario", "Escrutador"])
    fig, ax = plt.subplots(figsize=(9, 3.6))
    izquierda = np.zeros(len(t))
    for i, cat in enumerate(CATEGORIAS_OCUPACION):
        barras = ax.barh(t.index, t[cat], left=izquierda, color=estilo.CATEGORICA[i], edgecolor=estilo.SUPERFICIE,
                         linewidth=2, label=cat)
        for b, v in zip(barras, t[cat]):
            if v >= 7:
                ax.annotate(f"{v:.0f} %", (b.get_x() + b.get_width() / 2, b.get_y() + b.get_height() / 2),
                            ha="center", va="center", fontsize=8, color="white")
        izquierda += t[cat].values
    ax.invert_yaxis()
    ax.set_xlim(0, 100)
    ax.grid(axis="x")
    ax.grid(axis="y", visible=False)
    ax.tick_params(axis="y", length=0)
    ax.set(title="Ocupación de los funcionarios (escenario base)", xlabel="% del tiempo de la jornada")
    ax.legend(ncols=3, loc="upper center", bbox_to_anchor=(0.5, -0.22))
    guardar(fig, "06_ocupacion_funcionarios")


# --------------------------------------------------------------------------- 7. participación vs real
def participacion(resumen: pd.DataFrame):
    real = P["casilla"]["participacion"] * 100
    t = ic_por_grupo(resumen.assign(p=resumen["participacion"] * 100), ["escenario"], "p").set_index("escenario")
    t = t.reindex(ESCENARIOS)
    fig, ax = plt.subplots(figsize=(8, 4))
    nombres = [NOMBRE_ESCENARIO[e] for e in t.index]
    barras = estilo.barras(ax, nombres, t["media"], colores=[COLOR_ESCENARIO[e] for e in t.index], ancho=0.6,
                           yerr=errores(t), error_kw={"ecolor": estilo.TEXTO_2, "elinewidth": 1, "capsize": 3})
    ax.bar_label(barras, labels=[f"{v:.1f} %" for v in t["media"]], label_type="center", color="white", fontsize=10)
    ax.axhline(real, color=estilo.TEXTO, linewidth=1, linestyle="--")
    ax.annotate(f"Real: {real:.1f} %", (-0.45, real), xytext=(0, 4), textcoords="offset points",
                ha="left", va="bottom", color=estilo.TEXTO, fontsize=9)
    ax.set(title="Participación simulada contra la real", ylabel="% de la lista nominal (error = IC 95 %)")
    ax.set_ylim(0, max(real, t["alto"].max()) * 1.15)
    guardar(fig, "07_participacion_vs_real")


# --------------------------------------------------------------------------- 8. votos y ganador
def votos_por_partido(resumen: pd.DataFrame):
    base = resumen[resumen["escenario"] == "base"]
    cols = [c for c in base.columns if c.startswith("votos_") and c != "votos_perdidos_robo"]
    filas = []
    for c in cols:
        m, lo, hi = ic95(base[c].fillna(0))
        lo = max(lo, 0.0)
        filas.append({"opcion": c.replace("votos_", ""), "media": m, "bajo": lo, "alto": hi})
    t = pd.DataFrame(filas).sort_values("media", ascending=False)
    ganador = base["ganador"].mode().iloc[0]
    veces = (base["ganador"] == ganador).sum()
    colores = [estilo.OSCURO if o == ganador else (estilo.GRIS if o == "NULO" else estilo.PRINCIPAL) for o in t["opcion"]]
    fig, ax = plt.subplots(figsize=(8, 4))
    barras = estilo.barras(ax, [nombre_opcion(o) for o in t["opcion"]], t["media"], colores=colores, yerr=errores(t),
                           error_kw={"ecolor": estilo.TEXTO_2, "elinewidth": 1, "capsize": 3})
    ax.bar_label(barras, labels=[f"{v:.0f}" for v in t["media"]], padding=4, color=estilo.TEXTO_2, fontsize=9)
    ax.set(title=f"Votos por opción (escenario base) · Ganador: {nombre_opcion(ganador)} en {veces} de {len(base)} réplicas",
           ylabel="Votos (error = IC 95 %)")
    guardar(fig, "08_votos_por_partido")


# --------------------------------------------------------------------------- 9. pirámide sexo y edad
def piramide(electores: pd.DataFrame):
    v = electores[(electores["escenario"] == "base") & (electores["resultado"] == "VOTO")]
    n_rep = v["semilla"].nunique()
    grupos = ["18-29", "30-44", "45-64", "65+"]
    t = v.groupby(["grupo_edad", "sexo"]).size().unstack(fill_value=0).reindex(grupos, fill_value=0) / n_rep
    fig, ax = plt.subplots(figsize=(8, 4))
    for sexo, signo, color, nombre in [("M", -1, estilo.CATEGORICA[0], "Mujeres"), ("H", 1, estilo.CATEGORICA[1], "Hombres")]:
        vals = t.get(sexo, pd.Series(0, index=grupos))
        barras = ax.barh(grupos, signo * vals, color=color, edgecolor=estilo.SUPERFICIE, linewidth=2, label=nombre)
        ax.bar_label(barras, labels=[f"{x:.0f}" for x in vals], padding=4, color=estilo.TEXTO_2, fontsize=9)
    lim = t.values.max() * 1.25
    ax.set_xlim(-lim, lim)
    ticks = ax.get_xticks()
    ax.set_xticks(ticks, [f"{abs(x):.0f}" for x in ticks])
    ax.axvline(0, color=estilo.REJILLA, linewidth=1)
    ax.grid(axis="x")
    ax.grid(axis="y", visible=False)
    ax.tick_params(axis="y", length=0)
    ax.set(title="Votantes por sexo y grupo de edad (escenario base)", xlabel="Votantes por jornada (media)",
           ylabel="Edad")
    ax.legend(loc="lower right")
    guardar(fig, "09_piramide_sexo_edad")


# --------------------------------------------------------------------------- 11. voto por grupo de edad
def voto_por_edad(electores: pd.DataFrame):
    v = electores[(electores["escenario"] == "base") & (electores["resultado"] == "VOTO")]
    grupos = ["18-29", "30-44", "45-64", "65+"]
    t = v.groupby(["grupo_edad", "voto"]).size().unstack(fill_value=0).reindex(grupos, fill_value=0)
    orden = [c for c in P["partidos"] if c in t.columns]  # orden fijo del YAML: el color sigue a la candidatura
    otros = [c for c in t.columns if c not in orden]
    t = t[orden + otros]
    t = t.div(t.sum(axis=1), axis=0) * 100
    colores = {c: estilo.CATEGORICA[i] for i, c in enumerate(orden)} | {c: estilo.GRIS for c in otros}
    fig, ax = plt.subplots(figsize=(9, 3.8))
    izquierda = np.zeros(len(t))
    for c in t.columns:
        barras = ax.barh(t.index, t[c], left=izquierda, color=colores[c], edgecolor=estilo.SUPERFICIE, linewidth=2,
                         label=nombre_opcion(c))
        for b, x in zip(barras, t[c]):
            if x >= 6:
                ax.annotate(f"{x:.0f} %", (b.get_x() + b.get_width() / 2, b.get_y() + b.get_height() / 2),
                            ha="center", va="center", fontsize=8, color="white")
        izquierda += t[c].values
    ax.invert_yaxis()
    ax.set_xlim(0, 100)
    ax.grid(axis="x")
    ax.grid(axis="y", visible=False)
    ax.tick_params(axis="y", length=0)
    ax.set(title="Voto por grupo de edad (escenario base)", xlabel="% de los votos del grupo", ylabel="Edad")
    ax.legend(ncols=6, loc="upper center", bbox_to_anchor=(0.5, -0.2))
    guardar(fig, "11_voto_por_edad")


# --------------------------------------------------------------------------- 10. impacto de cada evento
IMPACTO = {"votaron": "Votaron", "espera_p95_min": "Espera p95 (min)", "votos_validos_finales": "Votos que cuentan"}


def impacto_eventos(resumen: pd.DataFrame):
    r = resumen.copy()
    cols = [c for c in r.columns if c.startswith("votos_") and c != "votos_perdidos_robo"]
    r["votos_validos_finales"] = r[cols].fillna(0).sum(axis=1)  # 0 si el paquete se perdió sin PREP
    fig, ejes = plt.subplots(1, 3, figsize=(12, 3.8))
    for ax, (ind, titulo) in zip(ejes, IMPACTO.items()):
        t = ic_por_grupo(r, ["escenario"], ind).set_index("escenario").reindex(ESCENARIOS)
        nombres = [NOMBRE_ESCENARIO[e] for e in t.index]
        estilo.barras(ax, nombres, t["media"], colores=[COLOR_ESCENARIO[e] for e in t.index], ancho=0.65,
                      yerr=errores(t), error_kw={"ecolor": estilo.TEXTO_2, "elinewidth": 1, "capsize": 3})
        ax.set_title(titulo, fontsize=10)
        ax.tick_params(axis="x", rotation=30)
    ejes[0].set_ylabel("Media de réplicas (error = IC 95 %)")
    fig.suptitle("Impacto de cada evento extraordinario", x=0.01, y=1.03, ha="left", fontweight="bold")
    guardar(fig, "10_impacto_eventos")


# --------------------------------------------------------------------------- indicadores con IC 95 %
INDICADORES = {
    "votaron": "Votaron", "participacion": "Participación", "abandonos": "Abandonos",
    "no_regresaron": "No regresaron tras suspensión", "no_esperaron": "Llegaron a casilla suspendida y se fueron",
    "espera_promedio_min": "Espera promedio (min)", "espera_p95_min": "Espera p95 (min)",
    "votos_perdidos_robo": "Votos perdidos por robo", "protestas": "Protestas de representantes",
    "incidentes": "Incidentes en la hoja", "duracion_votacion_h": "Duración de la votación (h)",
    "hora_fin_h": "Fin de la jornada (h)",
}


def indicadores(resumen: pd.DataFrame, fases: pd.DataFrame):
    d = duraciones_por_replica(fases)
    vot = d[d["fase"] == "VOTACION"].set_index(["escenario", "semilla"])["dur"] / 3600
    r = resumen.set_index(["escenario", "semilla"]).copy()
    r["duracion_votacion_h"] = vot
    r["hora_fin_h"] = r["hora_fin"].map(lambda s: int(s[:2]) + int(s[3:5]) / 60)
    filas = []
    for ind, nombre in INDICADORES.items():
        for esc in ESCENARIOS:
            m, lo, hi = ic95(r.loc[esc, ind])
            lo = max(lo, 0.0)  # conteos, tiempos y proporciones: no hay negativos
            filas.append({"indicador": nombre, "escenario": NOMBRE_ESCENARIO[esc], "media": m, "ic_bajo": lo, "ic_alto": hi})
    t = pd.DataFrame(filas)
    t.round(4).to_csv(RESULTADOS / "indicadores.csv", index=False)

    def celda(fila):
        ind = fila["indicador"]
        if ind == "Participación":
            return f"{fila['media']:.1%} ({fila['ic_bajo']:.1%}–{fila['ic_alto']:.1%})"
        if ind == "Fin de la jornada (h)":
            return f"{fmt_hora(fila['media'])} ({fmt_hora(fila['ic_bajo'])}–{fmt_hora(fila['ic_alto'])})"
        return f"{fila['media']:.2f} ({fila['ic_bajo']:.2f}–{fila['ic_alto']:.2f})"

    t["valor"] = t.apply(celda, axis=1)
    tabla = t.pivot(index="indicador", columns="escenario", values="valor")
    tabla = tabla.reindex(index=list(INDICADORES.values()), columns=[NOMBRE_ESCENARIO[e] for e in ESCENARIOS])
    n = resumen.groupby("escenario")["semilla"].nunique().min()
    md = [f"Media e IC 95 % entre {n} réplicas por escenario.\n",
          "| Indicador | " + " | ".join(tabla.columns) + " |",
          "| --- |" + " --- |" * len(tabla.columns)]
    md += [f"| {i} | " + " | ".join(tabla.loc[i]) + " |" for i in tabla.index]
    (RESULTADOS / "indicadores.md").write_text("\n".join(md) + "\n", encoding="utf-8")
    return tabla, n


def reporte_html(tabla: pd.DataFrame, n: int):
    imgs = sorted(SALIDA.glob("[0-9][0-9]_*.png"))
    extra = [SALIDA / "sensibilidad.png"] if (SALIDA / "sensibilidad.png").exists() else []
    filas = "".join(f"<tr><th>{html.escape(i)}</th>" + "".join(f"<td>{html.escape(v)}</td>" for v in tabla.loc[i]) + "</tr>"
                    for i in tabla.index)
    cab = "".join(f"<th>{html.escape(c)}</th>" for c in tabla.columns)
    figuras = "".join(f'<figure><img src="graficas/{p.name}" alt="{p.stem}"></figure>' for p in imgs + extra)
    (RESULTADOS / "reporte.html").write_text(f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Casilla multiagente: resultados</title>
<style>
body {{ background:#fcfcfb; color:#0b0b0b; font-family: system-ui, sans-serif; margin:0 auto; max-width:1100px; padding:24px 16px; }}
h1 {{ font-size:1.6rem; margin:0 0 4px; }} p {{ color:#52514e; margin:0 0 20px; }}
table {{ border-collapse:collapse; width:100%; font-size:.85rem; margin-bottom:28px; }}
th, td {{ border-bottom:1px solid #e4e3df; padding:6px 8px; text-align:left; vertical-align:top; }}
thead th {{ color:#52514e; font-weight:600; }}
.tabla {{ overflow-x:auto; }}
.galeria {{ display:grid; grid-template-columns:repeat(auto-fit, minmax(min(100%, 480px), 1fr)); gap:20px; }}
figure {{ margin:0; }} img {{ width:100%; height:auto; border:1px solid #e4e3df; border-radius:8px; }}
</style></head><body>
<h1>Simulación multiagente de una casilla electoral</h1>
<p>{n} réplicas por escenario. Cada valor es la media con su intervalo de confianza al 95 %.</p>
<div class="tabla"><table><thead><tr><th>Indicador</th>{cab}</tr></thead><tbody>{filas}</tbody></table></div>
<div class="galeria">{figuras}</div>
</body></html>
""", encoding="utf-8")


def main(entrada: Path = ENTRADA):
    estilo.aplicar()
    SALIDA.mkdir(parents=True, exist_ok=True)
    leer = lambda nombre: pd.read_csv(Path(entrada) / f"{nombre}.csv")  # noqa: E731
    resumen, muestras, electores = leer("resumen"), leer("muestras"), leer("electores")
    fases, ocupacion = leer("fases"), leer("ocupacion")

    espera_por_hora(electores)
    fila_en_el_tiempo(muestras)
    atendidos_por_hora(electores)
    abandonos(electores)
    duracion_etapas(fases)
    ocupacion_funcionarios(ocupacion)
    participacion(resumen)
    votos_por_partido(resumen)
    piramide(electores)
    impacto_eventos(resumen)
    voto_por_edad(electores)
    tabla, n = indicadores(resumen, fases)
    reporte_html(tabla, n)
    print(tabla.to_string())
    print(f"Gráficas en {SALIDA}; tabla en {RESULTADOS / 'indicadores.md'}; tablero en {RESULTADOS / 'reporte.html'}")


if __name__ == "__main__":
    main()
