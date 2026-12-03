# Contrato de estados (Python ↔ Unity)

Dueño: **Paul**. Cualquier cambio a este archivo se avisa en el grupo antes de hacer push, porque rompe a Nicole (animaciones) y a Victor (servidor y gráficas).
Fuente de verdad en código: `brain/casilla/estados.py`. Si no coinciden, gana el código y se corrige este archivo.

## Cómo se comunican

Unity llama al servidor de Python (`brain/server.py`, puerto 8000):

| Método | Ruta | Cuerpo | Respuesta |
| --- | --- | --- | --- |
| POST | `/reiniciar` | `{"semilla": 42, "sismo": null, "robo": null, "clima": null, "ajustes": [{"ruta": "clima.lluvia.probabilidad", "valor": 0.5}]}` | Estado |
| POST | `/avanzar` | `{"segundos": 6, "desde_t": 9354}` | Estado después de avanzar |
| GET | `/estado?desde_t=-1` | — | Estado actual |
| GET | `/resultados` | — | Resumen de la jornada |
| GET | `/series` | — | Series por minuto y votos por intervalo con 4 pronósticos (panel de estadísticas) |
| GET | `/parametros?defecto=false` | — | Parámetros ajustables (`ruta, etiqueta, grupo, min, max, entero, valor`); `defecto=true` = valores de `parametros.yaml` |
| POST | `/extra/llegada` | `{"externo_id": "ciudadano-1", "sexo": "M", "edad": 34}` | `{t, hora, id, estado}`; 409 después de las 18:00 |
| GET | `/extra/estado/{externo_id}` | — | Estado del ciudadano externo |
| GET | `/extra/reloj` | — | `{t, hora, fase, sismo}` |

`sismo` y `clima`: `true`/`false`/`null` (null = lo que diga `parametros.yaml`). `robo`: `"votacion"`, `"traslado"`, `"ninguno"` o `null`.
`ajustes`: solo rutas de `brain/casilla/ajustables.py` (otra ruta = 422); cada valor se recorta a su rango.
1 segundo simulado = 1 paso. Unity manda `segundos = velocidad × tiempo real`.

## Formato del estado

```json
{
  "t": 9360,
  "hora": "10:06:00",
  "fase": "VOTACION",
  "etapa": "",
  "motivo_suspension": "",
  "fila_interior": 8,
  "clima": {"lluvia": "", "tormenta": false, "calor": false, "apagon": false, "inundacion": false},
  "agentes": [
    {"id": 1, "tipo": "Presidente", "estado": "ATENDIENDO_INCIDENTE", "lugar": "puesto_presidente", "idx": -1, "sexo": "", "edad": 0},
    {"id": 74, "tipo": "Elector", "estado": "VOTANDO", "lugar": "mampara_1", "idx": -1, "sexo": "M", "edad": 20},
    {"id": 80, "tipo": "Elector", "estado": "EN_FILA", "lugar": "fila", "idx": 2, "sexo": "H", "edad": 67}
  ],
  "eventos": [{"t": 3918, "hora": "08:35:18", "tipo": "DESMAYO", "elector": 17}],
  "kpi": {"en_fila": 3, "votaron": 112, "abandonos": 1, "espera_promedio_min": 1.3,
          "votos": [{"opcion": "MORENA", "votos": 58}], "prep_transmitido": false}
}
```

- `idx`: lugar en la fila (0 = el siguiente en pasar), `-1` si no está formado. Los primeros `fila_interior` (2 por defecto) están dentro del salón; el resto espera en el patio frente a la puerta (ahí les afecta la lluvia y el calor).
- `mamparas`: cuántas mamparas tiene la casilla (1 a 5, ajustable); los lugares son `mampara_1` … `mampara_N`.
- `motivo_suspension`: `SISMO`, `ROBO` o `INUNDACION` mientras `fase` es `SUSPENDIDA`; vacío si no.
- `clima.lluvia`: `""`, `ligera` o `fuerte`. `partido`: solo en `Representante`.
- `kpi` también trae `participacion, lista_nominal, no_en_lista, desmayos, no_regresaron, incidentes, espera_p95_min, votos_perdidos_robo`.
- Un agente que deja de aparecer en `agentes` ya se fue: Unity lo destruye.
- `sexo`: `M` mujer, `H` hombre (vacío en funcionarios).
- `etapa`: subetapa del escrutinio mientras `fase` es `ESCRUTINIO`; vacío en cualquier otra fase.
  Orden: `CANCELAR_SOBRANTES → ABRIR_URNA → CLASIFICAR → CONTAR_1 → CONTAR_2 → (RECONTEO)`.

## Fases de la casilla

`INSTALACION → VOTACION → (SUSPENDIDA ↔ VOTACION) → CIERRE_FILA → ESCRUTINIO → ACTA → PREP → TRASLADO → TERMINADA`

Los electores llegan desde la hora oficial de apertura aunque la instalación se retrase (esperan en `fila`). Si llegan con la casilla `SUSPENDIDA`, esperan en `punto_reunion` (`EVACUANDO`/`RESGUARDADO`) o se van.

## Estados por agente (= nombre del estado en el Animator)

