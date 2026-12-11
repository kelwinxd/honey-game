using UnityEngine;

// Zona invisível na escada (colisor com "Is Trigger"): avisa quando a menina entra nela.
public class ChegadaNaEscada : MonoBehaviour
{
    [SerializeField] TelaFinal telaFinal;

    void OnTriggerEnter(Collider outro)
    {
        var jogador = outro.GetComponentInParent<Interacao>();
        if (jogador != null) telaFinal.Mostrar(jogador);
    }
}
