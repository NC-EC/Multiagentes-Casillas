# Justificación de distribuciones — Dueño: Nestor

Para cada proceso: qué se modela, qué distribución se eligió, por qué (forma del fenómeno), sus parámetros y de dónde salen. Los histogramas se generan con las mismas funciones que usa el cerebro:

```bash
python analysis/distribuciones.py      # resultados/graficas/distribuciones/*.png y resultados/distribuciones.csv
```

> **Datos reales:** casilla 143021B0100 (básica, sección 3021, Zapopan, distrito federal 06 de Jalisco), elegida con `analysis/datos_ine.py` por ser la más parecida al distrito. Lista nominal, participación, votos y población salen del INE (ficha y enlaces en `datos/casilla_real.md`). El perfil de llegadas por hora sigue siendo un supuesto.

## Por qué no todo es normal

Casi todos los tiempos de servicio son **positivos y con cola a la derecha**: la mayoría tarda poco y unos pocos tardan mucho (no encuentran su nombre, dudan en la mampara). Una normal daría tiempos negativos y subestimaría la cola. Por eso:

- **Lognormal** cuando el tiempo resulta de muchos factores que se multiplican (identificarse, atender un incidente, llenar el acta). Se parametriza por la media y la desviación de la variable, no del logaritmo (`distribuciones.lognormal`).
- **Gamma** cuando el tiempo es una suma de tareas parecidas (marcar la boleta, cancelar o contar *n* boletas). La media escala con el número de boletas y el coeficiente de variación se mantiene.
- **Weibull** con forma > 1 para la paciencia: el riesgo de abandonar **crece** con la espera, algo que la exponencial (riesgo constante) no captura.
- **Poisson no homogéneo** para las llegadas: personas independientes cuya tasa cambia con la hora.
- **Bernoulli** para eventos sí/no, **categórica** para elecciones discretas y **uniforme** para la hora de eventos externos sin preferencia horaria.

## Tabla de procesos aleatorios

| # | Proceso | Distribución | Justificación | Parámetros (YAML) | Fuente |
| --- | --- | --- | --- | --- | --- |
| 1 | Llegadas | Poisson no homogéneo por hora | llegadas independientes, tasa cambia en el día | λ(h) = 686 × 0.567 × factor_llegadas × perfil(h) | lista nominal y participación: cómputos 2024; perfil: supuesto |
| 2 | Sexo y edad del elector | Bernoulli / categórica | proporciones de la lista nominal | 49.6 % mujeres; 18–29: 29 %, 30–44: 33 %, 45–64: 29 %, 65+: 9 % | lista nominal de la sección 3021 (DERFE, 6 jun 2024) |
| 3 | Prioritario por discapacidad | Bernoulli | sí/no | `p_discapacidad` = 0.03 | supuesto (ENADID) |
| 4 | Identificación en la mesa | Lognormal | positiva, cola derecha | media 60 s, desv 25 s | cronometrar en clase / supuesto |
| 5 | Mampara | Gamma (×1.4 si 65+) | suma de pasos (leer, marcar, doblar) | media 90 s, cv 0.40 | supuesto |
| 6 | Depositar y entintar | Lognormal | corta y positiva | media 20 s, desv 8 s | supuesto |
| 7 | Opción de voto | Categórica según sexo y edad del elector | cada persona elige al azar, pero su perfil cambia las probabilidades; el total se calibra al de la casilla | casilla: Gálvez 43.3 %, Sheinbaum 37.1 %, Máynez 19.3 %, no registrados 0.3 %; afinidad por sexo y edad | cómputos 2024 de la casilla; perfil: FES / Ultra-Lab 2024 (Tabla 2) |
| 8 | Voto nulo | Bernoulli | sí/no | p = 0.0154 | cómputos 2024 de la casilla |
| 9 | Paciencia en la fila | Weibull | riesgo de abandono creciente (forma > 1) | forma 2, escala 35 min | supuesto |
| 10 | No está en la lista | Bernoulli | sí/no | p = 0.02 | supuesto |
| 11 | Desmayo y su atención | Bernoulli + lognormal | evento raro; duración positiva | p = 0.002; 10 ± 4 min | supuesto |
| 12 | Funcionario ausente y retraso | Bernoulli + lognormal | cada funcionario falta o no; el suplente tarda | p = 0.10; 10 ± 5 min | supuesto (INE reporta suplencias frecuentes) |
| 13 | Representantes que asisten | Bernoulli | cada uno asiste o no | `p_asiste` = 0.7 | supuesto |
| 14 | Protestas del representante | Poisson (tasa × 2 si la fila es larga) | eventos raros e independientes | 0.05 por hora; 4 ± 2 min | supuesto |
| 15 | Llegar a una casilla suspendida | Bernoulli | espera o se va | `p_esperar` = 0.6 | supuesto |
| 16 | Regresar tras una suspensión | Bernoulli con p decreciente | `p = 0.85·exp(−espera/60 min)` | `sismo.p_regresar_base`, `escala_desanimo_min` | supuesto |
| 17 | Sismo: hora / intensidad / suspensión | Uniforme / categórica / lognormal | hora sin preferencia; suspensión positiva y sesgada | ventana 09–17 h; 50/35/15 %; 15, 35, 75 min | supuesto (Atlas de riesgos, SSN) |
| 18 | Sismo fuerte: daño y reubicación | Bernoulli + lognormal | consecuencias raras de un sismo fuerte | 0.30 y 0.25; 20 ± 8 y 40 ± 15 min | supuesto |
| 19 | Robo de urnas: ocurre / momento / hora / boletas | Bernoulli / Bernoulli / uniforme / Bernoulli | evento raro | p = 0.05; 70 % en votación; ventana 10–17 h; 30 % se llevan boletas | supuesto (notas de incidentes INE 2018–2024) |
| 20 | Presidente reanuda tras el robo | Bernoulli | decisión sí/no | 0.5 | supuesto |
| 21 | Escrutinio por etapas | Gamma por boleta + lognormal | suma de tareas por boleta; abrir la urna es corto | 1.5 s/sobrante, 3 s/boleta clasificar, 1.5 s/boleta por conteo, cv 0.2; abrir 3 ± 1 min | supuesto / simulacro |
| 22 | Discrepancia entre conteos | Bernoulli | sí/no | 0.15 | supuesto |
| 23 | Acta, captura PREP, falla de señal, traslado | Lognormal / Bernoulli | positivas; falla más probable tras un sismo | 25, 10, 30 min; 0.10 / 0.40 | supuesto |

