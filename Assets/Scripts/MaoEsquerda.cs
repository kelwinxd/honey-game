using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// A mão esquerda da menina: abre maçanetas e janelas, pega coisas pequenas, lê bilhetes e segura o ursinho.
// Só aparece enquanto está fazendo alguma coisa. Com o ursinho, ela está ocupada:
// portas, janelas e itens funcionam do mesmo jeito, só que sem a animação.
public class MaoEsquerda : MonoBehaviour
{
    [SerializeField] Transform olhos;   // a câmera
    [SerializeField] Animator mao;
    [SerializeField] Transform encaixeUrso;
    [SerializeField] Transform encaixeItem;

    [Header("Portas")]
    [SerializeField] float ritmoDaPorta = 1.8f; // 1 = velocidade original da animação
    [SerializeField] Vector3 macanetaNoClipe = new Vector3(-0.05f, -0.09f, 0.5f); // vista da câmera
    [SerializeField] Vector2 ajusteMaximo = new Vector2(0.15f, 0.06f); // mais que isto mostra o corte do braço

    [Header("Janelas")]
    [SerializeField] Vector3 puxadorAoAbrir = new Vector3(-0.04f, -0.1f, 0.51f);
    [SerializeField] Vector3 puxadorAoFechar = new Vector3(-0.04f, 0.03f, 0.51f);

    [Header("Jogar o ursinho")]
    [SerializeField] InputAction jogar = new InputAction("Jogar", InputActionType.Button, "<Mouse>/leftButton");
    [SerializeField] float paraFrente = 6f; // metros por segundo
    [SerializeField] float paraCima = 2f;

    Esconder esconder;
    Vector3 lugarDaMao, ajusteAtual, recuo;
    Transform papel; // o bilhete que ela está lendo
    bool ocupada, estavaPreso;

    public Ursinho Urso { get; private set; } // null = não está segurando
    public bool Livre => !ocupada && Urso == null;

    void Awake()
    {
        esconder = GetComponent<Esconder>();
        lugarDaMao = mao.transform.localPosition;
        mao.gameObject.SetActive(false);
    }

    void OnEnable() => jogar.Enable();
    void OnDisable() => jogar.Disable();

    void Update()
    {
        // O clique que prende o cursor de volta ao jogo não pode jogar o ursinho.
        bool preso = Cursor.lockState == CursorLockMode.Locked;
        if (jogar.WasPressedThisFrame() && preso && estavaPreso) Jogar();
        estavaPreso = preso;
    }

    // No armário, ela abraça o ursinho junto ao corpo: esticado, ele atravessaria a porta.
    void LateUpdate()
    {
        recuo = Vector3.Lerp(recuo, esconder.RecuoDasMaos, 15f * Time.deltaTime);
        mao.transform.localPosition = lugarDaMao + ajusteAtual + recuo;
    }

    // ---------- Portas e janelas ----------

    // Devolvem quantos segundos faltam para a mão mexer na coisa (0 = sem animação).
    public float AbrirMacaneta(Vector3 macaneta) =>
        Alcancar("AbrirMacaneta", macaneta, macanetaNoClipe, ritmoDaPorta, 20f, 38f);
    public float ForcarMacaneta(Vector3 macaneta) =>
        Alcancar("MacanetaTrancada", macaneta, macanetaNoClipe, ritmoDaPorta, 14f, 34f);

    // A janela toca no mesmo ritmo que a mão, para as duas andarem juntas.
    public float AbrirJanela(Vector3 puxador, float ritmo) =>
        Alcancar("AbrirJanela", puxador, puxadorAoAbrir, ritmo, 4f, 35f);
    public float FecharJanela(Vector3 puxador, float ritmo) =>
        Alcancar("FecharJanela", puxador, puxadorAoFechar, ritmo, 8f, 31f, 0f); // o braço já está no alto

    // noClipe: onde a mão segura na animação, visto da câmera. quadro: quando a coisa começa a mexer.
    float Alcancar(string clipe, Vector3 coisa, Vector3 noClipe, float ritmo, float quadro, float total,
                   float subirAte = 1f)
    {
        if (!Livre) return 0f;

        // A animação é sempre igual, a 50 cm dos olhos. Acha o ponto dessa distância que, na tela,
        // cobre a coisa, e desloca a mão até lá (sem exagerar).
        // Pelo suporte da mão, e não pela câmera: no Outro Lado ele está virado, e a conta continua certa.
        Vector3 vista = mao.transform.parent.InverseTransformPoint(coisa);
        Vector3 naTela = vista * (noClipe.z / Mathf.Max(vista.z, 0.1f));
        Vector3 falta = naTela - noClipe;
        Vector3 ajuste = new Vector3(Limitar(falta.x, ajusteMaximo.x), Mathf.Min(Limitar(falta.y, ajusteMaximo.y), subirAte), 0f);
        Mostrar(clipe, ritmo, ajuste);
        StartCoroutine(GuardarDepois(Segundos(total) / ritmo));
        return Segundos(quadro) / ritmo;
    }

    static float Limitar(float valor, float maximo) => Mathf.Clamp(valor, -maximo, maximo);

    // ---------- Itens pequenos ----------

    // Recebe uma cópia só visual do item: o de verdade já foi para o inventário.
    public void PegarItem(GameObject item)
    {
        if (Livre) StartCoroutine(LevarItem(Copiar(item)));
    }

