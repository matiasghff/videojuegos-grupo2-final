# Tanda de penales (#7)

- Alternan jugador / rival. El jugador patea con `Jugada_Penal` y el rival con `Jugada_PenalRival` (se ve su tiro y ataja nuestro arquero, `ArqueroLocal`).
- El arquero elige un lado en el momento del golpe (38% izq, 38% der, 24% centro). Pegado al palo es casi imposible de atajar, pero ahí es más fácil errar. El rival convierte ~73%.
- 5 tiros c/u, se corta antes si ya no se alcanza, después muerte súbita.
- Llama `alTerminar(gano)` una vez. `Cancelar()` no devuelve nada.
- No toca marcador, ronda ni menús. Al terminar deja la escena como estaba.

## Conectarla en SampleScene

La escena principal ya tiene esta configuración:

1. Arrastrar `Prefabs/Tanda/TandaPenales` a la escena.
2. Llenar en el Inspector:
   - Pelota → `Pelota`
   - Ancla → `PosicionJugada`
   - Camara Tanda → `CamaraAreaRival`
   - Ocultar Durante Tanda → `CamaraGeneral`, `CamaraMedioCampo` y el panel del relato
   - Contenedor Cancha → `GestorFormaciones` (el objeto que mueve `MatchCore` para alinear el arco)
3. Arrastrarla al campo **Tanda Penales** de MatchCore.

## Probar
`Pruebas/PruebaTanda.unity` → Play:
- T iniciar, C cancelar
- G / F gol o fallo forzado
- 1 / 2 / 3: el rival siempre la tira afuera / nunca / normal (5%)
