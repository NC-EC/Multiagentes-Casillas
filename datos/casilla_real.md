# Ficha de la casilla real — Dueño: Nestor

Generada por `python analysis/datos_ine.py`. Estos números alimentan `brain/config/parametros.yaml`.

| Dato | Valor | Fuente |
| --- | --- | --- |
| Entidad / distrito / sección | Jalisco (14) / distrito federal 06, cabecera Nuevo México / sección 3021, municipio Zapopan | [Cómputos distritales 2024, PRES_2024.csv](https://computos2024.ine.mx/20240608_2030_COMPUTOS.zip) |
| Casilla | 143021B0100 (básica, urbana) | [Cómputos distritales 2024, PRES_2024.csv](https://computos2024.ine.mx/20240608_2030_COMPUTOS.zip) |
| Cómo se eligió | la básica urbana del distrito más parecida a la mediana en lista nominal, participación y votos (`analysis/datos_ine.py`), entre 488 casillas básicas y contiguas | — |
| Lista nominal de la casilla | 686 | [Cómputos distritales 2024, PRES_2024.csv](https://computos2024.ine.mx/20240608_2030_COMPUTOS.zip) |
| Votantes reales (elección presidencial 2024) | 389 | [Cómputos distritales 2024, PRES_2024.csv](https://computos2024.ine.mx/20240608_2030_COMPUTOS.zip) |
| Participación (%) | 56.7% (distrito: 55.6%) | [Cómputos distritales 2024, PRES_2024.csv](https://computos2024.ine.mx/20240608_2030_COMPUTOS.zip) |
| Votos por candidatura en la casilla | Sheinbaum 142, Gálvez 166, Máynez 74, No registrados 1 (distrito: Sheinbaum 38.3%, Gálvez 44.4%, Máynez 15.1%, No registrados 0.3%) | [Cómputos distritales 2024, PRES_2024.csv](https://computos2024.ine.mx/20240608_2030_COMPUTOS.zip) |
| Votos nulos | 6 (1.5%) | [Cómputos distritales 2024, PRES_2024.csv](https://computos2024.ine.mx/20240608_2030_COMPUTOS.zip) |
| Lista nominal por sexo (sección) | mujeres 1660, hombres 1685, no binario 0 | [Lista nominal por sección, sexo y edad, 6 jun 2024](https://ine.mx/wp-content/uploads/2024/07/DatosAbiertos-derfe-pdln_edms_re_20240606.xlsx) |
| Lista nominal por grupo de edad (sección) | 18-29: 29.3%, 30-44: 32.9%, 45-64: 28.7%, 65+: 9.1% | [Lista nominal por sección, sexo y edad, 6 jun 2024](https://ine.mx/wp-content/uploads/2024/07/DatosAbiertos-derfe-pdln_edms_re_20240606.xlsx) |
| Tipo de acta / cómputo | Recuento (Para recuento-SRA) | [Cómputos distritales 2024, PRES_2024.csv](https://computos2024.ine.mx/20240608_2030_COMPUTOS.zip) |
| Hora de instalación y de captura PREP | no disponible por casilla en estas bases; el perfil de llegadas sigue siendo supuesto | — |

## Notas

- Las opciones de voto son por **candidatura**: los votos de cada partido y coalición se suman a su candidatura (Sheinbaum: MORENA, PT, PVEM y sus combinaciones; Gálvez: PAN, PRI, PRD y sus combinaciones; Máynez: MC).
- El sexo y la edad son de la **sección**: las casillas de una sección se reparten por apellido, así que su composición es prácticamente la misma.
- La lista tiene 0 personas no binarias; el modelo solo distingue mujer y hombre, así que `p_mujer` se calcula sobre ambos.
- Para usar otra casilla (por ejemplo, donde votó alguien del equipo): `python analysis/datos_ine.py --casilla <CLAVE_CASILLA>`.
- Después de cambiar de casilla: `python analysis/validacion.py --calibrar --escribir`.
