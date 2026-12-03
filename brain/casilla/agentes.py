"""Agentes de la casilla. Dueño: Paul.

Cada agente sigue el ciclo percibir -> decidir -> actuar en su step():
  1. lee sus mensajes (buzón),
  2. mira su entorno local (fila, mesa, mamparas, fase de la casilla),
  3. cambia de estado y, si afecta a otro agente, le manda un mensaje.
Nadie modifica el estado de otro agente directamente.
"""
from __future__ import annotations

import math

import mesa

from . import clima as C
from . import distribuciones as D
from .estados import (
    EstadoElector as EE,
    EstadoEscrutador as EEs,
    EstadoPresidente as EP,
    EstadoRepresentante as ER,
    EstadoSecretario as ES,
    EtapaEscrutinio as Et,
    Fase,
)

INF = math.inf


class AgenteCasilla(mesa.Agent):
    tipo = "Agente"

    def __init__(self, model, estado, lugar):
        super().__init__(model)
        self.estado = estado
        self.lugar = lugar
        self.t_fin = INF

    def cambiar(self, estado, lugar=None):
        if estado != self.estado:
            self.model.registro.transicion(self.model, self, self.estado, estado)
        self.estado = estado
        if lugar is not None:
            self.lugar = lugar


# --------------------------------------------------------------------------- electores
class Elector(AgenteCasilla):
    tipo = "Elector"

    def __init__(self, model, sexo: str, edad: int, externo_id: str | None = None):
        super().__init__(model, None, "entrada")
        p, rng = model.p, model.np
        self.sexo = sexo
        self.edad = edad
        self.prioritario = edad >= 65 or D.bernoulli(rng, p["poblacion"]["p_discapacidad"])
        self.paciencia = D.weibull(rng, **p["paciencia_min"]) * 60
        self.no_en_lista = D.bernoulli(rng, p["eventos"]["p_no_en_lista"])
        self.externo_id = externo_id
        self.t_llegada = model.t
        self.t_atencion = None
        self.t_suspension = None
        self.espera_suspendida = 0.0
        self.mampara = None
        self.voto = None
        self.resultado = None
        if model.fase == Fase.SUSPENDIDA:
            self.llegar_a_casilla_suspendida()
        else:
            self.cambiar(EE.EN_FILA, "fila")
            model.formar(self)

    def llegar_a_casilla_suspendida(self):
        """Regla: ve la casilla suspendida y decide si espera con los demás o se va."""
        m = self.model
        if D.bernoulli(m.np, m.p["llegadas_en_suspension"]["p_esperar"]):
            self.t_suspension = m.t
            self.cambiar(EE.EVACUANDO if m.motivo_suspension == "SISMO" else EE.RESGUARDADO, "punto_reunion")
        else:
            self.salir("NO_ESPERO")

    # -- percibir / decidir / actuar
    def step(self):
        m, rng, p = self.model, self.model.np, self.model.p
        for msg in m.leer_buzon(self):
            self.recibir(msg)

        e = self.estado
        if e == EE.EN_FILA:
            esperado = m.t - self.t_llegada - self.espera_suspendida
            if m.fase in (Fase.VOTACION, Fase.CIERRE_FILA) and esperado > self.paciencia * self.factor_paciencia():
                m.quitar_de_fila(self)
                self.salir("ABANDONO")

        elif e == EE.IDENTIFICANDOSE and m.t >= self.t_fin:
            if self.no_en_lista:
                m.liberar_mesa(self)
                self.salir("NO_EN_LISTA")
                return
            idx = m.mampara_libre()
            if idx is None:
                return  # espera en la mesa a que se libere una mampara
            m.liberar_mesa(self)
            m.ocupar_mampara(idx, self)
            self.mampara = idx
            if D.bernoulli(rng, C.p_desmayo(m)):  # con ola de calor hay más desmayos
                dur = D.lognormal(rng, **p["eventos"]["desmayo_atencion_min"]) * 60
                self.t_fin = m.t + dur
                self.cambiar(EE.DESMAYADO, f"mampara_{idx + 1}")
                m.enviar(m.presidente, ("incidente", dur))
                m.registro.evento(m, "DESMAYO", elector=self.unique_id)
            else:
                t = D.gamma(rng, p["tiempos"]["mampara"]["media"], p["tiempos"]["mampara"]["cv"])
                if self.edad >= 65:
                    t *= p["tiempos"]["mampara"]["factor_65mas"]
                self.t_fin = m.t + t
                self.cambiar(EE.VOTANDO, f"mampara_{idx + 1}")

        elif e == EE.VOTANDO and m.t >= self.t_fin:
            m.liberar_mampara(self.mampara)
            self.mampara = None
            # Vota según su perfil: la probabilidad depende de su sexo y edad (casilla/voto.py).
            nulo = D.bernoulli(rng, p["p_voto_nulo"])
            self.voto = "NULO" if nulo else D.categorica(rng, m.voto.probabilidades(self.sexo, self.edad))
            self.t_fin = m.t + D.lognormal(rng, **p["tiempos"]["urna_y_tinta"])
            self.cambiar(EE.DEPOSITANDO, "urna")

        elif e == EE.DEPOSITANDO and m.t >= self.t_fin:
            m.depositar(self.voto)
            self.salir("VOTO")

        elif e == EE.DESMAYADO and m.t >= self.t_fin:
            m.liberar_mampara(self.mampara)
            self.mampara = None
            self.salir("DESMAYO")

        elif e == EE.SALIENDO and m.t >= self.t_fin:
            m.retirar(self)

    def afuera(self) -> bool:
        """Percibe dónde está formado: después de los primeros fila_interior lugares ya es el patio."""
        m = self.model
        return self in m.fila and m.fila.index(self) >= m.p.get("fila_interior", 2)

    def factor_paciencia(self) -> float:
        """Regla: en el patio, con lluvia o calor, la paciencia rinde menos (se va antes)."""
        f = C.factor_paciencia_afuera(self.model)
        return f if f < 1 and self.afuera() else 1.0

    def recibir(self, msg):
        m, rng, p = self.model, self.model.np, self.model.p
        tipo = msg[0]
        if tipo == "siguiente" and self.estado == EE.EN_FILA:
            factor = msg[1] if len(msg) > 1 else 1.0  # < 1 si la mesa va apurada o con apoyo
            self.t_atencion = m.t
            self.t_fin = m.t + D.lognormal(rng, **p["tiempos"]["identificacion"]) * factor
            self.cambiar(EE.IDENTIFICANDOSE, "mesa")

        elif tipo == "suspender":
            if self.estado == EE.DEPOSITANDO:  # ya tenía el voto en la mano: lo deposita y se va
                m.depositar(self.voto)
                self.salir("VOTO")
                return
            if self.estado not in (EE.EN_FILA, EE.IDENTIFICANDOSE, EE.VOTANDO):
                return
            m.quitar_de_fila(self)
            m.liberar_mesa(self)
            if self.mampara is not None:
                m.liberar_mampara(self.mampara)
                self.mampara = None
            self.t_suspension = m.t
            self.cambiar(EE.EVACUANDO if msg[1] == "SISMO" else EE.RESGUARDADO, "punto_reunion")

        elif tipo == "reanudar" and self.estado in (EE.EVACUANDO, EE.RESGUARDADO):
            self.espera_suspendida += m.t - self.t_suspension
            acumulada_min = (m.t - self.t_llegada) / 60
            p_regresar = p["sismo"]["p_regresar_base"] * math.exp(-acumulada_min / p["sismo"]["escala_desanimo_min"])
            if D.bernoulli(rng, p_regresar):
                self.cambiar(EE.EN_FILA, "fila")
                m.formar(self)
            else:
                self.salir("NO_REGRESO")

        elif tipo == "cerrar" and self.estado != EE.SALIENDO:
            m.quitar_de_fila(self)
            m.liberar_mesa(self)
            if self.mampara is not None:
                m.liberar_mampara(self.mampara)
                self.mampara = None
            self.salir("CASILLA_CERRADA")

    def salir(self, resultado: str):
        self.resultado = resultado
        self.t_fin = self.model.t + self.model.p["tiempos"]["salida"]
        self.cambiar(EE.SALIENDO, "salida")
        self.model.registro.fin_elector(self.model, self)


