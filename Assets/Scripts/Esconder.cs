using System.Collections;
using StarterAssets;
using UnityEngine;

// Fica na jogadora. Leva a câmera para dentro do esconderijo e de volta.
public class Esconder : MonoBehaviour
{
    [SerializeField] Transform olhos;
    [SerializeField] Collider corpo; // cápsula visual, que também tem colisor
    [SerializeField] float segundos = 0.6f;

    Interacao interacao;
    FirstPersonController controle;
    CharacterController controller;
    StarterAssetsInputs entrada;

    Esconderijo lugar;
    bool movendo;
    float giro, inclinacao;

    // De onde ela veio, para voltar exatamente ao mesmo ponto.
    Vector3 posicaoAntes;
    Quaternion rotacaoAntes, olharAntes;

    // O Homem consulta estes valores.
    public bool Escondida => lugar != null && !movendo;
    public Esconderijo Lugar => lugar;

    // As duas mãos consultam: vale desde que ela começa a entrar até acabar de sair.
    public Vector3 RecuoDasMaos => lugar != null && lugar.MaosJuntoAoCorpo ? new Vector3(0f, -0.3f, -0.3f) : Vector3.zero;

    public Vector3 PontoDeEntrada => posicaoAntes; // onde ela estava ao entrar no esconderijo
    public Vector3 Olhos => olhos.position;
    public Transform PontoDosOlhos => olhos;

    void Awake()
    {
        interacao = GetComponent<Interacao>();
        controle = GetComponent<FirstPersonController>();
        controller = GetComponent<CharacterController>();
        entrada = GetComponent<StarterAssetsInputs>();
    }

    void LateUpdate()
    {
        if (!Escondida) return;

        // Olhar em volta, mas com limite: ela está num lugar apertado.
        giro = Mathf.Clamp(giro + entrada.look.x * controle.RotationSpeed, -lugar.GiroMaximo, lugar.GiroMaximo);
        inclinacao = Mathf.Clamp(inclinacao + entrada.look.y * controle.RotationSpeed,
                                 -lugar.InclinacaoMaxima, lugar.InclinacaoMaxima);
        olhos.rotation = lugar.OlhosEscondidos.rotation * Quaternion.Euler(inclinacao, giro, 0f);
    }

    public void Entrar(Esconderijo novo)
    {
        if (movendo || lugar != null) return;

        posicaoAntes = transform.position;
        rotacaoAntes = transform.rotation;
        olharAntes = olhos.localRotation;

        Controlar(false);
        lugar = novo;
        lugar.Ocupado = true;
        giro = inclinacao = 0f;

        // Os olhos ficam acima dos pés: desconta essa altura para acertar a câmera.
        Transform alvo = lugar.OlhosEscondidos;
        Quaternion corpoFim = Quaternion.Euler(0f, alvo.eulerAngles.y, 0f);
        Vector3 fim = alvo.position - corpoFim * olhos.localPosition;
        StartCoroutine(Mover(fim, corpoFim, Quaternion.Inverse(corpoFim) * alvo.rotation, false));
    }

    // Vira a câmera aos poucos para um ponto (usado quando o Homem a pega).
    public void OlharPara(Vector3 ponto, float quanto)
    {
        olhos.rotation = Quaternion.Slerp(olhos.rotation, Quaternion.LookRotation(ponto - olhos.position), quanto);
    }

    // O Homem a pegou: para tudo, até uma passagem para dentro ou para fora do esconderijo.
    public void SerPega()
    {
        if (lugar == null) olharAntes = olhos.localRotation;
        StopAllCoroutines();
        enabled = false;
    }

    // Ela acorda em outro lugar. Se estava num esconderijo, ele fica livre e fechado.
    public void Acordar(Vector3 posicao, Quaternion rotacao)
    {
        if (lugar != null)
        {
            lugar.AbrirFolhas(0f);
            lugar.Ocupado = false;
            lugar = null;
        }
        movendo = false;
        interacao.AlvoFixo = null;
        interacao.Travada = false;

        controller.enabled = false; // ligado, ele a puxaria de volta ao lugar antigo
        transform.SetPositionAndRotation(posicao, rotacao);
        olhos.localRotation = olharAntes;
        Controlar(true);
        enabled = true;
    }

    public void Sair()
    {
        if (!Escondida) return;
        StartCoroutine(Mover(posicaoAntes, rotacaoAntes, olharAntes, true));
    }

    IEnumerator Mover(Vector3 posicao, Quaternion rotacao, Quaternion olhar, bool saindo)
    {
        movendo = true;
        interacao.Travada = true;
        Vector3 p = transform.position;
        Quaternion r = transform.rotation, o = olhos.localRotation;
        lugar.ComecarPassagem();

        for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
        {
            float s = Mathf.SmoothStep(0f, 1f, t);
            transform.SetPositionAndRotation(Vector3.Lerp(p, posicao, s), Quaternion.Slerp(r, rotacao, s));
            olhos.localRotation = Quaternion.Slerp(o, olhar, s);

            // Seno de 0 a 180 graus: sobe e desce. As portas abrem e fecham na passagem.
            lugar.AbrirFolhas(Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        transform.SetPositionAndRotation(posicao, rotacao);
        olhos.localRotation = olhar;
        lugar.AbrirFolhas(0f);
        lugar.TerminarPassagem();

        if (saindo)
        {
            lugar.Ocupado = false;
            lugar = null;
            Controlar(true);
        }
        interacao.AlvoFixo = lugar; // escondida, a tecla E sempre serve para sair
        interacao.Travada = false;
        movendo = false;
    }

    void Controlar(bool ligado)
    {
        controller.enabled = ligado;
        controle.enabled = ligado;
        corpo.enabled = ligado;
        entrada.jump = false; // esquece um pulo apertado lá dentro
    }
}
