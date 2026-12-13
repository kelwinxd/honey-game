using UnityEngine;

// Um dos três números do cofre, escondido na casa.
public class Pista : MonoBehaviour, IInteragivel
{
    [SerializeField, Range(0, 9)] int numero;
    [SerializeField] string frase = "Tem um número aqui. É o primeiro";

    public int Numero => numero;
    public string Acao => "olhar o número";
    public void Interagir(Interacao jogador) => jogador.Avisar($"{frase}: {numero}", 5f);
}
