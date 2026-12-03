"""Llena parametros.yaml con datos reales del INE de una casilla. Dueño: Nestor.

Fuentes (descargar a datos/fuentes/, que no se sube a git):
  - https://computos2024.ine.mx/20240608_2030_COMPUTOS.zip  (cómputos distritales 2024; trae PRES_2024.csv por casilla)
  - https://ine.mx/wp-content/uploads/2024/07/DatosAbiertos-derfe-pdln_edms_re_20240606.xlsx
    (lista nominal por sección, sexo y rango de edad, corte 6 jun 2024)

  python analysis/datos_ine.py                          # elige una casilla representativa del distrito
  python analysis/datos_ine.py --casilla 141234B0100    # usa una casilla concreta (CLAVE_CASILLA)
  python analysis/datos_ine.py --solo-mostrar           # no escribe nada

Escribe brain/config/parametros.yaml (respetando sus comentarios) y datos/casilla_real.md.
Las opciones de voto son por candidatura: los votos de cada partido y coalición se suman a su candidata o candidato.
"""
from __future__ import annotations

import argparse
import re
import zipfile
from pathlib import Path

import numpy as np
import openpyxl
import pandas as pd

RAIZ = Path(__file__).resolve().parent.parent
FUENTES = RAIZ / "datos" / "fuentes"
ZIP_COMPUTOS = FUENTES / "20240608_2030_COMPUTOS.zip"
XLSX_EDAD = FUENTES / "DatosAbiertos-derfe-pdln_edms_re_20240606.xlsx"
RUTA_YAML = RAIZ / "brain" / "config" / "parametros.yaml"
RUTA_FICHA = RAIZ / "datos" / "casilla_real.md"

URL_COMPUTOS = "https://computos2024.ine.mx/20240608_2030_COMPUTOS.zip"
URL_EDAD = "https://ine.mx/wp-content/uploads/2024/07/DatosAbiertos-derfe-pdln_edms_re_20240606.xlsx"

CANDIDATURAS = {
    "SHEINBAUM": ["MORENA", "PT", "PVEM", "PVEM_PT_MORENA", "PVEM_PT", "PVEM_MORENA", "PT_MORENA"],
    "GALVEZ": ["PAN", "PRI", "PRD", "PAN_PRI_PRD", "PAN_PRI", "PAN_PRD", "PRI_PRD"],
    "MAYNEZ": ["MC"],
    "NO_REGISTRADOS": ["CANDIDATO/A NO REGISTRADO/A"],
}
NOMBRE = {"SHEINBAUM": "Sheinbaum", "GALVEZ": "Gálvez", "MAYNEZ": "Máynez", "NO_REGISTRADOS": "No registrados"}
GRUPOS_EDAD = {
    "18-29": ["18", "19", "20_24", "25_29"],
    "30-44": ["30_34", "35_39", "40_44"],
    "45-64": ["45_49", "50_54", "55_59", "60_64"],
    "65+": ["65_Y_MAS"],
}


def _limpiar(s: pd.Series) -> pd.Series:
    return s.str.replace('="', "", regex=False).str.replace('"', "", regex=False).str.replace("'", "", regex=False)


def leer_computos(entidad: int, distrito: int) -> pd.DataFrame:
    with zipfile.ZipFile(ZIP_COMPUTOS) as z:
        interno = next(n for n in z.namelist() if n.endswith("_PRES.zip"))
        with zipfile.ZipFile(z.open(interno)) as zp:
            lineas = zp.read("PRES_2024.csv").decode("latin-1").splitlines()
    inicio = next(i for i, linea in enumerate(lineas) if linea.startswith("CLAVE_CASILLA"))
    df = pd.read_csv(pd.io.common.StringIO("\n".join(lineas[inicio:])), sep="|", dtype=str)
    for c in ("CLAVE_CASILLA", "ID_ENTIDAD", "ID_DISTRITO_FEDERAL", "SECCION", "ID_CASILLA", "EXT_CONTIGUA"):
        df[c] = _limpiar(df[c])
    df = df[(pd.to_numeric(df["ID_ENTIDAD"], errors="coerce") == entidad)
            & (pd.to_numeric(df["ID_DISTRITO_FEDERAL"], errors="coerce") == distrito)].copy()
    numericas = sum(CANDIDATURAS.values(), []) + ["VOTOS NULOS", "TOTAL_VOTOS_CALCULADOS", "LISTA_NOMINAL"]
    for c in numericas:
        df[c] = pd.to_numeric(df[c].str.replace(",", ""), errors="coerce").fillna(0)
    for cand, cols in CANDIDATURAS.items():
        df[cand] = df[cols].sum(axis=1)
    df["NULOS"] = df["VOTOS NULOS"]
    df["TOTAL"] = df["TOTAL_VOTOS_CALCULADOS"]
    df = df[df["TIPO_CASILLA"].isin(["B", "C"]) & (df["LISTA_NOMINAL"] > 0) & (df["TOTAL"] > 0)]
    df["PARTICIPACION"] = df["TOTAL"] / df["LISTA_NOMINAL"]
    return df


