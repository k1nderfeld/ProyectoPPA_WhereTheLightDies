# Where the Light Dies

Videojuego de horror psicológico en primera persona, ambientado en un sótano cuyas salas se vuelven cada vez más grotescas a medida que el jugador desciende. El jugador usa armas con munición limitada, gestiona su estamina y su inventario, sobrevive a oleadas de mutantes y ojos de carne y enfrenta a un jefe final para salir hacia la luz. No hay HUD: el estado del personaje se comunica con efectos visuales y sonoros.

Proyecto de la asignatura **Programación Avanzada**, Universidad Católica del Norte (2026).

- **Nombre del juego:** Where the Light Dies
- **Versión actual:** `v3.0.0` (versión final, entrega del 14 de diciembre de 2026)
- **Público objetivo:** 16 años o más, en PC con Windows
- **Plataforma:** Windows 10/11 de 64 bits, con teclado y mouse o mando (DualSense de PS5 u otro compatible)

## Cómo jugar (build)

1. Descarga `WhereTheLightDies_v3.0.0.zip` (163 MB) desde la [release v3.0.0](https://github.com/k1nderfeld/ProyectoPPA_WhereTheLightDies/releases/tag/v3.0.0).
2. Descomprime el archivo en cualquier carpeta.
3. Abre `WhereTheLightDies.exe`. Si Windows muestra "Windows protegió su PC", pulsa **Más información → Ejecutar de todas formas**.
4. En el menú principal elige **Jugar**. Para salir, usa **Volver al menú** en la pausa y luego **Salir**.

No requiere instalación ni conexión a internet. Ocupa unos 230 MB y se abre en pantalla completa a la resolución del monitor.

### Controles

| Acción | Teclado y mouse | Mando (PS5) |
|---|---|---|
| Moverse | W A S D | Stick izquierdo |
| Mirar | Mouse | Stick derecho |
| Correr | Shift | L3 |
| Disparar / golpear | Clic izquierdo | R2 |
| Recargar | R | Cuadrado |
| Recoger | E | Cuadrado |
| Inventario | Tab | Triángulo |
| Linterna | F | Flecha arriba |
| Cambiar arma | Rueda del mouse o 1 a 4 | R1 / L1 |
| Botar del inventario | Q | Cuadrado |
| Pausa | Escape | Options |
| Volver en los menús | Escape | Círculo |

La sensibilidad de la vista (mouse y mando), los volúmenes, la pantalla completa y la calidad gráfica se cambian en **Opciones**.

### Cómo se juega

- **Inicio:** una secuencia de viñetas presenta la historia. Se avanza con clic, Espacio o X, y se salta con Escape, Triángulo u Options.
- **Nivel 1, la primera sala:** dos oleadas de enemigos. Al superarlas se abre la puerta hacia abajo.
- **Nivel 2, las catacumbas:** tres oleadas de mutantes y ojos de carne, más rápidas y numerosas.
- **Nivel 3, el pozo:** la arena del jefe final, con munición repartida por el mapa. El jefe embiste cada cierto tiempo; si falla queda cansado y su cabeza recibe daño extra. Con la mitad de la vida ruge y entra en una segunda fase más rápida.
- **Final:** al derrotar al jefe cae un haz de luz desde arriba. Al entrar en él se ve el epílogo y los créditos.
- **Guardado:** el progreso se guarda al pasar de nivel. Si mueres, vuelves al inicio de ese nivel con tus armas y balas.
- **Recursos:** los enemigos sueltan munición y botiquines, y en el pozo aparecen suministros cada cierto tiempo. La munición es limitada.

Sin HUD: el daño se ve como sangre que escurre por la pantalla y bordes rojos que laten con poca vida, el cansancio se escucha en la respiración y el estado de las armas se revisa en el inventario.

## Equipo Goty Devs

| Integrante | Rol | GitHub |
|---|---|---|
| Baltazar Rodríguez | Líder | [@k1nderfeld](https://github.com/k1nderfeld) |
| Pablo Velásquez | Programador líder | [@pablovm01](https://github.com/pablovm01) |
| Geancarlo Bisquett | Programador asistente y control de versiones | [@Geannn27](https://github.com/Geannn27) |
| Luis Leyton | Diseñador de arte y sonido | [@Over-hub](https://github.com/Over-hub) |

## Tecnologías

- **Motor:** Unity `6000.6.0f1` (Unity 6)
- **Lenguaje:** C#
- **Render pipeline:** Universal Render Pipeline (URP) 17.6.0
- **Paquetes principales:** Input System 1.20.0, AI Navigation 2.0.14, Timeline 6.6.0, UI (uGUI) 2.6.0

## Cómo abrir el proyecto

1. Instala [Git](https://git-scm.com) y [Unity Hub](https://unity.com/download).
2. Desde Unity Hub, en **Installs → Install Editor**, instala la versión **6000.6.0f1** (si no aparece en la lista, usa la pestaña *Archive* y el enlace *Download Archive*). Es importante usar exactamente esa versión.
3. Clona el repositorio:
   ```bash
   git clone https://github.com/k1nderfeld/ProyectoPPA_WhereTheLightDies.git
   ```
   El repositorio es privado: hay que iniciar sesión con una cuenta que sea colaboradora. También se puede clonar con GitHub Desktop.
4. En Unity Hub pulsa **Add → Add project from disk** y selecciona la carpeta del repositorio.
5. Abre el proyecto con el editor `6000.6.0f1`. La primera vez Unity genera la carpeta `Library`, que está ignorada por Git y puede tardar varios minutos.
6. Abre la escena `Assets/Escenas/MenuPrincipal.unity` y pulsa **Play**. El botón *Jugar* pasa por las viñetas de introducción (`Vinetas_Intro`) y carga el sótano (`Sotano_Jugable`).

### Generar la build

En Unity: **File → Build Profiles → Windows**, con las escenas `MenuPrincipal`, `Vinetas_Intro` y `Sotano_Jugable` (en ese orden), y luego **Build**. El resultado se comprime y se sube a la release de la versión.

La versión 3.0.0 se exportó con scripting backend Mono, compresión LZ4HC, recolección de basura incremental y pantalla completa nativa. El **GPU Resident Drawer** de URP queda desactivado, porque en el juego exportado se caía al cambiar de escena.

## Estructura del repositorio

```
Assets/
├── Arte/             Concepto, interfaz, materiales, modelos, texturas y fuentes
├── Audio/            Musica y Efectos
├── Configuracion/    Ajustes de render (URP) y perfiles de efectos
├── Editor/           Comandos del menú "Goty Devs" (solo locales; no se suben)
├── Escenas/          Escenas del juego (menú, viñetas, sótano y pruebas)
├── Prefabs/          Enemigos de las oleadas y objetos reutilizables
├── Recursos/         Objetos que se cargan desde código (botiquín, sangre, munición)
├── Scripts/          Código del juego (Armas, Enemigos, Jugador, Menu, Recogibles, Sistemas, Vinetas)
└── Terceros/         Assets descargados (no se modifican)
docs/                 Documentación del equipo
Packages/             Paquetes de Unity (manifest.json)
ProjectSettings/      Configuración del proyecto Unity
README.md             Este archivo
.gitignore            Archivos ignorados (plantilla de Unity)
```

El detalle de cada carpeta, las reglas de nombres y cómo documentar el código están en [`docs/ESTRUCTURA_Y_CONVENCIONES.md`](docs/ESTRUCTURA_Y_CONVENCIONES.md).

## Flujo de trabajo

### Ramas
- `main`: versiones estables del proyecto. Solo recibe cambios desde `Develop`.
- `Develop`: integración de los avances del equipo.
- `Baltazar`, `Pablo`, `Gean` y `Luis`: ramas personales de cada integrante.

Flujo:

1. Cada integrante trabaja en su rama personal y trae los cambios de `Develop` con `git merge origin/Develop`.
2. Los avances se integran a `Develop` mediante pull request, revisado por al menos otro integrante. Al fusionar se usa **Create a merge commit** (no *Squash*), para conservar los commits de cada integrante.
3. `Develop` se integra a `main` mediante un pull request por cada versión (por ejemplo, `release: v0.2.0`), y luego se crea el tag de esa versión sobre `main`.

### Mensajes de commit
Se usa la convención de Angular: `tipo(ámbito): descripción`. La descripción va en imperativo, con la primera letra en minúscula y sin punto final. El ámbito es opcional.

| Tipo | Se usa cuando |
|---|---|
| `feat` | se añade una funcionalidad nueva |
| `fix` | se corrige un error |
| `docs` | solo cambia la documentación |
| `style` | cambia el formato del código sin afectar su funcionamiento |
| `refactor` | se mejora el código sin corregir errores ni añadir funcionalidades |
| `perf` | se mejora el rendimiento |
| `test` | se añaden o corrigen pruebas |
| `build` | cambia el compilado del proyecto |
| `ci` | cambian la configuración o los scripts de integración continua |
| `chore` | tareas rutinarias (por ejemplo, editar `.gitignore`) |
| `revert` | se revierte un commit anterior |

Ejemplos: `feat(inventario): añade inventario básico`, `docs(readme): añade pasos para abrir el proyecto`.

### Planificación
Las tareas se gestionan como **issues** de este repositorio, agrupadas en **milestones** que corresponden a las etapas del ciclo de desarrollo:

1. Requisitos
2. Análisis y diseño
3. Desarrollo
4. Validación y verificación
5. Producción
6. Mantención

El seguimiento se hace en un tablero Kanban y una Carta Gantt (vista Roadmap) de GitHub Projects (enlace por definir).

## Versionado semántico

Las versiones siguen el formato `MAJOR.MINOR.PATCH` (por ejemplo, `0.1.0`):

- **MAJOR:** cambio muy grande en el software, con funcionalidades añadidas o eliminadas en bloque; la versión anterior puede ser incompatible con la nueva.
- **MINOR:** se añade una nueva funcionalidad, manteniendo la compatibilidad con la versión anterior.
- **PATCH:** se corrigen fallas (también cambios estéticos), manteniendo la compatibilidad.

Historial de versiones:

| Versión | Contenido |
|---|---|
| `v0.1.0` | Primera iteración: proyecto Unity base |
| `v0.2.0` | Prototipo jugable (evaluación 2) |
| `v0.3.0` | Sala 2, guardado por sala y soporte de mando |
| `v3.0.0` | Versión final: tres niveles, jefe final, viñetas de introducción, final con epílogo y créditos, pantalla de carga y guardado por nivel |

## Documentación

- Estructura del proyecto y convenciones: [`docs/ESTRUCTURA_Y_CONVENCIONES.md`](docs/ESTRUCTURA_Y_CONVENCIONES.md)
- Guía de scripts: [`docs/SCRIPTS.md`](docs/SCRIPTS.md)
- Especificación de Requerimientos de Software (ERS) e informe final: entregados en la plataforma de la asignatura
- Tablero Kanban y Carta Gantt: [GitHub Projects del equipo](https://github.com/k1nderfeld/ProyectoPPA_WhereTheLightDies/projects)

## Créditos de assets

Todos los recursos de terceros (modelos, texturas, sonidos, música y fuentes) están en [`Assets/CREDITOS.md`](Assets/CREDITOS.md), con su autor, fuente y licencia. También se muestran en la pantalla de créditos del menú principal.
