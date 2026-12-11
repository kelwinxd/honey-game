using System.Collections;
using UnityEngine;

// Fica no objeto da dobradiça. Girar a dobradiça gira a folha da porta junto.
public class Porta : MonoBehaviour, IInteragivel
{
    [SerializeField] float anguloAberta = 90f;
    [SerializeField] float segundos = 0.7f;
    [SerializeField] BoxCollider folha;
    [SerializeField] LayerMask camadaDaJogadora = 1 << 8;

    bool movendo;

    public bool Aberta { get; private set; }
    public string Acao => movendo ? "" : Aberta ? "fechar a porta" : "abrir a porta";

    public void Interagir(Interacao jogador)
    {
        if (!movendo) StartCoroutine(Girar());
    }

    IEnumerator Girar()
    {
        movendo = true;
        Aberta = !Aberta;

        // Sem colisão durante o giro, para a porta não empurrar nem prender a menina.
        folha.enabled = false;

        Quaternion inicio = transform.localRotation;
        Quaternion fim = Quaternion.Euler(0f, Aberta ? anguloAberta : 0f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
        {
            // SmoothStep começa e termina devagar; Slerp gira entre as duas rotações.
            transform.localRotation = Quaternion.Slerp(inicio, fim, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.localRotation = fim;

        // Só volta a ser sólida quando a menina sair de dentro dela.
        while (JogadoraNoCaminho()) yield return null;
        folha.enabled = true;
        movendo = false;
    }

    bool JogadoraNoCaminho()
    {
        Transform f = folha.transform;
        Vector3 metade = Vector3.Scale(folha.size, f.lossyScale) / 2f;
        return Physics.CheckBox(f.TransformPoint(folha.center), metade, f.rotation, camadaDaJogadora);
    }
}
