using System;
using UnityEngine;

public abstract class TandaPenales : MonoBehaviour
{
    // El callback recibe true si gana el equipo del jugador.
    public abstract void Iniciar(Action<bool> alTerminar);
    public abstract void Cancelar();
}
