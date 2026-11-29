# Última Jugada

Demo 2D de fútbol. El partido se simula minuto a minuto y se interrumpe cuando tienes que intervenir en la cancha. El objetivo de la Entrega 6 es encadenar cuartos de final, semifinal y final.

## Abrir la base en Unity

1. Clona la rama de trabajo con `git clone --branch develop https://github.com/matiasghff/videojuegos-grupo2-final.git`. En Unity Hub agrega la carpeta raíz del clon como proyecto. Usa la versión definida en [`ProjectVersion.txt`](ProjectSettings/ProjectVersion.txt): `6000.5.6f1`.
2. Abre [`SampleScene.unity`](Assets/Scenes/SampleScene.unity) y presiona **Play**. La base importada permite jugar un partido con relato, niveles de esfuerzo, tiro al arco y regate. Usa el mouse para arrastrar, soltar y seleccionar el punto de golpeo; usa WASD o las flechas para regatear.
3. En el repositorio se comparten `Assets`, sus `.meta`, `Packages` y `ProjectSettings`. No subas `Library`, configuraciones locales ni builds. Los gráficos y efectos de sonido sin licencia documentada se sustituyeron por recursos originales.

## Trabajar en paralelo

- Cada integrante abre su propio clon en Unity. `develop` es la rama compartida: actualízala con `git pull --ff-only` antes de trabajar y vuelve a sincronizar antes de subir cambios. Si usas ramas por issue, los PR van hacia `develop`. Incluye los `.meta` junto con sus assets.
- Cuando la demo esté integrada y probada, abre un PR de `develop` a `main`. No subas trabajo parcial directamente a `main`.
- **Partido y torneo (@matiasghff):** `MatchCore`, `MatchPhaseUI`, marcador, progresión, menús y la escena principal. Solo esta persona guarda cambios en `SampleScene.unity` y conecta ahí los prefabs al integrar.
- **Cancha (@m-esp):** `BallInput`, `BallPhysics`, actores, IA, reglas locales de cada jugada y prefabs. Prueba tus componentes en escenas de prueba independientes; entrega prefabs y registra los campos que falten enlazar en la escena principal.
- Acuerden el contrato antes de conectar ambos lados: el partido pide el tipo de jugada y entrega los atributos efectivos; la cancha reporta un único resultado distinguible (gol, pase completado, regate completado o fallo). La tanda recibe una solicitud del torneo y devuelve el ganador sin controlar el cuadro ni los menús. Así cada lado puede avanzar con un reemplazo de prueba del otro.
- El ejecutable de entrega es para macOS. El otro integrante puede desarrollar y probar la misma base en Unity para Windows sin modificar los ajustes de plataforma compartidos para su trabajo diario.
