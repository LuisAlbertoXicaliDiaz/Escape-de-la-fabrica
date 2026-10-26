# Estado de la rúbrica Beta — Escape de la Fábrica

Diagnóstico del **25/10/2026**, rama `menu-musica-ambientacion` (commit `115b184`).
Fuentes revisadas: repositorio, `XicaliDiazLuisAlberto_diseño.docx` (GDD v1.0, 19/09/2026),
`XicaliDiazLuisAlberto_producción.xlsx` (Feature Log, Sprint Plan, Backlog, gráficas y Buglist), historial de Git
y registros de las pruebas automáticas (`Logs/`, carpeta ignorada por Git).

> **Implementado ≠ probado.** "Verificado" significa que hay una prueba automática que lo comprueba en Play Mode,
> o una captura revisada. Nada de este documento ha sido probado manualmente por un jugador ni en una compilación
> independiente. No se asigna puntuación definitiva.

Leyenda de estado: **Verificado** · **Parcial** · **Pendiente** · **No comprobado**

---

## 1. Matriz de cumplimiento

| # | Criterio | Máx. | Estado | Evidencia encontrada | Problemas detectados | Acción necesaria | Prueba para confirmar |
|---|---|---|---|---|---|---|---|
| 1 | Documentación y planeación | 10 | **Parcial (débil)** | GDD v1.0 completo en estructura; hoja de producción con 20 features y 8 sprints; README actualizado; historial de Git con fechas reales. | El GDD describe otro juego (5 niveles, jefe Guardian-01, Q = pulso, E = interactuar, clic = ataque, guardado, logros). En la hoja **todas** las features siguen en "Planeado", los sprints S1–S8 (01/09–23/10/2026) ya vencieron sin seguimiento, solo hay backlog del Sprint 1 y la Buglist dice "no hay errores". No existe registro de cambios ni evidencia Beta dentro del repositorio (los logs están en `Logs/`, ignorado por Git). | Actualizar GDD a v2.0 (sección 3), actualizar estados y fechas reales del Feature Log (sección 4), llenar Buglist con los errores reales ya corregidos (sección 5), añadir registro de cambios y carpeta de evidencias versionada. | Revisión cruzada: cada feature "Terminado" tiene commit/fecha y una prueba o captura que la respalda. |
| 2 | Contenido y niveles (flujo Beta) | 10 | **Parcial (fuerte)** | Flujo menú → nivel → pausa → victoria → reinicio/menú comprobado en Play Mode (150/150 comprobaciones, `PruebaFabricaAmpliada`). 6 objetivos principales en orden + 2 opcionales; 13 zonas. | La "derrota" es desactivación + reaparición en checkpoint, sin pantalla de derrota ni consecuencia mayor; el GDD espera "Victoria o Derrota". No hay pantalla de historia/introducción (los diálogos del GDD no están). | Decidir si la derrota se queda como reaparición (documentarlo) o añadir pantalla "R-01 desactivado" con reintentar/menú. Añadir mensajes de inicio del guion del GDD. | Prueba que lleva la vida a 0 y comprueba el mensaje/pantalla y la reaparición; prueba manual completa. |
| 3 | Arte, audio y UI/UX | 10 | **Parcial** | Assets del Industrial Zone Pack; enemigos rediseñados (dron, centinela, torreta) con colores de estado; cielo de atardecer, postprocesado; HUD con vida, objetivos, pulso, indicaciones; menús; música procedural (3 pistas) y 13 efectos. Capturas revisadas en `Logs/CapturasNivel` y `Logs/CapturasAmbiente`. | Faltan sonidos de pasos/rodar, salto, victoria y daño propio diferenciado (S01, S02, S10 del GDD). Música: 3 pistas frente a 5 del GDD. Audio **no escuchado** por una persona. Superposición de mensajes del HUD no comprobada en todas las resoluciones. | Añadir S01/S02/S10; prueba manual de audio; revisar HUD a 1280×720 y 1920×1080. | Lista de verificación manual de audio y UI firmada con fecha; capturas en dos resoluciones. |
| 4 | Respuesta de eventos y mecánicas | 10 | **Verificado (en editor)** | Pruebas automáticas cubren movimiento, salto, sprint/bola, pulso, F, puertas, tarjeta, nodos, interruptor, palanca, peligros cíclicos, visión/persecución/aturdimiento/inmunidad de enemigos, torreta, daño, invulnerabilidad, checkpoints, reaparición con progreso, secuencia de escape, pausa, sin errores de consola. | Solo verificado en editor y modo batch con teclado simulado. La escena `MenuPrincipal.unity` tiene cambios manuales sin commit (rotación de R-01 y un componente nuevo) que **se pierden al regenerar** el menú. | Repetir la prueba en la compilación; trasladar al constructor los cambios manuales que se quieran conservar. | `PruebaFabricaAmpliada` 150/150 + partida manual en la build. |
| 5 | Jugabilidad | 10 | **Parcial** | Recorrido completo inicio→victoria ejecutado por la prueba automática (con teletransportes entre tramos); `Camino()` comprueba rutas sobre NavMesh; prensa no atrapa; caída devuelve al checkpoint. | **Nadie ha jugado una partida completa a mano** de principio a fin con este estado. Dificultad y duración reales desconocidas (GDD: 30–60 min). | Partida manual cronometrada, anotando atascos y errores en la Buglist. | Registro de partida (fecha, duración, errores) + captura de la victoria. |
| 6 | Niveles | 10 | **Verificado (1 nivel)** | `Nivel_FabricaAmpliada` (173×231 m, 13 zonas) completable; escenas de respaldo `Nivel_SalaMantenimiento` y `SampleScene` intactas; construcción idempotente (1779 objetos). | El GDD/Feature Log prometen 5 niveles y un Núcleo con jefe; el juego es un nivel con zonas. Zonas del GDD "Zona de Seguridad" y "Núcleo" no coinciden con nombres reales. | Actualizar el GDD: un nivel con zonas que equivalen a los 5 "niveles" planeados (tabla en sección 3). El jefe pasa a "fuera de Beta" o se implementa como última tarea. | Revisión del GDD v2.0 contra la escena. |
| 7 | Ejecución (build independiente) | 10 | **Pendiente** | Build Settings correctas (MenuPrincipal es la escena 0); soporte de Windows instalado. | **No se ha generado ninguna compilación**. `companyName = DefaultCompany`, `bundleVersion = 0.1.0`, ventana 1024 px por defecto. Botón Salir, música y fundidos no probados fuera del editor. | Ajustar Player Settings, compilar para Windows, probar la build y registrar resultados. | `.exe` arranca en el menú, se completa la partida y se sale con "Salir"; Player.log sin errores. |

