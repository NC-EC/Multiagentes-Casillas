"""Pronósticos de series de tiempo para el panel de estadísticas (Recursos/Series de tiempo.png).

La serie y_t es el número de votos emitidos en cada intervalo (15 min por defecto). Para cada
periodo t se calcula el pronóstico ŷ_t con los datos hasta t-1, así se puede comparar contra el
valor real y medir el error de cada método:

- tendencia:           ŷ_{t+1} = y_t + (y_t - y_{t-1})
- promedio simple:     ŷ_{t+1} = (1/t) Σ_{i=1..t} y_i
- promedio móvil:      ŷ_{t+1} = (y_t + y_{t-1} + ... + y_{t-k+1}) / k
- suavización exp.:    ŷ_{t+1} = α y_t + (1 - α) ŷ_t,   con ŷ_1 = y_1,  α ∈ (0, 1)

Son funciones puras (sin aleatoriedad): reciben una lista y devuelven otra del mismo tamaño + 1;
la última posición es el pronóstico del siguiente periodo. None = todavía no hay datos suficientes.
"""
from __future__ import annotations

METODOS = ("tendencia", "promedio_simple", "promedio_movil", "suavizacion")


def tendencia(y: list[float]) -> list[float | None]:
    out: list[float | None] = [None] * (len(y) + 1)
    for t in range(2, len(y) + 1):
        out[t] = max(y[t - 1] + (y[t - 1] - y[t - 2]), 0.0)
    return out


def promedio_simple(y: list[float]) -> list[float | None]:
    out: list[float | None] = [None] * (len(y) + 1)
    acumulado = 0.0
    for t in range(1, len(y) + 1):
        acumulado += y[t - 1]
        out[t] = acumulado / t
    return out


def promedio_movil(y: list[float], k: int) -> list[float | None]:
    out: list[float | None] = [None] * (len(y) + 1)
    for t in range(k, len(y) + 1):
        out[t] = sum(y[t - k:t]) / k
    return out


def suavizacion(y: list[float], alfa: float) -> list[float | None]:
    out: list[float | None] = [None] * (len(y) + 1)
    if not y:
        return out
    s = y[0]          # ŷ_1 = y_1
    out[1] = s
    for t in range(1, len(y)):
        s = alfa * y[t] + (1 - alfa) * s
        out[t + 1] = s
    return out


def todos(y: list[float], k: int, alfa: float) -> dict[str, list[float | None]]:
    return {
        "tendencia": tendencia(y),
        "promedio_simple": promedio_simple(y),
        "promedio_movil": promedio_movil(y, k),
        "suavizacion": suavizacion(y, alfa),
    }


def mae(y: list[float], pron: list[float | None]) -> float | None:
    """Error absoluto medio sobre los periodos que tienen pronóstico."""
    errores = [abs(y[t] - pron[t]) for t in range(len(y)) if pron[t] is not None]
    return sum(errores) / len(errores) if errores else None


def por_intervalo(muestras: list[dict], campo: str, t_inicio: int, intervalo_s: int, t_actual: int) -> tuple[list[int], list[float]]:
    """Convierte la serie acumulada (una muestra por minuto) en incrementos por intervalo completo.

    Devuelve (inicio de cada intervalo en segundos, incremento). Solo intervalos ya terminados.
    """
    acumulado = {mu["t"]: mu[campo] for mu in muestras}
    inicios, valores = [], []
    a = t_inicio
    previo = 0
    while a + intervalo_s <= t_actual:
        b = a + intervalo_s
        # muestra más cercana al fin del intervalo (las muestras son por minuto)
        fin = acumulado.get(b)
        if fin is None:
            fin = next((acumulado[t] for t in range(b, b - intervalo_s, -60) if t in acumulado), previo)
        inicios.append(a)
        valores.append(float(max(fin - previo, 0)))
        previo = fin
        a = b
    return inicios, valores
