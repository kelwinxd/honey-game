using System.Collections;
using UnityEngine;

// Um disco do cofre, com os algarismos de 0 a 9. Cada E avança um número.
public class DiscoDoCofre : MonoBehaviour, IInteragivel
{
    [SerializeField] Cofre cofre;
    [SerializeField] float grausPorNumero = 36f; // 360 graus divididos por 10 números
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip clique;

    Quaternion zero;
    bool girando;

    public int Numero { get; private set; }
    public string Acao => cofre.Aberto ? "" : $"girar o disco (está no {Numero})";

    void Awake() => zero = transform.localRotation;

    public void Interagir(Interacao jogador)
    {
        if (girando || cofre.Aberto) return;
        Numero = (Numero + 1) % 10; // o resto da divisão por 10 faz o 9 voltar para o 0
        emissor.Tocar(clique);
        StartCoroutine(Girar());
    }

    IEnumerator Girar()
    {
        girando = true;
        Quaternion de = transform.localRotation;
        Quaternion ate = zero * Quaternion.Euler(grausPorNumero * Numero, 0f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
        {
            transform.localRotation = Quaternion.Slerp(de, ate, t);
            yield return null;
        }
        transform.localRotation = ate;
        girando = false;
    }
}