**Resumen honesto:** las mecánicas y el flujo están bien respaldados por pruebas automáticas; los puntos débiles
son la **documentación desactualizada (criterio 1)**, la **compilación inexistente (criterio 7)** y la **falta de
pruebas manuales** (criterios 3 y 5).

---

## 2. Problemas que pueden impedir la entrega Beta

1. **No hay compilación ejecutable.** El criterio 7 no puede cumplirse solo con el editor.
2. **GDD y cronograma contradicen el juego.** Un evaluador verá controles, niveles, jefe, guardado y logros que no existen, y un cronograma con todo "Planeado".
3. **Sin evidencia versionada.** Las pruebas y capturas viven en `Logs/` (ignorado por Git); si se clona el repositorio no hay evidencia.
4. **Sin partida manual registrada.** Las pruebas usan teletransportes; falta demostrar que una persona termina el juego.
5. **Cambios manuales en `MenuPrincipal.unity` sin guardar en el constructor** (riesgo de perderlos al regenerar).

---

## 3. GDD: lo que dice el documento frente a lo que tiene el juego

| Tema | GDD v1.0 | Juego real (25/10/2026) | Recomendación |
|---|---|---|---|
| Estructura | 5 niveles cortos | 1 nivel grande con 13 zonas y respaldos | Documentar como "1 nivel, 5 sectores" (tabla abajo) |
| Controles | E interactuar, Q pulso, clic ataque, Esc pausa | **F** interactuar, **E** pulso, Shift rodar, Esc/P pausa, sin ataque con clic | Corregir el GDD (no cambiar teclas del juego) |
| Jefe Guardian-01 | Jefe final en el Núcleo | No existe. Hay drones, centinelas y torretas | Marcar como fuera de Beta o implementarlo después (prioridad baja) |
| Enemigos | "Robot de Seguridad" | Dron de vigilancia, Robot centinela, Torreta eléctrica | Añadir fichas de los tres enemigos reales |
| Ítems | Baterías, interruptor, generador | Tarjeta de acceso, 9 componentes secretos, nodos, generadores, interruptor, palanca | Actualizar tabla de ítems |
| Guardar/Cargar | Progreso por niveles | Solo checkpoints en partida y opciones/estilo guardados | Documentar checkpoints; guardado entre sesiones = fuera de Beta |
| Logros L01–L05 | 5 logros | No implementados | Implementar (barato, ver tareas) o marcar fuera de alcance |
| Guion | Diálogos de inicio, núcleo y final | Registros y mensajes del sistema distintos | Añadir las líneas de inicio y final del GDD como mensajes del HUD |
| Música | M01–M05 | 3 pistas (menú, exploración, alarma) | Actualizar lista; opcional: pista por zona |
| Sonidos | S01–S10 | Faltan S01 pasos, S02 salto, S09 jefe, S10 final | Añadir S01, S02, S10 |
| Menú principal | Comenzar, cargar progreso, salir | Jugar, Estilo de R-01, Opciones, Controles, Créditos, Salir | Actualizar pantalla e incluir captura |
| Estados | Menú → Juego → Pausa → Nivel completado → Siguiente nivel → Victoria/Derrota | Menú → Juego ⇄ Pausa → Victoria → Reiniciar/Menú; derrota = reaparición | Actualizar diagrama |
| Imágenes de concepto | 7 imágenes previstas (1 incluida) | Capturas reales disponibles | Sustituir por capturas del juego |
| Estudio / contacto | "Por definir" | — | Completar |

