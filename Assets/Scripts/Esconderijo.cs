using UnityEngine;

// Um lugar onde a menina cabe (cama, armário...). Só guarda as informações do lugar:
// quem entra e sai é o script Esconder, que fica na jogadora.
public class Esconderijo : MonoBehaviour, IInteragivel
{
    [SerializeField] string acao = "se esconder";
    [SerializeField] Transform olhosEscondidos; // posição e direção do olhar lá dentro
    [SerializeField] float giroMaximo = 50f;    // quanto dá para olhar para os lados
    [SerializeField] float inclinacaoMaxima = 15f;
    [SerializeField] Transform[] folhas;        // portas que abrem na passagem (opcional)
    [SerializeField] float anguloDasFolhas = 70f;
    [SerializeField] bool maosJuntoAoCorpo;     // lugar raso: o que ela segura atravessaria a porta

    [Header("Sons (opcionais)")]
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip somAbrir;
    [SerializeField] AudioClip somFechar;

    public Transform OlhosEscondidos => olhosEscondidos;
    public float GiroMaximo => giroMaximo;
    public float InclinacaoMaxima => inclinacaoMaxima;
    public bool MaosJuntoAoCorpo => maosJuntoAoCorpo;
    public bool Ocupado { get; set; }

    public string Acao => Ocupado ? "sair" : acao;

    public void Interagir(Interacao jogador)
    {
        var esconder = jogador.GetComponent<Esconder>();
        if (Ocupado) esconder.Sair();
        else esconder.Entrar(this);
    }

    // O script Esconder chama no começo e no fim da passagem, tanto ao entrar quanto ao sair.
    public void ComecarPassagem() => TocarSom(somAbrir);
    public void TerminarPassagem() => TocarSom(somFechar);

    void TocarSom(AudioClip som)
    {
        if (emissor != null) emissor.Tocar(som);
    }

    // abertura: 0 = fechado, 1 = aberto. As duas folhas giram para lados opostos.
    public void AbrirFolhas(float abertura)
    {
        for (int i = 0; i < folhas.Length; i++)
        {
            float lado = i % 2 == 0 ? 1f : -1f;
            folhas[i].localRotation = Quaternion.Euler(0f, lado * anguloDasFolhas * abertura, 0f);
        }
    }
}
