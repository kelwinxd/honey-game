using UnityEngine;

// A parte visível da lanterna: modelo na mão, botão, brilho e luz.
// Quem decide se ela está ligada e quanta pilha tem é o script Lanterna.
public class LanternaNaMao : MonoBehaviour
{
    [SerializeField] Lanterna lanterna;
    [SerializeField] GameObject modelo;
    [SerializeField] Animator animator;
    [SerializeField] Transform brilho; // o tamanho dele é a força da luz: 1 = acesa, 0 = apagada
    [SerializeField] Light luz;

    [Header("Botão")]
    [SerializeField] Transform botao;
    [SerializeField] float cursoDoBotao = 0.0058f; // quanto ele desliza ao ligar, em metros

    [Header("Peças que brilham")]
    [SerializeField] Color cor = new Color(1f, 0.66f, 0.32f);
    [SerializeField] Renderer lampadinha;
    [SerializeField] Renderer refletor;
    [SerializeField] Renderer lente;
    [SerializeField] float forcaDaLampadinha = 6f;
    [SerializeField] float forcaDoRefletor = 1.5f;
    [SerializeField] float forcaDaLente = 0.3f;

    [Header("Perto de paredes")]
    [SerializeField] float folga = 0.13f; // da origem do modelo até um pouco à frente da lente
    [SerializeField] float distanciaPlena = 1.2f; // mais perto que isto, a luz enfraquece
    [SerializeField] LayerMask bloqueiam = 1;

    static readonly int CorDaEmissao = Shader.PropertyToID("_EmissionColor");

    MaterialPropertyBlock bloco;
    Vector3 naMao, botaoDesligado;
    float intensidadeCheia;

    public float Brilho => Mathf.Max(0f, brilho.localScale.x);

    void Awake()
    {
        bloco = new MaterialPropertyBlock();
        naMao = modelo.transform.localPosition;
        botaoDesligado = botao.localPosition;
        intensidadeCheia = luz.intensity;
        luz.enabled = false;
        modelo.SetActive(false); // ela ainda não achou a lanterna
    }

    // LateUpdate roda depois do Animator: o brilho já é o deste frame.
    void LateUpdate()
    {
        if (!lanterna.TemLanterna) return;
        if (!modelo.activeSelf) modelo.SetActive(true);

        animator.SetBool("Ligada", lanterna.Ligada);
        animator.SetBool("Fraca", lanterna.PilhaFraca);

        Vector3 alvo = botaoDesligado + Vector3.forward * (lanterna.Ligada ? cursoDoBotao : 0f);
        botao.localPosition = Vector3.MoveTowards(botao.localPosition, alvo, 0.05f * Time.deltaTime);

        luz.intensity = intensidadeCheia * Brilho * ForcaDePerto();
        luz.enabled = Brilho > 0.01f;
        Brilhar(lampadinha, forcaDaLampadinha);
        Brilhar(refletor, forcaDoRefletor);
        Brilhar(lente, forcaDaLente);

        RecuarPertoDaParede();
    }

    void Brilhar(Renderer peca, float forca)
    {
        bloco.SetVector(CorDaEmissao, cor * (forca * Brilho));
        peca.SetPropertyBlock(bloco);
    }

    // A luz fica muito mais forte de perto: sem este desconto, a parede vira uma mancha branca.
    float ForcaDePerto()
    {
        if (!Physics.Raycast(luz.transform.position, luz.transform.forward, out RaycastHit alvo, distanciaPlena,
                             bloqueiam, QueryTriggerInteraction.Ignore)) return 1f;
        float proximidade = alvo.distance / distanciaPlena; // 0 = encostada, 1 = longe
        return Mathf.Max(0.01f, proximidade * proximidade);
    }

    // Sem isto, a ponta da lanterna entraria na parede e a luz sumiria.
    void RecuarPertoDaParede()
    {
        Vector3 alvo = naMao;
        Transform olhos = transform;
        if (Physics.SphereCast(olhos.position, 0.05f, olhos.forward, out RaycastHit parede, naMao.z + folga,
                               bloqueiam, QueryTriggerInteraction.Ignore))
            alvo.z = Mathf.Max(0f, parede.distance - folga);

        modelo.transform.localPosition = Vector3.Lerp(modelo.transform.localPosition, alvo, 15f * Time.deltaTime);
    }
}
