# Assets y dificultad de los enemigos — Escape de la Fábrica

Registro del rediseño de enemigos del **25/10/2026**. Todos los modelos de terceros son **CC0 (dominio público)**:
pueden usarse, modificarse y distribuirse en el juego compilado sin pagar y sin atribución obligatoria.
Aun así se acredita a sus autores (README y créditos del menú).

## 1. Modelos integrados

| Enemigo | Asset | Autor | Origen | Licencia | Atribución | Formato original | Ubicación en `Assets/` |
|---|---|---|---|---|---|---|---|
| Dron de vigilancia | `Enemy_EyeDrone` del **Sci-Fi Essentials Kit (Standard)** | Quaternius | [OpenGameArt](https://opengameart.org/content/sci-fi-essentials-kit) · [quaternius.com](https://quaternius.com/packs/scifiessentialskit.html) | CC0 1.0 (`LICENCIA_CC0.txt` incluido) | No obligatoria | FBX (versión "FBX (Unity)") + PNG PBR | `Terceros/Quaternius_SciFiEssentials/Modelos/Enemy_EyeDrone.fbx` |
| Robot centinela | `Enemy_Trilobite` del mismo kit | Quaternius | ídem | CC0 1.0 | No obligatoria | FBX + PNG PBR | `Terceros/Quaternius_SciFiEssentials/Modelos/Enemy_Trilobite.fbx` |
| Torreta eléctrica | `turret_double` del **Space Kit 2.0** | Kenney | [kenney.nl/assets/space-kit](https://kenney.nl/assets/space-kit) | CC0 1.0 (`LICENCIA_CC0.txt` incluido) | No obligatoria ("support us by crediting", opcional) | FBX | `Terceros/Kenney_SpaceKit/Modelos/turret_double.fbx` |

También se importaron, sin usarse todavía: `Enemy_QuadShell` (robot cuadrúpedo, posible variante) y `turret_single`.

Texturas: `Terceros/Quaternius_SciFiEssentials/Texturas/T_Enemies_*` y `T_Enemies_Large_*` (BaseColor, Normal, ORM, Emissive).
Solo se copiaron al proyecto los archivos de enemigos; el resto del kit (armas, cajas, muebles) no se incluyó.

### Animaciones disponibles

| Modelo | Clips | Uso en el juego |
|---|---|---|
| Enemy_EyeDrone | Idle, Look, Charging, Attack, Hit, BackFlip | Idle patrulla/persigue · Look alerta/investiga · Charging aviso de ataque · Attack golpe · Hit aturdido |
| Enemy_Trilobite | Idle, Walk, Run, Look, Attack, AttackAuto, Hit, TurnOff, Hanging | Walk patrulla · Run persecución · Look alerta · Idle + visor parpadeando aviso · Attack golpe · Hit + TurnOff aturdido |
| turret_double | — (estático) | La cabeza (`turret`) se separa del pedestal y la gira `TorretaElectrica`; `VisualTorreta` anima retroceso, caída y luces |

### Adaptaciones realizadas

- **Importación** (`ConstructorFabricaAmpliada.ModelosEnemigos.cs`): animaciones *Legacy* (componente `Animation`, sin Animator ni Avatar), sin materiales importados.
- **Materiales URP** generados en `Escape_Fabrica_Generado/Enemigos/`: el mapa ORM del kit (oclusión, rugosidad, metal) se convierte a los mapas que usa URP/Lit (`MetalSuavidad`, `Oclusion`); el mapa emisivo (magenta) se pasa a gris para que el color de estado lo ponga el juego.
- **Límites de malla**: los rigs llevan los huesos a escala 100; se recalculan los límites y se activa `updateWhenOffscreen` para que el recorte por cámara sea correcto.
- **Dron**: escala 1.15 (≈1.2 m), lente emisiva añadida dentro del ojo para leer el estado desde lejos.
- **Centinela**: escala 0.8 (2.0 × 1.9 m), pies apoyados en el suelo con la primera pose de `Idle`, visor emisivo en el borde delantero del caparazón.
- **Torreta**: escala 2.6 sobre la base de hormigón del Industrial Zone Pack; materiales del proyecto (amarillo de seguridad, metal oscuro, acero); dos cañones, sensor, núcleo y LED de estado añadidos.
- **Colores de estado** (todos): cian patrulla · ámbar alerta/investigación · rojo persecución · **blanco parpadeante = va a atacar** · cian intermitente aturdido. Torreta: ámbar al cargar y apagada si se desconecta.
- Ningún modelo tiene colliders: la colisión y la visión siguen usando el collider lógico de cada enemigo.

### Limitaciones conocidas

- La torreta de Kenney es *low poly* de colores planos; se eligió porque es la única torreta CC0 encontrada en formato FBX. Hay una alternativa con texturas PBR, [Sci-fi turret de Irondust (CC0)](https://opengameart.org/content/sci-fi-turret), pero solo se distribuye como `.blend` y Unity necesita **Blender instalado** para importarla (no lo está en este equipo).
- El dron no tiene animación de desplazamiento propia; el movimiento lo da `VisualDron` (vaivén e inclinación).
- El menú principal sigue mostrando el dron antiguo hasta que se regenere (`Escape de la Fabrica > Construir Menú Principal`); no se regeneró para no perder los cambios manuales de la escena del menú.

## 2. Candidatos evaluados

| Candidato | Licencia | Formato | Resultado |
|---|---|---|---|
| Quaternius Sci-Fi Essentials Kit (Standard) | CC0 | FBX/OBJ/glTF | **Elegido** (dron y centinela): rig, animaciones y PBR |
| Kenney Space Kit 2.0 | CC0 | FBX/GLB/OBJ | **Elegido** (torreta) |
| Irondust "Sci-fi turret" (OpenGameArt) | CC0 | Solo `.blend` + texturas | Descartado por ahora: requiere Blender |
| Quaternius Animated Mech Pack | CC0 | FBX/glTF | No descargado; alternativa para el centinela (4 mechs animados) |
| Unity Asset Store "Sci-fi Drones" | EULA estándar de la Asset Store | Paquete Unity | No comprobado: la ficha no pudo leerse y requiere iniciar sesión; descarga manual |
| Sketchfab | Licencia por modelo | Varios | No usado: cada modelo exige comprobar licencia e iniciar sesión |

## 3. Dificultad: valores anteriores y nuevos

Valores del jugador sin cambios: vida 5, invulnerabilidad 1.2 s, velocidad 5 m/s (sprint 8), pulso con 1 s de espera
y radio 4 m, 11 puntos de control.

| Parámetro | Dron antes → ahora | Centinela antes → ahora | Torreta antes → ahora |
|---|---|---|---|
| Alcance de visión | 11 → **13 m** | 12 → **14 m** | 15 → **17 m** |
| Ángulo de visión | 100° → **110°** | 110° | 140° |
| Velocidad patrulla | 3 → **3.2 m/s** | 2.2 | — |
| Velocidad persecución | 4.4 → **5.2 m/s** | 4.2 → **4.6 m/s** | — |
| Tiempo de reacción | 0.6 → **0.45 s** | 0.6 | — |
| Daño | 1 | 2 | 1 |
| Alcance de ataque | 1.9 m | 2.2 → **2.6 m** | — |
| Aviso antes del golpe | 0 (golpe instantáneo) → **0.45 s** | 0 → **0.8 s** | carga 1.1 → **0.95 s** |
| Embestida | — → **1.6 m** | — → **2.2 m** | — |
| Pausa tras atacar | 1.5 → **1.3 s** | 1.5 → **2 s** | recarga 1.6 → **1.3 s** |
| Velocidad proyectil | — | — | 10 → **13 m/s** |
| Aturdimiento por pulso | 4 → **3.5 s** | 2.5 s | 4 → **3.5 s** |
| Inmunidad tras aturdir | 3 → **4 s** | 6 s | — |
| Radio de persecución (de R-01 a la zona de patrulla) | sin límite → **16 m** | sin límite → **12 m** | — |

**Por qué:**

- **Dron, rápido y frágil.** Persigue más rápido que el paso normal de R-01 (5.2 frente a 5 m/s), así que quedarse quieto o andar se castiga. Rodando (8 m/s) se escapa. El pulso lo neutraliza casi 4 s.
- **Centinela, resistente y contundente.** Golpea fuerte (2) y con más alcance, pero anuncia el golpe 0.8 s. Es más lento que R-01 andando, aguanta poco el aturdimiento (2.5 s) y queda inmune 6 s: hay que esquivarlo o usar cobertura, no solo el pulso.
- **Torreta, control de zona.** Dispara antes y más rápido, pero el proyectil sigue siendo esquivable: a 13 m/s, a 12 m tarda casi 1 s. Si R-01 se pone a cubierto durante la carga, la torreta cancela el disparo.
- **Justicia.**
  - Todos los golpes cuerpo a cuerpo se anuncian y fallan si R-01 se aparta, salta o aturde al enemigo durante el aviso.
  - **Solo un enemigo puede preparar un golpe a la vez**, así que no hay ataques encadenados inevitables; la invulnerabilidad de 1.2 s se mantiene.
  - Los enemigos no persiguen indefinidamente: si R-01 se aleja más de 16 m (dron) o 12 m (centinela) de todos los puntos de su zona de patrulla, vuelven a patrullar y no se fijan en él durante 2.5 s. Dentro de su zona persiguen y atacan en cualquier punto de la ruta.

> **Corrección del 25/10/2026 (noche).** La primera versión medía el límite desde la posición inicial del enemigo
> (28 m y 22 m). Varias rutas son más largas (hasta 46 m), así que en la parte lejana de su propia ruta el enemigo
> veía a R-01, pasaba a persecución y la abandonaba al instante: "me ve y no me hace nada". Ahora el límite se mide
> desde R-01 hasta la zona, y una prueba comprueba que cada dron y centinela ataca en el punto más lejano de su ruta.
- **Sin cambios:** el número y la posición de los enemigos (6 + 4 torretas), los puntos de control y las baterías. La curva sigue siendo progresiva: el dron del almacén va primero, luego la torreta del laboratorio, el centinela del muelle y, al final, las zonas opcionales y el sector exterior.

## 4. Archivos modificados

- **Scripts:**
  - `Enemies/EnemigoPatrulla.cs`: nuevo estado `Ataque`, aviso y embestida, turno único de ataque, radio de persecución, contadores `AtaquesLanzados` y `AtaquesFallados`.
  - `Enemies/TorretaElectrica.cs`: cancela la carga si pierde de vista a R-01.
  - `Enemies/Visual/PintorEmisivo.cs`: `AplicarEmision`.
  - Nuevo `Enemies/Visual/ModeloEnemigoAnimado.cs`.
- **Constructores:**
  - `ConstructorFabricaAmpliada.Enemigos.cs`: dron, centinela y torreta con los modelos nuevos y los valores de dificultad.
  - Nuevo `ConstructorFabricaAmpliada.ModelosEnemigos.cs`.
  - `ConstructorFabricaAmpliada.cs` y `.Menu.cs`: llamada a la preparación de modelos y compatibilidad del dron del menú.
- **Pruebas:**
  - `Pruebas/PruebaFabricaAmpliada.cs`: modelos, aviso del golpe y esquiva.
  - Nuevo `Editor/Pruebas/InspeccionarModelos.cs`: inventario y vistas previas de modelos de terceros.
- **Assets:** `Assets/Terceros/` (16 MB) y `Assets/Escape_Fabrica_Generado/Enemigos/` (materiales y mapas convertidos).
- **Escena:** `Nivel_FabricaAmpliada` regenerada por el constructor. `SampleScene`, `Nivel_SalaMantenimiento` y `MenuPrincipal` no se tocaron.

## 5. Pruebas ejecutadas (25/10/2026, modo batch, Unity 6000.6.2f1)

| Prueba | Resultado |
|---|---|
| `PruebaFabricaAmpliada` (Play Mode, teclado simulado, partida de inicio a victoria con teletransportes entre tramos) | **168/168**, sin errores en consola ([resultado](Evidencias/Enemigos/prueba_fabrica_resultado.txt)) |
| Ataque en toda la ruta | Los 6 drones y centinelas atacan a R-01 en el punto de su ruta más alejado de su inicio (22–46 m) y su ruta llega a ese punto |
| Nuevas comprobaciones | Modelos animados en drones y centinelas (6/6), torretas con modelo nuevo (4/4), centinela de 2.03 m apoyado en el suelo, golpe del dron anunciado (0.45 s), apartarse durante el aviso esquiva el golpe |
| Comprobaciones previas que siguen pasando | Visión bloqueada por contenedores, persecución, daño, invulnerabilidad, aturdimiento e inmunidad del pulso, investigación y vuelta a patrulla, torreta que carga y dispara, panel que la desconecta, enemigos sobre el NavMesh, nivel completable hasta la victoria |
| Idempotencia del constructor | Dos construcciones seguidas: 1647 objetos, 6 enemigos, 4 torretas (iguales) |
| Materiales rosas o vacíos (`MedirNivel`) | 0 |
| Capturas | [dron](Evidencias/Enemigos/dron.png), [centinela](Evidencias/Enemigos/centinela.png), [torreta](Evidencias/Enemigos/torreta.png) |

**No comprobado todavía:**

- Partida manual (sensación de dificultad, legibilidad de los avisos a velocidad real).
- FPS en una compilación.
- Aspecto de las animaciones en movimiento: las capturas son estáticas.

---

# Escenario, objetos de misión y salida final (26/10/2026)

## Modelos de terceros añadidos (todos CC0, sin atribución obligatoria)

| Uso | Modelo | Autor / origen | Ubicación en `Assets/` |
|---|---|---|---|
| Tarjeta de acceso | `Prop_KeyCard` (texturas `T_Props_Batch1`) | Quaternius, Sci-Fi Essentials Kit (OpenGameArt) | `Terceros/Quaternius_SciFiEssentials/` |
| Baterías | `Prop_HealthPack_Tube` (texturas `T_Props_Batch2`) | Quaternius, ídem | ídem |
| Módulo de energía del interruptor | `machine_generator` | Kenney, Space Kit | `Terceros/Kenney_SpaceKit/Modelos/` |
| Etapa final y complejo exterior | `machine_generatorLarge`, `structure_detailed`, `satelliteDish_large`, `hangar_largeA/B`, `hangar_roundA`, `chimney_detailed`, `pipe_straight`, `pipe_supportHigh`, `monorail_trackStraight`, `monorail_trackSupport`, `monorail_trainCargo` | Kenney, Space Kit | ídem |

Del **Industrial Zone Modular Pack** (ya en el proyecto) se usan por primera vez el *Factory Set* (naves modernas de
paneles blancos con remate rojo y anexo de entrada, como en la referencia) y el *Hangar Concrete* (naves de hormigón).
Los colores planos de Kenney se sustituyen por los materiales industriales del proyecto (acero, metal oscuro, goma,
amarillo de seguridad); las texturas de Quaternius se convierten a URP igual que las de los enemigos.

## Cambios

- **Interruptor (el "cubo")**: era el `Interruptor` heredado de SampleScene (cubo con `PulseSwitch`). Se conserva el
  objeto, su `BoxCollider`, `PulseSwitch` y `ActivadorPorObjetivo`; solo se oculta la malla del cubo y se añade un
  módulo de energía con zócalo, barra y piloto de estado (`IndicadorInterruptor`: rojo sin energía, ámbar listo,
  cian activado) y un aro de suelo.
- **Tarjeta de acceso**: credencial con cordón, ligeramente inclinada, marco holográfico cian, proyector en el suelo,
  haz vertical translúcido visible a distancia y luz suave. Mismo `Recogible`, trigger y objetivo.
- **Baterías**: célula verde con aro y luz verde. Colores por tipo: cian = misión (tarjeta), verde = curación,
  ámbar = componente secreto, rojo/ámbar/cian = estado de mecanismos.
- **Etapa final** (sector exterior):
  - Preparación junto al portón del muelle: registro 07 con la explicación de la salida, batería y cobertura.
  - Enfrentamiento: torreta en la plataforma de 2 m, dron nuevo patrullando el patio este, centinela en el camino central, punto de control intermedio a cubierto y otra batería.
  - Maquinaria, andamios y antena dan alturas y cobertura; luces de guía.
- **Salida norte**: portón industrial (mismo sistema `CompuertaDeslizante` que el resto) con balizas giratorias, pantallas, franjas de peligro y cartel de neón "SALIDA". `SalidaFinal` lo mantiene cerrado hasta que R-01 llega a la zona de acceso con la evacuación activa. La secuencia es:
  1. Acceso concedido, con mensaje y sonido.
  2. Las balizas pasan a verde.
  3. Suena la sirena, sale vapor con chispas y el portón sube en 3.5 s.

  El `ExitTrigger` original se movió detrás del portón y sigue disparando la victoria una sola vez.
- **Complejo industrial**: naves de hormigón, naves modernas, anexos, hangares, chimeneas, torres de andamio, antenas, una tubería elevada y un monorraíl de carga con tren, repartidos al norte, este, oeste y sur fuera de la zona jugable. No tienen colliders ni proyectan sombras (son 248 renderers).
- **Menú principal**: solo se cambió `MenuPrincipal.cs` (la escena no se regeneró, se conservan sus ajustes manuales):
  - Panel de cristal con línea de escaneo, cabecera con icono y título en dos tonos.
  - Botones numerados con estados animados (`BotonMenuAnimado`: normal, resaltado con ratón o teclado, pulsado).
  - Ficha de R-01, versión y marcas de esquina.
  - Anillo luminoso y foco sobre el robot.

## Pared que bloquea el paso

Búsqueda automática (`PruebaPasos`, argumento `-pruebaPasos`):

- Se mueve el CharacterController real de R-01 por los 23 marcos y huecos del nivel en ambos sentidos: solo bloquean la puerta de seguridad (se abre con el interruptor y el pulso) y los tablones de la sala secreta (tiene su propio hueco), ambos por diseño.
- Se barre todo el suelo: 89 706 tramos donde el NavMesh deja ir en línea recta. Lo que bloquea son barreras bajas para saltar, depósitos demasiado bajos para pasar por debajo, enemigos y bordes de escaleras. No apareció ningún muro en un paso previsto.

**Pendiente:** el usuario debe indicar la posición exacta del muro que encontró (coordenadas de R-01 en el Inspector o captura de la vista Scene), porque la búsqueda automática no lo reproduce.

## Pruebas (26/10/2026, modo batch)

| Prueba | Resultado |
|---|---|
| `PruebaFabricaAmpliada` | **181/181**, sin errores en consola ([resultado](Evidencias/Final/prueba_fabrica_resultado.txt)) |
| Nuevas | Interruptor con collider y lógica intactos; tarjeta y baterías con su aspecto; 7 enemigos y 5 torretas; el dron exterior ataca en toda su ruta; portón cerrado que tapa el hueco con la salida detrás; acceso concedido y apertura automática; victoria al cruzar y una sola vez; botones del menú y selección por teclado |
| Recorrido de pasos | [prueba_pasos.txt](Evidencias/Final/prueba_pasos.txt) |
| Idempotencia | 2087 objetos, 7 enemigos, 5 torretas, 12 puntos de control en dos construcciones seguidas |
| Materiales rosas | 0 |
| Escena | 1516 renderers (antes 1153), 113 luces (antes 94), 1 con sombras |
| Capturas | `Evidencias/Final/` |

**No comprobado:** partida manual, FPS reales en la laptop, sonido de la secuencia final y aspecto en movimiento.

## Mobiliario de interiores del nivel 2 (añadido 26/10/2026)

Mismos paquetes y licencia **CC0** (ya verificados arriba); solo se importan más modelos de los ZIP descargados:

- **Quaternius — Sci-Fi Essentials Kit:** `Prop_Crate`, `Prop_Crate_Large`, `Prop_Crate_Tarp`, `Prop_Crate_Tarp_Large`,
  `Prop_Barrel1`, `Prop_Barrel2_Closed`, `Prop_Barrel2_Open`, `Prop_Chest`, `Prop_Locker`, `Prop_Shelves_WideTall`,
  `Prop_Shelves_ThinTall`, `Prop_Shelves_WideShort` y las texturas `T_Props_Crates_*`, `T_Trim_01_*`, `T_Trim_02_*`
  (en `Assets/Terceros/Quaternius_SciFiEssentials/`).
- **Kenney — Space Kit:** `machine_barrel`, `machine_barrelLarge`, `machine_wireless`, `desk_computer`,
  `desk_computerCorner`, `desk_computerScreen`, `desk_chair`, `barrels`, `barrels_rail`, `pipe_corner`, `pipe_ring`,
  `pipe_ringSupport`, `pipe_supportLow`, `structure`, `structure_closed`, `supports_high`, `supports_low`
  (en `Assets/Terceros/Kenney_SpaceKit/Modelos/`).

Se colocan desde `ConstructorFabricaAmpliada.Interiores.cs` junto con piezas del Industrial Zone Modular Pack del proyecto.
