using UnityEngine;

// Passos, voz e goles do Homem. Só observa o que ele faz; não decide nada por ele.
[RequireComponent(typeof(Homem))]
public class SonsDoHomem : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] EmissorDeSom chao; // os passos saem daqui
    [SerializeField] EmissorDeSom boca; // a voz e os goles saem daqui

    [Header("Passos")]
    [SerializeField] Transform peEsquerdo;
    [SerializeField] Transform peDireito;
    [SerializeField] AudioClip[] passos;
    [SerializeField] float alturaErguido = 0.125f; // acima disto, o pé saiu do chão
    [SerializeField] float alturaPisando = 0.095f; // abaixo disto, pisou

    [Header("Voz")]
    [SerializeField] AudioClip[] resmungos;
    [SerializeField] AudioClip[] bravo;
    [SerializeField] Vector2 pausaPatrulhando = new Vector2(7f, 14f); // sorteia entre os dois valores
    [SerializeField] Vector2 pausaProcurando = new Vector2(4f, 7f);
    [SerializeField] Vector2 pausaPerseguindo = new Vector2(4f, 6f);

    [Header("Falas gravadas")]
    [SerializeField] AudioClip[] falasPatrulhando; // os "my honey"; revezam com os resmungos
    [SerializeField] AudioClip[] falasDeBarulho;   // ouviu alguma coisa
    [SerializeField] AudioClip[] falasAoVer;       // começou a perseguir
    [SerializeField] AudioClip[] falasAoPerder;    // perdeu a menina de vista
    [SerializeField] AudioClip[] falasDoUrso;      // encarando o ursinho

    [Header("Beber")]
    [SerializeField] AudioClip[] goles;
    [SerializeField] float[] segundosDosGoles = { 1.6f, 2f, 2.3f }; // momentos da animação

    [Header("Atrás de paredes")]
    [SerializeField] LayerMask bloqueiam = 1;
    [SerializeField] float tomLivre = 22000f;
    [SerializeField] float tomAbafado = 900f;

    Homem homem;
    AudioLowPassFilter[] filtros;
    Transform ouvido;
    bool esquerdoNoAr, direitoNoAr;
    EstadoDoHomem estadoAntes;
    bool investigavaAntes, encaravaAntes;
    float proximaFala;
    AudioClip[] reacao;  // o que aconteceu agora há pouco pede uma destas falas (null = nada)
    AudioClip ultimaFala;
    bool vezDaFala;      // na patrulha: um resmungo, uma fala, um resmungo...
    int golesDados;

    public int PassosDados { get; private set; }
    public bool Abafado { get; private set; }

    void Awake()
    {
        homem = GetComponent<Homem>();
        filtros = GetComponentsInChildren<AudioLowPassFilter>();
    }

    void Start()
    {
        ouvido = FindObjectOfType<AudioListener>().transform;
        proximaFala = Time.time + 3f;
    }

    // LateUpdate roda depois da animação: os pés já estão na posição deste frame.
    void LateUpdate()
    {
        Pisar(peEsquerdo, ref esquerdoNoAr);
        Pisar(peDireito, ref direitoNoAr);
        bool bebendo = Beber();
        Falar(bebendo);
        AbafarAtrasDeParede();
    }

    // "ref" deixa o método mudar a variável de fora: cada pé tem a sua.
    void Pisar(Transform pe, ref bool noAr)
    {
        float altura = pe.position.y - transform.position.y;
        if (altura > alturaErguido) noAr = true;
        else if (noAr && altura < alturaPisando)
        {
            noAr = false;
            PassosDados++;
            chao.Tocar(Sortear(passos, chao.UltimoSom));
        }
    }

    bool Beber()
    {
        AnimatorStateInfo animacao = animator.GetCurrentAnimatorStateInfo(0);
        if (!animacao.IsName("Beber"))
        {
            golesDados = 0;
            return false;
        }

        // normalizedTime vai de 0 a 1; vezes a duração, vira segundos.
        float segundos = animacao.normalizedTime * animacao.length;
        if (golesDados < segundosDosGoles.Length && segundos >= segundosDosGoles[golesDados])
        {
            golesDados++;
            boca.Tocar(Sortear(goles, boca.UltimoSom));
        }
        return true;
    }

    void Falar(bool bebendo)
    {
        Reagir();
        // De boca cheia ele não fala: espera terminar o gole.
        if (homem.Estado == EstadoDoHomem.Capturou || bebendo || Time.time < proximaFala) return;

        EstadoDoHomem estado = homem.Estado;
        Vector2 pausa = estado == EstadoDoHomem.Perseguindo ? pausaPerseguindo
                      : estado == EstadoDoHomem.Procurando ? pausaProcurando
                      : pausaPatrulhando;
        proximaFala = Time.time + Random.Range(pausa.x, pausa.y);

        if (reacao != null) Dizer(reacao);
        else if (estado == EstadoDoHomem.Patrulhando && vezDaFala) Dizer(falasPatrulhando);
        else
        {
            boca.Tocar(Sortear(estado == EstadoDoHomem.Perseguindo ? bravo : resmungos, boca.UltimoSom));
            vezDaFala = true;
        }
        reacao = null;
    }

    // Compara com o quadro anterior: só reage no momento em que algo muda.
    void Reagir()
    {
        EstadoDoHomem estado = homem.Estado;
        if (estado != estadoAntes)
        {
            reacao = null; // a reação antiga não vale mais
            if (estado == EstadoDoHomem.Perseguindo) Preparar(falasAoVer, 0f); // ele a viu: reage na hora
            else if (estadoAntes == EstadoDoHomem.Perseguindo && estado == EstadoDoHomem.Procurando) Preparar(falasAoPerder, 1f);
            else if (estadoAntes == EstadoDoHomem.Capturou) proximaFala = Time.time + 4f; // ela acabou de acordar
        }
        if (homem.Investigando && !investigavaAntes) Preparar(falasDeBarulho, 0.5f);
        if (homem.Encarando && !encaravaAntes) Preparar(falasDoUrso, 1f);

        estadoAntes = estado;
        investigavaAntes = homem.Investigando;
        encaravaAntes = homem.Encarando;
    }

    void Preparar(AudioClip[] falas, float espera)
    {
        reacao = falas;
        proximaFala = Time.time + espera;
    }

    void Dizer(AudioClip[] falas)
    {
        ultimaFala = Sortear(falas, ultimaFala);
        boca.Falar(ultimaFala);
        vezDaFala = false;
    }

    void AbafarAtrasDeParede()
    {
        // Ao pegar a menina, a voz soa limpa, mesmo com um móvel entre os dois.
        Abafado = homem.Estado != EstadoDoHomem.Capturou && Physics.Linecast(boca.transform.position, ouvido.position, bloqueiam, QueryTriggerInteraction.Ignore);

        // O filtro corta os sons agudos, como uma parede de verdade. A mudança é gradual.
        float alvo = Abafado ? tomAbafado : tomLivre;
        foreach (var filtro in filtros)
            filtro.cutoffFrequency = Mathf.Lerp(filtro.cutoffFrequency, alvo, 6f * Time.deltaTime);
    }

    // Escolhe um som ao acaso, sem repetir o anterior.
    static AudioClip Sortear(AudioClip[] sons, AudioClip anterior)
    {
        if (sons.Length == 0) return null;
        int i = Random.Range(0, sons.Length);
        if (sons[i] == anterior) i = (i + 1) % sons.Length;
        return sons[i];
    }
}
