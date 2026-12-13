using System.Collections;
using UnityEngine;

// Uma gaveta que desliza para fora e volta. Serve para qualquer móvel.
public class Gaveta : MonoBehaviour, IInteragivel
{
    [SerializeField] Vector3 desliza = new Vector3(0f, 0f, 0.24f); // quanto anda ao abrir, em metros
    [SerializeField] float segundos = 0.6f;

    [Header("Sons (opcionais)")]
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip somAbrir;
    [SerializeField] AudioClip somFechar;

    Vector3 fechada;
    bool movendo;

    public bool Aberta { get; private set; }
    public string Acao => movendo ? "" : Aberta ? "fechar a gaveta" : "abrir a gaveta";

    void Awake() => fechada = transform.localPosition;

    public void Interagir(Interacao jogador)
    {
        if (movendo) return;
        // Ela abre a gaveta de perto: sem isto, a gaveta bateria na menina e a empurraria.
        Physics.IgnoreCollision(GetComponent<Collider>(), jogador.GetComponent<CharacterController>());
        StartCoroutine(Mover());
    }

    IEnumerator Mover()
    {
        movendo = true;
        Aberta = !Aberta;
        if (emissor != null) emissor.Tocar(Aberta ? somAbrir : somFechar);

        Vector3 de = transform.localPosition;
        Vector3 ate = Aberta ? fechada + desliza : fechada;
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
        {
            transform.localPosition = Vector3.Lerp(de, ate, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.localPosition = ate;
        movendo = false;
    }
}