Hay más de 20 procesos aleatorios. El enunciado pide al menos 4 eventos aleatorios con distribución justificada: los principales son el 1, 4, 5, 9, 11, 12, 14 y 17–19.

## Voto según el perfil del elector

Nadie tiene el voto decidido de antemano: cada elector sortea su voto al salir de la mampara. Para que sea realista, la probabilidad depende de su sexo y edad (`brain/casilla/voto.py`):

`P(c | sexo, edad) ∝ base_c · afinidad_c(sexo) · afinidad_c(edad)`, con `afinidad_c(g) = P(g | simpatizante de c) / P(g)`.

- **Afinidades:** salen de la Tabla 2 de Espinoza, Meléndez y Zanotti (2024), *Perfil votante en las elecciones presidenciales en México 2024* (Fundación Friedrich Ebert; encuesta preelectoral Ultra-Lab, 22–28 de mayo de 2024, n = 1400). Esa tabla da cómo se reparten por sexo y edad los simpatizantes de cada candidatura; por Bayes, la afinidad es proporcional a P(c | grupo). La encuesta de salida de Enkoll no publica desglose por edad ni sexo.
- **Calibración:** `base_c` se ajusta de forma iterativa (raking) al crear el modelo, para que el promedio sobre la población de la sección (sexo y edad de la lista nominal) sea exactamente el resultado real de la casilla.
- **Supuestos:** el perfil nacional de los simpatizantes aplica a esta casilla, y el efecto del sexo y el de la edad se multiplican (independencia).
- **Resultado:** entre 18 y 29 años, Máynez recibe ~24 % de los votos; entre los mayores de 45, ~11–17 %, y Gálvez sube a ~50 % (gráfica `11_voto_por_edad.png`). Se desactiva con `voto_por_perfil.activo: false`.

## Clima y otros eventos aleatorios (`casilla/clima.py`)

Igual que el sismo, cada fenómeno se sortea al crear el modelo (Bernoulli por jornada) y su hora de inicio es uniforme dentro de una ventana; las duraciones son lognormales (positivas, sesgadas a la derecha: casi siempre cortas, a veces largas). Valores en `parametros.yaml`; son **supuestos** razonables para el 2 de junio en Guadalajara, no datos del INE.