# --------------------------------------------------------------------------- funcionarios
class Funcionario(AgenteCasilla):
    def __init__(self, model, estado_inicial, suplente: bool, puesto: str):
        super().__init__(model, estado_inicial, puesto)
        self.suplente = suplente
        self.puesto = puesto

    def ubicar(self, lugar_trabajo: str | None = None):
        """Durante un sismo todos evacúan; en cualquier otro momento cada quien está donde trabaja."""
        m = self.model
        sismo = m.fase == Fase.SUSPENDIDA and m.motivo_suspension == "SISMO"
        self.lugar = "punto_reunion" if sismo else (lugar_trabajo or self.puesto)


class Presidente(Funcionario):
    tipo = "Presidente"

    def __init__(self, model, suplente=False):
        super().__init__(model, EP.INSTALANDO, suplente, "puesto_presidente")
        self.ocupado_hasta = 0.0
        self.normales_seguidos = 0      # atendidos sin prioridad desde el último prioritario
        self.apoyo_pedido = False       # ya mandó a un escrutador a la mesa
        self.reconteo_pedido = False    # un representante pidió reconteo

    def step(self):
        m, rng, p = self.model, self.model.np, self.model.p
        for msg in m.leer_buzon(self):
            if msg[0] == "incidente":
                self.ocupado_hasta = max(self.ocupado_hasta, m.t + msg[1])
            elif msg[0] == "solicitar_reconteo":
                self.reconteo_pedido = True

        self.ubicar()
        f = m.fase
        if f == Fase.INSTALACION:
            self.cambiar(EP.INSTALANDO)

        elif f in (Fase.VOTACION, Fase.CIERRE_FILA):
            self.decidir_apoyo()
            if m.t < self.ocupado_hasta:
                self.cambiar(EP.ATENDIENDO_INCIDENTE)
                return
            if m.mesa is None and m.fila:
                elector = self.elegir_siguiente()
                m.quitar_de_fila(elector)
                m.mesa = elector
                m.enviar(elector, ("siguiente", self.factor_identificacion()))
            self.cambiar(EP.RECIBIENDO if m.mesa is not None else EP.ESPERANDO)
            if f == Fase.CIERRE_FILA and m.nadie_en_proceso():
                self.liberar_apoyo()
                self.iniciar_escrutinio()

        elif f == Fase.SUSPENDIDA:
            self.cambiar(EP.SUSPENDIDO)
            if m.t >= m.t_reanudar:
                # Decisión del presidente: tras un robo puede no reanudar; sin boletas no puede.
                robo = m.motivo_suspension == "ROBO"
                if robo and (m.boletas_robadas or not D.bernoulli(rng, p["robo_urnas"]["p_reanudar"])):
                    m.registro.evento(m, "PRESIDENTE_CIERRA_CASILLA")
                    m.cerrar_casilla()
                else:
                    m.registro.evento(m, "PRESIDENTE_REANUDA", motivo=m.motivo_suspension)
                    m.reanudar()

        elif f == Fase.ESCRUTINIO and m.t >= self.t_fin:
            self.siguiente_etapa()

        elif f == Fase.ACTA and m.t >= self.t_fin:
            m.cambiar_fase(Fase.PREP)
            self.t_fin = m.t + D.lognormal(rng, **p["prep"]["captura_min"]) * 60
            p_falla = p["prep"]["p_falla_senal_tras_sismo"] if m.sismo_ocurrio else p["prep"]["p_falla_senal"]
            if m.apagon:  # sin luz se cae el internet del lugar
                p_falla = max(p_falla, p["clima"]["apagon"]["p_falla_senal_prep"])
            if D.bernoulli(rng, p_falla):
                self.t_fin += D.lognormal(rng, **p["prep"]["reintento_min"]) * 60
                m.registro.evento(m, "PREP_FALLA_SENAL")
            self.cambiar(EP.TRANSMITIENDO_PREP)

        elif f == Fase.PREP and m.t >= self.t_fin:
            m.transmitir_prep()
            m.cambiar_fase(Fase.TRASLADO)
            self.t_fin = m.t + D.lognormal(rng, **p["traslado_min"]) * 60
            m.programar_robo_en_traslado(m.t, self.t_fin)
            self.cambiar(EP.TRASLADANDO)

        elif f == Fase.TRASLADO and m.t >= self.t_fin:
            m.entregar_paquete()
            m.cambiar_fase(Fase.TERMINADA)
            self.cambiar(EP.TERMINADO)

    # -- reglas de la mesa
    def elegir_siguiente(self):
        """Prioridad limitada: un prioritario se adelanta solo después de N normales seguidos
        (N = mesa.normales_entre_prioritarios; con 0 siempre pasan al frente)."""
        fila = self.model.fila
        n = self.model.p["mesa"]["normales_entre_prioritarios"]
        prioritario = next((e for e in fila if e.prioritario), None)
        if prioritario is not None and (n == 0 or self.normales_seguidos >= n):
            elegido = prioritario
        else:
            elegido = fila[0]
        self.normales_seguidos = 0 if elegido.prioritario else self.normales_seguidos + 1
        return elegido

    def decidir_apoyo(self):
        """Si la fila crece, manda a un escrutador a ayudar en la mesa; lo regresa cuando baja."""
        m = self.model
        u = m.p["mesa"]["apoyo_escrutador"]
        n = len(m.fila)
        if not self.apoyo_pedido and n >= u["activar"]:
            self.apoyo_pedido = True
            m.enviar(m.escrutadores[0], ("apoyar_mesa",))
            m.registro.evento(m, "PRESIDENTE_PIDE_APOYO", en_fila=n)
        elif self.apoyo_pedido and n <= u["desactivar"]:
            self.liberar_apoyo()

    def liberar_apoyo(self):
        if self.apoyo_pedido:
            self.apoyo_pedido = False
            self.model.enviar(self.model.escrutadores[0], ("regresar_puesto",))

    def factor_identificacion(self) -> float:
        """Percibe a sus compañeros: secretario apurado y escrutador en la mesa aceleran la identificación."""
        m = self.model
        u = m.p["mesa"]
        factor = 1.0
        if m.secretario.apurado:
            factor *= u["apuro_secretario"]["factor_identificacion"]
        if any(e.estado == EEs.APOYANDO_MESA for e in m.escrutadores):
            factor *= u["apoyo_escrutador"]["factor_identificacion"]
        return factor * C.factor_identificacion(m)  # apagón: buscar con linterna es más lento

    # -- escrutinio por etapas
    ORDEN_ETAPAS = [Et.CANCELAR_SOBRANTES, Et.ABRIR_URNA, Et.CLASIFICAR, Et.CONTAR_1, Et.CONTAR_2]

    def iniciar_escrutinio(self):
        self.model.cambiar_fase(Fase.ESCRUTINIO)
        self.cambiar(EP.ESCRUTANDO)
        self.iniciar_etapa(Et.CANCELAR_SOBRANTES)

    def iniciar_etapa(self, etapa):
        m, rng, e = self.model, self.model.np, self.model.p["escrutinio"]
        boletas = max(sum(m.urna.values()), 1)
        if etapa == Et.CANCELAR_SOBRANTES:
            dur = D.gamma(rng, e["seg_por_sobrante"] * max(m.boletas_sobrantes(), 1), e["cv"])
        elif etapa == Et.ABRIR_URNA:
            dur = D.lognormal(rng, **e["abrir_urna_min"]) * 60
        elif etapa == Et.CLASIFICAR:
            dur = D.gamma(rng, e["seg_por_boleta_clasificar"] * boletas, e["cv"])
        else:  # CONTAR_1, CONTAR_2, RECONTEO
            dur = D.gamma(rng, e["seg_por_boleta_contar"] * boletas, e["cv"])
        dur *= C.factor_escrutinio(m)  # apagón: se cuenta con la luz del celular
        m.etapa_escrutinio = etapa
        m.registro.evento(m, "ETAPA_ESCRUTINIO", etapa=etapa.value)
        self.t_fin = m.t + dur

    def siguiente_etapa(self):
        m, rng, p = self.model, self.model.np, self.model.p
        actual = m.etapa_escrutinio
        if actual in self.ORDEN_ETAPAS[:-1]:
            self.iniciar_etapa(self.ORDEN_ETAPAS[self.ORDEN_ETAPAS.index(actual) + 1])
            return
        if actual == Et.CONTAR_2:
            # Decide si hay reconteo: los dos conteos no cuadraron o un representante lo pidió.
            discrepancia = D.bernoulli(rng, p["escrutinio"]["p_discrepancia"])
            if discrepancia or self.reconteo_pedido:
                m.registro.evento(m, "RECONTEO", motivo="discrepancia" if discrepancia else "representante")
                self.iniciar_etapa(Et.RECONTEO)
                return
        m.etapa_escrutinio = None
        m.cambiar_fase(Fase.ACTA)
        self.t_fin = m.t + D.lognormal(rng, **p["acta_min"]) * 60
        self.cambiar(EP.LLENANDO_ACTA)


