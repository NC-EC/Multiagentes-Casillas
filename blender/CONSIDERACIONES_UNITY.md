# Consideraciones para Unity (Lepe → Nicole y Tania)

Notas para importar los modelos de `blender/exports/` en `Main.unity`. Si algo no cuadra, avísale a Lepe.

Todas las posiciones están en **coordenadas de Unity** (X a la derecha, Y arriba, Z hacia el norte) y coinciden con la escena gris actual.

## Antes de importar

- **Escala:** 1 unidad = 1 metro. En el Import Settings deja *Scale Factor* = 1 y *Convert Units* activado. Prueba rápida: la mesa debe medir 0.75 m de alto.
- **Orientación (por confirmar):** en Blender el norte es +Y, y debería llegar como +Z en Unity. Revisa con `salon.fbx` que los huecos de las puertas queden en el **muro sur** (z = −3, hacia el patio). Si quedan al norte o girados 180°, activa *Bake Axis Conversion* en el Import Settings o gira la raíz 180° en Y, y avísale a Lepe para corregirlo desde Blender.
- **Origen:** cada modelo tiene el origen en el centro de su base, así que se para en el piso con y = 0.
- **Materiales:** traen solo color base. Cámbialos por materiales URP si quieres más detalle. Los transparentes **no se pasan bien por FBX** (ver abajo).

## Qué es cada archivo y dónde va

| Archivo | Qué trae | Posición en Unity | Notas |
| --- | --- | --- | --- |
| `salon.fbx` | Piso, 4 muros, huecos de entrada y salida con dintel a 2.1 m, 3 ventanas (muro oeste), pizarrón (muro norte), patio de 14 × 7 m, punto de reunión con letrero | (0, 0, 0) | Reemplaza `Salon` (piso, muros, patio). Los huecos están en las mismas x que tus `Muro_S_*`: entrada x −1.65 a −0.25, salida x 1.75 a 3.15. La cara superior del piso está en y = 0 y la del patio en y = −0.01, como en tu escena. El círculo del punto de reunión está en (−3.5, 0, −6.5), igual que tu lugar `punto_reunion`. |
| `mesa_casilla.fbx` | Mesa de 1.5 × 0.75 × 0.75 m | (−1, 0, 1) | Reemplaza el cubo `Mesa`. |
| `silla.fbx` | Silla escolar, asiento a 0.45 m | Ver abajo | El frente mira a −Z (sur) y el respaldo a +Z. Colócala 4 veces. |
| `mampara.fbx` | Mampara de 3 paneles, 0.5 (X) × 0.9 (Z) × 1.6 m, repisa a 0.9 m | (3.6, 0, −0.6) y (3.6, 0, −1.9) | **Abre hacia el oeste (−X)**: el elector se para en tus lugares `mampara_1` / `mampara_2` (x = 3) mirando al este. Ocupa de x 3.35 a 3.85, más fondo que tu cubo. |
| `crayon.fbx` | Crayón de 9 cm | Sobre la repisa de cada mampara, a y ≈ 0.9 | Uno por mampara. Es detalle visual; puedes hacerlo hijo de la mampara. |
| `urnas.fbx` | `base_urnas` (1.4 × 0.45 × 0.45 m) con 3 hijas: `urna_presidencia`, `urna_senado`, `urna_diputaciones` | (2.4, 0, 1) | Reemplaza el cubo `Urna`. El frente (etiqueta blanca) mira al sur, hacia tu lugar `urna` (z = 0.3). Colores de franja: café = presidencia, verde = senado, morado = diputaciones. |
| `materiales_mesa.fbx` | Raíz vacía `materiales_mesa` con hijos: `lista_nominal`, `boletas_presidencia`, `boletas_senado`, `boletas_diputaciones`, `marcadora_credencial`, `tinta_indeleble` | (−1, 0, 1), **la misma que la mesa** | Ya vienen acomodados sobre la cubierta (y = 0.75): la lista nominal frente al secretario y las boletas frente al presidente. |
| `mampara_accesible.fbx` | Mampara para silla de ruedas: repisa a 0.75 m, 0.6 (X) × 0.9 (Z) × 1.35 m, sin travesaño al frente, placa azul a los lados | Opcional, p. ej. (3.5, 0, 0.3) | Abre hacia el oeste como las otras. **Es decorativa:** el cerebro solo usa `mampara_1` y `mampara_2`, así que ningún agente va a ella. |

