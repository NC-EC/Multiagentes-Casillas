"""Registro de todo lo que pasa en la corrida. Dueño: Victor.

De aquí salen todas las gráficas: nada se calcula a mano.
"""
from __future__ import annotations

from pathlib import Path

import pandas as pd


# Lo que el secretario anotaría en la hoja de incidentes.
TIPOS_INCIDENTE = {
    "FUNCIONARIO_AUSENTE", "DESMAYO", "SISMO", "DANO_MATERIALES", "CASILLA_REUBICADA", "ROBO_URNAS",
    "PRESIDENTE_CIERRA_CASILLA", "PROTESTA_REPRESENTANTE", "RECONTEO", "PREP_FALLA_SENAL",
    "INUNDACION", "APAGON", "PROPAGANDA_ILEGAL",
}


class Registro:
    def __init__(self):
        self.transiciones: list[dict] = []
        self.electores: list[dict] = []
        self.muestras: list[dict] = []
        self.eventos: list[dict] = []
        self.fases: list[dict] = []

    def transicion(self, m, agente, de, a):
        self.transiciones.append({
            "t": m.t, "hora": m.hora(), "id": agente.unique_id, "tipo": agente.tipo,
            "de": getattr(de, "value", de), "a": getattr(a, "value", a),
        })

    def evento(self, m, tipo: str, **datos):
        self.eventos.append({"t": m.t, "hora": m.hora(), "tipo": tipo, **datos})

    def incidentes(self) -> list[dict]:
        return [e for e in self.eventos if e["tipo"] in TIPOS_INCIDENTE]

    def fase(self, m, fase):
        self.fases.append({"t": m.t, "hora": m.hora(), "fase": fase.value})

    def fin_elector(self, m, el):
        espera = None if el.t_atencion is None else (el.t_atencion - el.t_llegada - el.espera_suspendida)
        self.electores.append({
            "id": el.unique_id, "externo_id": el.externo_id, "sexo": el.sexo, "edad": el.edad,
            "grupo_edad": m.grupo_de_edad(el.edad), "prioritario": el.prioritario,
            "t_llegada": el.t_llegada, "hora_llegada": m.hora(el.t_llegada),
            "t_atencion": el.t_atencion, "espera_s": espera,
            "t_salida": m.t, "resultado": el.resultado, "voto": el.voto if el.resultado == "VOTO" else None,
        })

    def muestra(self, m, cada_s: int = 60):
        if m.t % cada_s == 0:
            self.muestras.append({
                "t": m.t, "hora": m.hora(), "fase": m.fase.value, "en_fila": len(m.fila),
                "votaron": int(sum(m.urna.values())) + m.votos_perdidos,
                # votos en la urna por opción (bajan a 0 si roban la urna) y clima del minuto
                **{f"v_{o}": m.urna.get(o, 0) for o in m.opciones()},
                "lluvia": m.lluvia or "", "calor": m.calor, "apagon": m.apagon,
            })

    def a_csv(self, carpeta: str | Path, sufijo: str = "") -> None:
        carpeta = Path(carpeta)
        carpeta.mkdir(parents=True, exist_ok=True)
        for nombre in ("transiciones", "electores", "muestras", "eventos", "fases"):
            pd.DataFrame(getattr(self, nombre)).to_csv(carpeta / f"{nombre}{sufijo}.csv", index=False)
