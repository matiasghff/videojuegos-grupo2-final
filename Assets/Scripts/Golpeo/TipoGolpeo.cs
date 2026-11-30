// Tipos de golpeo que puede pedir el partido (Issue #5).
// Todos usan el mismo golpeo: arrastrar y soltar (dirección y potencia) + clic de precisión.
//   Tiro      -> éxito = gol
//   Pase      -> éxito = el compañero recibe (un balón que entra al arco NO cuenta como gol)
//   TiroLibre -> éxito = gol (con barrera delante)
//   Corner    -> éxito = el compañero recibe el centro, o gol olímpico
//   Penal     -> éxito = gol (lo reutiliza la tanda de penales, #7)
//   Ataque    -> éxito = un gol o un pase recibido cerca del área
public enum TipoGolpeo
{
    Tiro,
    Pase,
    TiroLibre,
    Corner,
    Penal,
    Ataque
}
