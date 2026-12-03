# Agentes y reglas de decisión — Dueño: Paul

Borrador para la sección del reporte. Código: `brain/casilla/agentes.py`. Parámetros: `brain/config/parametros.yaml`.

Cada agente sigue el ciclo **percibir → decidir → actuar** en su `step()` (1 paso = 1 segundo):

1. **Percibir:** lee su buzón de mensajes y mira su entorno local (fila, mesa, mamparas, fase, etapa del escrutinio, estado visible de sus compañeros).
2. **Decidir:** aplica sus reglas.
3. **Actuar:** cambia su propio estado o lugar, y si eso afecta a otro agente le manda un mensaje (`model.enviar` / `model.difundir`).

Nadie modifica el estado de otro agente directamente.

## Mensajes

| Mensaje | De → a | Efecto |
| --- | --- | --- |
| `siguiente, factor` | Presidente → Elector | pasa a la mesa; su tiempo de identificación se multiplica por `factor` |
| `apoyar_mesa` / `regresar_puesto` | Presidente → Escrutador 1 | va a la mesa a ayudar / vuelve a su puesto |
| `incidente, duración` | Elector (desmayo) o Representante (protesta) → Presidente | el presidente deja de recibir electores durante ese tiempo |
| `solicitar_reconteo, partido` | Representante → Presidente | al terminar el segundo conteo hay reconteo |
| `suspender, motivo` / `reanudar` / `cerrar` | Modelo → todos | sismo o robo / fin de la suspensión / el presidente decide cerrar |

## Elector

```mermaid
stateDiagram-v2
    [*] --> EN_FILA: llega (Poisson no homogéneo)
    [*] --> EVACUANDO_o_RESGUARDADO: llega con la casilla suspendida y decide esperar
    [*] --> SALIENDO: llega suspendida y no espera
    EN_FILA --> IDENTIFICANDOSE: mensaje "siguiente"
    EN_FILA --> SALIENDO: espera > paciencia (Weibull)
    IDENTIFICANDOSE --> SALIENDO: no está en la lista
    IDENTIFICANDOSE --> VOTANDO: hay mampara libre
    IDENTIFICANDOSE --> DESMAYADO: p_desmayo
    VOTANDO --> DEPOSITANDO
    DEPOSITANDO --> SALIENDO: deposita el voto
    DESMAYADO --> SALIENDO
    EN_FILA --> EVACUANDO_o_RESGUARDADO: "suspender"
    VOTANDO --> EVACUANDO_o_RESGUARDADO: "suspender"
    EVACUANDO_o_RESGUARDADO --> EN_FILA: "reanudar" y decide regresar
    EVACUANDO_o_RESGUARDADO --> SALIENDO: no regresa / "cerrar"
    SALIENDO --> [*]
```

Reglas:

- **Voto:** al salir de la mampara sortea su voto. La probabilidad depende de su sexo y edad, calibrada para que el total de la casilla sea el real (`casilla/voto.py`; detalle en `docs/distribuciones.md`).
- **Abandono:** se va si su espera (sin contar las suspensiones) supera su paciencia, que es una Weibull con forma mayor a 1: el riesgo de irse crece con el tiempo.
- **Regresar tras una suspensión:** `p = p_regresar_base · exp(−espera_acumulada / escala_desanimo)`. Mientras más lleva en la casilla, menos regresa.
- **Llegar a una casilla suspendida:** espera con probabilidad `llegadas_en_suspension.p_esperar`; si no, se va (`NO_ESPERO`).
- **Llegar antes de que abra:** si la instalación se retrasa por un funcionario ausente, se forma y espera.

## Presidente

```mermaid
stateDiagram-v2
    [*] --> INSTALANDO
    INSTALANDO --> RECIBIENDO: apertura (+ retraso por suplentes)
    RECIBIENDO --> ATENDIENDO_INCIDENTE: mensaje "incidente"
    ATENDIENDO_INCIDENTE --> RECIBIENDO: termina el incidente
    RECIBIENDO --> SUSPENDIDO: sismo o robo
    SUSPENDIDO --> RECIBIENDO: decide reanudar
    SUSPENDIDO --> RECIBIENDO: decide cerrar (solo vacía la fila)
    RECIBIENDO --> ESCRUTANDO: 18:00 y nadie en proceso
    ESCRUTANDO --> LLENANDO_ACTA
    LLENANDO_ACTA --> TRANSMITIENDO_PREP
    TRANSMITIENDO_PREP --> TRASLADANDO
    TRASLADANDO --> TERMINADO
```

Reglas:

- **A quién atender:** la fila va en orden de llegada. Un prioritario (65 años o más, o con discapacidad) se adelanta solo cuando ya pasaron `mesa.normales_entre_prioritarios` electores normales seguidos (por omisión 2, es decir 1 de cada 3). Con 0 los prioritarios siempre pasan al frente.
- **Pedir apoyo:** si la fila llega a `apoyo_escrutador.activar` personas, manda al escrutador 1 a la mesa; cuando baja a `desactivar`, lo regresa. Usa histéresis para no mandarlo y regresarlo cada segundo.
- **Ritmo de la mesa:** percibe si el secretario va apurado y si hay un escrutador en la mesa, y manda el factor de identificación en el mensaje `siguiente`.
- **Tras un robo:** decide si reanuda con una urna de reemplazo (`robo_urnas.p_reanudar`) o cierra la casilla.
- **Escrutinio por etapas:** cancelar sobrantes → abrir urna → clasificar → contar 1 → contar 2 → reconteo (si los conteos no cuadran, con `p_discrepancia`, o si un representante lo pidió). Cada etapa dura una gamma proporcional al número de boletas.

## Secretario

- Busca en la lista mientras hay un elector identificándose.
- **Se apura** si la fila llega a `apuro_secretario.activar` personas, y vuelve a su ritmo al bajar a `desactivar` (eventos `SECRETARIO_SE_APURA` / `SECRETARIO_RITMO_NORMAL`).
- En el escrutinio cancela las boletas sobrantes y luego cuenta.

## Escrutadores

- Entintan el pulgar cuando alguien deposita.
- El escrutador 1 obedece `apoyar_mesa` / `regresar_puesto` (estado `APOYANDO_MESA`, lugar `mesa`).
- En el escrutinio sacan las boletas y las clasifican (`CLASIFICANDO`), y luego cuentan (`CONTANDO`).

## Representante de partido (0 a 2)

- Cada uno asiste con probabilidad `p_asiste`.
- **Protesta:** tasa de Poisson `protestas_por_hora`, que se multiplica por `long_line_factor` (2 por omisión) si la fila pasa de `fila_molesta`. Al protestar ocupa al presidente unos minutos (lognormal).
- **Reconteo:** al empezar el segundo conteo decide si lo pide (`p_pide_reconteo`).
