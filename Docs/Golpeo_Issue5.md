# Issue #5 – Golpeo con precisión, pase y pelota parada

## Qué cambió

| Archivo | Cambio |
|---|---|
| `Scripts/Golpeo/TipoGolpeo.cs` | Enum `Tiro, Pase, TiroLibre, Corner, Penal`. |
| `Scripts/Golpeo/JugadaPreparada.cs` | Componente para la raíz de cada prefab de jugada: coloca el balón, fija el tipo y activa al receptor. No crea objetos. |
| `Scripts/BallInput.cs` | Lee el mouse o el dedo, fija la potencia y la dirección y ejecuta un solo golpe por jugada. |
| `Scripts/ImpactSelectorWidget.cs` | Dibuja el balón quieto, rodando o rebotando. Mide el toque sobre el mismo dibujo y muestra el tiempo disponible. |
| `Scripts/BallPhysics.cs` | Aplica el impulso al `Rigidbody2D` y actualiza la altura y la comba en `FixedUpdate`. Los rivales solo interceptan si el balón pasa a su alcance. |
| `Scripts/VistaBalon.cs` | Dibuja la esfera y la sombra enlazadas en `Pelota.prefab`. Solo se eleva el dibujo, no el collider ni la sombra. |
| `Scripts/GoalZone.cs` | En un **pase**, un balón que entra al arco no es gol. |

## Cómo funciona el golpeo
1. **Mira la llegada.** En un córner o un tiro libre el balón parte quieto. En juego abierto puede llegar al pie rodando (0,56 s) o con un bote (0,76 s), según el prefab. Los jugadores pueden ajustar su posición sin quitarte el balón. El control queda habilitado cuando llega al pie.
2. **Arrastra hacia atrás desde el balón.** La flecha indica dirección y potencia. Desde el inicio del arrastre y hasta el contacto, los compañeros y rivales no se desplazan.
3. **Toca el balón ampliado.** La barra baja durante 3,2 s (quieto), 2,4 s (rodando) o 2,0 s (rebotando). El impacto se mide con respecto al centro visible en el instante del toque.
   - Centro o arriba: pase rasante. Abajo: eleva el balón, incluso para picarlo con poca potencia.
   - Golpear un costado hace que el balón se curve hacia el lado contrario. Cuanto más lejos del eje, mayor el efecto. Una diagonal combina altura y comba.
   - Un impacto alejado del centro pierde algo de potencia. La mejora de precisión reduce esa pérdida, sin borrar el efecto ni introducir un desvío al azar.
4. **Sigue la jugada en cancha.** Si tocas fuera del círculo o se acaba el tiempo, pierdes sin patear. Una vez golpeado el balón, los defensores de campo reaccionan a los pases y centros tras 0,18 s; el arquero tiene 0,25 s de reacción y puede salir hasta 0,85 unidades desde su línea para disputar un centro cercano.

En cancha, la sombra sigue la posición del balón en el césped. Cuanto más alto va el balón, más se separa de la sombra. Al aterrizar se juntan otra vez y el balón puede dar un bote corto sin dejar de avanzar.

En pases y córners suaves, el impulso horizontal y la amortiguación se reducen juntos (hasta 20 %) para que el recorrido se lea mejor sin acortarlo. Un compañero controla cuando el balón entra en su alcance, llega por debajo del umbral de altura y lleva como máximo 5,2 unidades/s. Si llega demasiado fuerte puede seguir de largo, y uno flojo puede quedarse a mitad de camino. En un córner se distingue el despeje de un defensor de la atajada del arquero.

## Resultado único por jugada (contrato con el partido)
| Tipo | Éxito | Fallo |
|---|---|---|
| Tiro / TiroLibre / Penal | `OnGolAnotado` | `OnBallStolen` (arquero o barrera), `OnBalonPerdido` (fuera, balón detenido o sin clic a tiempo) |
| Pase | `OnPaseExitoso` (lo emite el receptor) | igual que arriba; un balón al arco **no** es gol |
| Ataque / Corner | `OnPaseExitoso` (entrega recibida) o `OnGolAnotado` (gol directo) | igual que arriba; el arquero también emite `OnAtajada` |

`BallInput` solo deja patear **una vez** por jugada (`ResetearEstadoInput()` lo rehabilita).

## Prefabs de jugada (`Assets/Prefabs/Jugadas`)
Las posiciones son relativas al centro de la cancha (límites ±3 en X y ±4,5 en Y; el arco está arriba).
- `Jugada_Pase`: apoyo corto, compañero adelantado y marca móvil. `Jugada_CambioDeBanda`: entrada con bote y un rival que bloquea la línea directa. `Jugada_PaseCorto`: cerca del área, puedes pasar o rematar con el mismo golpeo. Visión habilita un receptor adicional.
- `Jugada_TiroLibre`: barrera de 3 entre el balón y el arco, más el arquero.
- `Jugada_Corner`, `Jugada_CornerIzquierdo` y `Jugada_CornerCorto`: primer palo, centro/segundo palo y apoyo corto, respectivamente. El balón empieza quieto.
- `Jugada_Penal`: balón en el punto penal, más el arquero. **Lo reutiliza la tanda (#7).**
- `Arco`: sensor de gol (`GoalZone`) para escenas que no tienen cancha (prueba y tanda).
- `SelectorGolpeo` (en `Assets/Prefabs/UI`): el selector de la Beta convertido en prefab, con barra de tiempo.

## Integración en MatchCore

`MatchCore` instancia el prefab en el ancla y no repite inmediatamente el mismo diseño de pase o córner. La cámara encuadra el mediocampo para los pases largos y el área para los córners, los remates y la opción de pase o tiro. Un pase o centro recibido no suma gol: igual que un buen regate, tiene un 85 % de enlazar un remate sin avanzar el reloj. El nuevo remate empieza con una pelota que llega rodando.

Las escenas separadas y la tanda pueden seguir usando `Iniciar(ballInput)` sin los recursos del torneo.

## Prueba
En `Assets/Pruebas/PruebaIA.unity`, los escenarios 5 a 8 son los prefabs de jugada. El texto muestra el impacto relativo al centro del balón.
- Con el mismo arrastre, compara el centro con un toque en cada costado: los dos efectos curvan en sentidos opuestos.
- En el pase, el balón ampliado se mueve. Tocar el lugar que ocupaba antes puede cambiar el impacto o quedar fuera.
- Repite el mismo arrastre y compara un toque al centro con uno abajo: en el primero la pelota no se separa de la sombra; en el segundo se distinguen la subida, la caída y el contacto.
- Toca fuera del círculo o deja que se vacíe la barra para comprobar que se pierde la jugada. Usa **R** para repetir.
- Pase al receptor → "PASE RECIBIDO"; pase al arco → no es gol.
- Tiro libre raso contra la barrera → "BLOQUEO"; con globo (clic en la mitad inferior) pasa por encima.

En el partido, compara estas cuatro variantes (sin mejoras). Apunta a la posición del compañero después de que termine de acomodarse:

| Variante | Qué probar |
|---|---|
| `Jugada_CornerCorto` | Pase raso suave al apoyo junto a la banda, antes de que llegue la marca. |
| `Jugada_CornerIzquierdo` | Centro al segundo palo con más potencia y toque abajo, un poco al costado. Si el centro cae antes y cerca de la portería, el arquero puede salir a atraparlo. |
| `Jugada_Pase` | Pase raso al apoyo cercano mientras el rival sale a presionar. |
| `Jugada_CambioDeBanda` | Apunta al receptor opuesto. Con el mismo arrastre, el toque centrado se bloquea y el toque bajo levanta el balón sobre la marca. |
