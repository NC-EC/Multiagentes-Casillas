"""Corre una jornada sin Unity y guarda los CSV.

Ejemplos (desde brain/):
  python correr.py                       # semilla 42, eventos según parametros.yaml
  python correr.py --semilla 7 --sin-sismo --robo votacion
"""
import argparse
import json

from casilla import CasillaModel


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--semilla", type=int, default=42)
    ap.add_argument("--sin-sismo", action="store_true")
    ap.add_argument("--robo", choices=["votacion", "traslado", "ninguno"], default=None)
    ap.add_argument("--salida", default="../resultados/una_corrida")
    a = ap.parse_args()

    m = CasillaModel(semilla=a.semilla, sismo=False if a.sin_sismo else None, robo=a.robo)
    m.correr_jornada()
    m.registro.a_csv(a.salida)
    print(json.dumps(m.resultados(), ensure_ascii=False, indent=2))
    for e in m.registro.eventos:
        print(e["hora"], e["tipo"])


if __name__ == "__main__":
    main()