### Entorno (opcional)

Piezas repetibles para vestir alrededor del salón y del patio. Acomódalas como quieras; en `salon.blend` hay un ejemplo.

| Archivo | Medidas | Cómo se usa |
| --- | --- | --- |
| `arbol.fbx` | ~2.4 × 2 × 4.1 m | Cámbiale la escala (0.9–1.2) y gíralo en Y para que no se vean todos iguales. Ignóralo en el NavMesh o márcalo como obstáculo. |
| `barda_tramo.fbx` | 3 × 0.25 × 1.9 m, con castillo en el extremo +X | Repítelo cada 3 m en X. Para una esquina, gira 90° el siguiente tramo. |
| `banqueta_tramo.fbx` | 3 × 2 m, la parte de arriba en y = 0.15, guarnición del lado −Z | Repítelo cada 3 m. Puede servirle a la camioneta: ponlo al sur del patio (z ≈ −11) y la calle más allá. |

### Sillas

Posiciones sugeridas (las que se ven en `salon.blend`):

| Para | Posición | Rotación |
| --- | --- | --- |
| Secretario | (−1.4, 0, 1.75) | 0° (mira hacia la mesa, al sur) |
| Presidente | (−0.6, 0, 1.75) | 0° |
| Escrutador 1 | (2.4, 0, 2.1) | 0° |
| Escrutador 2 | (3.3, 0, 2.1) | 0° |

Tus lugares `puesto_presidente` y `puesto_secretario` están en z = 2.1, unos 35 cm detrás de las sillas. Si Tania usa una animación sentada, conviene mover esos dos lugares a z ≈ 1.75 o las sillas a z = 2.1. Decídelo con ella; a Lepe no le afecta.

## Transparencias

- **Urnas** (`mat_urna_acrilico`) y **ventanas** (`mat_vidrio`): en Unity llegan opacas. Crea un material URP Lit con *Surface Type = Transparent* y alfa ≈ 0.25 y asígnalo a esas mallas.

## NavMesh

- **Caminables:** `Piso`, `Patio` y los dos discos del punto de reunión (están a ras del patio).
- **Obstáculos:** muros, dinteles, `mesa_casilla`, sillas, `base_urnas`, mamparas, poste del letrero.
- **Ignorar al hornear:** los objetos chicos (`materiales_mesa` y sus hijos, crayones, urnas encima de la base, pizarrón, ventanas). Usa un *NavMeshModifier* con *Ignore From Build* para que no hagan agujeros raros.
- Los huecos de puerta miden 1.4 m de ancho y 2.1 m de alto, suficiente para el radio del agente.

## Eventos

- **Robo de urnas:** las 3 urnas son objetos separados, hijas de `base_urnas`. Para que un encapuchado se lleve una, sácala de la base (`SetParent`) y pégala a la mano del personaje (coordinar con Tania y su animación `CargandoUrna`).
- **Sismo y robo:** ver la tabla siguiente.

### Utilería de eventos y cierre

Ninguno de estos objetos está en la escena desde el inicio. Se activan o instancian cuando llega el evento del JSON (tabla de eventos en `contrato/CONTRATO.md`).

