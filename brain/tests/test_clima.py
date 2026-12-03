"""Una prueba por cada regla nueva de clima y eventos aleatorios (casilla/clima.py)."""
from fastapi.testclient import TestClient

import server
from casilla import CasillaModel
from casilla import clima as C
from casilla import pronosticos as P
from casilla.ajustables import a_cambios, catalogo
from casilla.config import cargar_parametros
from casilla.estados import EstadoElector as EE
from casilla.estados import EstadoPresidente as EP
from casilla.estados import Fase

from test_reglas import SIN_RUIDO, _fusionar, formar, modelo


def _con_clima(cambios: dict, semilla: int = 3, **kw) -> CasillaModel:
    """Modelo real (con llegadas) donde solo ocurre lo que pide 'cambios'."""
    base = _fusionar(SIN_RUIDO, {
        "clima": {"activo": True, "lluvia": {"probabilidad": 0}, "calor": {"probabilidad": 0},
                  "apagon": {"probabilidad": 0}},
    })
    p = cargar_parametros(cambios=_fusionar(base, cambios))
    return CasillaModel(semilla=semilla, parametros=p, sismo=False, robo="ninguno", **kw)


def _tipos(m) -> list[str]:
    return [e["tipo"] for e in m.registro.eventos]


def _hasta(m, hhmm: str):
    while m.hora() < hhmm + ":00":
        m.step()


# --------------------------------------------------------------------------- lluvia
def test_lluvia_baja_las_llegadas_y_luego_reponen():
    lluvia = {"clima": {"lluvia": {"probabilidad": 1, "ventana": ["12:00", "12:00"],
                                   "intensidad": {"fuerte": 1, "ligera": 0},
                                   "duracion_min": {"fuerte": {"media": 60, "desv": 1}},
                                   "p_tormenta_si_fuerte": 0},
                        "inundacion": {"p_si_lluvia_fuerte": 0}}}
    m = _con_clima(lluvia)
    _hasta(m, "12:01")
    assert m.lluvia == "fuerte" and "LLUVIA" in _tipos(m)
    assert C.factor_llegadas(m) == m.p["clima"]["lluvia"]["factor_llegadas"]["fuerte"]
    _hasta(m, "13:05")
    assert m.lluvia is None and "LLUVIA_FIN" in _tipos(m)
    # los que no llegaron por la lluvia ahora llegan con una tasa extra durante la ventana de reposición
    assert m.tasa_extra > 0 and m.t_fin_reposicion > m.t
    fin = next(e for e in m.registro.eventos if e["tipo"] == "LLUVIA_FIN")
    assert fin["reponen"] > 0


def test_con_lluvia_llegan_menos_que_sin_lluvia():
    def llegadas(p_lluvia):
        m = _con_clima({"clima": {"lluvia": {"probabilidad": p_lluvia, "ventana": ["09:00", "09:00"],
                                             "intensidad": {"fuerte": 1, "ligera": 0},
                                             "duracion_min": {"fuerte": {"media": 240, "desv": 1}},
                                             "p_reponen": 0, "p_tormenta_si_fuerte": 0},
                                  "inundacion": {"p_si_lluvia_fuerte": 0}}}, semilla=5)
        _hasta(m, "13:00")
        return len(m.registro.electores) + len(m.electores())
    assert llegadas(1) < 0.6 * llegadas(0)


def test_en_el_patio_la_lluvia_acaba_la_paciencia():
    m = modelo({"clima": {"activo": True}, "fila_interior": 2})
    e = formar(m, [30] * 5)
    m.lluvia = "fuerte"
    f = m.p["clima"]["lluvia"]["factor_paciencia_afuera"]["fuerte"]
    assert e[0].factor_paciencia() == 1.0     # adentro del salón no le llueve
    assert e[4].factor_paciencia() == f       # en el patio sí
    m.lluvia = None
    assert e[4].factor_paciencia() == 1.0


# --------------------------------------------------------------------------- inundación
def test_inundacion_suspende_la_casilla_y_se_reanuda():
    m = _con_clima({"clima": {"lluvia": {"probabilidad": 1, "ventana": ["11:00", "11:00"],
                                         "intensidad": {"fuerte": 1, "ligera": 0},
                                         "duracion_min": {"fuerte": {"media": 90, "desv": 1}},
                                         "p_tormenta_si_fuerte": 0},
                              "inundacion": {"p_si_lluvia_fuerte": 1, "retraso_min": {"media": 10, "desv": 1},
                                             "suspension_min": {"media": 20, "desv": 1}}}})
    _hasta(m, "11:15")
    assert m.fase == Fase.SUSPENDIDA and m.motivo_suspension == "INUNDACION" and m.inundacion
    esperando = [e for e in m.electores() if e.lugar == "punto_reunion"]
    assert all(e.estado == EE.RESGUARDADO for e in esperando)
    _hasta(m, "11:40")
    assert m.fase == Fase.VOTACION
    assert any(e["tipo"] == "PRESIDENTE_REANUDA" and e["motivo"] == "INUNDACION" for e in m.registro.eventos)


# --------------------------------------------------------------------------- calor y apagón
def test_ola_de_calor_multiplica_los_desmayos():
    m = modelo({"clima": {"activo": True}, "eventos": {"p_desmayo": 0.002}})
    assert C.p_desmayo(m) == 0.002
    m.calor = True
    assert C.p_desmayo(m) == 0.002 * m.p["clima"]["calor"]["factor_desmayo"]


def test_la_lluvia_corta_el_calor():
    m = _con_clima({"clima": {"calor": {"probabilidad": 1, "ventana": ["12:00", "12:00"],
                                        "duracion_min": {"media": 200, "desv": 1}},
                              "lluvia": {"probabilidad": 1, "ventana": ["13:00", "13:00"],
                                         "intensidad": {"ligera": 1, "fuerte": 0}}}})
    _hasta(m, "12:30")
    assert m.calor
    _hasta(m, "13:01")
    assert not m.calor and m.lluvia == "ligera"


