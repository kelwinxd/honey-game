using UnityEngine;

// Fica no Homem. Quando ele começa a perseguir: uma nota de piano e as bordas da tela escurecem.
// Só observa o estado dele; não decide nada.
[RequireComponent(typeof(Homem))]
public class AlertaDePerseguicao : MonoBehaviour
{
    [SerializeField] AudioSource fonte; // 2D: soa igual em qualquer lugar da casa
    [SerializeField] AudioClip nota;
    [SerializeField] CanvasGroup bordas;
    [SerializeField] float espera = 10f; // segundos até poder tocar de novo
    [SerializeField] float segundosDasBordas = 0.5f;
    [SerializeField, Range(0f, 1f)] float forcaDasBordas = 0.85f;

    Homem homem;
    EstadoDoHomem estadoAntes;
    float ultimoToque = float.NegativeInfinity; // "nunca tocou": a primeira vez não espera

    public int Toques { get; private set; } // os testes contam por aqui

    void Awake()
    {
        homem = GetComponent<Homem>();
        bordas.alpha = 0f;
    }

    // LateUpdate roda depois do Update do Homem: o estado já é o deste frame.
    void LateUpdate()
    {
        bool comecou = homem.Estado == EstadoDoHomem.Perseguindo && estadoAntes != EstadoDoHomem.Perseguindo;
        estadoAntes = homem.Estado;
        if (comecou && Time.time - ultimoToque >= espera) Alertar();

        // Vai de 0 a 1 durante o efeito. O seno sobe e desce: escurece e clareia sem tranco.
        float t = Mathf.Clamp01((Time.time - ultimoToque) / segundosDasBordas);
        bordas.alpha = t < 1f ? forcaDasBordas * Mathf.Sin(t * Mathf.PI) : 0f;
    }

    void Alertar()
    {
        ultimoToque = Time.time;
        Toques++;
        fonte.PlayOneShot(nota);
    }
}
