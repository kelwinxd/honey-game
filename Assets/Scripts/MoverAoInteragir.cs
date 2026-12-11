using System.Collections;
using UnityEngine;

// Objeto que sai do lugar uma única vez, revelando o que está embaixo (ex.: o travesseiro).
public class MoverAoInteragir : MonoBehaviour, IInteragivel
{
    [SerializeField] string acao = "mover";
    [SerializeField] Vector3 deslocamento;
    [SerializeField] float segundos = 0.4f;

    public bool Movido { get; private set; }
    public string Acao => Movido ? "" : acao;

    public void Interagir(Interacao jogador)
    {
        if (Movido) return;
        Movido = true;
        StartCoroutine(Deslizar());
    }

    IEnumerator Deslizar()
    {
        Vector3 inicio = transform.localPosition;
        Vector3 fim = inicio + deslocamento;
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
        {
            transform.localPosition = Vector3.Lerp(inicio, fim, t);
            yield return null;
        }
        transform.localPosition = fim;
    }
}
