using System.Collections;
using StarterAssets;
using UnityEngine;

// Um bilhete da mãe. A menina pega, lê e guarda; o jogo fica pausado enquanto isso.
// Depois ele volta para o lugar, e dá para reler.
public class Bilhete : MonoBehaviour, IInteragivel
{
    [SerializeField] GameObject papel; // a folha que aparece no lugar; a que vai para a mão é uma cópia
    [SerializeField] Color luzAoLer = new Color(0.62f, 0.57f, 0.5f); // a folha clareia na mão dela
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip somDoPapel;

    Interacao leitora;
    bool pausado;

    public bool Lendo { get; private set; } // com a folha aberta diante dos olhos
    public bool Lido { get; private set; }  // já leu pelo menos uma vez (vai contar para o final verdadeiro)
    public string Acao => Lendo ? "guardar o bilhete" : "ler o bilhete";

    // Este som é o único que toca com o jogo pausado.
    void Awake() => emissor.GetComponent<AudioSource>().ignoreListenerPause = true;

    // Se a cena fechar no meio da leitura, o jogo não pode continuar congelado.
    void OnDisable() => Pausar(false);

    public void Interagir(Interacao jogador)
    {
        if (Lendo) { StartCoroutine(Guardar()); return; }
        if (pausado) return; // ainda pegando ou guardando

        var mao = jogador.GetComponent<MaoEsquerda>();
        if (!mao.Livre)
        {
            jogador.Avisar("Preciso da mão livre para ler");
            return;
        }
        leitora = jogador;
        StartCoroutine(Pegar(mao));
    }

    IEnumerator Pegar(MaoEsquerda mao)
    {
        Pausar(true);
        emissor.Tocar(somDoPapel);
        yield return mao.PegarPapel(papel, luzAoLer.linear); // espera a animação inteira da mão
        Lendo = Lido = true;
        leitora.AlvoFixo = this; // para onde quer que ela olhe, a tecla E guarda
        leitora.Travada = false;
    }

    IEnumerator Guardar()
    {
        Lendo = false;
        leitora.AlvoFixo = null;
        leitora.Travada = true;
        emissor.Tocar(somDoPapel);
        yield return leitora.GetComponent<MaoEsquerda>().GuardarPapel();
        papel.SetActive(true);
        Pausar(false);
    }

    void Pausar(bool sim)
    {
        if (pausado == sim) return;
        pausado = sim;
        Time.timeScale = sim ? 0f : 1f; // o relógio do jogo para: Homem, física e animações
        AudioListener.pause = sim;      // os sons não seguem esse relógio, então param à parte
        if (leitora == null) return;

        leitora.Travada = sim;
        leitora.GetComponent<FirstPersonController>().enabled = !sim; // senão o mouse giraria a câmera
        leitora.GetComponent<StarterAssetsInputs>().jump = false;
    }
}