def leer_edad_sexo(entidad: int, seccion: int) -> dict:
    ws = openpyxl.load_workbook(XLSX_EDAD, read_only=True).active
    filas = ws.iter_rows(values_only=True)
    cab = [str(c).replace("\n", " ") for c in next(filas)]
    i_ent, i_sec = cab.index("CLAVE ENTIDAD"), cab.index("SECCION")
    for fila in filas:
        if fila[i_ent] == entidad and fila[i_sec] == seccion:
            d = dict(zip(cab, fila))
            break
    else:
        raise SystemExit(f"No encontré la sección {seccion} de la entidad {entidad} en {XLSX_EDAD.name}")
    grupos = {g: sum(d[f"LISTA_{r}_{s}"] for r in rangos for s in ("HOMBRES", "MUJERES")) for g, rangos in GRUPOS_EDAD.items()}
    return {
        "municipio": str(d["NOMBRE MUNICIPIO"]).strip(), "lista_seccion": d["LISTA NOMINAL"],
        "hombres": d["LISTA HOMBRES"], "mujeres": d["LISTA MUJERES"], "no_binario": d["LISTA NO BINARIO"],
        "grupos": grupos,
    }


def elegir_casilla(df: pd.DataFrame) -> pd.Series:
    """La casilla básica urbana más parecida al distrito en lista nominal, participación y votos."""
    tot = df[list(CANDIDATURAS)].sum()
    reparto_dist = tot / df["TOTAL"].sum()
    part_dist = df["TOTAL"].sum() / df["LISTA_NOMINAL"].sum()
    c = df[(df["TIPO_CASILLA"] == "B") & (df["CASILLA"] == "Urbana")].copy()
    reparto = c[list(CANDIDATURAS)].div(c["TOTAL"], axis=0)
    c["distancia"] = ((c["LISTA_NOMINAL"] - df["LISTA_NOMINAL"].median()).abs() / df["LISTA_NOMINAL"].std()
                      + (c["PARTICIPACION"] - part_dist).abs() / df["PARTICIPACION"].std()
                      + (reparto - reparto_dist).abs().sum(axis=1) / 0.10)
    return c.sort_values("distancia").iloc[0]


# --------------------------------------------------------------------------- escribir resultados
def _reemplazar(texto: str, patron: str, nuevo: str) -> str:
    salida, n = re.subn(patron, nuevo, texto, count=1, flags=re.M)
    if n != 1:
        raise SystemExit(f"No encontré en parametros.yaml: {patron}")
    return salida


def _bloque(nombre: str, valores: dict, sangria: int, comentario: str) -> str:
    esp = " " * sangria
    filas = "\n".join(f'{esp}  {k if not re.search(r"[-+]", k) else chr(34) + k + chr(34)}: {v}' for k, v in valores.items())
    return f"{esp}{nombre}:{comentario}\n{filas}\n"