class Secretario(Funcionario):
    tipo = "Secretario"

    def __init__(self, model, suplente=False):
        super().__init__(model, ES.INSTALANDO, suplente, "puesto_secretario")
        self.apurado = False

    def step(self):
        m = self.model
        m.leer_buzon(self)
        self.ubicar()
        f = m.fase
        if f == Fase.INSTALACION:
            self.cambiar(ES.INSTALANDO)
        elif f in (Fase.VOTACION, Fase.CIERRE_FILA):
            self.decidir_ritmo()
            atendiendo = m.mesa is not None and m.mesa.estado == EE.IDENTIFICANDOSE
            self.cambiar(ES.BUSCANDO_EN_LISTA if atendiendo else ES.ESPERANDO)
        elif f == Fase.SUSPENDIDA:
            self.cambiar(ES.SUSPENDIDO)
        elif f == Fase.ESCRUTINIO:
            self.apurado = False
            cancelando = m.etapa_escrutinio == Et.CANCELAR_SOBRANTES
            self.cambiar(ES.CANCELANDO_BOLETAS if cancelando else ES.CONTANDO)
        elif f == Fase.ACTA:
            self.cambiar(ES.LLENANDO_ACTA)
        else:
            self.cambiar(ES.TERMINADO)

    def decidir_ritmo(self):
        """Regla del plan: si la fila supera N personas, busca en la lista más rápido."""
        m = self.model
        u = m.p["mesa"]["apuro_secretario"]
        n = len(m.fila)
        if not self.apurado and n >= u["activar"]:
            self.apurado = True
            m.registro.evento(m, "SECRETARIO_SE_APURA", en_fila=n)
        elif self.apurado and n <= u["desactivar"]:
            self.apurado = False
            m.registro.evento(m, "SECRETARIO_RITMO_NORMAL", en_fila=n)


