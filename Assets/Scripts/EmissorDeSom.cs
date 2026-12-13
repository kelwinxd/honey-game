using UnityEngine;

// Toca sons curtos a partir de um ponto da casa. Porta e Esconderijo usam este script.
[RequireComponent(typeof(AudioSource))]
public class EmissorDeSom : MonoBehaviour
{
    [SerializeField, Range(0f, 0.3f)] float variacaoDoTom = 0.08f;

    AudioSource fonte;

    public AudioClip UltimoSom { get; private set; }

    void Awake() => fonte = GetComponent<AudioSource>();

    public void Tocar(AudioClip som, float volume = 1f)
    {
        if (som == null) return; // som opcional: sem arquivo, fica em silêncio

        // Um tom um pouco diferente a cada vez, para não soar repetido.
        fonte.pitch = Random.Range(1f - variacaoDoTom, 1f + variacaoDoTom);
        fonte.PlayOneShot(som, volume);
        UltimoSom = som;
    }

    // Uma fala com palavras: sempre no tom gravado, e corta a anterior para ele não falar por cima de si mesmo.
    public void Falar(AudioClip fala)
    {
        if (fala == null) return;
        fonte.Stop();
        fonte.pitch = 1f;
        fonte.PlayOneShot(fala);
        UltimoSom = fala;
    }
}
