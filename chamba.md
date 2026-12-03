# chamba.md — Plan técnico por persona

**Para usarlo con tu Claude:** abre Claude Code en la raíz del repo y escríbele:

> Lee `CLAUDE.md` y `chamba.md`. Soy **<tu nombre>**. Revisa qué tareas mías siguen sin marcar y empecemos por la primera.

Cada quien marca `[x]` en sus tareas al terminarlas y hace commit de este archivo junto con su trabajo.
Plan general (visión, agentes, eventos, cronograma): ver el doc del equipo. Contrato Python ↔ Unity: `contrato/CONTRATO.md`.

---

## 0. Lo que ya está hecho (al 30 de noviembre, PRs #1–#14 fusionados)

- `brain/`: cerebro en **Python + Mesa 3.5** que corre una jornada completa (07:30 → ~20:00) con 5 tipos de agente (elector, presidente, secretario, escrutadores, representante de partido), más de 20 procesos aleatorios, sismo y robo de urnas. Reglas de decisión con mensajes (`docs/agentes.md`), escrutinio por etapas y voto según sexo y edad del elector. **36 pruebas** pasando.
- **Datos reales del INE**: casilla 143021B0100, Zapopan, distrito 06 de Jalisco (`datos/casilla_real.md`). La participación simulada queda a 0.1 puntos de la real.
- `brain/server.py`: servidor **FastAPI** que Unity consulta (`/reiniciar`, `/avanzar`, `/estado`, `/resultados`, `/extra/...`). `brain/reloj.py` lo avanza sin Unity.
- `analysis/`: `replicas.py --n 30` deja en `resultados/` las 11 gráficas, los indicadores con IC 95 % y `reporte.html`; también hay validación, sensibilidad e histogramas (comandos en `CLAUDE.md`).
- `extra/ciudadano/`: el ciudadano en casa (computadora B), sincronizado con el reloj de A.
- `unity/CasillaUnity/`: proyecto de Nicole con escena gris, HUD y cápsulas conectadas al cerebro; personajes y animaciones de Tania (`Assets/Personajes/`, `Assets/Animaciones/`).
- `contrato/CONTRATO.md`: estados, lugares (13), eventos y formato JSON.

### Pendientes inmediatos después de fusionar #3–#14

