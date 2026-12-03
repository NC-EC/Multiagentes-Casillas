"""Ciudadano en casa (computadora B) para la EXPO. Dueño: Victor.

La computadora A corre el cerebro (brain/server.py) y es dueña del reloj. Este programa:
  1. lee el reloj de A (GET /extra/reloj),
  2. cada 30 min simulados decide si sale a votar (logística: interés, distancia, lluvia, ocupación, hábito, sismo),
  3. si sale, viaja (caminar / camión / auto, tiempo lognormal) y al llegar se mete a la fila de A
     (POST /extra/llegada) con su identidad,
  4. sigue su estado dentro de la casilla (GET /extra/estado/{id}).
Además sirve su propio estado en GET /ciudadano (puerto 8001) para la escena del extra en Unity.

Correr en B (con A en la misma red y el reloj de A avanzando, por Unity o por brain/reloj.py):
  python extra/ciudadano/ciudadano.py --url http://<IP_A>:8000 [--semilla 1] [--puerto 8001]
"""
from __future__ import annotations

import argparse
import math
import sys
import threading
import time
from pathlib import Path

import numpy as np
import yaml

RAIZ = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(RAIZ / "brain"))
from casilla import distribuciones as D  # noqa: E402
from casilla.config import hhmm_a_seg, seg_a_hhmm  # noqa: E402

RUTA_CONFIG = Path(__file__).resolve().parent / "config.yaml"
TERMINADOS = {"NO_VA", "LLEGO_TARDE", "SE_FUE"}


def cargar_config(ruta: str | Path | None = None, cambios: dict | None = None) -> dict:
    with open(ruta or RUTA_CONFIG, encoding="utf-8") as f:
        cfg = yaml.safe_load(f)
    for seccion, valores in (cambios or {}).items():
        cfg[seccion] = {**cfg.get(seccion, {}), **valores}
    return cfg


def logistica(z: float) -> float:
    return 1 / (1 + math.exp(-z))


