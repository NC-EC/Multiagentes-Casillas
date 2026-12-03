"""Modelo de la casilla. Dueño: Paul.

1 paso = 1 segundo simulado. t = segundos desde inicio_sim (07:30 por defecto).
"""
from __future__ import annotations

from collections import Counter, defaultdict

import mesa
import numpy as np

from . import clima as C
from . import distribuciones as D
from . import pronosticos as P
from .agentes import Elector, Escrutador, Presidente, Representante, Secretario
from .config import cargar_parametros, hhmm_a_seg, seg_a_hhmm
from .estados import EstadoElector as EE
from .estados import Fase
from .eventos import procesar_eventos, programar_eventos
from .registro import Registro
from .voto import ModeloVoto

# Edad del elector: grupo de la lista nominal y luego edad uniforme dentro del rango.
RANGOS_EDAD = {"18-29": (18, 29), "30-44": (30, 44), "45-64": (45, 64), "65+": (65, 90)}


class CasillaModel(mesa.Model):
    def __init__(
        self,
        semilla: int | None = None,
        parametros: dict | None = None,
        sismo: bool | None = None,
        robo: str | None = None,
        llegadas_automaticas: bool = True,
        clima: bool | None = None,
    ):
        super().__init__(rng=semilla)
        self.semilla = semilla
        self.np = np.random.default_rng(semilla)
        self.p = parametros or cargar_parametros()
        self.llegadas_automaticas = llegadas_automaticas

        c = self.p["casilla"]
        self.t0 = hhmm_a_seg(c["inicio_sim"])
        self.t = 0
        self.t_cierre = self.rel(c["cierre"])
        self.registro = Registro()

        # entorno compartido
        self.fila: list[Elector] = []
        self.mesa: Elector | None = None
        self.mamparas: list[Elector | None] = [None] * c["mamparas"]
        self.urna: Counter = Counter()
        self.votos_perdidos = 0
        self._buzones: dict[int, list] = defaultdict(list)
        self._por_retirar: list[Elector] = []

        # estado de la jornada
        self.fase = Fase.INSTALACION
        self.fase_previa = None
        self.motivo_suspension = None
        self.t_reanudar = None
        self.sismo_ocurrio = None
        self.paquete_robado = False
        self.boletas_robadas = False
        self.prep_transmitido = False
        self.resultados_prep = None
        self.resultados_oficiales = None
        self.etapa_escrutinio = None      # EtapaEscrutinio mientras fase == ESCRUTINIO
        self.registro.fase(self, self.fase)
        self.voto = ModeloVoto(self.p, self._poblacion_esperada())

        # funcionarios: los ausentes se cubren con suplentes y retrasan la apertura
        retraso = 0.0
        suplentes = {}
        for rol in ("presidente", "secretario", "escrutador_1", "escrutador_2"):
            ausente = D.bernoulli(self.np, self.p["eventos"]["p_funcionario_ausente"])
            suplentes[rol] = ausente
            if ausente:
                retraso += D.lognormal(self.np, **self.p["tiempos"]["retraso_suplente"])
                self.registro.evento(self, "FUNCIONARIO_AUSENTE", rol=rol)
        self.t_apertura = self.rel(c["apertura"]) + retraso
        self.presidente = Presidente(self, suplentes["presidente"])
        self.secretario = Secretario(self, suplentes["secretario"])
        self.escrutadores = [Escrutador(self, 1, suplentes["escrutador_1"]), Escrutador(self, 2, suplentes["escrutador_2"])]
        r = self.p["representantes"]
        self.representantes = [
            Representante(self, i + 1, D.categorica(self.np, self.p["partidos"]))
            for i in range(r["n"]) if D.bernoulli(self.np, r["p_asiste"])
        ]

        total = c["lista_nominal"] * c["participacion"] * c.get("factor_llegadas", 1.0)
        perfil = np.array(self.p["perfil_llegadas"], dtype=float)
        self._tasa_por_hora = total * perfil / perfil.sum() / 3600  # llegadas por segundo
        programar_eventos(self, forzar_sismo=sismo, forzar_robo=robo)
        C.programar_clima(self, forzar=clima)

    # ------------------------------------------------------------------ tiempo
    def rel(self, hhmm: str) -> int:
        return hhmm_a_seg(hhmm) - self.t0

    def hora(self, t: float | None = None) -> str:
        return seg_a_hhmm(self.t0 + (self.t if t is None else t))

    # ------------------------------------------------------------------ ciclo
    def step(self):
        self.t += 1
        self._actualizar_fase()
        procesar_eventos(self)
        C.procesar_clima(self)
        if self.llegadas_automaticas:
            self._llegadas()
        self.agents.shuffle_do("step")
        for el in self._por_retirar:
            el.remove()
        self._por_retirar.clear()
        self.registro.muestra(self)

    def avanzar(self, segundos: int) -> None:
        for _ in range(int(segundos)):
            if self.fase == Fase.TERMINADA:
                break
            self.step()

    def correr_jornada(self, limite_h: float = 18) -> None:
        while self.fase != Fase.TERMINADA and self.t < limite_h * 3600:
            self.step()

    def _actualizar_fase(self):
        if self.fase == Fase.INSTALACION and self.t >= self.t_apertura:
            self.cambiar_fase(Fase.VOTACION)
        elif self.fase == Fase.VOTACION and self.t >= self.t_cierre:
            self.cambiar_fase(Fase.CIERRE_FILA)

    def _llegadas(self):
        """Poisson no homogéneo desde la hora oficial de apertura hasta el cierre.
        Si la instalación se retrasa, los que llegan esperan formados; si la casilla
        está suspendida, cada elector decide si espera o se va (Elector.__init__)."""
        if self.fase not in (Fase.INSTALACION, Fase.VOTACION, Fase.SUSPENDIDA) or self.t >= self.t_cierre:
            return
        h = (self.t - self.rel(self.p["casilla"]["apertura"])) // 3600
        if not 0 <= h < len(self._tasa_por_hora):
            return
        base = self._tasa_por_hora[h]
        f = C.factor_llegadas(self)            # lluvia: llegan menos...
        self.deficit_lluvia += base * (1 - f)  # ...y se lleva la cuenta de los que faltaron
        tasa = base * f + (self.tasa_extra if self.t < self.t_fin_reposicion else 0.0)
        if self.np.random() < tasa:
            if self.credito_llegadas > 0:      # ya llegó antes con un grupo
                self.credito_llegadas -= 1
            else:
                self.nuevo_elector()

    def nuevo_elector(self, sexo: str | None = None, edad: int | None = None, externo_id: str | None = None) -> Elector:
        pob = self.p["poblacion"]
        if sexo is None:
            sexo = "M" if D.bernoulli(self.np, pob["p_mujer"]) else "H"
        if edad is None:
            lo, hi = RANGOS_EDAD[D.categorica(self.np, pob["grupos_edad"])]
            edad = int(self.np.integers(lo, hi + 1))
        return Elector(self, sexo, edad, externo_id)

    def _poblacion_esperada(self) -> list[tuple[str, int, float]]:
        """(sexo, edad, peso) de los electores que genera nuevo_elector, para calibrar el voto por perfil."""
        pob = self.p["poblacion"]
        tot_g = sum(pob["grupos_edad"].values())
        filas = []
        for sexo, p_s in (("M", pob["p_mujer"]), ("H", 1 - pob["p_mujer"])):
            for grupo, p_g in pob["grupos_edad"].items():
                lo, hi = RANGOS_EDAD[grupo]
                filas += [(sexo, e, p_s * p_g / tot_g / (hi - lo + 1)) for e in range(lo, hi + 1)]
        return filas

    @staticmethod
    def grupo_de_edad(edad: int) -> str:
        return "18-29" if edad < 30 else "30-44" if edad < 45 else "45-64" if edad < 65 else "65+"

    # ------------------------------------------------------------------ mensajes
    def enviar(self, agente, msg: tuple) -> None:
        self._buzones[agente.unique_id].append(msg)

    def difundir(self, msg: tuple) -> None:
        for a in self.agents:
            self.enviar(a, msg)

    def leer_buzon(self, agente) -> list:
        return self._buzones.pop(agente.unique_id, [])

    # ------------------------------------------------------------------ entorno
    def electores(self):
        return self.agents_by_type.get(Elector, [])

    def formar(self, el: Elector) -> None:
        # La fila es por orden de llegada; la prioridad la decide el presidente (Presidente.elegir_siguiente).
        self.fila.append(el)
        self.fila.sort(key=lambda e: e.t_llegada)

    def quitar_de_fila(self, el: Elector) -> None:
        if el in self.fila:
            self.fila.remove(el)

    def liberar_mesa(self, el: Elector) -> None:
        if self.mesa is el:
            self.mesa = None

    def mampara_libre(self) -> int | None:
        for i, ocupante in enumerate(self.mamparas):
            if ocupante is None:
                return i
        return None

    def ocupar_mampara(self, i: int, el: Elector) -> None:
        self.mamparas[i] = el

    def liberar_mampara(self, i: int | None) -> None:
        if i is not None:
            self.mamparas[i] = None

    def boletas_sobrantes(self) -> int:
        """Boletas recibidas (una por elector de la lista) menos las usadas, incluidas las robadas."""
        if self.boletas_robadas:
            return 0
        usadas = int(sum(self.urna.values())) + self.votos_perdidos
        return max(self.p["casilla"]["lista_nominal"] - usadas, 0)

    def depositar(self, voto: str) -> None:
        self.urna[voto] += 1

    def retirar(self, el: Elector) -> None:
        self._por_retirar.append(el)

    def nadie_en_proceso(self) -> bool:
        if self.fila or self.mesa is not None or any(self.mamparas):
            return False
        ocupados = (EE.IDENTIFICANDOSE, EE.VOTANDO, EE.DEPOSITANDO, EE.DESMAYADO, EE.EVACUANDO, EE.RESGUARDADO)
        return not any(e.estado in ocupados for e in self.electores())

    # ------------------------------------------------------------------ fases
    def cambiar_fase(self, fase: Fase) -> None:
        self.fase = fase
        self.registro.fase(self, fase)

    def suspender(self, motivo: str, duracion_s: float) -> None:
        self.fase_previa = self.fase
        self.motivo_suspension = motivo
        self.t_reanudar = self.t + duracion_s
        self.cambiar_fase(Fase.SUSPENDIDA)
        self.difundir(("suspender", motivo))

    def reanudar(self) -> None:
        self.cambiar_fase(Fase.CIERRE_FILA if self.t >= self.t_cierre else self.fase_previa)
        self.motivo_suspension = None
        self.difundir(("reanudar",))

    def cerrar_casilla(self) -> None:
        self.cambiar_fase(Fase.CIERRE_FILA)
        self.motivo_suspension = None
        self.difundir(("cerrar",))

    def transmitir_prep(self) -> None:
        self.prep_transmitido = True
        self.resultados_prep = dict(self.urna)
        self.registro.evento(self, "PREP_TRANSMITIDO")

    def programar_robo_en_traslado(self, desde: float, hasta: float) -> None:
        if self.robo_momento == "traslado":
            self.t_robo = int(D.uniforme(self.np, desde, hasta))

    def entregar_paquete(self) -> None:
        if not self.paquete_robado:
            self.resultados_oficiales = dict(self.urna)
            self.registro.evento(self, "PAQUETE_ENTREGADO")

    # ------------------------------------------------------------------ salidas
    def estado_json(self, desde_t: int = -1) -> dict:
        """Lo que Unity recibe en cada consulta. Formato definido en contrato/CONTRATO.md."""
        pos = {e.unique_id: i for i, e in enumerate(self.fila)}
        r = self.resultados()
        return {
            "t": self.t,
            "hora": self.hora(),
            "fase": self.fase.value,
            "etapa": self.etapa_escrutinio.value if self.etapa_escrutinio else "",
            "motivo_suspension": self.motivo_suspension or "",
            "fila_interior": self.p.get("fila_interior", 2),
            "mamparas": len(self.mamparas),
            "clima": C.estado(self),
            "agentes": [
                {
                    "id": a.unique_id, "tipo": a.tipo, "estado": a.estado.value, "lugar": a.lugar,
                    "idx": pos.get(a.unique_id, -1), "sexo": getattr(a, "sexo", ""), "edad": getattr(a, "edad", 0),
                    "partido": getattr(a, "partido", ""),
                }
                for a in self.agents
            ],
            "eventos": [e for e in self.registro.eventos if e["t"] > desde_t],
            "kpi": {
                "en_fila": len(self.fila),
                "votaron": r["votaron"],
                "abandonos": r["abandonos"],
                "espera_promedio_min": r["espera_promedio_min"],
                "votos": [{"opcion": k, "votos": v} for k, v in sorted(self.urna.items(), key=lambda kv: -kv[1])],
                "prep_transmitido": self.prep_transmitido,
                "participacion": round(r["participacion"], 4),
                "lista_nominal": self.p["casilla"]["lista_nominal"],
                "no_en_lista": r["no_en_lista"],
                "desmayos": r["desmayos"],
                "no_regresaron": r["no_regresaron"] + r["no_esperaron"],
                "incidentes": r["incidentes"],
                "espera_p95_min": r["espera_p95_min"],
                "votos_perdidos_robo": self.votos_perdidos,
            },
        }

    def opciones(self) -> list[str]:
        """Opciones de la boleta en orden fijo (para las series de Unity)."""
        return list(self.p["partidos"]) + ["NULO"]

    def series_json(self) -> dict:
        """Series de tiempo para el panel de estadísticas: una muestra por minuto y votos por
        intervalo con los cuatro pronósticos (casilla/pronosticos.py)."""
        pr = self.p["pronosticos"]
        opciones = self.opciones()
        muestras = self.registro.muestras
        inicio = self.rel(self.p["casilla"]["apertura"])
        intervalo = int(pr["intervalo_min"] * 60)
        inicios, y = P.por_intervalo(muestras, "votaron", inicio, intervalo, self.t)
        k, alfa = int(pr["k_movil"]), float(pr["alfa"])
        pron = P.todos(y, k, alfa)
        n = len(y)
        intervalos = [
            {"hora": self.hora(inicios[i])[:5], "real": y[i],
             **{m: (-1.0 if pron[m][i] is None else round(pron[m][i], 2)) for m in P.METODOS}}
            for i in range(n)
        ]
        siguiente = {m: (-1.0 if pron[m][n] is None else round(pron[m][n], 2)) for m in P.METODOS}
        errores = {m: (-1.0 if P.mae(y, pron[m]) is None else round(P.mae(y, pron[m]), 2)) for m in P.METODOS}
        # proyección al cierre: lo que llevan + el pronóstico suavizado por cada intervalo que falta
        faltan = max((self.t_cierre - self.t) / intervalo, 0) if self.t < self.t_cierre else 0
        votaron = muestras[-1]["votaron"] if muestras else 0
        proyeccion = votaron + (siguiente["suavizacion"] if siguiente["suavizacion"] >= 0 else 0) * faltan
        return {
            "t": self.t,
            "hora": self.hora(),
            "opciones": opciones,
            "muestras": [
                {"t": mu["t"], "en_fila": mu["en_fila"], "votaron": mu["votaron"],
                 "votos": [mu.get(f"v_{o}", 0) for o in opciones]}
                for mu in muestras
            ],
            "intervalo_min": pr["intervalo_min"],
            "k": k,
            "alfa": alfa,
            "intervalos": intervalos,
            "siguiente": siguiente,
            "mae": errores,
            "proyeccion_cierre": round(proyeccion, 1),
            "lista_nominal": self.p["casilla"]["lista_nominal"],
        }

    def resultados(self) -> dict:
        el = self.registro.electores
        esperas = [e["espera_s"] for e in el if e["espera_s"] is not None]
        conteo = Counter(e["resultado"] for e in el)
        finales = self.resultados_oficiales if self.resultados_oficiales is not None else self.resultados_prep
        validos = {k: v for k, v in (finales or {}).items() if k != "NULO"}
        votaron = conteo["VOTO"]
        return {
            "semilla": self.semilla,
            "votaron": votaron,
            "abandonos": conteo["ABANDONO"],
            "no_en_lista": conteo["NO_EN_LISTA"],
            "desmayos": conteo["DESMAYO"],
            "no_regresaron": conteo["NO_REGRESO"],
            "casilla_cerrada": conteo["CASILLA_CERRADA"],
            "no_esperaron": conteo["NO_ESPERO"],
            "protestas": sum(e["tipo"] == "PROTESTA_REPRESENTANTE" for e in self.registro.eventos),
            "reconteo": any(e["tipo"] == "RECONTEO" for e in self.registro.eventos),
            "incidentes": len(self.registro.incidentes()),
            "participacion": votaron / self.p["casilla"]["lista_nominal"],
            "espera_promedio_min": round(float(np.mean(esperas)) / 60, 2) if esperas else 0.0,
            "espera_p95_min": round(float(np.percentile(esperas, 95)) / 60, 2) if esperas else 0.0,
            "votos_perdidos_robo": self.votos_perdidos,
            "resultados": finales,
            "ganador": max(validos, key=validos.get) if validos else None,
            "sismo": self.sismo_ocurrio,
            "robo": self.robo_momento if any(e["tipo"] == "ROBO_URNAS" for e in self.registro.eventos) else None,
            "paquete_robado": self.paquete_robado,
            "lluvia": next((e["intensidad"] for e in self.registro.eventos if e["tipo"] == "LLUVIA"), None),
            "calor": any(e["tipo"] == "CALOR" for e in self.registro.eventos),
            "apagon": any(e["tipo"] == "APAGON" for e in self.registro.eventos),
            "inundacion": any(e["tipo"] == "INUNDACION" for e in self.registro.eventos),
            "propaganda": any(e["tipo"] == "PROPAGANDA_ILEGAL" for e in self.registro.eventos),
            "grupos": sum(e["n"] for e in self.registro.eventos if e["tipo"] == "LLEGA_GRUPO"),
            "hora_fin": self.hora(),
        }
