using System.Collections;
using UnityEngine;

// Uma tranca da porta da frente. O mesmo script serve para as três (corrente, cadeado e trinco alto):
// o que muda entre elas é preenchido no Inspector.
public class Tranca : MonoBehaviour, IInteragivel
{
    [SerializeField] string acao = "abrir o cadeado";

    [Header("O que precisa")]
    [SerializeField] bool precisaDeItem = true;
    [SerializeField] TipoDeItem item;
    [SerializeField] Banquinho banquinho; // só no trinco alto: ela precisa estar em cima dele
    [SerializeField] string faltaAlgo = "Preciso da chave";
    [SerializeField] string abriu = "O cadeado abriu!";

    [Header("O que muda ao abrir")]
    [SerializeField] GameObject[] somem;
    [SerializeField] GameObject[] aparecem;
    [SerializeField] Transform move;      // peça que desliza ou gira (opcional)
    [SerializeField] Vector3 desliza;
    [SerializeField] float gira;
    [SerializeField] float segundos = 0.5f;

    [Header("Barulho")]
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip som;
    [SerializeField] AudioClip somPresa;
    [SerializeField] Homem homem;
    [SerializeField] float alcanceDoBarulho = 9f;

    public bool Aberta { get; private set; }
    public string Acao => Aberta ? "" : acao;

    void Awake()
    {
        foreach (var peca in aparecem) peca.SetActive(false);
    }

    public void Interagir(Interacao jogador)
    {
        if (Aberta) return;
        if (!Consegue(jogador))
        {
            emissor.Tocar(somPresa);
            jogador.Avisar(faltaAlgo);
            return;
        }
        Abrir();
        jogador.Avisar(abriu);
    }

    bool Consegue(Interacao jogador)
    {
        if (banquinho != null && !banquinho.Segura(jogador.transform)) return false;
        return !precisaDeItem || jogador.GetComponent<Inventario>().Tem(item);
    }

    public void Abrir()
    {
        if (Aberta) return;
        Aberta = true;
        GetComponent<Collider>().enabled = false; // para a mira passar por aqui e chegar à porta
        foreach (var peca in somem) peca.SetActive(false);
        foreach (var peca in aparecem) peca.SetActive(true);
        if (move != null) StartCoroutine(Mover());

        emissor.Tocar(som);
        if (homem != null) homem.Ouvir(transform.position, alcanceDoBarulho); // o design manda: cada tranca faz barulho
    }

    IEnumerator Mover()
    {
        Vector3 p = move.localPosition;
        Quaternion r = move.localRotation;
        Quaternion fim = r * Quaternion.Euler(0f, gira, 0f);
        Quaternion meio = r * Quaternion.Euler(0f, gira / 2f, 0f); // passa pelo meio, para girar pelo lado certo
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
        {
            float s = Mathf.SmoothStep(0f, 1f, t);
            move.localPosition = p + desliza * s;
            move.localRotation = s < 0.5f ? Quaternion.Slerp(r, meio, s * 2f) : Quaternion.Slerp(meio, fim, s * 2f - 1f);
            yield return null;
        }
        move.localPosition = p + desliza;
        move.localRotation = fim;
    }
}
