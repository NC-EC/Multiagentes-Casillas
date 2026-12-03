"""Prueba de humo de cada endpoint y medición de latencia para Unity. Dueño: Victor.

Requiere el servidor corriendo:  uvicorn server:app --port 8000
Correr:  python medir_latencia.py [--url http://localhost:8000] [--velocidad 200] [--hz 10]

Simula lo que hace SimClient: cada 1/hz segundos manda POST /avanzar con
segundos = velocidad / hz y mide cuánto tarda la respuesta. Para que Unity
reciba estado al menos `hz` veces por segundo, el p95 debe quedar por debajo
de 1000 / hz ms.
"""
from __future__ import annotations

import argparse
import statistics
import time

import httpx


def probar_endpoints(c: httpx.Client) -> None:
    """Llama cada endpoint una vez y revisa que responda lo esperado."""
    r = c.post("/reiniciar", json={"semilla": 7, "sismo": False, "robo": "ninguno"})
    r.raise_for_status()
    print(f"POST /reiniciar        {r.status_code}  hora={r.json().get('hora')}")

    r = c.post("/avanzar", json={"segundos": 60})
    r.raise_for_status()
    print(f"POST /avanzar          {r.status_code}  hora={r.json().get('hora')}")

    for ruta in ("/estado", "/resultados", "/extra/reloj"):
        r = c.get(ruta)
        r.raise_for_status()
        print(f"GET  {ruta:<17} {r.status_code}")

    # La llegada externa solo se acepta en VOTACION: avanzar hasta abrir la casilla.
    while c.get("/extra/reloj").json()["fase"] != "VOTACION":
        c.post("/avanzar", json={"segundos": 300})
    r = c.post("/extra/llegada", json={"externo_id": "prueba", "sexo": "M", "edad": 30})
    r.raise_for_status()
    print(f"POST /extra/llegada    {r.status_code}  id={r.json()['id']}")
    r = c.get("/extra/estado/prueba")
    r.raise_for_status()
    print(f"GET  /extra/estado/... {r.status_code}  estado={r.json()['estado']}")
    r = c.get("/extra/estado/no-existe")
    assert r.status_code == 404, r.status_code
    print(f"GET  /extra/estado/??  {r.status_code}  (esperado)")


def medir(c: httpx.Client, velocidad: float, hz: float) -> None:
    """Recorre una jornada completa como lo haría Unity y reporta latencias."""
    c.post("/reiniciar", json={"semilla": 7}).raise_for_status()
    paso = max(1, round(velocidad / hz))
    tiempos_ms, bytes_resp = [], []
    desde_t = -1
    tope = int(14 * 3600 / paso)  # más de una jornada: algo se atoró
    for _ in range(tope):
        t0 = time.perf_counter()
        r = c.post("/avanzar", json={"segundos": paso, "desde_t": desde_t})
        tiempos_ms.append((time.perf_counter() - t0) * 1000)
        r.raise_for_status()
        estado = r.json()
        bytes_resp.append(len(r.content))
        desde_t = estado.get("t", desde_t)
        if estado.get("fase") == "TERMINADA":
            break
    else:
        print(f"AVISO: la jornada no llegó a TERMINADA en {tope} llamadas")

    tiempos_ms.sort()
    p95 = tiempos_ms[int(0.95 * (len(tiempos_ms) - 1))]
    limite = 1000 / hz
    print(f"\nx{velocidad:g} a {hz:g} Hz -> {paso} s simulados por llamada, {len(tiempos_ms)} llamadas")
    print(f"latencia ms: media={statistics.mean(tiempos_ms):.1f}  p50={statistics.median(tiempos_ms):.1f}  "
          f"p95={p95:.1f}  max={tiempos_ms[-1]:.1f}  (límite {limite:.0f})")
    print(f"respuesta: media={statistics.mean(bytes_resp) / 1024:.1f} KB  max={max(bytes_resp) / 1024:.1f} KB")
    print("OK: HTTP alcanza" if p95 < limite else "NO alcanza: considerar WebSocket")


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--url", default="http://localhost:8000")
    p.add_argument("--velocidad", type=float, default=200)
    p.add_argument("--hz", type=float, default=10)
    args = p.parse_args()
    with httpx.Client(base_url=args.url, timeout=10) as c:
        probar_endpoints(c)
        medir(c, args.velocidad, args.hz)
