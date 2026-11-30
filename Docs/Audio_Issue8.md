# Audio (#8)

- `AudioJuego` (prefab en `Prefabs/Audio`): música en loop, ambiente de estadio y la hinchada que reacciona (celebra el gol, se lamenta en el fallo). También la patada al golpear.
- Sobrevive entre escenas, así que no se corta ni se duplica al reiniciar o cambiar de ronda.
- Gol / fallo / regate los sigue tocando MatchCore, esto va de fondo. La música baja un poco cuando hay un resultado para que se escuche bien.
- Los sonidos nuevos (`MusicaPartido`, `AmbienteEstadio`, `HinchadaGol`, `HinchadaLamento`, `Patada`, `Silbato`) son originales del proyecto, sin licencias de terceros.

## Conectar en SampleScene
1. Arrastrar `Prefabs/Audio/AudioJuego` a la escena. Con eso ya suena todo.
2. Opcional en MatchCore:
   - `AudioJuego.Instancia?.Silbato();` en el pitazo inicial, el entretiempo y el final
   - `AudioJuego.Instancia?.ModoMenu();` en el menú y `ModoPartido();` al empezar el partido

Los volúmenes se ajustan en el Inspector del prefab.

## Probar
`Pruebas/PruebaAudio` → Play. G gol, F fallo, E regate, S silbato, K patada, M/P menú/partido, R recargar (tiene que seguir habiendo 1 AudioJuego y la música no vuelve a 0).
