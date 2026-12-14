# Créditos de assets

Registro de todos los recursos que no son código del juego: autor, fuente, licencia y dónde están en el proyecto. **Todo asset nuevo se anota aquí** (regla del equipo, ver `docs/ESTRUCTURA_Y_CONVENCIONES.md`).

## Assets de terceros

| Asset | Autor | Fuente | Licencia | Ubicación |
|---|---|---|---|---|
| Low Poly Shooter Pack - Free Sample (modelos de armas, brazos, barril y tanque, materiales, texturas y sonidos de armas) | Infima Games | Unity Asset Store | Unity Asset Store EULA | `Assets/Terceros/Infima Games/` |
| Creep Horror Creature (modelo y animaciones del jefe final) | Publicador del Asset Store (paquete 244853) | Unity Asset Store | Unity Asset Store EULA | `Assets/Creep Horror Creature/` |
| Monster Mutant 7 (modelo y animaciones del mutante) | Publicador del Asset Store (paquete 188552) | Unity Asset Store | Unity Asset Store EULA | `Assets/MonsterMutant 7/` y `Assets/Arte/Modelos/Mutante/` |
| Crowbar Free - Wrecking bar (modelo de la palanca) | Publicador del Asset Store (paquete 285620) | Unity Asset Store | Unity Asset Store EULA | `Assets/Crowbar/` |

Notas sobre el pack:
- Se usa la versión gratuita (*Free Sample*).
- Los materiales se convirtieron a URP con el *Render Pipeline Converter* de Unity.
- Las carpetas de animaciones (`Animations` y `Animators`) están excluidas del repositorio por su peso (más de 170 MB). Se agregarán solo si se usan.
- El repositorio es privado; el pack solo se usa dentro de este proyecto, como permite la licencia del Asset Store.

## Assets propios del equipo

| Asset | Autor | Origen | Ubicación |
|---|---|---|---|
| Arte conceptual (vista en primera persona, protagonista, enemigos y escena conceptual) | Equipo Goty Devs | Dibujos originales | `Assets/Arte/Concepto/` |
| Degradado del menú | Equipo Goty Devs | Generado con código | `Assets/Arte/Interfaz/` |
| Cuadrícula y marco de los slots del inventario (`inventario_grilla.png`, `inventario_marco_slot.png`) | Equipo Goty Devs | Generada con código. El diseño del inventario se inspira en Resident Evil 4 (Capcom); no usa imágenes de ese juego | `Assets/Arte/Interfaz/` |
| Marca de bala (`marca_bala.png`) | Equipo Goty Devs | Generada con código | `Assets/Arte/Texturas/` |
| Materiales de la escena del sótano | Equipo Goty Devs | Creados en Unity | `Assets/Arte/Materiales/` |
| Música de ambiente del menú (`ambiente_menu.wav`) | Equipo Goty Devs | Generada con código (síntesis); **provisoria** | `Assets/Audio/Musica/` |
| Sonidos de botones (`click.wav`, `hover.wav`) | Equipo Goty Devs | Generados con código (síntesis); **provisorios** | `Assets/Audio/Efectos/` |

Los sonidos del menú son originales y no tienen restricciones de uso. Están pensados para ser reemplazados por los definitivos del diseñador de sonido.

## Recursos incluidos en Unity

| Recurso | Licencia |
|---|---|
| Fuente por defecto de la interfaz (`LegacyRuntime`) | Incluida en el editor de Unity |
| Imágenes de sliders y casillas de la interfaz (`UI/Skin`) | Incluidas en el editor de Unity |

## Texturas y modelos del ambiente (CC0)

Licencia **CC0 (dominio público)**: se pueden usar libremente, sin pedir permiso ni dar crédito. Igual se dejan anotados.

| Recurso | Autor | Fuente | Ubicación |
|---|---|---|---|
| Texturas Concrete031, Concrete034, PaintedPlaster017, Bricks076C, Metal046B, Rust007, Asphalt025C (1K) | ambientCG | https://ambientcg.com | `Assets/Arte/Ambiente/Texturas/` |
| Modelos Barrel_01, barrel_03, cardboard_box_01, Shelf_01, WoodenTable_03, hanging_industrial_lamp, ammo_box, drawer_cabinet (1K) | Poly Haven | https://polyhaven.com | `Assets/Arte/Ambiente/Modelos/` |

## Fuente de los textos en las paredes

| Recurso | Autor | Licencia | Ubicación |
|---|---|---|---|
| Fuente "Special Elite" (`SpecialElite-Regular.ttf`) | Astigmatic (Brian J. Bonislawsky), vía Google Fonts | Apache 2.0 (uso libre, incluso comercial) | `Assets/Arte/Fuentes/` |

## Botiquín

| Recurso | Autor | Licencia | Ubicación |
|---|---|---|---|
| Modelo "First Aid Kit 3D" | GGBotNet, vía OpenGameArt (https://opengameart.org/content/first-aid-kit-3d) | CC0 (dominio público) | `Assets/Arte/Modelos/Botiquin/` |

## Sangre

| Recurso | Autor | Licencia | Ubicación |
|---|---|---|---|
| Textura "Blood Splatter" (recortada en 4 manchas para los charcos) | ExileGL, vía OpenGameArt (https://opengameart.org/content/blood-splatter) | CC0 (dominio público) | `Assets/Arte/Texturas/Sangre/` |

## Agregados para la entrega final

| Recurso | Autor | Licencia | Ubicación |
|---|---|---|---|
| Texturas Concrete035 y Metal046A (1K) | ambientCG (https://ambientcg.com) | CC0 | `Assets/Terceros/AmbientCG/` |
| Texturas brown_planks_09 y cracked_concrete (puerta del nivel 3) | Poly Haven (https://polyhaven.com) | CC0 | `Assets/Terceros/Poly Haven/` |
| Fuente "Help Me" (todos los textos del juego). Se le agregaron las tildes y la ñ | GGBotNet | SIL Open Font License 1.1 | `Assets/Recursos/Resources/Fuentes/` |
| Viñetas de la introducción | Luis Leyton (equipo Goty Devs) | Propias | `Assets/Arte/Vinetas/Definitivas/` |
| Efectos de sonido y música del juego (seleccionados y editados por Luis Leyton) | Pixabay (https://pixabay.com/sound-effects/) | Licencia de contenido de Pixabay (uso libre, sin atribución obligatoria) | `Assets/Audio/` |
