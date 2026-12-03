# Extra: el ciudadano en casa (EXPO INGENIERÍAS) — Dueño: Victor

Corre en la **computadora B**. La **computadora A** corre el cerebro principal y es dueña del reloj.
Código: `extra/ciudadano/ciudadano.py`. Parámetros: `extra/ciudadano/config.yaml`. Pruebas: `brain/tests/test_extra.py`.

## Cómo correrlo

En **A** (con Unity, o sin Unity usando `reloj.py` para avanzar el tiempo):

```bash
cd brain && source .venv/bin/activate
uvicorn server:app --host 0.0.0.0 --port 8000     # 0.0.0.0 para que B se pueda conectar
python reloj.py --velocidad 200 --reiniciar --semilla 7   # solo si no está Unity
```

En **B** (misma red; clonar el repo y crear el venv de `brain/` igual que en A):

```bash
brain/.venv/bin/python extra/ciudadano/ciudadano.py --url http://<IP_A>:8000 --semilla 17
```

B imprime cada cambio de estado y sirve el suyo en `http://<IP_B>:8001/ciudadano` para la escena del extra en Unity (Tania). Para probar en una sola computadora basta usar `--url http://localhost:8000`.

Semillas útiles para la demo, con el `config.yaml` actual: **17** y **18** salen a las 9:00 caminando; **5** sale a las 12:30 en camión porque llueve; **1** y **3** deciden no ir. En 20 semillas, 13 van a votar (65 %), cerca de la participación de la casilla.

## Protocolo

1. B lee la hora simulada en `GET http://<IP_A>:8000/extra/reloj` (`{t, hora, fase, sismo}`) cada segundo real (`--intervalo`).
2. Mientras está en casa, B evalúa cada 30 min simulados, desde las 08:00, si sale a votar (ver *Decisión*).
3. Si sale, calcula su tiempo de viaje. Cuando el reloj de A llega a `hora_salida + viaje`, manda
   `POST /extra/llegada {"externo_id": "ciudadano-1", "sexo": "M", "edad": 34}`.
   A lo mete a la fila con su identidad y las **mismas reglas** que a cualquier elector: se forma aunque la instalación se haya retrasado y, si la casilla está suspendida, decide si espera. Después de las 18:00 A responde 409 y B queda en `LLEGO_TARDE`.
4. B consulta `GET /extra/estado/ciudadano-1` para saber qué le pasa (en fila, votando, se fue y con qué resultado).
5. Si `/extra/reloj` reporta `sismo`, el ciudadano que aún no sale lo toma en cuenta en sus siguientes decisiones.

**Consistencia:** A es la única fuente de tiempo. B no tiene reloj propio: cada evaluación y cada llegada se calcula con la hora de A. Si B se sincroniza tarde (red lenta), las evaluaciones atrasadas se hacen con su hora correcta, y la llegada a la fila ocurre en el primer avance de A posterior a `hora_salida + viaje`. Con Unity a x200 y 10 Hz eso es a lo más 20 s simulados de diferencia; la prueba lo verifica con avances de 60 s.

## Decisión

En cada evaluación:

`P(salir ahora) = logística(b0 + b_interés·interés − b_distancia·km − b_lluvia·lluvia − b_ocupado·ocupado + b_hábito·hábito − b_sismo·sismo)`

- **Interés y hábito** (0 a 1): características del ciudadano.
- **Distancia:** distancia real casa–casilla, en km.
- **Lluvia:** se sortea una vez por hora al empezar el día (Bernoulli con `p_lluvia_por_hora`).
- **Ocupado:** si está dentro de alguno de sus horarios ocupados.
- **Sismo:** si A ya reportó un sismo.
- Si ya no alcanzaría a llegar antes de las 18:00, decide no ir (`NO_VA`).

Con los valores del `config.yaml`, la probabilidad por evaluación es de ~6 % (0.3 % cuando está ocupado), y la probabilidad acumulada de ir en el día queda alrededor de 60 %.

**Viaje:**
- Camina si vive a 1.5 km o menos y no llueve; si no, toma el auto si tiene, o el camión.
- El tiempo es lognormal con media = distancia / velocidad y desviación = cv × media.
- El camión suma una espera lognormal y el auto unos minutos para estacionarse.
- Con lluvia, todo tarda 15 % más.

## Estado de B para Unity (`GET /ciudadano`)

```json
{"hora": "09:12:40", "estado": "EN_CAMINO", "estado_casilla": "", "resultado": "",
 "modo": "caminar", "progreso": 0.42, "lluvia": false, "p_salir": 0.061, "motivo": "sale en caminar, llega en 16 min"}
```

| `estado` | Qué dibuja la escena del extra |
| --- | --- |
| `EN_CASA` | el ciudadano en su casa (`p_salir` muestra qué tan cerca está de decidirse) |
| `EN_CAMINO` | camina o va en camión/auto por la calle; `progreso` de 0 a 1 |
| `EN_CASILLA` | ya llegó; `estado_casilla` es su estado en A (`EN_FILA`, `VOTANDO`, ...) |
| `SE_FUE` | salió de la casilla; `resultado` = `VOTO`, `ABANDONO`, `NO_ESPERO`, ... |
| `NO_VA` / `LLEGO_TARDE` | decidió no ir / llegó después del cierre |

`GET /ciudadano/decisiones` devuelve la bitácora de cada evaluación (hora, probabilidad, si salió), útil para el reporte.