| Agente | Estado | Lugar | Animación sugerida |
| --- | --- | --- | --- |
| Elector | EN_FILA | fila | parado esperando, ver el celular |
| Elector | IDENTIFICANDOSE | mesa | entrega credencial |
| Elector | VOTANDO | mampara_1 / mampara_2 | marcar boleta |
| Elector | DEPOSITANDO | urna | depositar y estirar el pulgar |
| Elector | DESMAYADO | mampara_N | caer al piso / acostado |
| Elector | EVACUANDO | punto_reunion | correr (sismo) |
| Elector | RESGUARDADO | punto_reunion | agacharse, manos arriba (robo) |
| Elector | SALIENDO | salida | caminar |
| Elector | EN_CAMINO | — | solo en la escena del extra |
| Presidente | INSTALANDO | puesto_presidente | acomodar materiales |
| Presidente | RECIBIENDO | puesto_presidente | sentado, revisar credencial |
| Presidente | ESPERANDO | puesto_presidente | sentado sin nadie en la mesa |
| Presidente | ATENDIENDO_INCIDENTE | puesto_presidente | de pie, alarmado |
| Presidente | SUSPENDIDO | puesto_presidente o punto_reunion | de pie esperando |
| Presidente | ESCRUTANDO | puesto_presidente | contar boletas |
| Presidente | LLENANDO_ACTA | puesto_presidente | escribir |
| Presidente | TRANSMITIENDO_PREP | puesto_presidente | tomar foto con celular |
| Presidente | TRASLADANDO | puesto_presidente | cargar paquete |
| Presidente | TERMINADO | puesto_presidente | idle |
| Secretario | INSTALANDO, ESPERANDO, BUSCANDO_EN_LISTA, SUSPENDIDO, CANCELANDO_BOLETAS, CONTANDO, LLENANDO_ACTA, TERMINADO | puesto_secretario | buscar en lista = hojear cuaderno; cancelar = rayar boletas |
| Escrutador | INSTALANDO, ESPERANDO, ENTINTANDO, SUSPENDIDO, CLASIFICANDO, CONTANDO, TERMINADO | puesto_escrutador_1 / _2 | entintar = marcar pulgar; clasificar = hacer montones |
| Escrutador | APOYANDO_MESA | mesa | de pie junto a la mesa, ayudar a buscar en la lista |
| Representante | OBSERVANDO, SUSPENDIDO, VIGILANDO_CONTEO, TERMINADO | puesto_representantes | sentado mirando |
| Representante | PROTESTANDO | puesto_representantes | de pie, entregar una hoja al presidente |

Durante un sismo los funcionarios y representantes cambian su `lugar` a `punto_reunion`.
Puede haber 0, 1 o 2 representantes (`tipo: "Representante"`); comparten `puesto_representantes`, así que Unity los separa por `id`.

## Lugares (un GameObject vacío por cada uno en la escena)

`entrada`, `fila`, `mesa`, `mampara_1`, `mampara_2` (hasta `mampara_5` si se ajustan más mamparas), `urna`, `salida`, `punto_reunion`, `puesto_presidente`, `puesto_secretario`, `puesto_escrutador_1`, `puesto_escrutador_2`, `puesto_representantes` (13 en total).

## Eventos que Unity debe dibujar

| Tipo | Campos extra | Qué hace Unity |
| --- | --- | --- |
| SISMO | intensidad (leve, moderado, fuerte), suspension_min | vibración de cámara, sonido, polvo; más fuerte = más objetos caen |
| DANO_MATERIALES / CASILLA_REUBICADA | — | solo sismo fuerte: mampara o urna dañada / aviso "la casilla se cambia de lugar" |
| ROBO_URNAS | momento (votacion, traslado), votos_perdidos | llega camioneta, encapuchados se llevan las urnas (sin violencia gráfica) |
| DESMAYO | elector | el elector cae; el presidente se acerca |
| FUNCIONARIO_AUSENTE | rol | aviso en pantalla: entra un suplente |
| PRESIDENTE_REANUDA / PRESIDENTE_CIERRA_CASILLA | motivo | aviso en pantalla |
| PREP_FALLA_SENAL / PREP_TRANSMITIDO | — | pantalla PREP: "sin señal" / "acta enviada" |
| PAQUETE_ENTREGADO | — | fin de la jornada |
| LLEGADA_EXTERNA | externo_id | resaltar al ciudadano del extra |
| PRESIDENTE_PIDE_APOYO | en_fila | aviso: un escrutador pasa a la mesa |
| SECRETARIO_SE_APURA / SECRETARIO_RITMO_NORMAL | en_fila | aviso opcional |
| PROTESTA_REPRESENTANTE | representante, partido | el representante se levanta y entrega un escrito |
| ETAPA_ESCRUTINIO | etapa | cambiar el texto de la etapa en el HUD |
| RECONTEO / REPRESENTANTE_PIDE_RECONTEO | motivo (discrepancia, representante) / partido | aviso: se vuelven a contar los votos |
| LLUVIA / LLUVIA_FIN | intensidad (ligera, fuerte), tormenta, duracion_min / reponen | lluvia, cielo nublado, piso mojado, paraguas; relámpagos si hay tormenta |
| INUNDACION / INUNDACION_FIN | suspension_min, suspendida | sube el agua en la calle y el patio; si suspende, entra al salón |
| APAGON / APAGON_FIN | duracion_min, por_tormenta | se apagan las luces del salón y de la calle; linternas |
| CALOR / CALOR_FIN | duracion_min / motivo (tiempo, lluvia) | luz más cálida; los de la fila en el patio se abanican |
| PROPAGANDA_ILEGAL | atencion_min | auto con perifoneo frente a la casilla; el presidente atiende el incidente |
| LLEGA_GRUPO | n | llega una combi y bajan n electores |

Estados nuevos: ninguno. La inundación usa los estados que ya existían (`RESGUARDADO` en `punto_reunion`).
