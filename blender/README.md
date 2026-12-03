# Blender — Dueña: Lepe (personajes: Tania, en `src/personajes/` y `exports/personajes/`)

## Carpetas

- `blender/src/` — archivos `.blend` de trabajo (van por Git LFS).
- `blender/exports/` — `.fbx` listos para Unity (Git LFS). Nicole los copia a `Assets/Modelos/`.
- `blender/referencias/` — fotos de casillas reales, medidas, texturas.

## Convenciones (para que todo llegue bien a Unity)

- **Escala real:** 1 unidad = 1 metro. Una mesa mide ~0.75 m de alto; una puerta ~2.1 m.
- **Origen** de cada objeto en la base, centrado (así se para en el piso en Unity).
- **Aplicar transformaciones** antes de exportar (Ctrl+A → All Transforms).
- **Exportar FBX:** Forward = -Z, Up = Y, *Apply Scalings* = FBX All, *Apply Transform* activado, solo la selección.
- **Nombres** en inglés sin espacios ni acentos: `mesa_casilla.fbx`, `mampara.fbx`, `urna_presidencia.fbx`.
- **Pocos polígonos** (estilo low-poly): la escena debe correr fluida con ~40 personajes.
- Un material por objeto cuando se pueda; texturas en PNG de 1024 px como máximo.

## Lista de modelos

Ver `blender/lista_assets.md`. Marca [x] cuando el `.fbx` ya esté en `exports/`.

Cómo importar cada modelo en Unity (posición, orientación, NavMesh, transparencias): `blender/CONSIDERACIONES_UNITY.md`.

## MCP de Blender

Instrucciones en `chamba.md` → sección de Lepe. Con el MCP, el Claude de Lepe puede crear y modificar objetos en Blender directamente; aun así, revisa escala y origen antes de exportar.