| Quién | Qué |
| --- | --- |
| Todos | `git pull` y `pip install -r requirements.txt` (se agregó `openpyxl`). |
| Paul | Revisar y **congelar** el contrato con los estados nuevos; pasar a español `long_line_factor` y `protest_rate()` (#12). |
| Nestor | Revisar sus archivos, que se fusionaron sin su revisión (#4 y #7), y confirmar las opciones de voto por candidatura. |
| Nicole | Lugar `puesto_representantes`, prefab del Representante y conectar los prefabs de Tania en `AgentRegistry`. |
| Tania | Estados nuevos en los Animator, controlador del Representante y limpiar los estados `*_Anterior`. |
| Lepe | Salón y mobiliario: Nicole y Tania ya los esperan para hornear el NavMesh real. |

## 1. Setup común (todos, día 1)

```bash
git lfs install                    # una vez por computadora (Arch: sudo pacman -S git-lfs)
git clone https://github.com/Victor-123321/casilla-multiagentes.git
cd casilla-multiagentes/brain
python -m venv .venv
source .venv/bin/activate          # Windows: .venv\Scripts\activate
pip install -r requirements.txt    # requiere Python 3.12+
pytest                             # deben pasar 36 pruebas
python correr.py --semilla 7       # imprime resultados de una jornada
uvicorn server:app --port 8000     # abre http://localhost:8000/docs
```

Si ya lo tenías clonado: `git pull` y vuelve a correr `pip install -r requirements.txt`, porque se agregan dependencias.

Instalar Claude Code: ver https://docs.claude.com (Claude Code → instalación).
Instalar `uv` (lo usan los MCP de Unity y Blender):
- Linux/macOS: `curl -LsSf https://astral.sh/uv/install.sh | sh` (Arch: `sudo pacman -S uv`)
- Windows: `winget install --id=astral-sh.uv -e`

## 2. Reglas de trabajo en Git

- Nunca trabajes directo en `main`. Rama por tarea: `nombre/tarea` (ej. `nestor/distribuciones`, `nicole/navmesh`).
- Pull request a `main`; alguien más lo revisa. Cambios a `contrato/` o `brain/casilla/estados.py` los aprueba **Paul**.
- Antes de cada PR del cerebro: `pytest` en verde.
- Archivos grandes (`.blend`, `.fbx`, `.png`, audio) van por **Git LFS** (`git lfs install` una vez; `.gitattributes` ya está).
- Cada archivo tiene un dueño (tabla abajo). Si necesitas cambiar algo de otro, avísale antes.

| Carpeta / archivo | Dueño |
| --- | --- |
| `datos/`, `docs/distribuciones.md`, `brain/config/parametros.yaml`, `brain/casilla/distribuciones.py`, `brain/casilla/eventos.py` (probabilidades) | Nestor |
| `brain/casilla/agentes.py`, `modelo.py`, `estados.py`, `contrato/` | Paul |
| `brain/server.py`, `brain/casilla/registro.py`, `analysis/`, `extra/` | Victor |
| `blender/` (salón, mobiliario, utilería) | Lepe |
| `unity/` (escena principal, HUD, efectos, cámaras) | Nicole |
| Personajes y animaciones: `blender/src/personajes/`, `blender/exports/personajes/`, `unity/CasillaUnity/Assets/Personajes/`, `Assets/Animaciones/`, `Escenas/Extra.unity` | Tania |

## 3. Puntos de control

| Fin de | Demo de 15 min entre los 5 |
| --- | --- |
| Semana 1 | Contrato congelado. Unity muestra cubos moviéndose con datos reales del servidor. |
| Semana 2 | Un elector con modelo y animación llega, vota y se va en el salón real. Parámetros con datos del INE. |
| Semana 3 | Sismo y robo se ven en Unity y cambian los indicadores. 30 réplicas corren. |
| Semana 4 | Gráficas finales, video demo, reporte y ensayo. Extra si la semana 3 cerró a tiempo. |

---

## Nestor — Datos y modelo estadístico

**Objetivo:** que cada número del modelo venga de un dato real o de un supuesto justificado.

### Semana 1
- [x] Elegir la casilla (idealmente donde votó alguien del equipo) y llenar `datos/casilla_real.md` con enlace a cada fuente del INE. (Victor: 143021B0100, Zapopan, distrito 06, con `analysis/datos_ine.py`; se cambia con `--casilla`.)
- [x] Pasar lista nominal, participación, votos por partido/coalición y estructura por sexo y edad a `brain/config/parametros.yaml` (quitar "EJEMPLO").
- [ ] Decidir con el equipo qué opciones de voto usar (partidos individuales o candidaturas/coaliciones 2024) y que las claves de `partidos` coincidan con lo que mostrará Unity. (Propuesta de Victor ya aplicada: por candidatura, SHEINBAUM / GALVEZ / MAYNEZ / NO_REGISTRADOS. Confirmar.)

### Semana 2
- [ ] Perfil de llegadas por hora: buscar horas de captura del PREP o estudios de afluencia; si no hay, justificar la forma elegida.
- [ ] Medir (cronometrar a 10–15 compañeros en un simulacro) identificación, mampara y urna; ajustar medias y desviaciones.
- [x] Llenar `docs/distribuciones.md` con justificación y una gráfica de histograma por distribución (notebook o script en `analysis/`). (Victor: `analysis/distribuciones.py`; revisar fuentes cuando haya datos reales.)
- [x] Validación: con 30 réplicas del escenario base, la participación simulada debe quedar a ±3 puntos de la real; si no, ajustar. (Con la casilla real: 56.8 % simulado contra 56.7 % real.)

### Semana 3
- [x] Afinar sismo (probabilidad de daño a materiales si es fuerte, que la casilla cambie de lugar) y robo (qué pasa con las boletas sobrantes, hoja de incidentes) en `eventos.py`, coordinado con Paul. (Victor: `DANO_MATERIALES`, `CASILLA_REUBICADA`, `p_roban_boletas`, `Registro.incidentes()`. Nestor revisa las probabilidades.)
- [x] Análisis de sensibilidad: cómo cambia la espera si hay 1, 2 o 3 mamparas y si la participación sube 10 puntos. (`analysis/sensibilidad.py`; volver a correr con datos reales.)

- [ ] Revisar lo que Victor hizo en tus archivos y se fusionó sin tu revisión (#4 y #7): `docs/distribuciones.md`, `analysis/datos_ine.py`, `analysis/validacion.py`, `analysis/sensibilidad.py`, las probabilidades nuevas de `parametros.yaml` y el voto por perfil (`voto_por_perfil`, fuente FES / Ultra-Lab 2024).

### Semana 4
- [ ] Sección de metodología del reporte: casilla real, distribuciones, supuestos, validación.

**Prompts útiles para tu Claude:** "Ajusta una lognormal a estos tiempos y dime media y desviación", "Genera histogramas de cada distribución de parametros.yaml", "Corre 30 réplicas y compara la participación con la real".

---

## Paul — Cerebro multiagente (líder técnico)

**Objetivo:** que los agentes decidan de forma autónoma y creíble, y que el contrato no cambie después de la semana 1.

### Semana 1
- [ ] Revisar `contrato/CONTRATO.md` con Nicole y Victor; cerrar la lista de estados, lugares y eventos. Congelar al final de la semana. (Con #3 y #5 entraron `CANCELANDO_BOLETAS`, `APOYANDO_MESA`, `CLASIFICANDO`, `ESPERANDO` del presidente, el Representante, el lugar `puesto_representantes` y el campo `etapa`; revisarlos con Nicole y Tania antes de congelar.)
- [ ] Leer `brain/casilla/agentes.py` y `modelo.py`; documentar en comentarios cualquier regla que cambies.
- [x] Prioridad en la fila: hoy los prioritarios pasan al frente; confirmar que así se quiere o limitar (ej. 1 de cada 3). (Victor: limitado a 1 de cada 3 con `mesa.normales_entre_prioritarios`; con 0 vuelven a pasar siempre al frente. Paul confirma.)

### Semana 2
- [x] Escrutador como agente que realmente decide: hoy solo "percibe"; que el presidente lo reasigne (ayudar en mesa cuando la fila > N) con mensajes. (Victor: `apoyar_mesa` / `regresar_puesto`, estado `APOYANDO_MESA`.)
- [x] Secretario se acelera si la fila supera N personas (regla del plan). (Victor: con histéresis, `mesa.apuro_secretario`.)
- [x] Representante de partido (opcional del plan): observa y presenta protesta con probabilidad baja. (Victor: también puede pedir reconteo.)
- [x] Pruebas nuevas en `brain/tests/` por cada regla. (`tests/test_reglas.py`, 13 pruebas.)

### Semana 3
- [x] Escrutinio y acta por etapas: cancelar boletas sobrantes, abrir urna, clasificar, contar dos veces (subestados o eventos para que Unity los muestre). (Victor: campo `etapa` en el JSON + evento `ETAPA_ESCRUTINIO`.)
- [x] Electores que llegan durante una suspensión: hoy no llegan; decidir si esperan afuera o se van. (Victor: esperan con probabilidad `llegadas_en_suspension.p_esperar`; también se forman si la instalación se retrasa.)
- [x] Revisar que todo el día sea reproducible con la misma semilla (prueba ya existe; mantenerla verde). (`tests/test_reproducibility.py`, #13.)
- [ ] Pasar a español `representantes.long_line_factor` y `Representante.protest_rate()` (de #12), como el resto del repo (p. ej. `factor_fila_larga`, `tasa_protesta()`), con su prueba y `docs/agentes.md`.

### Semana 4
- [ ] Pruebas finales con Unity conectado; corregir lo que se vea raro (agentes atorados, estados que no cambian).
- [ ] Sección del reporte: arquitectura y reglas de decisión de cada agente (diagrama de estados). (Borrador en `docs/agentes.md`.)

**Prompts útiles:** "Agrega al Escrutador la regla de ayudar en la mesa cuando la fila pase de 8, con mensajes del presidente, y su prueba", "Dibuja el diagrama de estados del Elector a partir de agentes.py".

---

## Victor — Integración, métricas y extra

**Objetivo:** que Unity, Python y las gráficas hablen sin fricción, y entregar el extra.

### Semana 1
- [x] Levantar `uvicorn server:app` y probar cada endpoint en `/docs`. Ayudar a Nicole a conectar `SimClient`. (Endpoints probados con `brain/medir_latencia.py`; Nicole ya conectó `SimClient` en #9.)
- [x] Medir latencia: Unity a velocidad x200 debe recibir estado al menos 10 veces por segundo. Si no, agregar un endpoint WebSocket. (`python medir_latencia.py`: p95 ≈ 6 ms a x200/10 Hz y ≈ 7 ms a x1000/30 Hz, ~1 KB por respuesta. HTTP alcanza, no hace falta WebSocket.)
- [x] Revisar que `registro.py` guarde todo lo que piden las gráficas del plan. (Todo sale de `electores`, `muestras`, `fases`, `eventos` y `transiciones`; la ocupación de funcionarios se calcula de `transiciones`.)

### Semana 2
- [x] Completar `analysis/graficas.py` con las 10 gráficas del plan: espera por hora (media y p95), fila en el tiempo, atendidos por hora, abandonos, duración de etapas (Gantt), ocupación de funcionarios, participación simulada vs. real, votos por partido y ganador, pirámide por sexo y edad, impacto de cada evento.
- [x] Intervalos de confianza al 95 % entre réplicas para cada indicador. (`resultados/indicadores.md` y bandas/barras de error en las gráficas.)

### Semana 3
- [x] `python analysis/replicas.py --n 30` como comando único que deja todo en `resultados/`. (En paralelo: ~2 min para 120 jornadas.)
- [x] Tablero (opcional): un HTML o Streamlit con las gráficas para la presentación. (`resultados/reporte.html`.)
- [x] Extra: empezar `extra/ciudadano/` siguiendo `extra/README.md` (decisión logística, viaje, sincronización con el reloj de A). (Funciona; probado con procesos reales en una computadora y `brain/reloj.py`.)

### Semana 4
- [ ] Prueba del extra en dos computadoras en la misma red (`--host 0.0.0.0`).
- [ ] Sección de resultados del reporte con las gráficas e interpretación (ya con los datos reales de Zapopan).

**Prompts útiles:** "Agrega a graficas.py la pirámide de votantes por sexo y grupo de edad", "Haz un endpoint WebSocket que mande el estado cada 100 ms", "Programa el agente ciudadano de extra/README.md".

---

## Lepe — Blender (modelado)

**Objetivo:** el salón, el mobiliario electoral, los personajes y la utilería de eventos, todo en FBX listo para Unity.

### Configurar Blender + MCP (día 1)

Con el MCP, tu Claude puede crear, mover y modificar objetos en Blender por ti.

1. Instalar **Blender 4.x** o más nuevo.
2. Instalar `uv` (sección 1).
3. Instalar el servidor MCP y el addon. La forma más corta:
   ```bash
   uvx mcp-for-blender setup            # detecta Claude Code/Desktop y configura
   ```
   O a mano:
   ```bash
   claude mcp add blender uvx mcp-for-blender
   uvx mcp-for-blender install-addon
   ```
   Si el addon no se instala solo: descarga `addon.py` de https://github.com/ahujasid/blender-mcp y en Blender → Edit → Preferences → Add-ons → Install from Disk.
4. En Blender: panel lateral del viewport (tecla **N**) → pestaña **BlenderMCP** → **Connect**.
5. Reinicia Claude Code y verifica con `claude mcp list` que aparezca `blender`.
6. Prueba: "Crea en Blender una mesa de 1.5 × 0.75 × 0.75 m con el origen en la base".

Precauciones: el MCP ejecuta Python dentro de Blender, así que **guarda seguido** (Ctrl+S) y usa un solo cliente MCP a la vez (no Claude Desktop y Claude Code al mismo tiempo).

### Semana 1
- [x] Leer `blender/README.md` (escala, origen, exportación) y `blender/lista_assets.md`.
- [x] Salón y patio con medidas reales (P1). Exportar una primera versión aunque sea con cajas, para que Nicole hornee el NavMesh. (`blender/exports/salon.fbx`: mismas medidas y huecos que la escena gris de `Main.unity`; Nicole confirma la orientación en Unity.)
- [x] Mesa con sillas y mampara (P1). (`mesa_casilla.fbx`, `silla.fbx` y `mampara.fbx` en `blender/exports/`, con las medidas de los cubos de Nicole; Nicole coloca 4 sillas y 2 mamparas.)

### Semana 2
- [x] Urnas, lista nominal, boletas, crayones, tinta (P1–P2). (`urnas.fbx`, `materiales_mesa.fbx`, `crayon.fbx`; notas para Unity en `blender/CONSIDERACIONES_UNITY.md`.)
- Personajes: ahora los hace **Tania**. Tú solo le pasas la escala del salón y la altura de mesa y mampara para que queden a la medida.

### Semana 3
- [x] Utilería del sismo: mampara caída, sillas volteadas, escombro, grietas (P2). (`mampara_caida.fbx`, `silla_volteada.fbx`, `escombro.fbx`, `grieta_muro.fbx`.)
- [x] Utilería del robo: camioneta, sin armas visibles ni detalle gráfico (P2). Los encapuchados los hace Tania. (`camioneta.fbx`.)
- [x] Paquete electoral y cartel de resultados (P2). (`paquete_electoral.fbx`, `cartel_resultados.fbx`.)

### Semana 4
- [ ] Casa y calle para el extra (P3). Retoques de materiales e iluminación junto con Nicole. (Casa y calle listas: `casa_calle.fbx`. Falta el retoque con Nicole.)

**Prompts útiles para tu Claude (con MCP):** "Modela un salón de escuela de 8 × 6 m con puerta y 3 ventanas, low-poly, origen en el piso", "Crea una mampara electoral plegable de 3 paneles", "Revisa que todos los objetos tengan transformaciones aplicadas y exporta la selección a blender/exports/mampara.fbx con Forward -Z, Up Y".

---

## Nicole — Unity (escena, animación e interfaz)

**Objetivo:** que todo lo que decide el cerebro se vea en la casilla, con efectos para los eventos y un HUD claro.

### Configurar Unity + MCP (día 1)

Con el MCP, tu Claude puede crear GameObjects, componentes, scripts y escenas en el Editor.

1. Instalar **Unity 6 LTS** (todo el equipo con la **misma versión**) y crear el proyecto como dice `unity/README.md`.
2. Instalar `uv` y Python 3.10+ (sección 1).
3. En Unity: Window → Package Manager → **+** → *Add package from git URL…* →
   `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main`
4. Se abre el asistente de **MCP for Unity** (o Window → MCP for Unity). Revisa que detecte Python y uv, inicia el servidor y en la sección de clientes configura **Claude Code**.
   Si la autoconfiguración falla: `claude mcp add --transport http unityMCP http://localhost:8080/mcp`
5. Reinicia Claude Code y verifica con `claude mcp list` que aparezca `unityMCP`.
6. Prueba: "En Unity crea un GameObject vacío llamado Simulacion y agrégale el componente SimClient".

Nota: el servidor MCP de Unity usa el puerto 8080 y el cerebro de Python el 8000; no los cambies.

### Semana 1
- [x] Crear el proyecto (`unity/README.md`), copiar `ScriptsIniciales/Sim/`, configurar HTTP, Force Text, push. (Unity **6000.3.10f1**, URP.)
- [x] Escena gris: piso, cubos en el lugar de mesa, mamparas y urna; 12 GameObjects de `Lugares` con los nombres del contrato (falta el 13: ver semana 2). (`Escenas/Main.unity`: salón 8 × 6 m con entrada y salida en el muro sur, patio al frente.)
- [x] Prefabs temporales (cápsulas de color por tipo) con `NavMeshAgent` + `AgentView`; NavMesh horneado. (`Assets/Prefabs/Temporales/`; caminan más rápido a mayor velocidad de simulación y salen por `salida` al dejar el JSON.)
- [x] Demo: con `uvicorn` corriendo, Play muestra electores formándose y avanzando.
- [x] Adelantado: HUD con reloj, fase, contadores, votos, lista de eventos y aviso al centro (`HudSim`).

### Semana 2
- [ ] Importar modelos de Lepe conforme lleguen; volver a hornear NavMesh.
- [ ] Recibir de Tania los prefabs de personajes (modelo + Animator) y ponerlos en `AgentRegistry` en lugar de las cápsulas. (Ya están en `Assets/Personajes/`, #14.)
- [ ] Contrato nuevo (#3): GameObject `puesto_representantes` en `Lugares` (13 en total) y prefab para `tipo: "Representante"` (0 a 2 por jornada, comparten lugar: separarlos por `id`).
- [ ] HUD: mostrar la etapa del escrutinio (campo `etapa`, ya está en tu `EstadoSim.cs`) y avisos de los eventos nuevos: `PROTESTA_REPRESENTANTE`, `RECONTEO`, `PRESIDENTE_PIDE_APOYO`, `DANO_MATERIALES`, `CASILLA_REUBICADA` (tabla en `CONTRATO.md`).
- [ ] HUD: reloj, fase, contadores, votos por partido, control de velocidad (slider a `SimClient.velocidad`) y pausa.

### Semana 3
- [ ] Sismo (`HudSim.alSismo`): vibración de cámara según intensidad, sonido, objetos que caen, evacuación corriendo.
- [ ] Robo (`alRoboUrnas`): llega la camioneta, encapuchados se llevan las urnas, electores se agachan.
- [ ] Pantalla PREP: "sin señal" / "acta transmitida". Avisos para desmayo, funcionario ausente, reanudación.
- [ ] Cámaras: vista general, vista de la fila, vista de la mesa (teclas 1–3).

### Semana 4
- [ ] Grabar el video demo (una jornada a x200 con sismo y otra con robo).
- [ ] Revisar con Tania que la escena del extra use los mismos ajustes de render que `Main.unity`.

**Prompts útiles para tu Claude (con MCP):** "Crea los 13 GameObjects de Lugares con los nombres de contrato/CONTRATO.md y asígnalos al componente Lugares", "Agrega una vibración de cámara que se dispare desde HudSim.alSismo".

---

## Tania — Personajes, animación y escena del extra

**Objetivo:** que cada agente se vea como una persona (elector, funcionario, encapuchado) y que cada estado del contrato tenga su animación; además, la escena del ciudadano en casa.

Trabajas entre Blender y Unity: Lepe hace el escenario y Nicole la escena principal; tú haces la gente que se mueve en ella.

### Configurar (día 1)
- [ ] Blender + MCP: mismos pasos que en la sección de Lepe.
- [ ] Unity + MCP: mismos pasos que en la sección de Nicole, con **la misma versión de Unity**. Trabaja en tu propia escena (`Escenas/Personajes.unity` para probar, `Escenas/Extra.unity` para el extra); `Main.unity` es de Nicole.
- [ ] Cuenta en Mixamo (gratis, con cuenta de Adobe).

### Semana 1
- [x] Leer `contrato/CONTRATO.md` y hacer una tabla `estado → clip de Mixamo` para cada tipo de agente (ej. `EN_FILA` → idle con peso cambiante, `VOTANDO` → escribir de pie, `EVACUANDO` → correr). Ponerla en `unity/README.md` y revisarla con Nicole y Paul. (#10.)
- [x] Prueba técnica: un personaje de Mixamo con `Idle` y `Walk`, rig Humanoid, importado en Unity con `NavMeshAgent` + `AgentView`, caminando en la escena gris de Nicole. (Jody en `Escenas/PruebaJody.unity`, #14.)

### Semana 2
- [x] Personajes: decidir con Nicole si se usan los de Mixamo tal cual o bases propias en Blender riggeadas para Mixamo. Variantes hombre, mujer, adulto mayor (bastón), joven; colores de ropa distintos (`blender/lista_assets.md`, sección Personajes). (Mixamo: Jody, hombre, joven y adulto mayor, #14.)
- [ ] Funcionarios con gafete (presidente, secretario, escrutadores) para distinguirlos de los electores.
- [x] Animator Controller con un estado por cada estado del contrato, **con el mismo nombre** (`AgentView` hace `CrossFade` por nombre), más `Idle`. (Elector, Presidente, Secretario y Escrutador, #14.)
- [ ] Estados nuevos del contrato (#3 y #5) en los Animator, **con el mismo nombre**: `CANCELANDO_BOLETAS` (Secretario), `APOYANDO_MESA` y `CLASIFICANDO` (Escrutador), `ESPERANDO` (Presidente, mesa vacía), y un `RepresentanteController` con `OBSERVANDO`, `PROTESTANDO`, `SUSPENDIDO`, `VIGILANDO_CONTEO` y `TERMINADO`. Agregarlos también a la tabla de `unity/README.md`.
- [ ] Quitar los estados `*_Anterior` del `ElectorController` (`AgentView` nunca los usa) y corregir la orientación inicial del presidente.
- [ ] Prefabs por tipo en `Assets/Personajes/` (modelo + `NavMeshAgent` + `Animator` + `AgentView`) y entregarlos a Nicole. El JSON ya trae `sexo` y `edad` de cada elector: elegir la variante según eso (coordinar con Nicole, que es dueña de `AgentView.cs` y `AgentRegistry.cs`).

### Semana 3
- [ ] Animaciones de eventos: caer o agacharse en el sismo, evacuar corriendo, desmayo (acostarse en el piso), agacharse durante el robo (`RESGUARDADO`).
- [x] Encapuchados del robo: ropa oscura y capucha, **sin armas visibles ni violencia gráfica**; animación de cargar la urna. (`Encapuchado_Prefab` con `CargandoUrna`, #14.)
- [ ] Ajustar la velocidad de los clips para que a x200 no se vean acelerados de forma rara (o bajar a `Idle` cuando el agente casi no se mueve).

### Semana 4
- [ ] Escena del extra (`Escenas/Extra.unity`): casa y calle de Lepe, el ciudadano que se levanta, decide y camina a la parada; consulta a la computadora B (protocolo en `extra/README.md`, coordinar con Victor).
- [ ] Con Nicole: grabar el video demo y retocar materiales e iluminación de los personajes.

**Prompts útiles para tu Claude (con MCP):** "Crea un Animator Controller con un estado por cada estado del Elector de contrato/CONTRATO.md y asigna estos clips", "Configura como Humanoid todos los FBX de Assets/Animaciones y quita el root motion", "En Blender, cambia el color de la ropa de este personaje a 5 variantes y exporta cada una a blender/exports/personajes/".
