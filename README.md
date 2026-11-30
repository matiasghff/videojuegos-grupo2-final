# Última Jugada

Demo 2D de fútbol. El partido se simula minuto a minuto y se interrumpe cuando tienes que intervenir en la cancha. El objetivo de la Entrega 6 es encadenar cuartos de final, semifinal y final.

## Abrir la base en Unity

1. Clona la rama de trabajo con `git clone --branch develop https://github.com/matiasghff/videojuegos-grupo2-final.git`. En Unity Hub agrega la carpeta raíz del clon como proyecto. Usa la versión definida en [`ProjectVersion.txt`](ProjectSettings/ProjectVersion.txt): `6000.5.6f1`.
2. Abre [`SampleScene.unity`](Assets/Scenes/SampleScene.unity) y presiona **Play**. Gana en cuartos, semifinal y final para llevarte la copa. Una derrota termina el torneo. Para tirar o pasar, arrastra desde el balón hacia atrás, suelta y toca el balón ampliado. Usa WASD o las flechas para regatear. **Backspace** vuelve al inicio y **Esc** cierra el ejecutable.
3. En el repositorio se comparten `Assets`, sus `.meta`, `Packages` y `ProjectSettings`. No subas `Library`, configuraciones locales ni builds. Los gráficos y efectos de sonido sin licencia documentada se sustituyeron por recursos originales.

## Ritmo y oportunidades

- En el relato, el botón **Ritmo** alterna entre x1, x2 y x4 sin acelerar las jugadas. **Bajo**, **Normal** y **Alto** afectan el esfuerzo y la frecuencia de oportunidades, no el reloj. Este parte en x1 cada partido y se detiene durante las jugadas, al descanso y al final.
- Los tiros salen siempre cerca del área (también el remate que sigue a un regate o pase) y la meta del regate queda en el último tercio. Se ajusta en `MatchCore` (*Zona de tiro*).
- Cada ronda es más difícil: los defensores son más rápidos y el arquero reacciona antes (*Dificultad por ronda* en `MatchCore`).
- Un fallo reduce en 15 puntos porcentuales la posibilidad de intervenir durante ese partido, hasta un mínimo de 40 % para una oportunidad normal. Un regate completo o un pase recibido tiene un 85 % de dar paso a un remate en la misma jugada, sin que avance el reloj.

## Stamina y mejoras

- La barra muestra la stamina real. **Alto** abre más oportunidades, pero gasta más. Bajo 20 % hay fatiga: fuerza, velocidad de regate y el factor de precisión bajan un 25 %. La stamina vuelve a 100 % al empezar el siguiente partido.
- Cada partido completado da 2 XP. Si clasificas, antes de seguir puedes gastar 1 XP por mejora o guardar el saldo. Fuerza, precisión y velocidad suben 10 % por punto. **Visión** cuesta 1 XP una sola vez y habilita un receptor adicional con una línea de pase más segura. Las mejoras duran todo el torneo.
- El panel de mejoras es un prefab que se instancia al mostrar el resultado. Los atributos afectan el golpeo, el regate y las opciones de pase en la cancha.

## Atajos de demo

- **Shift + N**: después de empezar el torneo, salta a la siguiente ronda. Prueba desde una jugada: debe abrir la siguiente ronda al minuto 0, sin la jugada anterior. Conserva los XP y las mejoras, pero no da XP por el partido saltado. En la final no hace nada.
- **Shift + R**: recarga la stamina al 100 % y da 2 XP. Prueba después de gastar stamina en **Alto** o con el resultado abierto; el saldo actualizado se ve en el panel de mejoras. Puedes repetirlo para la demo.
- **Shift + G**: termina el partido en curso con victoria 3–0 y da los 2 XP normales. Prueba desde una jugada o en el descanso: aparece el resultado y puedes continuar. En la final ganas la copa. No cambia un resultado que ya se mostró.
- Los atajos están inactivos en la pantalla de nombre. Se incluyen en el ejecutable para el informe de entrega.

## Sprites de cancha

