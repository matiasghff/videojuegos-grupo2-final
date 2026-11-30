using UnityEngine;

// confeti en el arco cuando hacemos un gol
[RequireComponent(typeof(ParticleSystem))]
public class ConfetiGol : MonoBehaviour
{
    private ParticleSystem particulas;

    void Awake() => particulas = GetComponent<ParticleSystem>();
    void OnEnable() => ControlFestejo.AlFestejar += AlFestejar;
    void OnDisable() => ControlFestejo.AlFestejar -= AlFestejar;

    private void AlFestejar(bool nuestro)
    {
        if (nuestro) particulas.Play();
    }
}
