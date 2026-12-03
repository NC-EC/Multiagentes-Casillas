"""Una prueba por cada regla de decisión de los agentes. Correr con:  pytest   (desde brain/)"""
from casilla import CasillaModel
from casilla.config import cargar_parametros
from casilla.estados import EstadoElector as EE
from casilla.estados import EstadoEscrutador as EEs
from casilla.estados import EstadoPresidente as EP
from casilla.estados import EtapaEscrutinio as Et
from casilla.estados import Fase

# Sin ruido: nadie falta, nadie abandona, nadie se desmaya, sin representantes.
SIN_RUIDO = {
    "eventos": {"p_funcionario_ausente": 0, "p_no_en_lista": 0, "p_desmayo": 0},
    "poblacion": {"p_discapacidad": 0},
    "paciencia_min": {"escala": 10_000},
    "representantes": {"n": 0},
    "clima": {"activo": False},
    "propaganda": {"probabilidad": 0},
    "grupo": {"probabilidad": 0},
}


def _fusionar(a: dict, b: dict) -> dict:
    out = {k: (dict(v) if isinstance(v, dict) else v) for k, v in a.items()}
    for k, v in b.items():
        out[k] = _fusionar(out.get(k, {}), v) if isinstance(v, dict) else v
    return out


def modelo(cambios: dict | None = None, semilla: int = 1) -> CasillaModel:
    """Modelo en VOTACION, sin llegadas automáticas, para armar la fila a mano."""
    p = cargar_parametros(cambios=_fusionar(SIN_RUIDO, cambios or {}))
    m = CasillaModel(semilla=semilla, parametros=p, sismo=False, robo="ninguno", llegadas_automaticas=False)
    while m.fase != Fase.VOTACION:
        m.step()
    return m


def formar(m, edades: list[int]) -> list:
    return [m.nuevo_elector(sexo="M", edad=e) for e in edades]


def orden_de_atencion(m, electores) -> list[int]:
    m.avanzar(3 * 3600)
    atencion = {e["id"]: e["t_atencion"] for e in m.registro.electores}
    return sorted(range(len(electores)), key=lambda i: atencion[electores[i].unique_id])


# --------------------------------------------------------------------------- presidente
def test_prioridad_limitada_uno_de_cada_tres():
    m = modelo({"mesa": {"normales_entre_prioritarios": 2}})
    e = formar(m, [30, 30, 30, 70, 70])  # N1 N2 N3 P1 P2
    assert orden_de_atencion(m, e) == [0, 1, 3, 2, 4]  # N1 N2 P1 N3 P2


def test_prioridad_sin_limite_pasan_al_frente():
    m = modelo({"mesa": {"normales_entre_prioritarios": 0}})
    e = formar(m, [30, 30, 70, 70])
    assert orden_de_atencion(m, e)[:2] == [2, 3]


def test_presidente_pide_apoyo_y_lo_regresa():
    m = modelo()
    formar(m, [30] * 12)
    m.avanzar(2)  # el mensaje llega en el paso siguiente si el escrutador actuó antes que el presidente
    esc = m.escrutadores[0]
    assert esc.estado == EEs.APOYANDO_MESA and esc.lugar == "mesa"
    assert "PRESIDENTE_PIDE_APOYO" in [x["tipo"] for x in m.registro.eventos]
    while len(m.fila) > m.p["mesa"]["apoyo_escrutador"]["desactivar"]:
        m.step()
    m.avanzar(2)
    assert esc.estado != EEs.APOYANDO_MESA and esc.lugar == esc.puesto


def test_apoyo_y_apuro_aceleran_la_identificacion():
    m = modelo()
    formar(m, [30] * 15)
    m.avanzar(2)
    u = m.p["mesa"]
    esperado = u["apoyo_escrutador"]["factor_identificacion"] * u["apuro_secretario"]["factor_identificacion"]
    assert m.secretario.apurado
    assert abs(m.presidente.factor_identificacion() - esperado) < 1e-9


# --------------------------------------------------------------------------- secretario
def test_secretario_se_apura_y_regresa_a_ritmo_normal():
    m = modelo()
    formar(m, [30] * 13)
    m.step()
    assert m.secretario.apurado
    m.avanzar(2 * 3600)
    tipos = [x["tipo"] for x in m.registro.eventos]
    assert "SECRETARIO_SE_APURA" in tipos and "SECRETARIO_RITMO_NORMAL" in tipos
    assert not m.secretario.apurado


# --------------------------------------------------------------------------- representante
def test_protesta_ocupa_al_presidente():
    m = modelo({"representantes": {"n": 1, "p_asiste": 1, "protestas_por_hora": 3600}})
    assert len(m.representantes) == 1
    m.avanzar(3)
    assert "PROTESTA_REPRESENTANTE" in [x["tipo"] for x in m.registro.eventos]
    assert m.presidente.estado == EP.ATENDIENDO_INCIDENTE


def test_protest_rate_rises_with_long_line():
    m = modelo({"representantes": {"n": 1, "p_asiste": 1, "protestas_por_hora": 36,
                                    "fila_molesta": 4, "long_line_factor": 3}})
    rep = m.representantes[0]
    formar(m, [30] * 4)
    assert abs(rep.protest_rate() - 0.01) < 1e-12
    formar(m, [30])
    assert abs(rep.protest_rate() - 0.03) < 1e-12


def test_representante_pide_reconteo():
    m = modelo({"representantes": {"n": 1, "p_asiste": 1, "protestas_por_hora": 0, "p_pide_reconteo": 1},
                "escrutinio": {"p_discrepancia": 0}})
    formar(m, [30] * 3)
    m.avanzar(14 * 3600)
    reconteos = [x for x in m.registro.eventos if x["tipo"] == "RECONTEO"]
    assert reconteos and reconteos[0]["motivo"] == "representante"


