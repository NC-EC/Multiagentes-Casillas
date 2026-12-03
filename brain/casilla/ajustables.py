"""Parámetros que Unity puede ajustar desde su panel antes de reiniciar la jornada.

Es la única lista: el servidor la expone en GET /parametros y Unity arma un slider por renglón.
El valor por defecto sale de parametros.yaml, así que no hay números duplicados.
Un ajuste es {"ruta": "clima.lluvia.probabilidad", "valor": 0.5}.
"""
from __future__ import annotations

# (ruta en parametros.yaml, etiqueta, grupo, mínimo, máximo, entero)
CATALOGO: list[tuple[str, str, str, float, float, bool]] = [
    ("clima.activo", "Clima activo (0/1)", "Clima", 0, 1, True),
    ("clima.lluvia.probabilidad", "Lluvia", "Clima", 0, 1, False),
    ("clima.lluvia.p_tormenta_si_fuerte", "Tormenta si llueve fuerte", "Clima", 0, 1, False),
    ("clima.inundacion.p_si_lluvia_fuerte", "Inundación si llueve fuerte", "Clima", 0, 1, False),
    ("clima.calor.probabilidad", "Ola de calor", "Clima", 0, 1, False),
    ("clima.apagon.probabilidad", "Apagón", "Clima", 0, 1, False),
    ("clima.apagon.p_si_tormenta", "Apagón si hay tormenta", "Clima", 0, 1, False),
    ("sismo.activo", "Sismo activo (0/1)", "Desastres", 0, 1, True),
    ("sismo.intensidad.fuerte", "Peso sismo fuerte", "Desastres", 0, 1, False),
    ("robo_urnas.probabilidad", "Robo de urnas", "Desastres", 0, 1, False),
    ("robo_urnas.p_durante_votacion", "Robo durante la votación", "Desastres", 0, 1, False),
    ("eventos.p_desmayo", "Desmayo por elector", "Personas", 0, 0.02, False),
    ("eventos.p_no_en_lista", "No está en la lista", "Personas", 0, 0.2, False),
    ("eventos.p_funcionario_ausente", "Funcionario ausente", "Personas", 0, 1, False),
    ("representantes.protestas_por_hora", "Protestas por hora", "Personas", 0, 1, False),
    ("propaganda.probabilidad", "Propaganda ilegal", "Personas", 0, 1, False),
    ("grupo.probabilidad", "Llega un grupo", "Personas", 0, 1, False),
    ("casilla.participacion", "Participación esperada", "Casilla", 0.2, 0.95, False),
    ("casilla.mamparas", "Mamparas", "Casilla", 1, 5, True),
    ("pronosticos.alfa", "Alfa (suavización)", "Pronóstico", 0.05, 0.95, False),
    ("pronosticos.k_movil", "k (promedio móvil)", "Pronóstico", 2, 8, True),
]
RUTAS = {r[0]: r for r in CATALOGO}


def _leer(p: dict, ruta: str):
    for k in ruta.split("."):
        p = p[k]
    return p


def catalogo(p: dict) -> list[dict]:
    return [
        {"ruta": ruta, "etiqueta": et, "grupo": g, "min": lo, "max": hi, "entero": ent, "valor": float(_leer(p, ruta))}
        for ruta, et, g, lo, hi, ent in CATALOGO
    ]


def a_cambios(ajustes: list[dict]) -> dict:
    """Lista de ajustes -> diccionario anidado para cargar_parametros(cambios=...).

    Rechaza rutas que no estén en el catálogo y recorta cada valor a su rango.
    """
    cambios: dict = {}
    for a in ajustes:
        ruta = a["ruta"]
        if ruta not in RUTAS:
            raise ValueError(f"Parámetro no ajustable: {ruta}")
        _, _, _, lo, hi, entero = RUTAS[ruta]
        v = min(max(float(a["valor"]), lo), hi)
        v = int(round(v)) if entero else v
        if ruta.endswith(".activo"):
            v = bool(v)
        nodo = cambios
        *padres, hoja = ruta.split(".")
        for k in padres:
            nodo = nodo.setdefault(k, {})
        nodo[hoja] = v
    return cambios