| Proceso | Distribución | Por qué |
| --- | --- | --- |
| ¿Llueve? / ¿fuerte? | Bernoulli 0.35 / categórica 60-40 | junio es temporada de lluvias; las tormentas son de tarde (ventana 12:00-17:30) |
| Duración de la lluvia | lognormal (45 ± 20 / 60 ± 25 min) | aguaceros cortos con colas largas |
| Llegadas con lluvia | Poisson con tasa × 0.6 (ligera) o × 0.25 (fuerte) | la gente pospone la salida; el 70 % de los que faltaron llega en la hora siguiente |
| Inundación | Bernoulli 0.25 si llueve fuerte; retraso lognormal | encharcamiento de la calle; suspende la casilla (lognormal 30 ± 10 min) |
| Apagón | Bernoulli 0.08, o 0.5 si hay tormenta | identificación × 1.3, escrutinio × 1.25, PREP falla con p = 0.6 |
| Ola de calor | Bernoulli 0.30, lognormal 150 ± 40 min | desmayos × 4; la lluvia la corta |
| Paciencia en el patio | Weibull × 0.75/0.5 (lluvia) y × 0.8 (calor) | solo a quien está fuera del salón (lugar ≥ `fila_interior`) |
| Propaganda ilegal | Bernoulli 0.30; atención lognormal 6 ± 3 min | el presidente deja la mesa para atenderla |
| Grupo en combi | Bernoulli 0.6; tamaño uniforme 4-9 | se descuentan de las llegadas siguientes: el total esperado no cambia |

## Pronósticos (`casilla/pronosticos.py`)

Los votos por intervalo de 15 min forman una serie de tiempo. El panel de Unity compara cuatro métodos (`Recursos/Series de tiempo.png`): tendencia ŷₜ₊₁ = yₜ + (yₜ − yₜ₋₁), promedio simple, promedio móvil de k periodos y suavización exponencial ŷₜ₊₁ = α yₜ + (1 − α) ŷₜ. Para cada uno se reporta el pronóstico del siguiente intervalo y su error absoluto medio (MAE); la proyección al cierre suma lo votado más el pronóstico suavizado por cada intervalo que falta. α y k se ajustan desde Unity.

## Calibración y validación

Llegan más personas de las que votan: algunas abandonan la fila, no están en la lista o se desmayan. Si las llegadas fueran exactamente `lista × participación`, la participación simulada quedaría abajo de la real. Por eso las llegadas se multiplican por `casilla.factor_llegadas`, que se calibra así:

```bash
python analysis/validacion.py --n 30 --calibrar --escribir
```

En cada iteración `f ← f · real / simulada`, hasta que la diferencia es menor a 0.5 puntos. Criterio del plan: la media de 30 réplicas del escenario base debe quedar a **±3 puntos** de la participación real.

Resultado con la casilla real (participación real 56.7 %): factor 1.023, participación simulada **56.8 %** (IC 95 % 55.6–58.0 %), dentro de la tolerancia. Con el voto por perfil, el porcentaje de cada candidatura queda a menos de 0.15 puntos del real (Gálvez 42.5 % simulado contra 42.7 % real; Sheinbaum 36.5 % contra 36.5 %; Máynez 19.0 % contra 19.0 %). Gálvez gana en 27 de 30 réplicas y Sheinbaum en 3: el resultado no está fijo, varía de una jornada a otra.

## Sensibilidad

```bash
python analysis/sensibilidad.py --n 30
```

Con la casilla real y 30 réplicas del escenario base:

| Configuración | Espera promedio | Espera p95 | Abandonos |
| --- | --- | --- | --- |
| 1 mampara | 9.5 min | 22.8 min | 54.2 |
| 2 mamparas (real) | 2.2 min | 7.9 min | 4.6 |
| 3 mamparas | 1.7 min | 6.3 min | 2.5 |
| Participación +10 pts (67 %) | 3.5 min | 10.2 min | 11.5 |
| +10 pts y 3 mamparas | 2.6 min | 8.1 min | 6.6 |

La mampara es el cuello de botella: con una sola, la espera p95 casi se triplica y los abandonos se multiplican por 12. Una tercera mampara compensa casi por completo un aumento de 10 puntos en la participación.
