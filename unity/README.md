# Unity — Dueña: Nicole

## Primera vez (solo Nicole, una vez)

1. Unity Hub → New project → **Unity 6 LTS**, plantilla **Universal 3D (URP)**.
   Nombre: `CasillaUnity`. Ubicación: esta carpeta (`unity/`). Queda `unity/CasillaUnity/`.
2. Package Manager → instalar **AI Navigation** (`com.unity.ai.navigation`) para NavMesh.
3. Copiar `unity/ScriptsIniciales/Sim/` a `unity/CasillaUnity/Assets/Scripts/Sim/`.
4. Project Settings → Player → *Allow downloads over HTTP* = **Always allowed** (el servidor es http://localhost).
5. Editor → Project Settings → Editor → *Asset Serialization* = **Force Text** y *Version Control* = **Visible Meta Files**.
6. Commit y push de `unity/CasillaUnity/` (el `.gitignore` de la raíz ya excluye Library/, Temp/, Logs/, etc.).

Todos los demás solo abren `unity/CasillaUnity` desde Unity Hub → Add → Add project from disk, con **la misma versión de Unity**.

## Cómo se arma la escena

```
Simulacion            (SimClient: url, semilla, velocidad)
Lugares               (Lugares: lista nombre → Transform; ver contrato/CONTRATO.md)
  entrada, fila, mesa, mampara_1, mampara_2, urna, salida, punto_reunion,
  puesto_presidente, puesto_secretario, puesto_escrutador_1, puesto_escrutador_2, puesto_representantes
Agentes               (AgentRegistry: prefabs por tipo)
HUD (Canvas)          (HudSim: textos + UnityEvents alSismo, alRoboUrnas, alPrepTransmitido)
Salon                 (modelos de Blender, NavMeshSurface horneado)
```

- Prefab de cada tipo: modelo + `NavMeshAgent` + `Animator` + `AgentView`.
- En el Animator Controller, **cada estado se llama igual que en el contrato** (`EN_FILA`, `VOTANDO`, ...) más un `Idle`. `AgentView` hace `CrossFade` al estado con ese nombre.
- Animaciones: Mixamo (gratis) exportadas como FBX for Unity, rig Humanoid.
  
### Animaciones de personajes

Los nombres de la columna Estado deben coincidir con los del Animator Controller. La última columna contiene términos sugeridos para buscar clips en Mixamo.

| Agente | Estado | Animación sugerida en Mixamo |
|---|---|---|
| Elector | `EN_FILA` | `Idle` de pie |
| Elector | `IDENTIFICANDOSE` | `Give` para entregar la credencial |
| Elector | `VOTANDO` | `Writing` de pie para marcar la boleta |
| Elector | `DEPOSITANDO` | `Put Down` como base para depositar la boleta |
| Elector | `DESMAYADO` | `Falling Down`, manteniendo la pose final en el suelo |
| Elector | `EVACUANDO` | `Run` en el sitio |
| Elector | `RESGUARDADO` | `Crouch Idle` para permanecer agachado |
| Elector | `SALIENDO` | `Walk` en el sitio |
| Elector | `EN_CAMINO` | `Walk` en el sitio, para la escena del extra |
| Presidente, Secretario y Escrutador | `INSTALANDO` | `Picking Up` o `Put Down` para acomodar materiales |
| Presidente | `RECIBIENDO` | `Sitting Idle` como base para revisar la credencial |
| Presidente | `ATENDIENDO_INCIDENTE` | `Surprised` para una reacción breve de pie |
| Presidente, Secretario y Escrutador | `SUSPENDIDO` | `Idle` de pie mientras espera |
| Presidente | `ESCRUTANDO` | `Counting` o un gesto de manos para contar boletas |
| Presidente y Secretario | `LLENANDO_ACTA` | `Writing` sentado |
| Presidente | `TRANSMITIENDO_PREP` | `Taking Photo` con el celular |
| Presidente | `TRASLADANDO` | `Carrying` para sostener el paquete electoral |
| Presidente, Secretario y Escrutador | `TERMINADO` | `Idle` |
| Secretario y Escrutador | `ESPERANDO` | `Sitting Idle` |
| Secretario | `BUSCANDO_EN_LISTA` | `Reading` como base para revisar la lista |
| Secretario y Escrutador | `CONTANDO` | Reutilizar el clip de conteo de `ESCRUTANDO` |
| Escrutador | `ENTINTANDO` | `Give` como base para acercar la mano al pulgar del elector |

Además de los estados del contrato, cada Animator Controller incluye un estado base `Idle`.

## Escena Simulacion3D (todo por código)

`Assets/Escenas/Simulacion3D.unity` no usa prefabs ni FBX: `Assets/Scripts/Sim3D/` arma al dar Play la calle, las casas, la escuela, el estacionamiento, el salón, los personajes (figuras simples articuladas), los coches, el clima, el ciclo de día y la interfaz (indicadores, gráficas con pronósticos, bitácora y panel de parámetros). `Main.unity` sigue igual.

Controles: botón derecho gira, rueda acerca, botón central o Shift + clic desplaza, WASD mueve, clic en una persona la inspecciona, F la sigue, 1-4 vistas, T techo, Espacio pausa, P parámetros, H oculta la interfaz.

## Probar

```bash
cd brain
uvicorn server:app --port 8000
```

Luego Play en Unity. La consola muestra cada evento (`[10:06:00] DESMAYO`). Si sale "¿Está corriendo el servidor?", el servidor no está arriba.

## Reglas para no pelear en Git

- Una escena por persona si alguien más necesita tocar Unity (`Escenas/Main.unity` es de Nicole; `Escenas/Personajes.unity` y `Escenas/Extra.unity` son de Tania).
- Los modelos se importan desde `blender/exports/` copiándolos a `Assets/Modelos/` (Lepe exporta, Nicole importa).
- Personajes y animaciones viven en `Assets/Personajes/` y `Assets/Animaciones/` (Tania). Nicole solo usa los prefabs ya armados.
- Nunca subas `Library/`.