def escribir_yaml(c: pd.Series, demo: dict, probs: dict, p_nulo: float) -> None:
    t = RUTA_YAML.read_text(encoding="utf-8")
    seccion = f"{int(c['ID_ENTIDAD']):02d}-{int(c['SECCION']):04d}"
    t = _reemplazar(t, r"^(?:# TODO\(Nestor\).*\n# y anotar.*\n|# Datos reales:.*\n)",
                    "# Datos reales: casilla elegida con analysis/datos_ine.py; fuentes en datos/casilla_real.md.\n")
    t = _reemplazar(t, r'^  seccion: .*$', f'  seccion: "{seccion}"         # entidad-sección (INE)')
    t = _reemplazar(t, r'^  tipo: .*$', f'  tipo: "{"basica" if c["TIPO_CASILLA"] == "B" else "contigua"}"            # basica | contigua  ({c["CLAVE_CASILLA"]})')
    t = _reemplazar(t, r"^  lista_nominal: .*$", f"  lista_nominal: {int(c['LISTA_NOMINAL'])}        # cómputos 2024")
    t = _reemplazar(t, r"^  participacion: .*$", f"  participacion: {c['PARTICIPACION']:.4f}   # cómputos 2024: total de votos / lista nominal")
    t = _reemplazar(t, r"^poblacion:.*\n(?:  .*\n|    .*\n)+?(?=  p_discapacidad)",
                    "poblacion:                  # lista nominal de la sección por sexo y edad (DERFE, 6 jun 2024)\n"
                    f"  p_mujer: {demo['mujeres'] / (demo['mujeres'] + demo['hombres']):.4f}\n"
                    + _bloque("grupos_edad", {g: round(n / sum(demo["grupos"].values()), 4) for g, n in demo["grupos"].items()}, 2, ""))
    t = _reemplazar(t, r"^# Probabilidad de voto por (?:opción|candidatura).*\npartidos:\n(?:  .*\n)+",
                    "# Probabilidad de voto por candidatura (votos válidos de la casilla, cómputos 2024).\n"
                    + _bloque("partidos", {k: round(v, 4) for k, v in probs.items()}, 0, ""))
    t = _reemplazar(t, r"^p_voto_nulo: .*$", f"p_voto_nulo: {p_nulo:.4f}        # cómputos 2024")
    RUTA_YAML.write_text(t, encoding="utf-8")


