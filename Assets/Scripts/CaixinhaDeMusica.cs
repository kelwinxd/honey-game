using System.Collections;
using UnityEngine;

// Dar corda toca a música inteira. Só quando ela acaba a gaveta da chave se abre:
// a menina precisa esperar perto do barulho.
public class CaixinhaDeMusica : MonoBehaviour, IInteragivel
{
    [SerializeField] AudioSource som;
    [SerializeField] Transform tampa;
    [SerializeField] Transform bailarina;
    [SerializeField] Transform gaveta;
    [SerializeField] float anguloDaTampa = -100f;
    [SerializeField] Vector3 gavetaAberta = new Vector3(-0.14f, 0f, 0f);
    [SerializeField] float voltasPorSegundo = 0.4f;

    // Vai servir para acalmar as entidades e atrair o Homem nas próximas etapas.
    public bool Tocando { get; private set; }
    public bool GavetaAberta { get; private set; }
    public float Duracao => som.clip.length;

    public string Acao => Tocando ? "" : "dar corda na caixinha";

    public void Interagir(Interacao jogador)
    {
        if (!Tocando) StartCoroutine(Tocar());
    }

    IEnumerator Tocar()
    {
        Tocando = true;
        som.Play();

        for (float t = 0f; t < Duracao; t += Time.deltaTime)
        {
            // A tampa abre no primeiro segundo e fecha no último.
            float abertura = Mathf.Clamp01(Mathf.Min(t, Duracao - t));
            tampa.localRotation = Quaternion.Euler(0f, 0f, anguloDaTampa * abertura);
            bailarina.Rotate(0f, 360f * voltasPorSegundo * Time.deltaTime, 0f);
            yield return null;
        }
        tampa.localRotation = Quaternion.identity;
        Tocando = false;

        if (!GavetaAberta) yield return AbrirGaveta();
    }

    IEnumerator AbrirGaveta()
    {
        GavetaAberta = true;
        Vector3 inicio = gaveta.localPosition;
        Vector3 fim = inicio + gavetaAberta;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            gaveta.localPosition = Vector3.Lerp(inicio, fim, t);
            yield return null;
        }
        gaveta.localPosition = fim;
    }
}
