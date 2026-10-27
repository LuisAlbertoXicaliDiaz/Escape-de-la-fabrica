# Escape de la Fábrica 🤖

Videojuego 3D de aventura en tercera persona hecho en **Unity 6** y **C#**. Controlas a **R-01**, un pequeño robot
de mantenimiento que debe escapar de una fábrica a punto de ser demolida. Combina exploración no lineal, sigilo,
acertijos eléctricos, peligros ambientales y un combate final contra un jefe.

![Menú principal](Documentacion/Evidencias/Actualizacion_Nivel2/01_menu_16x9.png)

---

## Índice

- [Historia](#-historia)
- [Cómo jugar](#️-cómo-jugar)
- [Niveles](#️-niveles)
- [Enemigos](#-enemigos)
- [Mecánicas](#-mecánicas)
- [Menú, estilos e interfaz](#-menú-estilos-e-interfaz)
- [Cómo se construyen los niveles](#️-cómo-se-construyen-los-niveles)
- [Pruebas automáticas](#-pruebas-automáticas)
- [Estructura del proyecto](#-estructura-del-proyecto)
- [Recursos y licencias](#-recursos-y-licencias)

---

## 📖 Historia

R-01 despierta en una fábrica abandonada. La energía está cortada, los drones de vigilancia siguen activos y las
salidas están bloqueadas. En el **nivel 1** escapa de la planta de producción hasta la salida norte. En el **nivel 2**
baja al complejo central, desde donde se controla la demolición: allí tendrá que restaurar la energía, arrancar la
producción, burlar la seguridad y apagar el reactor protegido por **GUARDIAN-01**.

Los registros de mantenimiento repartidos por los niveles cuentan qué ocurrió en la fábrica.

## ▶️ Cómo jugar

1. Abre el proyecto con **Unity 6000.6.2f1** desde Unity Hub.
2. Abre `Assets/Scenes/MenuPrincipal.unity` y pulsa **Play**.
3. **JUGAR** abre el selector de niveles; elige el nivel 1 o el nivel 2.

### Controles

| Tecla | Acción |
|---|---|
| **W A S D** | Moverse (relativo a la cámara) |
| **Shift** | Rodar en forma de bola (sprint) |
| **Espacio** | Saltar |
| **E** | Pulso eléctrico |
| **F** | Interactuar (paneles, puertas, objetos) |
| **Ratón** | Girar la cámara |
| **Esc / P** | Pausa (Esc también vuelve atrás en los menús) |
| **R · M · N** | Tras la victoria: reiniciar · menú principal · siguiente nivel |

### Escenas

| Escena | Uso |
|---|---|
| `MenuPrincipal` | Menú de inicio (primera escena de la build) |
| `Nivel_FabricaAmpliada` | Nivel 1: la fábrica |
| `Nivel_Nucleo` | Nivel 2: el núcleo y GUARDIAN-01 |
| `Nivel_SalaMantenimiento` | Primera versión del nivel (respaldo) |
| `SampleScene` | Prototipo original con las mecánicas básicas |

---

## 🗺️ Niveles

### Nivel 1 · La Fábrica

Misión principal (el objetivo actual se muestra siempre en el HUD):

1. Explorar el taller de mantenimiento y entrar en la nave de producción.
2. Recuperar la **tarjeta de acceso** en el almacén, vigilado por un dron.
3. Reactivar **tres nodos eléctricos** con el pulso (sala de calderas y laboratorio de energía).
4. Abrir la **puerta de seguridad**: interruptor y pulso junto a la puerta.
5. Activar la **palanca de evacuación** en el muelle de carga.
6. **Escapar** por el sector exterior hasta el portón norte, que se abre con una secuencia de acceso.

| Zona | Qué hay |
|---|---|
| Taller de mantenimiento | Inicio y primer registro |
| Nave de producción | Barreras saltables y plataforma con escalera |
| Almacén | Tarjeta de acceso, dron y una sala secreta |
| Pasillos de mantenimiento | Conexión con las calderas y atajo al acceso eléctrico |
| Sala de calderas | Vapor con válvula de corte, plataformas y primer nodo |
| Laboratorio de energía | Dos nodos, placas electrificadas, torreta y panel secreto |
| Acceso eléctrico | Interruptor y puerta de seguridad |
| Muelle de carga | Centinela, ruta elevada, palanca de evacuación y prensas |
| Almacén automatizado *(opcional)* | Pasillos entre contenedores, dron y atajo al taller |
| Planta de generadores *(opcional)* | Objetivo secundario: restaurar 3 generadores |
| Fundición *(opcional)* | Hornos, escoria caliente y pasarela con torreta |
| Centro de seguridad *(opcional)* | Panel que desconecta la torreta del muelle |
| Sector exterior | Tramo final hasta el portón norte |

9 componentes coleccionables, 8 registros, baterías de integridad y 11 puntos de control.

### Nivel 2 · El Núcleo

Un complejo de unos **210 × 225 m** con ocho sectores conectados y **rutas alternativas**:

```
            oeste                              este
            [ H Escape ]                                  norte
            [ G Núcleo ]        [ F Ensamblaje ]
[ E Seguridad ][ B Producción ] [   (2 alturas) ]
[ C Almacén   ][ A Patio      ] [ D Eléctrica   ]         sur
```

![Plano del nivel 2](Documentacion/Evidencias/Actualizacion_Nivel2/00_plano_oblicuo.png)

| Sector | Qué hay | Objetivo |
|---|---|---|
| A · Patio (exterior) | Inicio, registro, contenedores apilados, zona de carga | — |
| C · Almacén | Estanterías, pasillos de contenedores, tarjeta en una plataforma, dron | Tarjeta |
| D · Instalación eléctrica (exterior) | 3 generadores, transformadores, placas electrificadas, centinela | Energía (3) |
| B · Nave de producción | Líneas de producción, prensas, pasarela elevada, 2 drones | Arrancar la línea |
| E · Seguridad | Armería, oficina, barreras, 2 torretas, centinela | Desbloquear el núcleo |
| F · Ensamblaje | Chasis en montaje, plataformas a 2 y 4 m, enemigo pesado y élite | Grúa *(opcional)* |
| G · Núcleo | Reactor bajo un lucernario, pilares de cobertura, **GUARDIAN-01** | Jefe y reactor |
| H · Escape | Portón final con secuencia de salida | Escapar |

**Progresión no lineal:**

- El almacén y la zona eléctrica se hacen **en cualquier orden**.
- La energía abre producción; la línea abre ensamblaje; la tarjeta abre seguridad.
- El panel de seguridad abre el núcleo y **apaga las torretas** del sector.
- **Atajos:** de seguridad a producción (solo se abre desde seguridad) y, si reactivas la grúa, una entrada lateral
  al núcleo desde ensamblaje.
- **GUARDIAN-01** persigue, anuncia su golpe con un anillo rojo y queda **expuesto** unos segundos tras golpear: solo
  entonces le daña el pulso. A media vida entra en una segunda fase con ráfagas esquivables.

| | | |
|---|---|---|
| ![Patio](Documentacion/Evidencias/Actualizacion_Nivel2/01_patio.png) | ![Eléctrica](Documentacion/Evidencias/Actualizacion_Nivel2/03_electrico.png) | ![Producción](Documentacion/Evidencias/Actualizacion_Nivel2/04_produccion.png) |
| ![Seguridad](Documentacion/Evidencias/Actualizacion_Nivel2/05_seguridad.png) | ![Ensamblaje](Documentacion/Evidencias/Actualizacion_Nivel2/06_ensamblaje.png) | ![Núcleo](Documentacion/Evidencias/Actualizacion_Nivel2/07_nucleo.png) |

Detalle completo en [`Documentacion/Nivel_2_Nucleo.md`](Documentacion/Nivel_2_Nucleo.md).

---

## 👾 Enemigos

| Enemigo | Comportamiento |
|---|---|
| **Dron de reconocimiento** | Patrulla, detecta por distancia, ángulo y línea de visión. En el nivel 2 **avisa** a los enemigos cercanos, que van a investigar. |
| **Centinela** | Persigue y embiste tras un aviso visible. |
| **Pesado** | Lento y muy resistente; su golpe hace más daño pero se anuncia durante más tiempo. |
| **Élite** | Combina ataque cuerpo a cuerpo y **disparo anunciado** a media distancia. Si R-01 rompe la línea de visión, cancela el disparo. |
| **Torreta eléctrica** | Avisa con una carga visible antes de disparar proyectiles esquivables. |
| **GUARDIAN-01** | Jefe del nivel 2 (ver arriba). |

Todos tienen estados claros (patrulla, alerta, persecución, investigación, ataque, aturdido) que se reconocen por el
color de sus luces. Solo uno ataca cuerpo a cuerpo a la vez, no se amontonan y no detectan a través de las paredes.
El pulso eléctrico los aturde un momento.

## ✨ Mecánicas

- **Movimiento y cámara:** `CharacterController` con salto, gravedad y sprint (R-01 rueda como una bola). La cámara
  orbital no atraviesa paredes.
- **Pulso eléctrico:** activa nodos e interruptores, abre paneles secretos y aturde a los enemigos.
- **Integridad y puntos de control:** 5 celdas de vida, invulnerabilidad breve tras un golpe y reaparición en el último
  punto de control conservando el progreso.
- **Peligros con aviso previo:** placas electrificadas, vapor, escoria caliente y prensas.
- **Objetivos:** principal y opcionales, con barra de progreso, registros y coleccionables.
- **Ambientación:** música generada por código (menú, exploración, alarma), cielo de atardecer, niebla, polvo en
  suspensión y postprocesado (bloom, ACES, viñeta).

## 🎨 Menú, estilos e interfaz

- **Menú principal** con un diorama animado, una paleta de colores por sección y R-01 mirando siempre a la cámara.
- **Selector de niveles** con tarjetas (imagen, título y descripción). Los nombres de escena están centralizados en
  `Assets/Scripts/Core/CatalogoNiveles.cs`.
- **9 estilos para R-01**, elegidos con muestras de color y vista previa en vivo:
  Industrial original, Cian tecnológico, Rojo de combate, Naranja de seguridad, Blanco de laboratorio, Negro táctico,
  Verde energético, Violeta futurista y Dorado especial. El estilo se guarda y se mantiene en todos los niveles.
- **HUD** legible en 16:9, 5:4 y 21:9: los paneles crecen con el texto (nada se corta) y los mensajes llevan icono y
  color según su tipo (información, logro, aviso o peligro).
- **Pantallas** de pausa (con el nombre del nivel), de derrota («R-01 DESACTIVADO») y de victoria.

| | | |
|---|---|---|
| ![Selector de niveles](Documentacion/Evidencias/Actualizacion_Nivel2/02_niveles_16x9.png) | ![Estilos](Documentacion/Evidencias/Actualizacion_Nivel2/03_estilos_violeta.png) | ![HUD](Documentacion/Evidencias/Actualizacion_Nivel2/05_hud_aviso_16x9.png) |

---

## 🏗️ Cómo se construyen los niveles

Los niveles **no están colocados a mano**: los generan scripts de editor (`Assets/Editor/ConstructorFabricaAmpliada*.cs`)
a partir de los prefabs y modelos del proyecto, midiendo el tamaño real de cada pieza. Desde el menú
**Escape de la Fabrica** de Unity:

| Opción | Qué hace |
|---|---|
| Construir Fábrica Ampliada | Regenera `Nivel_FabricaAmpliada` |
| Construir Nivel 2 (Núcleo) | Regenera `Nivel_Nucleo` (estructura, mobiliario, enemigos, NavMesh y sistemas) |
| Actualizar Menú (estilos y vistas previas) | Actualiza los estilos de R-01 y las imágenes de los niveles **sin reconstruir** el menú |
| Construir Menú Principal | Regenera `MenuPrincipal` desde cero |
| Construir Sala de Mantenimiento | Regenera la versión anterior del nivel |

> ⚠️ Reconstruir una escena borra los cambios hechos a mano en ella. Para cambios permanentes, edita los constructores.
> El menú tiene ajustes manuales: usa **Actualizar Menú** en lugar de reconstruirlo.

## 🧪 Pruebas automáticas

Las pruebas recorren los niveles en Play Mode con un teclado simulado. Ejecútalas con Unity cerrado, desde la carpeta
del proyecto:

```bash
Unity.exe -batchmode -projectPath . -executeMethod EjecutarPruebas.PruebaJugabilidad -pruebaFabrica -logFile Logs/prueba.log
```

```bash
Unity.exe -batchmode -projectPath . -executeMethod EjecutarPruebas.PruebaNucleo -pruebaNucleo -logFile Logs/pruebaNucleo.log
```

| Prueba | Último resultado | Qué cubre |
|---|---|---|
| Nivel 1 + menú | **187/187** | Movimiento, enemigos, objetivos, atajos, peligros, secretos, victoria, menú, selector de niveles y estilos |
| Nivel 2 | **66/66** | Orden libre, cada compuerta, alturas, atajos, avisos entre enemigos, disparo de la élite, ataques en toda la ruta, jefe y salida |
| Idempotencia nivel 2 | Iguales | Reconstruir no duplica objetos; 0 materiales rosas |

Otras herramientas en `Assets/Editor/Pruebas/` (`EjecutarPruebas`):

- `Capturas`, `CapturasNucleo`: vistas de cada zona.
- `CapturaInterfaz` (con `-capturaInterfaz`): menú, HUD, pausa, derrota y victoria en tres resoluciones.
- `Idempotencia`, `IdempotenciaNucleo`: reconstruir no duplica objetos.
- `DiagnosticoColisiones.Ejecutar` y `MedirNivel.Ejecutar`: muros invisibles, área caminable y materiales rotos.

Los resultados y las capturas están en [`Documentacion/Evidencias/`](Documentacion/Evidencias/).

## 📁 Estructura del proyecto

```
Assets/
├── Editor/
│   ├── ConstructorFabricaAmpliada*.cs   Constructores de niveles, menú, enemigos, estilos e interiores
│   ├── ConstructorSalaMantenimiento.cs  Primera versión del nivel
│   └── Pruebas/                         Ejecución de pruebas, capturas y diagnósticos
├── Scripts/
│   ├── Player/        Movimiento, cámara, vida, interacción, animación y estilos de R-01
│   ├── Mechanics/     Pulso, nodos, checkpoints, zonas, secuencia y portón de salida
│   ├── Interactions/  Puertas, atajos, paneles y objetos recogibles
│   ├── Enemies/       IA de enemigos, jefe, visión, torretas y animación visual
│   ├── Hazards/       Peligros cíclicos
│   ├── Core/          Objetivos, catálogo de niveles, ajustes y sonidos
│   ├── UI/            Menú principal, pausa, HUD, iconos y victoria
│   └── Pruebas/       Pruebas en Play Mode y capturas de la interfaz
├── Terceros/          Modelos CC0 (Quaternius y Kenney) con su licencia
├── Escape_Fabrica_Generado/  Materiales, texturas y vistas previas que generan los constructores
└── Scenes/            Escenas del juego
Documentacion/         Diseño de niveles, recursos, rúbrica y evidencias
```

## 🛠️ Tecnologías

Unity 6 (6000.6.2f1) · Universal Render Pipeline (Forward+) · C# · Input System · AI Navigation (NavMesh) · Git

## 📦 Recursos y licencias

| Recurso | Uso | Licencia |
|---|---|---|
| **Industrial Zone Modular Pack** (Vencious Games) | Escenario, estructuras y atrezo | Asset Store |
| **RobotSphere** | Modelo y animaciones de R-01 | Asset Store |
| **Sci-Fi Essentials Kit** (Quaternius) | Dron, centinela, élite, jefe, tarjeta, baterías, cajas, bidones, taquillas y estanterías | CC0 |
| **Space Kit** (Kenney) | Torretas, maquinaria, consolas, tuberías, hangares y estructuras | CC0 |

Los sonidos, la música, los iconos del HUD y los estilos de R-01 se generan por código. Detalle de licencias y
adaptaciones en [`Documentacion/Assets_Enemigos.md`](Documentacion/Assets_Enemigos.md).

---

Proyecto escolar de desarrollo de videojuegos · **Luis Diaz**
