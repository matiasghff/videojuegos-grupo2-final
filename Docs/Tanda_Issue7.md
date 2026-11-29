# Tanda de penales (#7)

- Alternan jugador / rival. El jugador patea con `Jugada_Penal`, el rival es random (70%).
- 5 tiros c/u, se corta antes si ya no se alcanza, después muerte súbita.
- Llama `alTerminar(gano)` una vez. `Cancelar()` no devuelve nada.
- No toca marcador, ronda ni menús. Al terminar deja la escena como estaba.

## Conectarla en SampleScene
1. Arrastrar `Prefabs/Tanda/TandaPenales` a la escena.
2. Llenar en el Inspector:
   - Pelota → `Pelota`
   - Ancla → `PosicionJugada`
   - Camara Tanda → `CamaraAreaRival`
   - Ocultar Durante Tanda → `CamaraGeneral`, `CamaraMedioCampo` y el panel del relato
   - Contenedor Cancha → `CanchaContenedor` (para que calce el arco)
3. Arrastrarla al campo **Tanda Penales** de MatchCore.

## Probar
`Pruebas/PruebaTanda.unity` → Play:
- T iniciar, C cancelar
- G / F gol o fallo forzado
- 1 / 2 / 3: el rival nunca convierte / siempre convierte / 70%

El prefab y la escena de prueba se arman desde el menú **Última Jugada → Crear tanda de penales**.
