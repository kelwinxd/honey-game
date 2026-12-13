using System.Collections;
using UnityEngine;

// Fica no volante do cofre. Só abre quando cada disco mostra o número da pista correspondente.
public class Cofre : MonoBehaviour, IInteragivel
{
    [SerializeField] DiscoDoCofre[] discos; // da esquerda para a direita
    [SerializeField] Pista[] pistas;        // na mesma ordem: a senha são os números delas
    [SerializeField] Transform porta;
    [SerializeField] float anguloAberta = -110f;
    [SerializeField] Collider blocoFechado;    // sólido enquanto fechado
    [SerializeField] GameObject dentro;        // só aparece com o cofre aberto
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip somAbrir;
    [SerializeField] AudioClip somTravado;

    public bool Aberto { get; private set; }
    public string Acao => Aberto ? "" : "abrir o cofre";

    void Awake()
    {
        dentro.SetActive(false);
        // Os discos e o volante estão na porta: giram junto com ela.
        foreach (var disco in discos) disco.transform.SetParent(porta, true);
        transform.SetParent(porta, true);
    }

    public void Interagir(Interacao jogador)
    {
        if (Aberto) return;
        if (!SenhaCerta())
        {
            emissor.Tocar(somTravado);
            jogador.Avisar("Não abriu. São três números, e devem estar pela casa");
            return;
        }
        Aberto = true;
        emissor.Tocar(somAbrir);
        jogador.Avisar("O cofre abriu!");
        blocoFechado.enabled = false;
        foreach (var c in porta.GetComponentsInChildren<Collider>()) c.enabled = false;
        dentro.SetActive(true);
        StartCoroutine(AbrirPorta());
    }

    bool SenhaCerta()
    {
        for (int i = 0; i < discos.Length; i++)
            if (discos[i].Numero != pistas[i].Numero) return false;
        return true;
    }

    IEnumerator AbrirPorta()
    {
        Quaternion fechada = porta.localRotation;
        Quaternion aberta = fechada * Quaternion.Euler(0f, anguloAberta, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
        {
            porta.localRotation = Quaternion.Slerp(fechada, aberta, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        porta.localRotation = aberta;
    }
}
