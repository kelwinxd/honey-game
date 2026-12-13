using System.Collections;
using UnityEngine;

// A parte visível da lanterna: a mão da menina, o modelo, o botão, o brilho e a luz.
// Quem decide se ela está ligada e quanta pilha tem é o script Lanterna.
public class LanternaNaMao : MonoBehaviour
{
    [SerializeField] Lanterna lanterna;
    [SerializeField] Esconder esconder;
    [SerializeField] GameObject modelo;
    [SerializeField] Animator animator;
    [SerializeField] Transform brilho; // o tamanho dele é a força da luz: 1 = acesa, 0 = apagada
    [SerializeField] Light luz;

    [Header("Mão")]
    [SerializeField] Animator mao;
    [SerializeField] float lanternaAparece = 0.6f; // segundos depois de começar a pegar
    [SerializeField] float fimDePegar = 1f;
    [SerializeField] float polegarAperta = 0.2f; // segundos depois de começar a apertar
    [SerializeField] float fimDeApertar = 0.5f;

    [Header("Botão")]
    [SerializeField] Transform botao;
    [SerializeField] float cursoDoBotao = 0.0058f; // quanto ele desliza ao ligar, em metros

    [Header("Som do botão")]
    [SerializeField] EmissorDeSom som;
    [SerializeField] AudioClip somDeLigar;
    [SerializeField] AudioClip somDeDesligar;

    [Header("Peças que brilham")]
    [SerializeField] Color cor = new Color(1f, 0.66f, 0.32f);
    [SerializeField] Renderer lampadinha;
    [SerializeField] Renderer refletor;
    [SerializeField] Renderer lente;
    [SerializeField] float forcaDaLampadinha = 6f;
    [SerializeField] float forcaDoRefletor = 1.5f;
    [SerializeField] float forcaDaLente = 0.3f;

    [Header("Perto de paredes")]
    [SerializeField] float folga = 0.18f; // do pulso até um pouco à frente da lente
    [SerializeField] float distanciaPlena = 1.2f; // mais perto que isto, a luz enfraquece
    [SerializeField] LayerMask bloqueiam = 1;
    [SerializeField] LayerMask vaos = 1 << 2; // o vão embaixo da mesa: a toalha não tem colisor

    static readonly int CorDaEmissao = Shader.PropertyToID("_EmissionColor");

    MaterialPropertyBlock bloco;
    Vector3 naMao, botaoDesligado;
    float intensidadeCheia;
    bool pronta, apertando, acesa; // acesa: o que se vê, que muda só quando o polegar aperta

    public float Brilho => Mathf.Max(0f, brilho.localScale.x);

    void Awake()
    {
        bloco = new MaterialPropertyBlock();
        naMao = mao.transform.localPosition;
        botaoDesligado = botao.localPosition;
        intensidadeCheia = luz.intensity;
        luz.enabled = false;
        modelo.SetActive(false);
        mao.gameObject.SetActive(false); // ela ainda não achou a lanterna
    }

    // LateUpdate roda depois do Animator: o brilho já é o deste frame.
    void LateUpdate()
    {
        if (!lanterna.TemLanterna) return;
        if (!mao.gameObject.activeSelf) StartCoroutine(Pegar());
        RecuarPertoDaParede();
        if (!modelo.activeSelf) return;

        if (lanterna.Carga <= 0f) acesa = false; // a pilha acabou: apaga sem apertar nada
        else if (pronta && !apertando && acesa != lanterna.Ligada) StartCoroutine(Apertar());

        animator.SetBool("Ligada", acesa);
        animator.SetBool("Fraca", lanterna.PilhaFraca);

        Vector3 alvo = botaoDesligado + Vector3.forward * (acesa ? cursoDoBotao : 0f);
        botao.localPosition = Vector3.MoveTowards(botao.localPosition, alvo, 0.05f * Time.deltaTime);

        luz.intensity = intensidadeCheia * Brilho * ForcaDePerto();
        luz.enabled = Brilho > 0.01f;
        Brilhar(lampadinha, forcaDaLampadinha);
        Brilhar(refletor, forcaDoRefletor);
        Brilhar(lente, forcaDaLente);
    }

    // A mão aparece já tocando a animação de pegar, e a lanterna surge no meio dela.
    IEnumerator Pegar()
    {
        mao.gameObject.SetActive(true);
        yield return new WaitForSeconds(lanternaAparece);
        modelo.SetActive(true);
        yield return new WaitForSeconds(fimDePegar - lanternaAparece);
        pronta = true;
    }

    IEnumerator Apertar()
    {
        apertando = true;
        mao.SetTrigger("Apertar");
        yield return new WaitForSeconds(polegarAperta);
        acesa = lanterna.Ligada;
        som.Tocar(acesa ? somDeLigar : somDeDesligar); // o tique, junto com o botão e a luz
        yield return new WaitForSeconds(fimDeApertar - polegarAperta);
        apertando = false;
    }

    void Brilhar(Renderer peca, float forca)
    {
        bloco.SetVector(CorDaEmissao, cor * (forca * Brilho));
        peca.SetPropertyBlock(bloco);
    }

    // A luz fica muito mais forte de perto: sem este desconto, a parede vira uma mancha branca.
    float ForcaDePerto()
    {
        var raio = new Ray(luz.transform.position, luz.transform.forward);
        float distancia = distanciaPlena;
        if (Physics.Raycast(raio, out RaycastHit alvo, distancia, bloqueiam, QueryTriggerInteraction.Ignore))
            distancia = alvo.distance;

        // Nesta camada também há proteções invisíveis na escada: só contam os vãos de esconderijos.
        if (Physics.Raycast(raio, out alvo, distancia, vaos, QueryTriggerInteraction.Ignore)
            && alvo.collider.GetComponentInParent<Esconderijo>() != null)
            distancia = alvo.distance;

        float proximidade = distancia / distanciaPlena; // 0 = encostada, 1 = longe
        return Mathf.Max(0.01f, proximidade * proximidade);
    }

    // Sem isto, a ponta da lanterna entraria na parede e a luz sumiria. A lanterna vai junto com a mão.
    void RecuarPertoDaParede()
    {
        Vector3 alvo = naMao;
        Transform olhos = transform;
        if (Physics.SphereCast(olhos.position, 0.05f, olhos.forward, out RaycastHit parede, naMao.z + folga,
                               bloqueiam, QueryTriggerInteraction.Ignore))
            alvo.z = Mathf.Max(0f, parede.distance - folga);
        if (esconder.RecuoDasMaos != Vector3.zero) alvo = naMao + esconder.RecuoDasMaos; // dentro do armário

        mao.transform.localPosition = Vector3.Lerp(mao.transform.localPosition, alvo, 15f * Time.deltaTime);
    }
}
