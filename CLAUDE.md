# Contexto del proyecto para Claude

Proyecto escolar de **sistemas multiagentes**: simulación de una casilla electoral mexicana durante una jornada completa (instalación, votación, cierre, escrutinio, acta, PREP, traslado), con eventos aleatorios y dos eventos extraordinarios (sismo y robo de urnas). Equipo: Nestor, Paul, Victor, Lepe (Blender), Nicole (Unity) y Tania (personajes y animación, en Blender y Unity). El plan por persona está en `chamba.md`.

## Arquitectura

- `brain/` — cerebro en **Python 3.12+ con Mesa 3.5**. 1 paso = 1 segundo simulado. Los agentes deciden en `step()` (percibir → decidir → actuar) y se comunican por mensajes (`model.enviar`, `model.difundir`, `model.leer_buzon`); ningún agente modifica a otro directamente.
- `brain/server.py` — FastAPI en el puerto 8000. Unity hace POST `/avanzar` y recibe el estado.
- `unity/` — Unity 6 LTS. Unity **solo dibuja**: no toma decisiones de simulación.
- `blender/` — modelos; se exportan a FBX y se importan en Unity.
- `analysis/` — réplicas y gráficas a partir de los CSV de `registro.py`.
- `contrato/CONTRATO.md` — estados, lugares, eventos y formato JSON. **Es la frontera entre Python y Unity.**

## Comandos

```bash
cd brain && source .venv/bin/activate
pytest                                  # pruebas
python correr.py --semilla 7            # una jornada sin Unity
uvicorn server:app --port 8000 --reload # servidor para Unity
python reloj.py --velocidad 200        # avanza el servidor sin Unity
python ../analysis/replicas.py --n 30   # réplicas en paralelo + 10 gráficas + indicadores con IC 95 % + reporte.html
python ../analysis/graficas.py          # solo regenerar gráficas e indicadores
python ../analysis/validacion.py --calibrar --escribir  # participación simulada vs real; calibra factor_llegadas
python ../analysis/sensibilidad.py      # 1/2/3 mamparas y participación +10 pts
python ../analysis/distribuciones.py    # histograma de cada distribución
python ../extra/ciudadano/ciudadano.py --url http://localhost:8000   # extra: ciudadano en casa (computadora B)
```

## Reglas para Claude en este repo

- Responde y comenta código en **español**.
- Todo número del modelo va en `brain/config/parametros.yaml`, nunca fijo en el código.
- Toda aleatoriedad usa `model.np` (generador con semilla) y las funciones de `casilla/distribuciones.py`; nunca `random` ni `np.random` global. La misma semilla debe dar el mismo resultado.
- No cambies nombres de estados, lugares, eventos ni campos del JSON sin actualizar `contrato/CONTRATO.md`, `brain/casilla/estados.py` y `unity/.../EstadoSim.cs` juntos, y avisa al usuario que debe consultarlo con Paul, Nicole y Tania (los estados son nombres de animaciones).
- Cada regla nueva de un agente lleva su prueba en `brain/tests/`. Corre `pytest` antes de terminar.
- Respeta los dueños de cada carpeta (tabla en `chamba.md`): si la tarea pide tocar archivos de otra persona, dilo antes de hacerlo.
- No subas `resultados/`, `Library/` ni entornos virtuales.
- Robo de urnas: representarlo sin violencia gráfica.
