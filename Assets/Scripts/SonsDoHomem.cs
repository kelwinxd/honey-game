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
    float proximaFala;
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
        EstadoDoHomem estado = homem.Estado;
        bool mudou = estado != estadoAntes;
        estadoAntes = estado;

        if (estado == EstadoDoHomem.Capturou) return;
        if (mudou && estado == EstadoDoHomem.Perseguindo) proximaFala = 0f; // ele a viu: reage na hora
        if (Time.time < proximaFala) return;

        Vector2 pausa = estado == EstadoDoHomem.Perseguindo ? pausaPerseguindo
                      : estado == EstadoDoHomem.Procurando ? pausaProcurando
                      : pausaPatrulhando;
        proximaFala = Time.time + Random.Range(pausa.x, pausa.y);

        // De boca cheia ele não fala: espera a próxima vez.
        if (!bebendo) boca.Tocar(Sortear(estado == EstadoDoHomem.Perseguindo ? bravo : resmungos, boca.UltimoSom));
    }

    void AbafarAtrasDeParede()
    {
        Abafado = Physics.Linecast(boca.transform.position, ouvido.position, bloqueiam, QueryTriggerInteraction.Ignore);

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
