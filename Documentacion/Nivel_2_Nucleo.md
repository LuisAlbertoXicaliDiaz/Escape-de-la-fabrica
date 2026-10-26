# Nivel 2 — El Núcleo (26/10/2026)

Escena `Assets/Scenes/Nivel_Nucleo.unity`, generada por `ConstructorFabricaAmpliada.ConstruirNucleo()`
(menú *Escape de la Fabrica > Construir Nivel 2 (Núcleo)*). Parte de una copia de SampleScene para reutilizar
jugador, cámara, HUD, victoria y zona de caída, y usa los mismos sistemas que el nivel 1.
Al ganar el nivel 1 la pantalla de victoria ofrece **N · siguiente nivel**.

## Recorrido (unos 10–15 min)

| Zona | Contenido | Objetivo |
|---|---|---|
| A. Acceso de servicio | Inicio, registro 08 con la historia, componente secreto | — |
| B. Sala de refrigeración | 3 condensadores (pulso), 2 chorros de vapor, placas electrificadas, dron, batería | `refrigeracion` (3) abre la compuerta |
| C. Pasarelas del reactor | Pasarela elevada con un salto de 1,5 m, suelo electrificado de 30×30 m por ciclos, 2 torretas, centinela, batería, componente | `llave` (al final de la pasarela) abre la cámara |
| D. Cámara del núcleo | Reactor bajo lucernario, 4 pilares de cobertura, 2 baterías, componente, GUARDIAN-01, consola | `guardian`, `reactor`, `escapar` |

Hay 3 puntos de control (entrada de B, entrada de C y entrada de la cámara) y 3 componentes secretos.

## GUARDIAN-01 (`GuardianJefe`)

- **Modelo:** `Enemy_QuadShell` de Quaternius (CC0) a escala 2,4 (4,8 × 3,2 m), con núcleo, foco y anillo de aviso.
- **Ciclo de combate:**
  1. Duerme hasta que R-01 entra en la cámara.
  2. Persigue a R-01.
  3. Se prepara: un anillo rojo crece en el suelo durante 1,1 s (0,8 s en la fase 2).
  4. Golpea en área: 2 de daño en un radio de 4,5 m.
  5. Queda **expuesto** 2,8 s con el núcleo en cian.
- **Daño:** el pulso solo le hace daño mientras está expuesto. Si no lo está, el escudo lo absorbe y el HUD explica cómo vencerlo.
- **Fase 2** (al llegar a media vida): es más rápido y lanza una ráfaga de 3 proyectiles esquivables al empezar cada persecución.
- **Vida:** 6 golpes. Tiene una barra en la parte superior de la pantalla durante el combate y la música cambia a la de alarma.
- **Si R-01 cae:** reaparece a la entrada de la cámara y el jefe vuelve a dormir con la vida completa.
- **Al derrotarlo:** completa `guardian` y habilita la consola del reactor, que abre la compuerta de salida.

## Archivos

- **Scripts nuevos:**
  - `Enemies/GuardianJefe.cs`
  - `Mechanics/ZonaActivadora.cs`
  - `Pruebas/PruebaNucleo.cs`
- **Scripts modificados:**
  - `UI/VictoryScreen.cs`: siguiente nivel con N.
  - `UI/EstiloUI.cs`: tabla de controles.
  - `Pruebas/PruebaFabricaAmpliada.cs`: comprueba que la victoria ofrece el nivel 2.
- **Constructor:**
  - Nuevo `ConstructorFabricaAmpliada.Nucleo.cs`.
  - En `ConstructorFabricaAmpliada.cs`:
    - la configuración del jugador pasa a `ConfigurarJugador`, compartida por los dos niveles;
    - el NavMesh se guarda junto a cada escena;
    - el nivel 1 enlaza al nivel 2.
  - `.Menu.cs`: orden de Build Settings (menú, nivel 1, nivel 2, respaldos).
- **Pruebas:** `EjecutarPruebas.PruebaNucleo`, `IdempotenciaNucleo` y `CapturasNucleo`.

## Pruebas ejecutadas (modo batch)

| Prueba | Resultado |
|---|---|
| `PruebaNucleo` (`-pruebaNucleo`) | **29/29**, sin errores en consola ([resultado](Evidencias/Nivel2/prueba_nucleo_resultado.txt)) |
| Qué cubre | Compuertas bloqueadas y abiertas por objetivo, 3 condensadores, salto de la pasarela, llave, despertar del jefe, escudo, reinicio al caer, aviso de cada golpe, esquiva saliendo del anillo, ráfagas en fase 2, derrota con el pulso, consola, compuerta y victoria final sin siguiente nivel |
| `PruebaFabricaAmpliada` (nivel 1) | **182/182**; incluye que la victoria ofrece el nivel 2 |
| Idempotencia nivel 2 | 604 objetos, 2 enemigos, 2 torretas, 1 jefe, 3 puntos de control, 398 renderers, 40 luces, 0 materiales rosas (iguales en dos construcciones) |
| Capturas | `Evidencias/Nivel2/` |

**No comprobado:**

- La partida manual: la dificultad del jefe con mando real y la legibilidad del anillo a velocidad de juego.
- Los FPS.
- La carga del nivel 2 con N desde una compilación. La prueba solo verifica que la opción está disponible; no carga la escena.