    static Transform Copiar(GameObject item)
    {
        var copia = Instantiate(item, item.transform.position, item.transform.rotation);
        copia.transform.localScale = item.transform.lossyScale;
        foreach (var c in copia.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var s in copia.GetComponentsInChildren<MonoBehaviour>()) s.enabled = false;
        return copia.transform;
    }

    IEnumerator LevarItem(Transform item)
    {
        Mostrar("PegarItem", 1f, Vector3.zero);
        yield return new WaitForSeconds(Segundos(9));
        yield return Deslizar(item, encaixeItem, Segundos(4));
        yield return new WaitForSeconds(Segundos(17));
        Destroy(item.gameObject);
        Guardar();
    }

    // ---------- Bilhetes ----------

    // Aqui o jogo está pausado: tudo usa o tempo real (Realtime), que não para.
    // luz: quanto a folha clareia na mão, para dar para ler no escuro.
    public IEnumerator PegarPapel(GameObject original, Color luz)
    {
        papel = Copiar(original);
        original.SetActive(false);
        Mostrar("PegarBilhete", 1f, Vector3.zero, true);
        yield return new WaitForSecondsRealtime(Segundos(9));
        yield return Deslizar(papel, encaixeItem, Segundos(3), true);
        yield return Clarear(papel.GetComponentInChildren<Renderer>(), luz, Segundos(18));
        Mostrar("LerBilhete", 1f, Vector3.zero, true); // repete até ela guardar
    }

    static IEnumerator Clarear(Renderer folha, Color luz, float segundos)
    {
        // O bloco muda a cor só desta folha, sem mexer no material que as outras usam.
        var bloco = new MaterialPropertyBlock();
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / segundos)
        {
            bloco.SetColor("_EmissionColor", luz * t);
            folha.SetPropertyBlock(bloco);
            yield return null;
        }
        bloco.SetColor("_EmissionColor", luz);
        folha.SetPropertyBlock(bloco);
    }

    public IEnumerator GuardarPapel()
    {
        Mostrar("GuardarBilhete", 1f, Vector3.zero, true);
        yield return new WaitForSecondsRealtime(Segundos(20));
        Destroy(papel.gameObject);
        Guardar();
    }

    // ---------- Ursinho ----------

    public void Pegar(Ursinho urso)
    {
        if (!Livre) return;
        Urso = urso;
        urso.Segurar();
        StartCoroutine(TrazerUrso());
    }

    IEnumerator TrazerUrso()
    {
        Mostrar("PegarUrso", 1f, Vector3.zero);
        yield return new WaitForSeconds(Segundos(13));
        yield return Deslizar(Urso.transform, encaixeUrso, Segundos(4));
        yield return new WaitForSeconds(Segundos(13)); // o Animator passa sozinho para SegurarUrso
        ocupada = false;
    }

    public void Jogar()
    {
        if (Urso == null || ocupada || esconder.Lugar != null) return; // escondida, não há espaço
        StartCoroutine(JogarUrso());
    }

    IEnumerator JogarUrso()
    {
        Mostrar("JogarUrso", 1f, Vector3.zero);
        yield return new WaitForSeconds(Segundos(14));
        // A mão está à esquerda: mira num ponto 5 metros à frente, no centro da tela.
        Vector3 rumo = (olhos.position + olhos.forward * 5f - Urso.transform.position).normalized;
        Urso.Soltar(olhos.position, rumo * paraFrente + Vector3.up * paraCima);
        Urso = null;
        yield return new WaitForSeconds(Segundos(16));
        Guardar();
    }

    // ---------- Comum ----------

    static float Segundos(float quadros) => quadros / 30f; // as animações têm 30 quadros por segundo

    void Mostrar(string clipe, float ritmo, Vector3 ajuste, bool pausado = false)
    {
        ocupada = true;
        ajusteAtual = ajuste;
        mao.transform.localPosition = lugarDaMao + ajuste + recuo;
        mao.gameObject.SetActive(true);
        mao.updateMode = pausado ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal;
        mao.speed = ritmo;
        mao.Play(clipe, 0, 0f);
        mao.Update(0f); // já começa na pose certa, sem piscar um quadro na pose antiga
    }

    void Guardar()
    {
        mao.gameObject.SetActive(false);
        ocupada = false;
    }

    IEnumerator GuardarDepois(float segundos)
    {
        yield return new WaitForSeconds(segundos);
        Guardar();
    }

    // Prende a coisa no osso da mão e a traz aos poucos, para ela não dar um salto.
    static IEnumerator Deslizar(Transform coisa, Transform encaixe, float segundos, bool pausado = false)
    {
        coisa.SetParent(encaixe, true);
        Vector3 e = coisa.localScale; // no Outro Lado o suporte está virado; na mão, a coisa fica de pé
        coisa.localScale = new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z));
        Vector3 p = coisa.localPosition;
        Quaternion r = coisa.localRotation;
        for (float t = 0f; t < 1f; t += (pausado ? Time.unscaledDeltaTime : Time.deltaTime) / segundos)
        {
            coisa.localPosition = Vector3.Lerp(p, Vector3.zero, t);
            coisa.localRotation = Quaternion.Slerp(r, Quaternion.identity, t);
            yield return null;
        }
        coisa.localPosition = Vector3.zero;
        coisa.localRotation = Quaternion.identity;
    }
}
