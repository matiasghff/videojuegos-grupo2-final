# Issue #5 – Golpeo con precisión, pase y pelota parada

## Qué cambió

| Archivo | Cambio |
|---|---|
| `Scripts/Golpeo/TipoGolpeo.cs` | Enum `Tiro, Pase, TiroLibre, Corner, Penal`. |
| `Scripts/Golpeo/JugadaPreparada.cs` | Componente para la raíz de cada prefab de jugada: coloca el balón, fija el tipo y activa al receptor. No crea objetos. |
| `Scripts/BallInput.cs` | Precisión, atributos (`multiplicadorFuerza/Precision/Velocidad`), `tipoGolpeo`, `FallarPorTiempo()` y un solo golpe por jugada. Los campos de la Beta se mantienen con el mismo nombre. |
| `Scripts/ImpactSelectorWidget.cs` | Tiempo límite para el clic (`tiempoLimite`, 2,5 s), calidad según la distancia al centro, barra de tiempo opcional. |
| `Scripts/BallPhysics.cs` | `IniciarVuelo(impulso)`: **arregla un bug de la Beta**. La elevación (globo) y la comba elegidas en el selector nunca se aplicaban, porque `BallInput` pateaba con `AddForce` y no pasaba por `BallPhysics`. |
| `Scripts/GoalZone.cs` | En un **pase**, un balón que entra al arco no es gol. |

## Cómo funciona el golpeo
1. **Arrastrar y soltar** (resortera): dirección y potencia, como en la Beta.
2. **Clic en el selector** dentro de 2,5 s:
   - La posición del clic define la **elevación** (mitad inferior = globo, que pasa por encima de defensores y barrera) y la **comba** (izquierda/derecha).
   - La distancia al centro define la **calidad**: `calidad = 1 − 0,6 · distancia` (centro = 100 %, borde = 40 %).
   - **Riesgo/recompensa:** un golpe con mucho efecto o globo es menos preciso.
3. Error aplicado: `error = (1 − calidad) / precisión`. El ángulo se desvía hasta ±18° · error y la fuerza pierde hasta 25 % · error. Luego se multiplica por `multiplicadorFuerza`.
4. **Si se acaba el tiempo**, se emite **un solo** `OnBalonPerdido` y la jugada termina (no se traba).

## Resultado único por jugada (contrato con el partido)
| Tipo | Éxito | Fallo |
|---|---|---|
| Tiro / TiroLibre / Penal | `OnGolAnotado` | `OnBallStolen` (arquero o barrera), `OnBalonPerdido` (fuera, balón detenido o sin clic a tiempo) |
| Pase | `OnPaseExitoso` (lo emite el receptor) | igual que arriba; un balón al arco **no** es gol |
| Corner | `OnPaseExitoso` (centro recibido) o `OnGolAnotado` (gol olímpico) | igual que arriba |

`BallInput` solo deja patear **una vez** por jugada (`ResetearEstadoInput()` lo rehabilita).

## Prefabs de jugada (`Assets/Prefabs/Jugadas`)
Armados a mano con los prefabs del #6. Las posiciones son relativas al centro de la cancha (límites ±3 en X y ±4,5 en Y; el arco está arriba).
- `Jugada_Pase`: receptor marcado por dos barreras y un defensor con IA.
- `Jugada_TiroLibre`: barrera de 3 entre el balón y el arco, más el arquero.
- `Jugada_Corner`: balón en el córner, receptor en el área marcado, más el arquero.
- `Jugada_Penal`: balón en el punto penal, más el arquero. **Lo reutiliza la tanda (#7).**
- `Arco`: sensor de gol (`GoalZone`) para escenas que no tienen cancha (prueba y tanda).
- `SelectorGolpeo` (en `Assets/Prefabs/UI`): el selector de la Beta convertido en prefab, con barra de tiempo.

## Integración en MatchCore (para @matiasghff, #2)
```csharp
[Header("Jugadas preparadas (#5)")]
public JugadaPreparada[] prefabsJugada;   // arrastrar Jugada_Pase, _TiroLibre, _Corner, _Penal
private JugadaPreparada jugadaActual;

// Al elegir una de estas jugadas en PrepararJugadaInteractiva:
DesplazarCanchaYCamara(camaraAreaRival, anclaCanchaJugada);
jugadaActual = Instantiate(prefabsJugada[i], anclaCanchaJugada.position, Quaternion.identity);
jugadaActual.Iniciar(ballInput);
if (tituloPausa != null) tituloPausa.text = jugadaActual.titulo;

// En EsconderElementosFisicos():
if (jugadaActual != null) { Destroy(jugadaActual.gameObject); jugadaActual = null; }

// En el tiro normal que ya existe, fijar el tipo (no se resetea solo):
ballInput.tipoGolpeo = TipoGolpeo.Tiro;

// Pase/córner exitoso: suscribirse a EventManager.OnPaseExitoso (hoy MatchCore no lo escucha).
// Atributos (#3): ballInput.multiplicadorFuerza / multiplicadorPrecision / multiplicadorVelocidad.
```
`EntrarALaCancha()` llama a `ResetearEstadoInput()`: eso **no** borra el tipo ni la posición, así que el flujo actual sirve.

## Prueba
En `Assets/Pruebas/PruebaIA.unity`, los escenarios 5 a 8 son los prefabs de jugada. El texto muestra el tipo de golpeo, la calidad del clic y el desvío aplicado.
- Clic al centro → calidad 100 %, desvío 0°.
- Clic en el borde → calidad ~40 % y desvío visible.
- No hacer clic → a los 2,5 s aparece "FUERA O BALÓN DETENIDO (fallo)" y se puede repetir con R.
- Pase al receptor → "PASE RECIBIDO"; pase al arco → no es gol.
- Tiro libre raso contra la barrera → "BLOQUEO"; con globo (clic en la mitad inferior) pasa por encima.