- Los sprites de [cancha](Assets/Arte/Cancha.png) son originales del proyecto; no usan material de terceros. Los prefabs conservan sus colisiones y su IA.
- Durante el regate controlas solo el balón y ves a los rivales que lo persiguen. En tiros y pases, el protagonista marca el lugar del golpe. El arquero se distingue por los guantes y cambia de pose al atajar.
- Los avisos de jugada tienen texto, no solo color. Para probarlos sin torneo, abre [`PruebaIA.unity`](Assets/Pruebas/PruebaIA.unity): prueba el regate con **1** y el tiro con **3**. Usa **R** para repetir.
- El [estadio](Assets/Prefabs/Estadio.prefab) se ve al abrir la escena: ahí están el dibujo de la cancha, los postes y el sensor de gol. Las marcas del piso quedan detrás de los jugadores.
- En un globo aparece una marca en el suelo donde va a caer, y vuela más lento para que se pueda seguir.
- **Cómo jugar** en el menú de inicio explica controles y reglas. Se cierra con Volver o Backspace.
- **Música: sí/no** en la esquina inferior izquierda cambia solo la música; el ambiente y los efectos siguen activos.

## Preparar la entrega para macOS

1. En un clon limpio de la revisión a entregar, abre el proyecto con Unity `6000.5.6f1` y el módulo **Mac Build Support**. En **File → Build Profiles**, selecciona **macOS**, deja [`SampleScene`](Assets/Scenes/SampleScene.unity) como primera escena y elige **Intel 64-bit + Apple silicon**. Compila `UltimaJugada.app` fuera del repositorio.
2. Prueba la app sin Unity con `open -n UltimaJugada.app --args -screen-fullscreen 0 -screen-width 1920 -screen-height 1080`. Comprueba el inicio, ritmo **x4**, regate, tiro, pase, tiro libre y córner; también un empate que vaya a penales, victoria, derrota, atajos de demo y vuelta al inicio. Verifica que la música no se duplique al cambiar de ronda o al pulsar **Backspace**, y que **Esc** cierre la app. Las escenas de [prueba](Assets/Pruebas) permiten verificar las jugadas, la tanda y el audio por separado.
3. En **Assets → Export Package**, exporta `Assets` como `UltimaJugada.unitypackage` desde la misma revisión. El paquete conserva los assets y sus referencias; para reconstruir el proyecto completo usa también `Packages` y `ProjectSettings` del clon.
4. Comprime la app sin cambiar la estructura del bundle: `ditto -c -k --sequesterRsrc --keepParent UltimaJugada.app UltimaJugada-macOS.zip`. Registra `git rev-parse --short HEAD` junto a los dos archivos.

## Trabajar en paralelo

- Cada integrante abre su propio clon en Unity. `develop` es la rama compartida: actualízala con `git pull --ff-only` antes de trabajar y vuelve a sincronizar antes de subir cambios. Si usas ramas por issue, los PR van hacia `develop`. Incluye los `.meta` junto con sus assets.
- Cuando la demo esté integrada y probada, abre un PR de `develop` a `main`. No subas trabajo parcial directamente a `main`.
- **Partido y torneo (@matiasghff):** `MatchCore`, `MatchPhaseUI`, marcador, progresión, menús y la escena principal. Solo esta persona guarda cambios en `SampleScene.unity` y conecta ahí los prefabs al integrar.
- **Cancha (@m-esp):** `BallInput`, `BallPhysics`, actores, IA, reglas locales de cada jugada y prefabs. Prueba tus componentes en escenas de prueba independientes; entrega prefabs y registra los campos que falten enlazar en la escena principal.
- **Pase y pelota parada (#5):** el pase, el tiro libre y el córner están conectados a `GameManager`. [`JugadaPreparada`](Assets/Scripts/Golpeo/JugadaPreparada.cs) coloca el balón y activa a sus receptores. La cancha informa el resultado por `EventManager`; no cambia el marcador ni reanuda el reloj.
- **Atributos de cancha:** `MatchCore` pasa los multiplicadores efectivos al `BallInput` compartido y deja que ese componente calcule el golpeo o el regate. `ReceptorAdicional` agrega una opción de pase en la variante correspondiente.
- **Tanda jugable (#7):** el componente que implementa [`TandaPenales`](Assets/Scripts/TandaPenales.cs) se asigna a `MatchCore` en el Inspector. `Iniciar` recibe un callback: devuelve `true` si gana el jugador, sin cambiar el marcador del partido. `Cancelar` limpia la tanda al volver al inicio o saltar de ronda. Sin componente asignado, el torneo usa un desempate provisional identificado en el resultado.
- El ejecutable de entrega es para macOS. El otro integrante puede desarrollar y probar la misma base en Unity para Windows sin modificar los ajustes de plataforma compartidos para su trabajo diario.
