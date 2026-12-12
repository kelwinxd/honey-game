using System.Collections;
using UnityEngine;

// Janela de guilhotina: a folha de baixo sobe e desce. A animação mexe na folha e no trinco;
// este script decide quando ela toca. Uma barreira invisível impede a menina de passar.
public class Janela : MonoBehaviour, IInteragivel
{
    [SerializeField] Animator folhas;
    [SerializeField] Transform puxador; // fica preso à folha, então sobe e desce com ela
    [SerializeField] float ritmo = 1.3f; // 1 = velocidade original; os sons foram feitos para 1,3

    [Header("Sons")]
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip somAbrir;
    [SerializeField] AudioClip somFechar;

    bool movendo;

    public bool Aberta { get; private set; }
    public string Acao => movendo ? "" : Aberta ? "fechar a janela" : "abrir a janela";

    void Awake() => folhas.enabled = false; // parada, ela não precisa gastar processamento

    public void Interagir(Interacao jogador)
    {
        if (!movendo) StartCoroutine(Mover(jogador));
    }

    IEnumerator Mover(Interacao jogador)
    {
        movendo = true;
        float espera = EsperaDaMao(jogador);
        if (espera > 0f) yield return new WaitForSeconds(espera);

        Aberta = !Aberta;
        folhas.enabled = true;
        folhas.speed = ritmo;
        folhas.Play(Aberta ? "Abrir" : "Fechar", 0, 0f);
        folhas.Update(0f); // faz a troca agora, para ler a duração do clipe certo
        emissor.Tocar(Aberta ? somAbrir : somFechar);

        // O comprimento já vem dividido pelo ritmo. A sobra garante que ele chegou ao último quadro.
        yield return new WaitForSeconds(folhas.GetCurrentAnimatorStateInfo(0).length + 0.05f);
        folhas.enabled = false;
        movendo = false;
    }

    // Quantos segundos faltam para a mão mexer na janela (0 = sem animação da mão).
    float EsperaDaMao(Interacao jogador)
    {
        var mao = jogador != null ? jogador.GetComponent<MaoEsquerda>() : null;
        if (mao == null) return 0f;
        return Aberta ? mao.FecharJanela(puxador.position, ritmo) : mao.AbrirJanela(puxador.position, ritmo);
    }
}
