using UnityEngine;

// Ursinho de pelúcia: ela pega, segura e joga. A batida faz barulho e atrai o Homem.
[RequireComponent(typeof(Rigidbody))]
public class Ursinho : MonoBehaviour, IInteragivel
{
    [SerializeField] Collider corpo;
    [SerializeField] Collider[] daJogadora; // não batem nele, para ele não esbarrar nela ao sair da mão
    [SerializeField] float raio = 0.1f;

    [Header("Barulho")]
    [SerializeField] Homem homem;
    [SerializeField] float alcanceDoBarulho = 8f;
    [SerializeField] float forcaMinima = 1.5f; // batida mais fraca que isto não faz barulho
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip[] batidas;
    [SerializeField] AudioClip[] apitos; // o som fino do bichinho espremido; toca junto com a batida
    [SerializeField] AudioClip somDeJogar; // o pano amassando ao sair da mão
    [SerializeField] AudioClip somDeQuicar; // baixinho: não chama o Homem
    [SerializeField] float forcaDoQuique = 0.8f;

    Rigidbody fisica;
    Transform paiNaCasa;
    Vector3 inicio, escala;
    bool noAr;
    float podeQuicarEm; // evita vários sons colados na mesma batida

    public bool NaMao { get; private set; }
    public AudioClip ApitoTocado { get; private set; } // os testes consultam
    public string Acao => "pegar o ursinho";

    void Awake()
    {
        fisica = GetComponent<Rigidbody>();
        fisica.isKinematic = true; // parado onde foi colocado, até ser jogado
        fisica.interpolation = RigidbodyInterpolation.None;
        paiNaCasa = transform.parent;
        inicio = transform.position;
        escala = transform.localScale;
        foreach (var c in daJogadora) Physics.IgnoreCollision(corpo, c);
    }

    void Update()
    {
        if (transform.position.y < -8f) Voltar(); // caiu para fora da casa
    }

    public void Interagir(Interacao jogador)
    {
        var mao = jogador.GetComponent<MaoEsquerda>();
        if (!mao.Livre) return;
        mao.Pegar(this);
        jogador.Avisar("Ursinho: clique com o botão esquerdo para jogar");
    }

    public void Segurar()
    {
        noAr = false;
        NaMao = true;
        fisica.isKinematic = true;
        // A suavização da física puxaria o ursinho para trás quando ela anda.
        fisica.interpolation = RigidbodyInterpolation.None;
        corpo.enabled = false;
    }

    public void Soltar(Vector3 olhos, Vector3 velocidade)
    {
        // Colada numa parede, a mão pode estar do outro lado dela: solta antes da parede.
        Vector3 ateAMao = transform.position - olhos;
        if (Physics.SphereCast(olhos, raio, ateAMao, out RaycastHit parede, ateAMao.magnitude, 1,
                               QueryTriggerInteraction.Ignore))
            transform.position = olhos + ateAMao.normalized * parede.distance;

        transform.SetParent(paiNaCasa, true);
        transform.localScale = escala; // a mão virada do Outro Lado o deixaria do avesso
        corpo.enabled = true;
        // Avisa a física de onde ele está agora; sem isto, ela o devolveria à última posição que conhece.
        fisica.position = transform.position;
        fisica.rotation = transform.rotation;
        fisica.isKinematic = false;
        fisica.interpolation = RigidbodyInterpolation.Interpolate;
        fisica.velocity = velocidade;
        fisica.angularVelocity = transform.right * 8f; // gira no ar
        noAr = true;
        NaMao = false;
        emissor.Tocar(somDeJogar);
    }

    // A Unity chama quando o corpo encosta em outro. Só a primeira batida forte chama o Homem.
    void OnCollisionEnter(Collision batida)
    {
        float forca = batida.relativeVelocity.magnitude;
        if (!noAr && !fisica.isKinematic && forca > forcaDoQuique && Time.time > podeQuicarEm)
        {
            podeQuicarEm = Time.time + 0.15f;
            emissor.Tocar(somDeQuicar);
        }
        if (!noAr || forca < forcaMinima) return;
        noAr = false;
        bool quebrouVidro = Vidro.Bater(batida.GetContact(0).point);
        podeQuicarEm = Time.time + 0.15f;
        ApitoTocado = apitos[Random.Range(0, apitos.Length)];
        emissor.Tocar(ApitoTocado); // os dois sons começam juntos e se misturam
        emissor.Tocar(batidas[Random.Range(0, batidas.Length)]);
        // Se quebrou um vidro, ele já foi chamado por um barulho maior.
        if (homem != null && !quebrouVidro) homem.Ouvir(transform.position, alcanceDoBarulho, this);
    }

    void Voltar()
    {
        Segurar();
        NaMao = false;
        corpo.enabled = true;
        transform.position = inicio;
    }
}