# --------------------------------------------------------------------------- escrutinio
def test_escrutinio_por_etapas_en_orden():
    m = modelo({"escrutinio": {"p_discrepancia": 0}})
    formar(m, [30] * 3)
    vistas = set()
    while m.fase != Fase.TERMINADA:
        m.step()
        if m.fase == Fase.ESCRUTINIO:
            assert m.estado_json()["etapa"] == m.etapa_escrutinio.value
            vistas.add(m.etapa_escrutinio)
    etapas = [x["etapa"] for x in m.registro.eventos if x["tipo"] == "ETAPA_ESCRUTINIO"]
    assert etapas == ["CANCELAR_SOBRANTES", "ABRIR_URNA", "CLASIFICAR", "CONTAR_1", "CONTAR_2"]
    assert Et.RECONTEO not in vistas
    assert m.estado_json()["etapa"] == ""


def test_discrepancia_provoca_reconteo():
    m = modelo({"escrutinio": {"p_discrepancia": 1}})
    formar(m, [30] * 3)
    m.avanzar(14 * 3600)
    etapas = [x["etapa"] for x in m.registro.eventos if x["tipo"] == "ETAPA_ESCRUTINIO"]
    assert etapas[-1] == "RECONTEO"
    assert m.fase == Fase.TERMINADA


# --------------------------------------------------------------------------- llegadas
def test_llega_a_casilla_suspendida_y_espera():
    m = modelo({"llegadas_en_suspension": {"p_esperar": 1}})
    m.suspender("SISMO", 600)
    el = m.nuevo_elector(sexo="H", edad=40)
    assert el.estado == EE.EVACUANDO and el.lugar == "punto_reunion"
    m.avanzar(700)
    assert el.estado in (EE.EN_FILA, EE.IDENTIFICANDOSE, EE.VOTANDO, EE.DEPOSITANDO, EE.SALIENDO)


def test_llega_a_casilla_suspendida_y_se_va():
    m = modelo({"llegadas_en_suspension": {"p_esperar": 0}})
    m.suspender("ROBO", 600)
    el = m.nuevo_elector(sexo="H", edad=40)
    assert el.resultado == "NO_ESPERO"


def test_llegadas_durante_instalacion_retrasada_se_forman():
    p = cargar_parametros(cambios=_fusionar(SIN_RUIDO, {"eventos": {"p_funcionario_ausente": 1}}))
    m = CasillaModel(semilla=2, parametros=p, sismo=False, robo="ninguno")
    m.avanzar(m.rel(p["casilla"]["apertura"]) + 20 * 60)
    assert m.fase == Fase.INSTALACION
    assert len(m.fila) > 0


# --------------------------------------------------------------------------- sismo
def test_sismo_fuerte_dania_y_reubica():
    p = cargar_parametros(cambios=_fusionar(SIN_RUIDO, {"sismo": {
        "intensidad": {"leve": 0, "moderado": 0, "fuerte": 1},
        "p_danio_materiales_fuerte": 1, "p_reubicar_si_danio": 1,
    }}))
    m = CasillaModel(semilla=4, parametros=p, sismo=True, robo="ninguno")
    m.correr_jornada()
    tipos = [x["tipo"] for x in m.registro.eventos]
    assert {"SISMO", "DANO_MATERIALES", "CASILLA_REUBICADA"} <= set(tipos)


# --------------------------------------------------------------------------- robo
def test_sin_boletas_el_presidente_no_reanuda():
    p = cargar_parametros(cambios=_fusionar(SIN_RUIDO, {"robo_urnas": {"p_roban_boletas": 1, "p_reanudar": 1}}))
    m = CasillaModel(semilla=3, parametros=p, sismo=False, robo="votacion")
    m.correr_jornada()
    tipos = [x["tipo"] for x in m.registro.eventos]
    assert "PRESIDENTE_CIERRA_CASILLA" in tipos and "PRESIDENTE_REANUDA" not in tipos
    assert m.boletas_sobrantes() == 0
    assert m.resultados()["incidentes"] >= 2  # robo + cierre en la hoja de incidentes


# --------------------------------------------------------------------------- voto por perfil
def test_voto_por_perfil_conserva_el_total_de_la_casilla():
    m = modelo()
    for c, objetivo in m.voto.objetivo.items():
        assert abs(m.voto.marginal[c] - objetivo) < 1e-6


def test_jovenes_y_mayores_votan_distinto():
    v = modelo().voto
    joven, mayor = v.probabilidades("H", 20), v.probabilidades("H", 70)
    assert joven["MAYNEZ"] > mayor["MAYNEZ"]
    assert mayor["GALVEZ"] > joven["GALVEZ"]
    assert abs(sum(joven.values()) - 1) < 1e-9


def test_voto_sin_perfil_usa_el_resultado_de_la_casilla():
    v = modelo({"voto_por_perfil": {"activo": False}}).voto
    assert v.probabilidades("H", 20) == v.probabilidades("M", 80) == v.objetivo


def test_votos_simulados_por_edad_siguen_el_perfil():
    """Con muchos electores, los jóvenes votan más por Máynez que los mayores de 65."""
    from casilla import distribuciones as D

    m = modelo()
    def frac(edad, n=4000):
        return sum(D.categorica(m.np, m.voto.probabilidades("M", edad)) == "MAYNEZ" for _ in range(n)) / n
    assert frac(20) > frac(70) + 0.1
