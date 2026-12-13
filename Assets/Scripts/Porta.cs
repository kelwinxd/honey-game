using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Fica no objeto da dobradiça. Girar a dobradiça gira a folha da porta junto.
public class Porta : MonoBehaviour, IInteragivel
{
    [SerializeField] string nome = "a porta";
    [SerializeField] bool trancada;
    [SerializeField] TipoDeItem chave = TipoDeItem.ChaveDoPortaozinho;
    [SerializeField] Tranca[] trancas; // só na porta da frente: enquanto faltar uma, ela não abre
    [SerializeField] float anguloAberta = 90f;
    [SerializeField] float segundos = 0.7f;
    [SerializeField] BoxCollider folha;
    [SerializeField] Transform macaneta; // onde a mão da menina pega
    [SerializeField] NavMeshObstacle obstaculo; // aberta, o Homem dá a volta na folha
    [SerializeField] LayerMask camadaDaJogadora = 1 << 8;

    [Header("Sons")]
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip somAbrir;
    [SerializeField] AudioClip somFechar;
    [SerializeField] AudioClip somTrancada;
    [SerializeField] AudioClip somDestrancar; // a chave girando; só nas portas com chave

    bool movendo;
    bool girarChave; // acabou de usar a chave: ela gira antes de a porta abrir

    public bool Aberta { get; private set; }
    public bool Trancada => trancada || TrancasFechadas > 0;
    int TrancasFechadas
    {
        get
        {
            int n = 0;
            foreach (var t in trancas) if (!t.Aberta) n++;
            return n;
        }
    }

    public string Acao => movendo ? "" : (Aberta ? "fechar " : "abrir ") + nome;

    public void Interagir(Interacao jogador)
    {
        if (movendo) return;
        if (Trancada && !Destrancar(jogador)) return;
        StartCoroutine(AbrirComAMao(jogador));
    }

    // Ao abrir, espera a mão chegar à maçaneta. Ao fechar, a porta gira na hora.
    IEnumerator AbrirComAMao(Interacao jogador)
    {
        movendo = true;
        float espera = Aberta ? 0f : EsperaDaMao(jogador, false);
        if (espera > 0f) yield return new WaitForSeconds(espera);
        if (girarChave && somDestrancar != null)
        {
            TocarSom(somDestrancar);
            yield return new WaitForSeconds(somDestrancar.length * 0.8f);
        }
        girarChave = false;
        yield return Girar();
    }

    float EsperaDaMao(Interacao jogador, bool presa)
    {
        var mao = jogador != null ? jogador.GetComponent<MaoEsquerda>() : null;
        if (mao == null || macaneta == null) return 0f;
        return presa ? mao.ForcarMacaneta(macaneta.position) : mao.AbrirMacaneta(macaneta.position);
    }

    // O Homem usa este: só abre, nunca fecha.
    public void Abrir()
    {
        if (!movendo && !Trancada && !Aberta) StartCoroutine(Girar());
    }

    bool Destrancar(Interacao jogador)
    {
        if (jogador == null) return false;
        int faltam = TrancasFechadas;
        if (faltam > 0)
        {
            StartCoroutine(SomDeTrancada(EsperaDaMao(jogador, true)));
            jogador.Avisar(faltam == 1 ? "Ainda falta uma tranca" : $"Trancada. Faltam {faltam} trancas");
            return false;
        }
        if (!jogador.GetComponent<Inventario>().Tem(chave))
        {
            StartCoroutine(SomDeTrancada(EsperaDaMao(jogador, true)));
            jogador.Avisar("Está trancado. A chave deve estar em algum lugar aqui em cima");
            return false;
        }
        trancada = false;
        girarChave = true;
        return true;
    }

    IEnumerator Girar()
    {
        movendo = true;
        Aberta = !Aberta;
        if (Aberta) TocarSom(somAbrir); // o trinco faz barulho no começo

        // Sem colisão durante o giro, para a porta não empurrar nem prender a menina.
        folha.enabled = false;
        if (obstaculo != null) obstaculo.enabled = false;

        Quaternion inicio = transform.localRotation;
        Quaternion fim = Quaternion.Euler(0f, Aberta ? anguloAberta : 0f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
        {
            // SmoothStep começa e termina devagar; Slerp gira entre as duas rotações.
            transform.localRotation = Quaternion.Slerp(inicio, fim, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.localRotation = fim;
        if (obstaculo != null) obstaculo.enabled = Aberta;
        if (!Aberta) TocarSom(somFechar); // a batida só acontece quando a folha encosta

        // Só volta a ser sólida quando a menina sair de dentro dela.
        while (JogadoraNoCaminho()) yield return null;
        folha.enabled = true;
        movendo = false;
    }

    IEnumerator SomDeTrancada(float espera)
    {
        if (espera > 0f) yield return new WaitForSeconds(espera);
        TocarSom(somTrancada);
    }

    void TocarSom(AudioClip som)
    {
        if (emissor != null) emissor.Tocar(som);
    }

    bool JogadoraNoCaminho()
    {
        Transform f = folha.transform;
        Vector3 metade = Vector3.Scale(folha.size, f.lossyScale) / 2f;
        return Physics.CheckBox(f.TransformPoint(folha.center), metade, f.rotation, camadaDaJogadora);
    }
}
