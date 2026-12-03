# Simulación multiagente de una casilla electoral

Simulación de una jornada electoral en una casilla real del INE: electores, presidente, secretario y escrutadores que deciden de forma autónoma, 11 procesos aleatorios, un sismo y el robo de urnas. El cerebro corre en Python (Mesa) y la visualización en Unity con modelos de Blender.

## Empezar

1. Lee `chamba.md`: setup, reglas de Git y tus tareas.
2. Si usas Claude Code, `CLAUDE.md` le da el contexto del proyecto.
3. Contrato Python ↔ Unity: `contrato/CONTRATO.md`.

## Estructura

| Carpeta | Qué hay | Dueño |
| --- | --- | --- |
| `brain/` | Modelo multiagente, servidor HTTP, pruebas | Paul, Nestor, Victor |
| `analysis/` | Réplicas y gráficas | Victor |
| `contrato/` | Estados, lugares, eventos, formato JSON | Paul |
| `datos/` | Ficha de la casilla real con fuentes | Nestor |
| `docs/` | Justificación de distribuciones, reporte | Todos |
| `unity/` | Proyecto de Unity y scripts iniciales | Nicole (personajes, animaciones y escena del extra: Tania) |
| `blender/` | Archivos .blend y exportes FBX | Lepe (personajes: Tania) |
| `extra/` | Ciudadano en casa (EXPO INGENIERÍAS) | Victor |

## Correr rápido

```bash
cd brain
python -m venv .venv && source .venv/bin/activate
pip install -r requirements.txt
pytest
uvicorn server:app --port 8000
```
