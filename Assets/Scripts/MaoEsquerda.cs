using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// A mão esquerda da menina: abre maçanetas, pega coisas pequenas e segura o ursinho.
// Só aparece enquanto está fazendo alguma coisa. Com o ursinho, ela está ocupada:
// portas e itens funcionam do mesmo jeito, só que sem a animação.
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

    [Header("Jogar o ursinho")]
    [SerializeField] InputAction jogar = new InputAction("Jogar", InputActionType.Button, "<Mouse>/leftButton");
    [SerializeField] float paraFrente = 6f; // metros por segundo
    [SerializeField] float paraCima = 2f;

    Esconder esconder;
    Vector3 lugarDaMao;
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

    // ---------- Portas ----------

    // Devolvem quantos segundos faltam para a mão mexer na maçaneta (0 = sem animação).
    public float AbrirMacaneta(Vector3 macaneta) => NaMacaneta("AbrirMacaneta", macaneta, 20f, 38f);
    public float ForcarMacaneta(Vector3 macaneta) => NaMacaneta("MacanetaTrancada", macaneta, 14f, 34f);

    float NaMacaneta(string clipe, Vector3 macaneta, float quadro, float total)
    {
        if (!Livre) return 0f;

        // A animação é sempre igual, a 50 cm dos olhos. Acha o ponto dessa distância que, na tela,
        // cobre a maçaneta, e desloca a mão até lá (sem exagerar).
        Vector3 vista = olhos.InverseTransformPoint(macaneta);
        Vector3 naTela = vista * (macanetaNoClipe.z / Mathf.Max(vista.z, 0.1f));
        Vector3 falta = naTela - macanetaNoClipe;
        Vector3 ajuste = new Vector3(Limitar(falta.x, ajusteMaximo.x), Limitar(falta.y, ajusteMaximo.y), 0f);
        Mostrar(clipe, ritmoDaPorta, ajuste);
        StartCoroutine(GuardarDepois(Segundos(total) / ritmoDaPorta));
        return Segundos(quadro) / ritmoDaPorta;
    }

    static float Limitar(float valor, float maximo) => Mathf.Clamp(valor, -maximo, maximo);

    // ---------- Itens pequenos ----------

    // Recebe uma cópia só visual do item: o de verdade já foi para o inventário.
    public void PegarItem(GameObject item)
    {
        if (!Livre) return;
        var copia = Instantiate(item, item.transform.position, item.transform.rotation);
        copia.transform.localScale = item.transform.lossyScale;
        foreach (var c in copia.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var s in copia.GetComponentsInChildren<MonoBehaviour>()) s.enabled = false;
        StartCoroutine(LevarItem(copia.transform));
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

    void Mostrar(string clipe, float ritmo, Vector3 ajuste)
    {
        ocupada = true;
        mao.transform.localPosition = lugarDaMao + ajuste;
        mao.gameObject.SetActive(true);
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
    static IEnumerator Deslizar(Transform coisa, Transform encaixe, float segundos)
    {
        coisa.SetParent(encaixe, true);
        Vector3 p = coisa.localPosition;
        Quaternion r = coisa.localRotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
        {
            coisa.localPosition = Vector3.Lerp(p, Vector3.zero, t);
            coisa.localRotation = Quaternion.Slerp(r, Quaternion.identity, t);
            yield return null;
        }
        coisa.localPosition = Vector3.zero;
        coisa.localRotation = Quaternion.identity;
    }
}