class Escrutador(Funcionario):
    tipo = "Escrutador"

    def __init__(self, model, numero: int, suplente=False):
        super().__init__(model, EEs.INSTALANDO, suplente, f"puesto_escrutador_{numero}")
        self.apoyando = False

    def step(self):
        m = self.model
        for msg in m.leer_buzon(self):
            if msg[0] == "apoyar_mesa":
                self.apoyando = True
            elif msg[0] == "regresar_puesto":
                self.apoyando = False
        f = m.fase
        en_votacion = f in (Fase.VOTACION, Fase.CIERRE_FILA)
        self.ubicar("mesa" if self.apoyando and en_votacion else None)
        if f == Fase.INSTALACION:
            self.cambiar(EEs.INSTALANDO)
        elif en_votacion:
            if self.apoyando:
                self.cambiar(EEs.APOYANDO_MESA)
                return
            entintando = any(e.estado == EE.DEPOSITANDO for e in m.electores())
            self.cambiar(EEs.ENTINTANDO if entintando else EEs.ESPERANDO)
        elif f == Fase.SUSPENDIDA:
            self.cambiar(EEs.SUSPENDIDO)
        elif f == Fase.ESCRUTINIO:
            etapa = m.etapa_escrutinio
            if etapa in (Et.ABRIR_URNA, Et.CLASIFICAR):
                self.cambiar(EEs.CLASIFICANDO)
            elif etapa == Et.CANCELAR_SOBRANTES:
                self.cambiar(EEs.ESPERANDO)
            else:
                self.cambiar(EEs.CONTANDO)
        else:
            self.cambiar(EEs.TERMINADO)