| Archivo | Cuándo se ve | Dónde ponerlo | Notas |
| --- | --- | --- | --- |
| `mampara_caida.fbx` | `SISMO` moderado o fuerte, `DANO_MATERIALES` | En el lugar de la mampara que cae, p. ej. (2.9, 0, −1.9) | La mampara acostada sobre su fondo, con las patas hacia el oeste. Mide 1.6 (X) × 0.9 (Z) × 0.5 m de alto. Oculta la mampara de pie mientras tanto. |
| `silla_volteada.fbx` | `SISMO` | Donde estaba una silla, p. ej. (−0.6, 0, 1.9) | Silla acostada sobre el respaldo. Oculta la silla de pie. |
| `escombro.fbx` | `SISMO` fuerte | Junto a un muro, p. ej. (−3.4, 0, 0.5) | Mancha de polvo de 1.1 × 0.7 m con trozos de aplanado. Es plano: ignóralo en el NavMesh. Puedes ponerlo en varios lugares. |
| `grieta_muro.fbx` | `SISMO` fuerte | En la cara interior de un muro, **1 cm separada** de la superficie; p. ej. muro norte en (2.4, 0.9, 2.89) | Calca de malla (1.7 × 0.7 m) que mira a −Z. Para otro muro, gírala en Y. |
| `camioneta.fbx` | `ROBO_URNAS` | Afuera del patio: el patio termina en z = −10, p. ej. (3, 0, −13) | Pickup de 2.2 × 5.4 × 1.8 m. El frente mira a −Z y la caja de carga está abierta atrás (+Z) para subir las urnas. No hay calle modelada todavía (llega con la casa del extra); mientras, que entre por el sur. Sin armas ni detalle gráfico. |
| `paquete_electoral.fbx` | Fase de cierre / traslado, `PAQUETE_ENTREGADO` | Sobre la mesa, p. ej. (−1.3, 0.75, 0.95) | Caja de 0.52 × 0.37 × 0.39 m con asa. El presidente la lleva en la mano: coordinar con Tania. |
| `cartel_resultados.fbx` | Al terminar el escrutinio | Cara **exterior** del muro sur, junto a la entrada: (−2.9, 1.2, −3.1) | Hoja de 0.9 × 0.6 m; el frente mira a −Z (hacia el patio) y el origen está en el borde inferior. Los renglones de colores son decorativos; los números reales van en el HUD. |

## Escena del extra (`Escenas/Extra.unity`, de Tania)

`casa_calle.fbx` es independiente de `Main.unity`. Trae una raíz vacía `extra_escenario` con estos hijos (posiciones en Unity, con la raíz en el origen):

| Objeto | Qué es | Notas |
| --- | --- | --- |
| `calle` | Asfalto de 40 × 7 m a lo largo de X (z de −8 a −1), con línea central punteada | Por aquí pasan el camión o el auto cuando `modo` es `camion` o `auto`. |
| `banqueta_norte`, `banqueta_sur` | Banquetas de 2 m, la parte de arriba en y = 0.15 | Por la del norte camina el ciudadano (`modo: caminar`). |
| `pasto` | Terreno de 40 × 12 m detrás de la banqueta norte, arriba en y = 0.10 | |
| `casa_piso`, `casa_muros`, `casa_ventana` | Cuarto de 5 × 4 m (x −2.5 a 2.5, z 2 a 6), muros de 2.6 m, ventana en el muro este, piso interior en y = 0.15 | |
| `casa_techo` | Techo, **objeto aparte** | Ocúltalo para que la cámara vea adentro mientras el ciudadano está `EN_CASA`. |
| `casa_puerta` | Puerta de 0.9 × 2.1 m en la fachada sur | **El origen está en la bisagra** (0.56, 0.15, 2.08): para abrirla, gírala en Y (prueba ±90°). |
| `casa_escalon` | Escalón entre la puerta y la banqueta | |
| `cama` | Cama individual en la esquina noroeste (−1.8, 0.15, 4.85), colchón a 0.5 m | Para el ciudadano acostado o levantándose. |
| `parada_camion` | Parada con techo, banca (asiento a 0.47 m) y letrero, en (12, 0.15, −0.4) | Aquí espera el ciudadano cuando `modo` es `camion` (llueve o vive lejos). |

Caminables: banquetas, pasto, `casa_piso` y `casa_escalon`. Obstáculos: muros, cama y parada. La calle puede ser caminable o no, según si quieres que cruce.

## Pendientes y preguntas para Nicole

- [ ] Confirmar la orientación de `salon.fbx` (puertas al sur).
- [ ] ¿Las sillas quedan bien sueltas o prefieres la mesa con las sillas en un solo FBX?
- [ ] ¿El fondo de la mampara (0.5 m) estorba en el NavMesh junto al muro este?
- [ ] ¿Por dónde quieres que llegue la camioneta? ¿Hace falta una calle o banqueta al sur del patio antes de la semana 4?