Correspondencia propuesta entre los "niveles" del GDD y las zonas reales:

| Nivel del GDD | Zonas del juego |
|---|---|
| 1. Sala de Mantenimiento | Taller de mantenimiento (inicio) |
| 2. Línea de Producción | Nave de producción, muelle de carga (prensas) |
| 3. Almacén | Almacén, almacén automatizado, sala secreta |
| 4. Zona de Seguridad | Acceso eléctrico, laboratorio, centro de seguridad, calderas |
| 5. Núcleo de la Fábrica | Planta de generadores, fundición, secuencia de evacuación y sector exterior |

---

## 4. Cronograma: plan frente a fechas reales

El Sprint Plan fija S1–S8 del 01/09/2026 al 23/10/2026. El único registro de fechas reales es Git:

| Fecha real (Git) | Trabajo registrado | Sprint planeado equivalente |
|---|---|---|
| 10/10/2026 | Repositorio, README, efecto del pulso, puerta por pulso, interruptor conectado ("Sprint 2"), assets, Robot Sphere, muros | S1–S3 |
| 24/10/2026 | Escenario de la fábrica | S4–S5 |
| 25/10/2026 | Mapa ampliado, enemigos, peligros, objetivos, checkpoints, 5 zonas nuevas, nivel completo, README | S5–S7 |
| 25/10/2026 | Menú principal, pausa, música, cielo, estilos de R-01, pruebas (150) | S8 |

**Pendiente de confirmar por el equipo:** si hubo trabajo antes del 10/10/2026 fuera de Git (prototipo, pruebas),
sus fechas reales. No se deben inventar.

Estado real propuesto para el Feature Log (para copiar a la hoja, columna Estado):

| ID | Feature | Estado real | Evidencia |
|---|---|---|---|
| F01 | Movimiento | Terminado | Prueba: apoyo, sprint 7.3 m/s |
| F02 | Cámara 3D | Terminado | Colisión con paredes; prueba de pausa |
| F03 | Salto | Terminado | Prueba: salto a bloques de 1 y 2 m |
| F04 | Interacción | Terminado (tecla F) | Pruebas de paneles, válvula, tarjeta |
| F05 | Puertas | Terminado | Compuertas, puerta de seguridad, atajos |
| F06 | Interruptores | Terminado | Interruptor dependiente de 3 nodos |
| F07 | Pulso eléctrico | Terminado | Nodos, aturdimiento, panel secreto |
| F08 | Vida | Terminado | 5 celdas, invulnerabilidad, reaparición |
| F09 | Enemigo básico | Terminado (3 tipos) | Visión, persecución, aturdimiento |
| F10 | Puzzles | Terminado | Nodos, tarjeta, generadores, válvula |
| F11–F15 | Niveles 1–5 | Terminado como 1 nivel con 5 sectores | Escena `Nivel_FabricaAmpliada` |
| F16 | Jefe final | **No iniciado** | — |
| F17 | Menú principal | Terminado | Prueba pausa→menú→Jugar |
| F18 | Guardado | **Parcial** (checkpoints y opciones) | — |
| F19 | Sonido | Parcial (faltan S01, S02, S10) | 3 pistas + 13 efectos |
| F20 | Pruebas y correcciones | En curso | 150 comprobaciones; falta build y prueba manual |

