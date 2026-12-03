"""Corre N réplicas por escenario y deja todo en resultados/. Dueño: Victor.

Desde la raíz del repo, un solo comando:
  python analysis/replicas.py --n 30
Genera resultados/replicas/{resumen, muestras, electores, fases, eventos, ocupacion}.csv,
luego las gráficas (analysis/graficas.py) y la tabla de indicadores con IC 95 %.
Las réplicas corren en paralelo; la semilla i es siempre la misma, así que el resultado es reproducible.
"""
import argparse
import time
from pathlib import Path

import pandas as pd

from comun import ESCENARIOS, RAIZ, correr_replicas

# Agrupa los estados de los funcionarios para la gráfica de ocupación.
CATEGORIA_ESTADO = {
    "INSTALANDO": "Instalación",
    "RECIBIENDO": "Atendiendo electores", "BUSCANDO_EN_LISTA": "Atendiendo electores",
    "ENTINTANDO": "Atendiendo electores", "APOYANDO_MESA": "Atendiendo electores",
    "ESPERANDO": "Esperando",  # el presidente también: mesa vacía
    "ATENDIENDO_INCIDENTE": "Incidentes y suspensiones", "SUSPENDIDO": "Incidentes y suspensiones",
    "ESCRUTANDO": "Escrutinio, acta y traslado", "CANCELANDO_BOLETAS": "Escrutinio, acta y traslado",
    "CLASIFICANDO": "Escrutinio, acta y traslado", "CONTANDO": "Escrutinio, acta y traslado",
    "LLENANDO_ACTA": "Escrutinio, acta y traslado", "TRANSMITIENDO_PREP": "Escrutinio, acta y traslado",
    "TRASLADANDO": "Escrutinio, acta y traslado",
}
ROLES = ("Presidente", "Secretario", "Escrutador")


def ocupacion(transiciones: list[dict], t_fin: int) -> list[dict]:
    """Segundos que cada rol pasa en cada categoría de estado, de las 07:30 al fin de la jornada."""
    por_agente: dict[int, list[dict]] = {}
    for tr in transiciones:
        if tr["tipo"] in ROLES:
            por_agente.setdefault(tr["id"], []).append(tr)
    total: dict[tuple[str, str], float] = {}
    for trs in por_agente.values():
        t_prev, estado = 0, trs[0]["de"]
        for tr in trs + [{"t": t_fin, "a": None}]:
            cat = CATEGORIA_ESTADO.get(estado)
            if cat:
                clave = (trs[0]["tipo"], cat)
                total[clave] = total.get(clave, 0) + tr["t"] - t_prev
            t_prev, estado = tr["t"], tr["a"]
    return [{"rol": r, "categoria": c, "segundos": s} for (r, c), s in total.items()]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--n", type=int, default=30)
    ap.add_argument("--salida", default=str(RAIZ / "resultados" / "replicas"))
    ap.add_argument("--sin-graficas", action="store_true")
    a = ap.parse_args()

    tablas = {k: [] for k in ("resumen", "muestras", "electores", "fases", "eventos", "ocupacion")}
    inicio = time.time()
    for nombre, kw in ESCENARIOS.items():
        for semilla, r in enumerate(correr_replicas(a.n, kw, completo=True)):
            ids = {"escenario": nombre, "semilla": semilla}
            tablas["resumen"].append({**ids, **r["resumen"]})
            for k in ("muestras", "electores", "fases", "eventos"):
                tablas[k] += [{**ids, **x} for x in r[k]]
            tablas["ocupacion"] += [{**ids, **x} for x in ocupacion(r["transiciones"], r["fases"][-1]["t"])]
        print(f"{nombre}: {a.n} réplicas listas ({time.time() - inicio:.0f} s)")

    out = Path(a.salida)
    out.mkdir(parents=True, exist_ok=True)
    for k, filas in tablas.items():
        pd.DataFrame(filas).to_csv(out / f"{k}.csv", index=False)
    print(f"Guardado en {out}")

    if not a.sin_graficas:
        import graficas

        graficas.main(entrada=out)


if __name__ == "__main__":
    main()
