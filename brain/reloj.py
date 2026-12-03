"""Avanza el reloj del servidor sin Unity (para probar el extra o dejar corriendo la casilla). Dueño: Victor.

Hace lo mismo que SimClient en Unity: POST /avanzar con segundos = velocidad / hz, hz veces por segundo.
  uvicorn server:app --host 0.0.0.0 --port 8000      # en una terminal
  python reloj.py --velocidad 200 [--reiniciar --semilla 7]
"""
import argparse
import time

import httpx


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--url", default="http://localhost:8000")
    ap.add_argument("--velocidad", type=float, default=200, help="segundos simulados por segundo real")
    ap.add_argument("--hz", type=float, default=10)
    ap.add_argument("--reiniciar", action="store_true")
    ap.add_argument("--semilla", type=int, default=42)
    a = ap.parse_args()

    with httpx.Client(base_url=a.url, timeout=10) as c:
        if a.reiniciar:
            c.post("/reiniciar", json={"semilla": a.semilla}).raise_for_status()
        paso = max(1, round(a.velocidad / a.hz))
        desde_t, ultima_hora = -1, ""
        while True:
            e = c.post("/avanzar", json={"segundos": paso, "desde_t": desde_t}).json()
            for ev in e["eventos"]:
                print(f"[{ev['hora']}] {ev['tipo']}")
            desde_t = e["t"]
            if e["hora"][:2] != ultima_hora:
                ultima_hora = e["hora"][:2]
                print(f"{e['hora']}  {e['fase']}  en fila {e['kpi']['en_fila']}  votaron {e['kpi']['votaron']}")
            if e["fase"] == "TERMINADA":
                break
            time.sleep(1 / a.hz)


if __name__ == "__main__":
    main()