class Ciudadano:
    """Estados propios: EN_CASA → EN_CAMINO → EN_CASILLA → SE_FUE, o NO_VA / LLEGO_TARDE."""

    def __init__(self, cfg: dict, cliente, semilla: int | None = None):
        self.cfg = cfg
        self.cliente = cliente          # httpx.Client o TestClient: .get/.post con base_url de A
        self.rng = np.random.default_rng(semilla)
        c = cfg["ciudadano"]
        self.id = c["externo_id"]
        self.estado = "EN_CASA"
        self.estado_casilla = None      # estado del elector dentro de A (EN_FILA, VOTANDO...)
        self.resultado = None           # VOTO, ABANDONO... al salir de la casilla
        self.motivo = ""
        self.hora = None
        self.t = 0
        self.sismo = None
        self.p_ultima = None
        self.lluvia = self._sortear_lluvia()
        self.proxima_eval = hhmm_a_seg(cfg["decision"]["desde"])
        self.modo = None
        self.t_salida = self.t_llegada = None
        self.decisiones: list[dict] = []   # bitácora para el reporte

    # ------------------------------------------------------------------ entorno
    def _sortear_lluvia(self) -> dict[int, bool]:
        """Clima del día: Bernoulli por hora, sorteado una vez con la semilla."""
        h0 = hhmm_a_seg(self.cfg["decision"]["desde"]) // 3600
        return {h0 + i: D.bernoulli(self.rng, p) for i, p in enumerate(self.cfg["clima"]["p_lluvia_por_hora"])}

    def llueve(self, seg_dia: float) -> bool:
        return self.lluvia.get(int(seg_dia // 3600), False)

    def ocupado(self, seg_dia: float) -> bool:
        return any(hhmm_a_seg(a) <= seg_dia < hhmm_a_seg(b) for a, b in self.cfg["ciudadano"]["ocupado"])

    # ------------------------------------------------------------------ decisión
    def p_salir(self, seg_dia: float, sismo: bool = False) -> float:
        d, c = self.cfg["decision"], self.cfg["ciudadano"]
        z = (d["b0"] + d["b_interes"] * c["interes"] - d["b_distancia"] * self.cfg["casa"]["distancia_km"]
             - d["b_lluvia"] * self.llueve(seg_dia) - d["b_ocupado"] * self.ocupado(seg_dia)
             + d["b_habito"] * c["habito"] - d["b_sismo"] * bool(sismo))
        return logistica(z)

    def elegir_modo(self, seg_dia: float) -> str:
        v = self.cfg["viaje"]
        if self.cfg["casa"]["distancia_km"] <= v["max_caminar_km"] and not self.llueve(seg_dia):
            return "caminar"
        return "auto" if self.cfg["ciudadano"]["tiene_auto"] else "camion"

    def tiempo_viaje(self, modo: str, seg_dia: float) -> float:
        v = self.cfg["viaje"]
        m = v[modo]
        media = self.cfg["casa"]["distancia_km"] / m["velocidad_kmh"] * 3600
        t = D.lognormal(self.rng, media, m["cv"] * media)
        if modo == "camion":
            t += D.lognormal(self.rng, **m["espera_min"]) * 60
        elif modo == "auto":
            t += m["estacionar_min"] * 60
        return t * (v["factor_lluvia"] if self.llueve(seg_dia) else 1.0)

    def evaluar(self, seg_dia: float) -> None:
        """Se ejecuta cada 'cada_min' minutos simulados mientras está en casa."""
        d = self.cfg["decision"]
        modo = self.elegir_modo(seg_dia)
        viaje = self.tiempo_viaje(modo, seg_dia)
        if seg_dia + viaje >= hhmm_a_seg(d["cierre"]):
            self.estado, self.motivo = "NO_VA", "ya no alcanza a llegar antes del cierre"
            self.decisiones.append({"hora": seg_a_hhmm(seg_dia), "p_salir": 0.0, "sale": False, "motivo": self.motivo})
            return
        p = self.p_salir(seg_dia, self.sismo)
        sale = D.bernoulli(self.rng, p)
        self.p_ultima = p
        self.decisiones.append({"hora": seg_a_hhmm(seg_dia), "p_salir": round(p, 4), "sale": sale,
                                "lluvia": self.llueve(seg_dia), "ocupado": self.ocupado(seg_dia),
                                "sismo": bool(self.sismo)})
        if sale:
            self.estado, self.modo = "EN_CAMINO", modo
            self.t_salida, self.t_llegada = seg_dia, seg_dia + viaje
            self.motivo = f"sale en {modo}, llega en {viaje / 60:.0f} min"
        else:
            self.proxima_eval = seg_dia + d["cada_min"] * 60

    # ------------------------------------------------------------------ ciclo sincronizado con A
    def tick(self) -> None:
        """Una sincronización con el reloj de A. Llamar cada segundo real (o tras cada avance de A)."""
        reloj = self.cliente.get("/extra/reloj").json()
        self.t, self.hora = reloj["t"], reloj["hora"]
        self.sismo = self.sismo or reloj.get("sismo")
        ahora = hhmm_a_seg(self.hora[:5]) + int(self.hora[6:8])

        if self.estado == "EN_CASA":
            while self.estado == "EN_CASA" and ahora >= self.proxima_eval:
                self.evaluar(self.proxima_eval)
        if self.estado == "EN_CAMINO" and ahora >= self.t_llegada:
            self.llegar()
        if self.estado == "EN_CASILLA":
            r = self.cliente.get(f"/extra/estado/{self.id}").json()
            self.estado_casilla = r["estado"]
            if r["estado"] == "SE_FUE":
                self.estado, self.resultado = "SE_FUE", r.get("resultado")

    def llegar(self) -> None:
        c = self.cfg["ciudadano"]
        r = self.cliente.post("/extra/llegada", json={"externo_id": self.id, "sexo": c["sexo"], "edad": c["edad"]})
        if r.status_code == 200:
            self.estado, self.motivo = "EN_CASILLA", f"llegó a las {r.json()['hora']}"
        else:
            self.estado, self.motivo = "LLEGO_TARDE", r.json().get("detail", "la casilla no lo recibió")

    @property
    def terminado(self) -> bool:
        return self.estado in TERMINADOS

    def progreso(self) -> float:
        if self.estado != "EN_CAMINO":
            return 1.0 if self.estado in ("EN_CASILLA", "SE_FUE") else 0.0
        ahora = hhmm_a_seg(self.hora[:5]) + int(self.hora[6:8])
        return min(max((ahora - self.t_salida) / (self.t_llegada - self.t_salida), 0.0), 1.0)

    def estado_json(self) -> dict:
        """Lo que la escena del extra en Unity consulta en B (GET /ciudadano)."""
        seg = hhmm_a_seg(self.hora[:5]) if self.hora else hhmm_a_seg(self.cfg["decision"]["desde"])
        return {
            "hora": self.hora, "estado": self.estado, "estado_casilla": self.estado_casilla or "",
            "resultado": self.resultado or "", "modo": self.modo or "", "progreso": round(self.progreso(), 3),
            "lluvia": self.llueve(seg), "p_salir": self.p_ultima, "motivo": self.motivo,
        }


# --------------------------------------------------------------------------- programa de B
def servidor_b(ciudadano: Ciudadano):
    from fastapi import FastAPI

    app = FastAPI(title="Ciudadano en casa (computadora B)")

    @app.get("/ciudadano")
    def estado():
        return ciudadano.estado_json()

    @app.get("/ciudadano/decisiones")
    def decisiones():
        return ciudadano.decisiones

    return app


def main():
    import httpx
    import uvicorn

    ap = argparse.ArgumentParser()
    ap.add_argument("--url", default="http://localhost:8000", help="servidor de la computadora A")
    ap.add_argument("--semilla", type=int, default=1)
    ap.add_argument("--puerto", type=int, default=8001, help="puerto de B para Unity")
    ap.add_argument("--intervalo", type=float, default=1.0, help="segundos reales entre sincronizaciones")
    ap.add_argument("--config", default=None)
    a = ap.parse_args()

    ciudadano = Ciudadano(cargar_config(a.config), httpx.Client(base_url=a.url, timeout=5), a.semilla)

    def ciclo():
        anterior = None
        while not ciudadano.terminado:
            try:
                ciudadano.tick()
            except httpx.HTTPError as e:
                print(f"No hay conexión con A ({a.url}): {e}")
            if ciudadano.estado != anterior:
                print(f"[{ciudadano.hora}] {ciudadano.estado} {ciudadano.motivo}")
                anterior = ciudadano.estado
            time.sleep(a.intervalo)
        print(f"[{ciudadano.hora}] Fin: {ciudadano.estado} {ciudadano.resultado or ''} {ciudadano.motivo}")

    threading.Thread(target=ciclo, daemon=True).start()
    uvicorn.run(servidor_b(ciudadano), host="0.0.0.0", port=a.puerto, log_level="warning")


if __name__ == "__main__":
    main()