class Representante(Funcionario):
    """Representante de partido: observa, puede protestar y pedir reconteo. No vota ni cuenta."""
    tipo = "Representante"

    def __init__(self, model, numero: int, partido: str):
        super().__init__(model, ER.OBSERVANDO, False, "puesto_representantes")
        self.numero = numero
        self.partido = partido
        self.decidio_reconteo = False

    def step(self):
        m, rng, p = self.model, self.model.np, self.model.p
        m.leer_buzon(self)
        self.ubicar()
        r = p["representantes"]
        f = m.fase
        if f in (Fase.VOTACION, Fase.CIERRE_FILA):
            if self.estado == ER.PROTESTANDO and m.t < self.t_fin:
                return
            self.cambiar(ER.OBSERVANDO)
            if D.bernoulli(rng, self.protest_rate()):
                dur = D.lognormal(rng, **r["protesta_min"]) * 60
                self.t_fin = m.t + dur
                self.cambiar(ER.PROTESTANDO)
                m.enviar(m.presidente, ("incidente", dur))
                m.registro.evento(m, "PROTESTA_REPRESENTANTE", representante=self.unique_id, partido=self.partido)
        elif f == Fase.SUSPENDIDA:
            self.cambiar(ER.SUSPENDIDO)
        elif f in (Fase.ESCRUTINIO, Fase.ACTA, Fase.PREP):
            self.cambiar(ER.VIGILANDO_CONTEO)
            if m.etapa_escrutinio == Et.CONTAR_2 and not self.decidio_reconteo:
                self.decidio_reconteo = True
                if D.bernoulli(rng, r["p_pide_reconteo"]):
                    m.enviar(m.presidente, ("solicitar_reconteo", self.partido))
                    m.registro.evento(m, "REPRESENTANTE_PIDE_RECONTEO", partido=self.partido)
        elif f != Fase.INSTALACION:
            self.cambiar(ER.TERMINADO)

    def protest_rate(self):
        """Protest probability per second; a long line makes a protest more likely."""
        r = self.model.p["representantes"]
        rate = r["protestas_por_hora"] / 3600
        if len(self.model.fila) > r["fila_molesta"]:
            rate *= r["long_line_factor"]
        return rate