---

## 5. Errores reales para la Buglist (ya corregidos, con fecha 24–25/10/2026)

| ID | Descripción | Causa técnica | Estado |
|---|---|---|---|
| B01 | Objetos de SampleScene flotando | Desfase +15.09 en Y | Corregido |
| B02 | El modelo del robot se movía solo | Script de demo `RobotFreeAnim` activo | Corregido (`AnimacionRobot`) |
| B03 | Sprint no coincidía con la bola (1.88 s) | Transición de animación lenta | Corregido (0.82 s) |
| B04 | Muros invisibles | Colliders de caja en silos/postes | Corregido (colliders de malla) |
| B05 | El dron veía a través de estanterías | Estantería con huecos usada como cobertura | Corregido (contenedores sólidos) |
| B06 | Cara de R-01 blanca, sin ojos | Material de visor transparente con alfa 1 | Corregido (cristal propio) |
| B07 | Play empezaba en el nivel y no en el menú | Escena abierta en el editor | Corregido (`InicioDesdeMenu`) |

---

## 6. Tareas prioritarias (máximo 5)

1. **Compilación de Windows y prueba fuera de Unity** (criterio 7). Ajustar Player Settings, compilar en `Builds/`, jugar la build completa, guardar `Player.log` y capturas.
2. **Partida manual completa registrada** (criterios 2 y 5): cronometrar, anotar errores en la Buglist y corregir los bloqueantes.
3. **Actualizar GDD a v2.0 y la hoja de producción** con la sección 3, la sección 4 y la Buglist (criterio 1).
4. **Pantalla/mensaje de derrota y guion de inicio/final del GDD** (criterio 2): mensaje "R-01 desactivado" claro y las líneas "Sistema de emergencia activado…" / "Escape completado".
5. **Audio faltante S01/S02/S10 y revisión manual de audio y HUD** (criterio 3).

Fuera de Beta salvo que el profesor lo exija: jefe Guardian-01, logros, guardado entre sesiones, más niveles.

## 7. Archivos que se proponen modificar en la siguiente fase

| Archivo | Motivo |
|---|---|
| `ProjectSettings/ProjectSettings.asset` | Empresa, versión 0.9-beta, resolución (vía Player Settings) |
| `Assets/Editor/Pruebas/EjecutarPruebas.cs` | Método de compilación por línea de comandos (`ConstruirWindows`) |
| `Assets/Scripts/UI/GameplayHUD.cs` | Mensajes de inicio y de derrota del guion |
| `Assets/Scripts/Core/Sonidos.cs`, `Player/PlayerController.cs` | Sonidos de salto y pasos/rodar |
| `Assets/Scripts/UI/VictoryScreen.cs` | Sonido y texto final ("Escape completado") |
| `Assets/Editor/ConstructorFabricaAmpliada.Menu.cs` | Conservar los ajustes manuales del menú, si se quieren mantener |
| `Assets/Scripts/Pruebas/PruebaFabricaAmpliada.cs` | Pruebas de derrota y mensajes |
| `Documentacion/` (nuevo contenido) | GDD v2.0, Registro_Pruebas.md, Registro_Cambios.md, Evidencias/ |
| `.gitignore` | Nada que cambiar en `Logs/`; las evidencias se copian a `Documentacion/Evidencias/` |

Los documentos `.docx` y `.xlsx` están fuera del repositorio (carpeta Descargas); se propone copiarlos a
`Documentacion/` para que queden versionados junto al juego.
