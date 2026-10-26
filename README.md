# Escape de la Fábrica 🤖

Videojuego 3D de aventura en tercera persona desarrollado en **Unity 6** y **C#**. Combina exploración, sigilo, acertijos eléctricos y peligros ambientales en una fábrica industrial abandonada.

## 📋 Historia

El jugador controla a **R-01**, un pequeño robot de mantenimiento que despierta en una fábrica abandonada a punto de ser destruida. La energía está cortada, los drones de vigilancia siguen activos y las salidas están bloqueadas. Para escapar, R-01 tendrá que recuperar una tarjeta de acceso, reactivar los nodos eléctricos con su **pulso eléctrico**, abrir la puerta de seguridad y activar la evacuación de emergencia antes de huir por el sector exterior.

Los registros de mantenimiento repartidos por el mapa cuentan qué ocurrió en la fábrica.

## 🎮 Controles

| Tecla | Acción |
|---|---|
| **W A S D** | Moverse (relativo a la cámara) |
| **Shift** | Rodar en forma de bola (sprint) |
| **Espacio** | Saltar |
| **E** | Pulso eléctrico |
| **F** | Interactuar (paneles, puertas, objetos) |
| **Ratón** | Girar la cámara |
| **Esc / P** | Menú de pausa (Esc también vuelve atrás en los submenús) |
| **R** | Reiniciar el nivel tras la victoria |
| **M** | Volver al menú principal tras la victoria |
| **N** | Pasar al siguiente nivel tras la victoria |

## 🗺️ Nivel 2: el Núcleo

Al escapar por la salida norte, R-01 baja al núcleo, desde donde se controla la demolición de la fábrica:

1. **Acceso de servicio**: registro con la historia.
2. **Sala de refrigeración**: reactivar 3 condensadores con el pulso, entre chorros de vapor, placas electrificadas y un dron.
3. **Pasarelas del reactor**: pasarela elevada con un salto, suelo electrificado por ciclos, dos torretas y un centinela. La llave del núcleo está al final de la pasarela.
4. **Cámara del núcleo**: combate contra **GUARDIAN-01**. Persigue, anuncia su golpe con un anillo rojo en el suelo y, tras golpear, queda expuesto unos segundos: solo entonces el pulso le hace daño. A media vida entra en una segunda fase más rápida y lanza ráfagas esquivables. Al derrotarlo se apaga el reactor desde la consola y se escapa por la compuerta norte.

## 🗺️ Recorrido del nivel

La misión principal sigue este orden; el objetivo actual se muestra siempre en el HUD:

1. **Explorar** el taller de mantenimiento y entrar en la nave de producción.
2. **Recuperar la tarjeta de acceso** en el almacén, vigilado por un dron.
3. **Reactivar tres nodos eléctricos** con el pulso: uno en la sala de calderas y dos en el laboratorio de energía.
4. **Abrir la puerta de seguridad**: activar el interruptor y después emitir otro pulso junto a la puerta.
5. **Activar la palanca de evacuación** en el muelle de carga: suena la alarma y se abre el portón.
6. **Escapar** cruzando el sector exterior hasta la salida norte.

### Zonas

| Zona | Qué hay |
|---|---|
| Taller de mantenimiento | Punto de inicio y primer registro |
| Nave de producción | Barreras saltables y plataforma con escalera |
| Almacén | Tarjeta de acceso, dron de vigilancia y una sala secreta |
| Pasillos de mantenimiento | Conexión con las calderas y atajo al acceso eléctrico |
| Sala de calderas | Vapor con válvula de corte, plataformas y saltos, primer nodo |
| Laboratorio de energía | Dos nodos, placas electrificadas, torreta y un panel secreto |
| Acceso eléctrico | Interruptor y puerta de seguridad |
| Muelle de carga | Centinela, ruta elevada, palanca de evacuación y prensas |
| Almacén automatizado *(opcional)* | Pasillos entre contenedores, dron y atajo al taller |
| Planta de generadores *(opcional)* | Objetivo secundario: restaurar 3 generadores |
| Fundición *(opcional)* | Hornos, escoria caliente y pasarela elevada con torreta |
| Centro de seguridad *(opcional)* | Sala de vigilancia y panel que desconecta la torreta del muelle |
| Sector exterior | Tramo final hasta la salida, vigilado por un centinela |

Hay **9 componentes coleccionables** escondidos, **8 registros de mantenimiento**, baterías que recuperan integridad y **11 puntos de control**.

## ✨ Mecánicas

- **Movimiento y cámara:** `CharacterController` con salto, gravedad y sprint sincronizado con la animación de bola del robot. Cámara orbital que no atraviesa paredes.
- **Pulso eléctrico:** activa interruptores y nodos, abre paneles secretos y aturde temporalmente a drones, centinelas y torretas (con inmunidad posterior).
- **Integridad y puntos de control:** 5 celdas de vida, invulnerabilidad breve tras un golpe y reaparición en el último punto de control conservando el progreso.
- **Enemigos con IA:**
  - *Dron de vigilancia:* patrulla, detecta por distancia, ángulo y línea de visión, persigue, investiga la última posición conocida y vuelve a su ruta.
  - *Robot centinela:* más lento y resistente, causa más daño.
  - *Torreta eléctrica:* avisa con una carga visible antes de disparar proyectiles esquivables.
