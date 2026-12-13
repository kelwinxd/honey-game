using StarterAssets;
using UnityEngine;

// Fica na menina. Conta quantos metros ela andou: a cada passada, uma pisada.
// Só faz som; não decide se o Homem ouve.
[RequireComponent(typeof(FirstPersonController))]
public class PassosDaMenina : MonoBehaviour
{
    [SerializeField] EmissorDeSom pes;
    [SerializeField] AudioClip[] pisadas;
    [SerializeField] float metrosAndando = 1.3f;  // distância entre uma pisada e outra
    [SerializeField] float metrosCorrendo = 1.45f;
    [SerializeField] float velocidadeDeCorrida = 4f; // acima disto (m/s), ela está correndo
    [SerializeField, Range(0f, 1f)] float volumeAndando = 0.5f;
    [SerializeField, Range(0f, 1f)] float volumeCorrendo = 0.85f;

    FirstPersonController pernas;
    Vector3 antes;
    float andou; // metros desde a última pisada

    public int Pisadas { get; private set; } // os testes contam por aqui

    void Awake()
    {
        pernas = GetComponent<FirstPersonController>();
        antes = transform.position;
    }

    // LateUpdate roda depois do movimento: a posição já é a deste quadro.
    void LateUpdate()
    {
        Vector3 d = transform.position - antes;
        antes = transform.position;
        d.y = 0f; // na escada conta só o quanto ela avançou
        float metros = d.magnitude;
        float velocidade = metros / Mathf.Max(Time.deltaTime, 0.0001f);

        // Parada, no ar, escondida ou levada de volta para a cama: nenhuma pisada.
        bool andando = pernas.enabled && pernas.Grounded && velocidade > 0.3f && metros < 1f;
        bool correndo = velocidade > velocidadeDeCorrida;
        float passada = correndo ? metrosCorrendo : metrosAndando;
        if (!andando)
        {
            andou = metrosAndando * 0.6f; // a primeira pisada vem logo depois de ela sair do lugar
            return;
        }

        andou += metros;
        if (andou < passada) return;
        andou -= passada;
        Pisadas++;
        pes.Tocar(Sortear(), correndo ? volumeCorrendo : volumeAndando);
    }

    // Uma pisada ao acaso, sem repetir a anterior.
    AudioClip Sortear()
    {
        int i = Random.Range(0, pisadas.Length);
        if (pisadas[i] == pes.UltimoSom) i = (i + 1) % pisadas.Length;
        return pisadas[i];
    }
}
