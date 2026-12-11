using UnityEngine;

// Toca sons curtos a partir de um ponto da casa. Porta e Esconderijo usam este script.
[RequireComponent(typeof(AudioSource))]
public class EmissorDeSom : MonoBehaviour
{
    [SerializeField, Range(0f, 0.3f)] float variacaoDoTom = 0.08f;

    AudioSource fonte;

    public AudioClip UltimoSom { get; private set; }

    void Awake() => fonte = GetComponent<AudioSource>();

    public void Tocar(AudioClip som)
    {
        if (som == null) return; // som opcional: sem arquivo, fica em silêncio

        // Um tom um pouco diferente a cada vez, para não soar repetido.
        fonte.pitch = Random.Range(1f - variacaoDoTom, 1f + variacaoDoTom);
        fonte.PlayOneShot(som);
        UltimoSom = som;
    }
}