def escribir_ficha(c, demo, probs, p_nulo, dist: pd.DataFrame) -> None:
    votos = {k: int(c[k]) for k in CANDIDATURAS}
    part_dist = dist["TOTAL"].sum() / dist["LISTA_NOMINAL"].sum()
    rep_dist = dist[list(CANDIDATURAS)].sum() / dist["TOTAL"].sum()
    g = demo["grupos"]
    tg = sum(g.values())
    filas = [
        ("Entidad / distrito / sección", f"Jalisco (14) / distrito federal {int(c['ID_DISTRITO_FEDERAL']):02d}, cabecera {c['DISTRITO_FEDERAL'].title()} / sección {int(c['SECCION'])}, municipio {demo['municipio'].title()}", "cómputos"),
        ("Casilla", f"{c['CLAVE_CASILLA']} ({'básica' if c['TIPO_CASILLA'] == 'B' else 'contigua'}, {c['CASILLA'].lower()})", "cómputos"),
        ("Cómo se eligió", f"la básica urbana del distrito más parecida a la mediana en lista nominal, participación y votos (`analysis/datos_ine.py`), entre {len(dist)} casillas básicas y contiguas", "—"),
        ("Lista nominal de la casilla", f"{int(c['LISTA_NOMINAL'])}", "cómputos"),
        ("Votantes reales (elección presidencial 2024)", f"{int(c['TOTAL'])}", "cómputos"),
        ("Participación (%)", f"{c['PARTICIPACION']:.1%} (distrito: {part_dist:.1%})", "cómputos"),
        ("Votos por candidatura en la casilla", ", ".join(f"{NOMBRE[k]} {v}" for k, v in votos.items())
         + " (distrito: " + ", ".join(f"{NOMBRE[k]} {rep_dist[k]:.1%}" for k in CANDIDATURAS) + ")", "cómputos"),
        ("Votos nulos", f"{int(c['NULOS'])} ({p_nulo:.1%})", "cómputos"),
        ("Lista nominal por sexo (sección)", f"mujeres {demo['mujeres']}, hombres {demo['hombres']}, no binario {demo['no_binario']}", "DERFE"),
        ("Lista nominal por grupo de edad (sección)", ", ".join(f"{k}: {v / tg:.1%}" for k, v in g.items()), "DERFE"),
        ("Tipo de acta / cómputo", f"{c['OBSERVACIONES']}", "cómputos"),
        ("Hora de instalación y de captura PREP", "no disponible por casilla en estas bases; el perfil de llegadas sigue siendo supuesto", "—"),
    ]
    fuentes = {"cómputos": f"[Cómputos distritales 2024, PRES_2024.csv]({URL_COMPUTOS})",
               "DERFE": f"[Lista nominal por sección, sexo y edad, 6 jun 2024]({URL_EDAD})", "—": "—"}
    md = ["# Ficha de la casilla real — Dueño: Nestor", "",
          "Generada por `python analysis/datos_ine.py`. Estos números alimentan `brain/config/parametros.yaml`.", "",
          "| Dato | Valor | Fuente |", "| --- | --- | --- |"]
    md += [f"| {a} | {b} | {fuentes[f]} |" for a, b, f in filas]
    md += ["", "## Notas", "",
           "- Las opciones de voto son por **candidatura**: los votos de cada partido y coalición se suman a su candidatura "
           "(Sheinbaum: MORENA, PT, PVEM y sus combinaciones; Gálvez: PAN, PRI, PRD y sus combinaciones; Máynez: MC).",
           "- El sexo y la edad son de la **sección**: las casillas de una sección se reparten por apellido, así que su composición es prácticamente la misma.",
           f"- La lista tiene {demo['no_binario']} personas no binarias; el modelo solo distingue mujer y hombre, así que `p_mujer` se calcula sobre ambos.",
           "- Para usar otra casilla (por ejemplo, donde votó alguien del equipo): `python analysis/datos_ine.py --casilla <CLAVE_CASILLA>`.",
           "- Después de cambiar de casilla: `python analysis/validacion.py --calibrar --escribir`.", ""]
    RUTA_FICHA.write_text("\n".join(md), encoding="utf-8")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--entidad", type=int, default=14)
    ap.add_argument("--distrito", type=int, default=6)
    ap.add_argument("--casilla", help="CLAVE_CASILLA, p. ej. 141234B0100")
    ap.add_argument("--solo-mostrar", action="store_true")
    a = ap.parse_args()
    for f, url in ((ZIP_COMPUTOS, URL_COMPUTOS), (XLSX_EDAD, URL_EDAD)):
        if not f.exists():
            raise SystemExit(f"Falta {f.relative_to(RAIZ)}. Descárgalo de {url}")

    dist = leer_computos(a.entidad, a.distrito)
    if a.casilla:
        sel = dist[dist["CLAVE_CASILLA"] == a.casilla]
        if sel.empty:
            raise SystemExit(f"No encontré la casilla {a.casilla} en el distrito {a.distrito}")
        c = sel.iloc[0]
    else:
        c = elegir_casilla(dist)
    demo = leer_edad_sexo(a.entidad, int(c["SECCION"]))
    validos = c["TOTAL"] - c["NULOS"]
    probs = {k: float(c[k]) / validos for k in CANDIDATURAS}
    p_nulo = float(c["NULOS"]) / float(c["TOTAL"])

    print(f"Casilla {c['CLAVE_CASILLA']} sección {int(c['SECCION'])} ({demo['municipio'].strip()}), "
          f"lista {int(c['LISTA_NOMINAL'])}, votaron {int(c['TOTAL'])} ({c['PARTICIPACION']:.1%})")
    print("  votos válidos:", {k: f"{v:.1%}" for k, v in probs.items()}, f"nulos {p_nulo:.1%}")
    print("  edad:", {k: f"{v / sum(demo['grupos'].values()):.1%}" for k, v in demo["grupos"].items()},
          f"mujeres {demo['mujeres'] / (demo['mujeres'] + demo['hombres']):.1%}")
    if not a.solo_mostrar:
        escribir_yaml(c, demo, probs, p_nulo)
        escribir_ficha(c, demo, probs, p_nulo, dist)
        print(f"Escrito {RUTA_YAML.relative_to(RAIZ)} y {RUTA_FICHA.relative_to(RAIZ)}")
        print("Siguiente: python analysis/validacion.py --calibrar --escribir")


if __name__ == "__main__":
    np.seterr(all="ignore")
    main()