def test_apagon_hace_lenta_la_identificacion():
    m = modelo({"clima": {"activo": True}})
    normal = m.presidente.factor_identificacion()
    m.apagon = True
    assert m.presidente.factor_identificacion() == normal * m.p["clima"]["apagon"]["factor_identificacion"]
    assert C.factor_escrutinio(m) == m.p["clima"]["apagon"]["factor_escrutinio"]


def test_tormenta_puede_provocar_apagon_durante_la_lluvia():
    m = _con_clima({"clima": {"lluvia": {"probabilidad": 1, "ventana": ["12:00", "12:00"],
                                         "intensidad": {"fuerte": 1, "ligera": 0},
                                         "duracion_min": {"fuerte": {"media": 60, "desv": 1}},
                                         "p_tormenta_si_fuerte": 1},
                              "inundacion": {"p_si_lluvia_fuerte": 0},
                              "apagon": {"p_si_tormenta": 1}}})
    ap = next(a for a in m.agenda if a["accion"] == "APAGON_INICIO")
    assert ap["por_tormenta"] and m.rel("12:00") <= ap["t"] <= m.rel("13:01")


# --------------------------------------------------------------------------- propaganda y grupo
def test_propaganda_ocupa_al_presidente():
    m = _con_clima({"propaganda": {"probabilidad": 1, "ventana": ["10:00", "10:00"],
                                   "atencion_min": {"media": 5, "desv": 1}}})
    _hasta(m, "10:00")
    m.avanzar(3)
    assert "PROPAGANDA_ILEGAL" in _tipos(m)
    assert m.presidente.estado == EP.ATENDIENDO_INCIDENTE


def test_grupo_llega_junto_y_se_descuenta_despues():
    m = _con_clima({"grupo": {"probabilidad": 1, "ventana": ["10:00", "10:00"], "tamano": [6, 6]}},
                   llegadas_automaticas=False)
    _hasta(m, "10:00")
    m.step()
    assert "LLEGA_GRUPO" in _tipos(m)
    assert len(m.electores()) == 6 and m.credito_llegadas == 6


def test_clima_se_sortea_igual_con_la_misma_semilla():
    a = CasillaModel(semilla=9)
    b = CasillaModel(semilla=9)
    assert a.agenda == b.agenda


# --------------------------------------------------------------------------- pronósticos
def test_formulas_de_pronostico():
    y = [10, 12, 15, 14]
    assert P.tendencia(y)[2:] == [14, 18, 13]                       # y_t + (y_t - y_{t-1})
    assert P.promedio_simple(y)[1:] == [10, 11, 37 / 3, 51 / 4]
    assert P.promedio_movil(y, 3)[3:] == [37 / 3, 41 / 3]
    s = P.suavizacion(y, 0.5)
    assert s[1] == 10 and s[2] == 11 and s[3] == 13 and s[4] == 13.5
    assert P.mae(y, P.promedio_simple(y)) == (2 + 4 + (14 - 37 / 3)) / 3


def test_series_json_tiene_intervalos_y_pronosticos():
    m = CasillaModel(semilla=4, sismo=False, robo="ninguno")
    _hasta(m, "11:00")
    s = m.series_json()
    assert len(s["intervalos"]) == 12                # 8:00 a 11:00 en bloques de 15 min
    assert sum(i["real"] for i in s["intervalos"]) == s["muestras"][-1]["votaron"]
    assert set(s["siguiente"]) == set(P.METODOS)
    assert len(s["muestras"][-1]["votos"]) == len(s["opciones"])


# --------------------------------------------------------------------------- ajustes desde Unity
def test_ajustes_se_convierten_y_se_recortan():
    c = a_cambios([{"ruta": "clima.lluvia.probabilidad", "valor": 3}, {"ruta": "casilla.mamparas", "valor": 1.4},
                   {"ruta": "sismo.activo", "valor": 0}])
    assert c == {"clima": {"lluvia": {"probabilidad": 1}}, "casilla": {"mamparas": 1}, "sismo": {"activo": False}}
    assert all("valor" in r for r in catalogo(cargar_parametros()))


def test_mamparas_ajustables_hasta_cinco():
    a = TestClient(server.app)
    e = a.post("/reiniciar", json={"semilla": 1, "ajustes": [{"ruta": "casilla.mamparas", "valor": 4}]}).json()
    assert e["mamparas"] == 4 and len(server.modelo.mamparas) == 4
    vistos = set()
    for _ in range(5 * 60):                       # 5 horas, revisando cada minuto
        server.modelo.avanzar(60)
        vistos |= {x["lugar"] for x in server.modelo.estado_json()["agentes"]}
    assert "mampara_4" in vistos


def test_servidor_reinicia_con_ajustes_y_da_series():
    a = TestClient(server.app)
    r = a.post("/reiniciar", json={"semilla": 2, "ajustes": [{"ruta": "clima.lluvia.probabilidad", "valor": 1}]})
    assert r.status_code == 200 and "clima" in r.json()
    valor = next(x["valor"] for x in a.get("/parametros").json()["parametros"] if x["ruta"] == "clima.lluvia.probabilidad")
    assert valor == 1
    assert any(x["accion"] == "LLUVIA_INICIO" for x in server.modelo.agenda)
    a.post("/avanzar", json={"segundos": 3600})
    assert "intervalos" in a.get("/series").json()
    assert a.post("/reiniciar", json={"ajustes": [{"ruta": "casilla.lista_nominal", "valor": 1}]}).status_code == 422
