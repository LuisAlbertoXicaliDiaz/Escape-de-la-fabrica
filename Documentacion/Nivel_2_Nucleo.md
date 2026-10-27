# Nivel 2 — El Núcleo (ampliado, 26/10/2026)

Escena `Assets/Scenes/Nivel_Nucleo.unity`, generada por `ConstructorFabricaAmpliada.ConstruirNucleo()`
(menú *Escape de la Fabrica > Construir Nivel 2 (Núcleo)*). Parte de una copia de SampleScene para reutilizar
jugador, cámara, HUD, victoria y zona de caída, y usa los mismos sistemas que el nivel 1.
Se llega desde la victoria del nivel 1 (tecla **N**) o desde el selector de niveles del menú.

## Distribución: 8 sectores, unos 210 × 225 m

```
            x -105        -45          45          105
z 190..220            [ H Escape ]
z 130..190            [ G Núcleo  ]  [ F       ]
z  60..130  [ E Seg. ][ B Producc. ][ Ensambl. ]
z   0.. 60  [ C Alm. ][ A Patio    ][ D Eléct. ]
```

| Sector | Contenido | Objetivo |
|---|---|---|
| A. Patio (exterior) | Inicio, registro 08, anexos, torres de ventilación, contenedores apilados (componente arriba), luces de color en cada acceso | — |
| C. Almacén (cubierto, oeste) | Pasillos de contenedores, estanterías, plataforma de 2 m con la tarjeta, dron de reconocimiento | `tarjeta` |
| D. Instalación eléctrica (exterior, este) | 3 generadores (uno sobre placas electrificadas), transformadores, antena, centinela | `energia` (3) |
| B. Nave de producción (centro) | 2 líneas de producción con paso central, prensas, pasarela elevada oeste, consola de la línea, 2 drones | `linea` |
| E. Sector de seguridad (oeste) | Garitas, barreras de cobertura, 2 torretas, centinela, panel de bloqueo (apaga las torretas), registro 09, atajo a producción | `seguridad` |
| F. Planta de ensamblaje (este) | Maquinaria, andamios, prensa, pasarela este, plataformas a 2 m y 4 m, 2 nodos de la grúa, enemigo pesado y élite | `grua` (opcional, 2) |
| G. Núcleo | Reactor bajo lucernario, pilares de cobertura, GUARDIAN-01, consola del reactor | `guardian`, `reactor` |
| H. Escape | Portón de salida con secuencia (balizas, pantallas, chispas) | `escapar` |

### Rutas y progresión (no lineal)

- Desde el patio, el almacén (oeste) y el sector eléctrico (este) están abiertos: se hacen **en cualquier orden**.
- **Energía** abre A → B. En producción, la **línea** abre B → F.
- La **tarjeta** abre C → E. El panel de **seguridad** abre B → G y apaga las torretas de E.
- **Atajo E → B**: una compuerta que solo se abre desde el sector de seguridad.
- **Atajo opcional F → G**: reactivar los dos nodos de la grúa (uno en la plataforma de 4 m) abre una entrada lateral al núcleo.
- Al núcleo se puede entrar por B (sur) o por F (este); las dos entradas despiertan al jefe.
- Tras el jefe, la consola apaga el reactor y el portón de H se abre.

Hay 8 puntos de control y 7 componentes secretos (sobre contenedores, pasarelas y plataformas).

## Enemigos

| Enemigo | Dónde | Rol |
|---|---|---|
| Dron de reconocimiento (×3, EyeDrone) | Almacén y producción | Al detectar a R-01 **avisa** a los enemigos en 18 m, que van a investigar |
| Centinela (×2, Trilobite) | Eléctrico y seguridad | Persigue y embiste con aviso |
| Pesado (Trilobite ×1,3, placas ámbar) | Ensamblaje | Lento, golpe de 3 con 1,1 s de aviso, se recupera rápido del pulso |
| Élite (QuadShell ×1,25) | Ensamblaje | Cuerpo a cuerpo + **disparo anunciado** (0,75 s, luz ámbar) a media distancia; lo **cancela si R-01 rompe la línea de visión**; avisa a 20 m |
| Torretas (×2, Kenney) | Seguridad | Se apagan con el panel de seguridad |
| GUARDIAN-01 (QuadShell ×2,4) | Núcleo | Jefe (sin cambios de comportamiento; ver abajo) |

IA común (`EnemigoPatrulla`): estados claros (Patrulla, Alerta, Persecución, Investigación, Ataque, **Disparo**,
Aturdido); un solo atacante cuerpo a cuerpo a la vez; prioridades de evitación distintas para que no se apilen;
la persecución se limita a su zona.

## GUARDIAN-01 (`GuardianJefe`)

Duerme hasta que R-01 entra; persigue; anuncia el golpe con un anillo rojo; golpea en área; queda **expuesto**
2,8 s (solo entonces el pulso le daña). En la fase 2 lanza ráfagas de 3 proyectiles. 6 golpes. Si R-01 cae, el
jefe se reinicia dormido y R-01 vuelve a la entrada.

## Pruebas ejecutadas (modo batch)

| Prueba | Resultado |
|---|---|
| `PruebaNucleo` (`-pruebaNucleo`) | **66/66**, sin errores en consola |
| Qué cubre | 7 enemigos + 2 torretas + jefe sobre NavMesh, 8 sectores navegables, orden libre (tarjeta antes que energía), cada compuerta bloqueada y abierta por su objetivo, plataformas de 2 y 4 m, atajo de un solo sentido, torretas apagadas por el panel, grúa opcional, aviso del dron (cercano sí, lejano no), disparo de la élite cancelado sin visión y lanzado con visión, cada enemigo ataca en el punto más lejano de su ruta, jefe completo, portón cerrado sin reactor y abierto después, victoria final |
| `PruebaFabricaAmpliada` (nivel 1 + menú) | **187/187** |
| Idempotencia nivel 2 | 1596 objetos, 7 enemigos, 2 torretas, 1 jefe, 8 puntos de control, 1162 renderers, 74 luces, 0 materiales rosas (iguales en dos construcciones) |
| Capturas | `Evidencias/Actualizacion_Nivel2/` (sectores, plano y la interfaz en 16:9, 5:4 y 21:9) |

**No comprobado:** partida manual completa, equilibrio real de dificultad con mando/teclado, FPS en una compilación.
