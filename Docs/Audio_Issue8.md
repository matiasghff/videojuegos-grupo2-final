# Audio (#8)

- `AudioJuego` (prefab en `Prefabs/Audio`): música en loop, ambiente de estadio y la hinchada que reacciona (celebra el gol, se lamenta en el fallo). También la patada al golpear.
- Sobrevive entre escenas, así que no se corta ni se duplica al reiniciar o cambiar de ronda.
- Gol / fallo / regate los sigue tocando MatchCore, esto va de fondo. La música baja un poco cuando hay un resultado para que se escuche bien.
- Los sonidos nuevos (`MusicaPartido`, `AmbienteEstadio`, `HinchadaGol`, `HinchadaLamento`, `Patada`, `Silbato`) son originales del proyecto, sin licencias de terceros.

## Integración en SampleScene

`AudioJuego` está conectado en la escena principal. En el menú suena la música; al iniciar un partido se suma el ambiente del estadio. El botón **Música: sí/no** silencia solo la pista musical y recuerda la preferencia al volver a abrir el juego.

Los volúmenes se ajustan en el Inspector del prefab.

## Probar
`Pruebas/PruebaAudio` → Play. G gol, F fallo, E regate, S silbato, K patada, M/P menú/partido, R recargar (tiene que seguir habiendo 1 AudioJuego y la música no vuelve a 0).
