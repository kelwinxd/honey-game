using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.UI;

// A menina tem duas chances. Na primeira captura o Homem avisa, a tela escurece e ela acorda no quarto.
// Na segunda, o Homem chama a TelaFinal. O que ela já fez na casa (chaves, portas, pilhas) continua valendo.
public class SegundaChance : MonoBehaviour
{
    [SerializeField] Homem homem;
    [SerializeField] Esconder jogadora;
    [SerializeField] CanvasGroup escuro; // imagem preta que cobre a tela
    [SerializeField] Text legenda;

    [Header("A fala dele")]
    [SerializeField, TextArea] string frase =
        "\"Se eu ver você perambulando por aí de novo, já era. Entendeu, mocinha?\"";
    [SerializeField] EmissorDeSom boca;
    [SerializeField] AudioClip voz; // por enquanto um resmungo; troque aqui pela frase gravada
    [SerializeField] float segundosDaFala = 4.5f;

    [Header("Escurecer e acordar")]
    [SerializeField] float segundosEscurecendo = 0.8f;
    [SerializeField] float segundosNoEscuro = 1.2f;
    [SerializeField] float segundosClareando = 1.5f;

    Vector3 cama;
    Quaternion olhando;

    public bool JaFoiPega { get; private set; }
    public bool EmCena { get; private set; } // da captura até ela poder andar de novo

    void Awake()
    {
        // O lugar onde ela começa o jogo é o lugar onde ela acorda.
        cama = jogadora.transform.position;
        olhando = jogadora.transform.rotation;
        escuro.alpha = 0f;
        legenda.text = "";
    }

    public void Usar()
    {
        JaFoiPega = true;
        StartCoroutine(AvisarEAcordar());
    }

    // Uma corrotina é uma lista de passos com esperas no meio: lê-se de cima para baixo.
    IEnumerator AvisarEAcordar()
    {
        EmCena = true;
        Controles(false);

        legenda.text = frase;
        boca.Tocar(voz);
        yield return new WaitForSeconds(segundosDaFala);

        yield return Mudar(0f, 1f, segundosEscurecendo);
        legenda.text = "";
        // Com a tela preta ninguém vê os dois mudarem de lugar.
        jogadora.Acordar(cama, olhando);
        homem.VoltarAoComeco();
        yield return new WaitForSeconds(segundosNoEscuro);

        Controles(true);
        EmCena = false;
        yield return Mudar(1f, 0f, segundosClareando);
    }

    void Controles(bool ligados)
    {
        jogadora.GetComponent<Interacao>().enabled = ligados;
        jogadora.GetComponent<FirstPersonController>().enabled = ligados;
    }

    IEnumerator Mudar(float de, float ate, float segundos)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
        {
            escuro.alpha = Mathf.Lerp(de, ate, t);
            yield return null;
        }
        escuro.alpha = ate;
    }
}
