# Issue #6 – IA de defensa, arquero y receptor

## Archivos

| Archivo | Qué hace |
|---|---|
| `Assets/Scripts/IA/ArbolDecision.cs` | Árbol de decisión como en la Sesión 13: `NodoArbol` (Node), `NodoDecision` (DecisionNode), `DecisionBinaria` (BinaryDecision), `DecisionBool` / `DecisionRango` (Bool/DoubleDecision), `NodoAccion` (ActionNode). |
| `Assets/Scripts/IA/Steering.cs` | Velocity Computation cinemático (Sesión 12): Seek, Flee, Arrival y Separation. |
| `Assets/Scripts/IA/GridAStar.cs` | Pathfinding: grilla por Approximate Cell Decomposition, 8 vecinos, A* con heurística euclidiana (costo 1 / √2, sin cortar esquinas). |
| `Assets/Scripts/IA/NavegacionIA.cs` | **Componente** (se agrega en el Inspector): va directo si la recta está libre o sigue una ruta A* si hay obstáculos. Recalcula cada 0,3 s, no en cada frame. Sin este componente, el agente va directo. |
| `Assets/Scripts/IA/AIObstacle.cs` | Componente que marca obstáculos estáticos para A* (conos de la escena de prueba). |
| `Assets/Scripts/DefenderAI.cs` | Defensor de campo y arquero (reescrito, mismo contrato con MatchCore). |
| `Assets/Scripts/TeammateAI.cs` | Receptor del pase (reescrito, mismo contrato). |
| `Assets/Scripts/IA/PruebaIAController.cs` | Activa los escenarios armados a mano en la escena de prueba, aplica las reglas de MatchCore y muestra las decisiones en un texto TMP. No crea objetos. |

## Capas del modelo de IA (Sesiones 12–13)

Cada agente, en `FixedUpdate` (Update Method, Sesión 9):

1. **Percepción**: distancia al balón, si la jugada empezó, si el balón va al arco, rival más cercano.
2. **Decisión**: `raiz.Decidir()` devuelve un `NodoAccion`; un `switch` por nombre ejecuta la acción.
3. **Navegación** (componente `NavegacionIA`): si la recta al objetivo está libre, va directo; si hay un obstáculo, usa A*.
4. **Velocidad**: Seek / Arrival / Flee más Separation, y se aplica con `Rigidbody2D.MovePosition`.

## Árboles

**Defensor de campo**
```
¿Jugada iniciada?
├─ No  → Esperar
└─ Sí  → ¿Balón a ≤ radioPresion (1,2)?
         ├─ Sí → Presionar   (Seek directo, sin búsqueda)
         └─ No → ¿Soy el defensor más cercano al balón?
                 ├─ Sí → Perseguir (Navegador: directo o A*, + Seek)
                 └─ No → Cubrir    (marca zonal 1 u. delante del balón, Arrival)
```
Todos suman **Separation** para no amontonarse.

**Arquero** (solo se mueve en su línea, por eso **no usa A***: no hay nada que rodear en una dimensión)
```
¿Jugada iniciada?
├─ No → Esperar
└─ Sí → ¿El balón va hacia el arco (vy > 1)?
        ├─ No → Cubrir ángulo (Arrival a centro + (x balón − centro) · 0,6)
        └─ Sí → ¿Pasaron 0,25 s de reacción?
                ├─ No → Leer tiro (quieto: la respuesta no es instantánea)
                └─ Sí → Atajar tiro (predicción lineal del cruce con su línea, velocidad ×1,6)
```

**Receptor (compañero)**
```
¿Activado?
├─ No → Esperar
└─ Sí → ¿El balón viene hacia mí? (velocidad > 0,8 y ángulo < ~25°)
        ├─ Sí → Recibir (Arrival al punto de la trayectoria más cercano)
        └─ No → ¿Rival a ≤ 1?
                ├─ Sí → Desmarcarse (Flee del rival dentro de su zona; A* para rodear la barrera)
                └─ No → Esperar
```

## Cuándo se usa A* y cuándo no
- **Con A***: el defensor que persigue o cubre cuando hay conos o barrera en la recta, y el receptor que se desmarca rodeando a los defensores que lo marcan.
- **Sin A***: el arquero (movimiento en una línea), "Presionar" (el balón está a menos de 1,2) y el regate normal del partido (no hay obstáculos estáticos, la recta está libre). En esos casos basta con Velocity Computation, que es lo que recomienda la clase: Pathfinding es caro y se usa solo cuando hace falta.

## Cambios de comportamiento para el partido (avisar a @matiasghff)
- **No hay que cambiar nada en SampleScene.** Los campos nuevos tienen valores por defecto y `MatchCore` sigue usando `esArquero`, `velocidadBase` y `enabled` igual que antes. Como el Defensor de SampleScene no tiene `NavegacionIA`, en el partido los defensores van directo (en el partido no hay obstáculos estáticos que rodear).
- **Opcional para la integración (#10):** existe el prefab `Assets/Prefabs/IA/DefensorIA.prefab` con `DefenderAI` y `NavegacionIA` ya configurados. MatchCore podría instanciar ese prefab en vez del objeto `Defensor` de la escena, que es la forma más "Unity" de hacerlo.
- **La barrera ahora bloquea de verdad.** Antes, un defensor con la IA apagada nunca robaba el balón, porque su temporizador de gracia no avanzaba estando apagado, así que la barrera era "fantasma". Ahora un tiro **raso** que toca la barrera cuenta como bloqueo (`OnBallStolen`). Un **globo** (elevación del selector de impacto) la pasa por encima, como dice el diseño. Se puede desactivar con `bloqueaComoBarrera = false` en el Defensor.
- Los defensores de campo también dejan pasar un balón elevado. El arquero ataja aunque venga alto.
- El arquero ya no sigue el balón de inmediato: espera 0,25 s antes de lanzarse.

## Escena de prueba (`Assets/Pruebas/PruebaIA.unity`)
Armada a mano en el Editor con prefabs; el controlador no crea objetos. Cada escenario es un objeto padre:
- `1` **Regate libre**: defensores sin obstáculos, todos van [directo].
- `2` **Regate con conos**: un muro de conos (`AIObstacle`) entre el balón y los defensores; rodean con [A*]. Activa *Gizmos* en la vista Game para ver la ruta en celeste.
- `3` **Tiro al arco**: arquero y barrera (ramas Cubrir ángulo → Leer tiro → Atajar tiro).
- `4` **Pase**: receptor marcado por la barrera (Desmarcarse con A* → Recibir).
- `R` repite el escenario desde la misma posición (resultado reproducible).

Los colores indican la acción elegida: rojo Presionar, naranja Perseguir, amarillo Cubrir, celeste Cubrir ángulo, morado Leer tiro, rosado Atajar, gris Esperar/Barrera.