- **Peligros ambientales con aviso previo:** placas electrificadas, vapor, escoria caliente y prensas que nunca atrapan al jugador.
- **Objetivos, interacción y HUD:** objetivo principal y opcionales, indicaciones contextuales, registros, contador de componentes y recarga del pulso.
- **Menús:** menú principal con un diorama animado (Jugar, Opciones, Controles, Créditos, Salir) y menú de pausa (Continuar, Reiniciar, Opciones, Controles, Menú principal). Las opciones de volumen de música, volumen de efectos y sensibilidad del ratón se guardan entre partidas.
- **Música y ambientación:** música generada por código con tres pistas (menú, exploración y alarma durante la evacuación) y fundidos entre escenas. Cielo de atardecer con la silueta de una ciudad industrial, sol bajo, niebla, polvo en suspensión y postprocesado (bloom, ACES, viñeta).

## 🛠️ Tecnologías

- **Motor:** Unity 6 (6000.6.2f1)
- **Render:** Universal Render Pipeline (URP, Forward+)
- **Lenguaje:** C#
- **Entrada:** Input System (con compatibilidad con el sistema clásico)
- **Navegación:** AI Navigation (NavMesh)
- **Control de versiones:** Git / GitHub

## ▶️ Cómo abrir y jugar

1. Abre el proyecto con **Unity 6000.6.2f1** desde Unity Hub.
2. Abre la escena `Assets/Scenes/MenuPrincipal.unity` (o `Nivel_FabricaAmpliada.unity` para empezar directamente en el nivel).
3. Pulsa **Play** y elige **Jugar**.

Escenas incluidas:

| Escena | Uso |
|---|---|
| `MenuPrincipal` | Menú de inicio (primera escena de la build) |
| `Nivel_FabricaAmpliada` | Nivel 1: la fábrica (escape hasta la salida norte) |
| `Nivel_Nucleo` | Nivel 2: el núcleo de la fábrica y el jefe GUARDIAN-01 |
| `Nivel_SalaMantenimiento` | Primera versión del nivel, como respaldo |
| `SampleScene` | Prototipo original con las mecánicas básicas |

## 🏗️ Cómo se construye el nivel

El nivel **no está colocado a mano**: lo generan scripts de editor a partir de los prefabs del pack industrial. Cada pieza se coloca midiendo su tamaño real.

- Menú **Escape de la Fabrica > Construir Fábrica Ampliada**: regenera `Nivel_FabricaAmpliada`.
- Menú **Escape de la Fabrica > Construir Menú Principal**: regenera `MenuPrincipal`.
- Menú **Escape de la Fabrica > Construir Nivel 2 (Núcleo)**: regenera `Nivel_Nucleo`.
- Menú **Escape de la Fabrica > Construir Sala de Mantenimiento**: regenera la versión anterior.

> ⚠️ Al reconstruir se pierden los cambios hechos a mano en la escena. Para modificar el nivel de forma permanente, edita los constructores en `Assets/Editor/`.

## 📁 Estructura del proyecto

```
Assets/
├── Editor/
│   ├── ConstructorSalaMantenimiento.cs        Zonas originales
│   ├── ConstructorFabricaAmpliada*.cs         Nivel completo, enemigos y expansión
│   └── Pruebas/                               Pruebas, capturas, medidas y diagnóstico
├── Scripts/
│   ├── Player/        Movimiento, cámara, vida, interacción y animación de R-01
│   ├── Mechanics/     Pulso, nodos, checkpoints, objetivos y secuencia de escape
│   ├── Interactions/  Puertas, interruptores, paneles y objetos recogibles
│   ├── Enemies/       IA de enemigos, visión, torretas y su animación visual
│   ├── Hazards/       Peligros cíclicos (placas, vapor, prensas)
│   ├── Core/          Objetivos, sonidos y utilidades comunes
│   ├── UI/            HUD, iconos y pantalla de victoria
│   └── Pruebas/       Prueba automática de jugabilidad
├── Scenes/            Escenas del juego
└── Materials/         Materiales propios del proyecto
```

## 🧪 Pruebas automáticas

El proyecto incluye una prueba que recorre el nivel completo en Play Mode con un teclado simulado. Comprueba más de 120 puntos: movimiento, enemigos, objetivos, atajos, peligros, secretos, victoria y reinicio. Con Unity cerrado, desde la carpeta del proyecto:

```bash
Unity.exe -batchmode -projectPath . -executeMethod EjecutarPruebas.PruebaJugabilidad -pruebaFabrica -logFile Logs/prueba.log
```

Otras herramientas en `Assets/Editor/Pruebas/`:

- `EjecutarPruebas.Capturas`: renderiza vistas de cada zona en `Logs/CapturasNivel`.
- `EjecutarPruebas.Idempotencia`: comprueba que reconstruir el nivel no duplica objetos.
- `DiagnosticoColisiones.Ejecutar`: busca colliders sin geometría visible (muros invisibles).
- `MedirNivel.Ejecutar`: mide el área caminable, el tamaño del mapa y los materiales rotos.

## 🎨 Recursos utilizados

- **Industrial Zone Modular Pack** (Vencious Games): escenario, estructuras y atrezo.
- **RobotSphere**: modelo y animaciones de R-01.
- **Sci-Fi Essentials Kit** (Quaternius, CC0): modelos animados del dron (`Enemy_EyeDrone`) y del centinela (`Enemy_Trilobite`).
- **Space Kit** (Kenney, CC0): modelo de la torreta (`turret_double`).
- Detalle de licencias, adaptaciones y dificultad en [`Documentacion/Assets_Enemigos.md`](Documentacion/Assets_Enemigos.md).
- Los sonidos, los iconos del HUD y el diseño de los enemigos se generan por código a partir de mallas del pack y primitivas.
