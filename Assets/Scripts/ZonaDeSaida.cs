using UnityEngine;

// Zona invisível do lado de fora da porta da frente (colisor com "Is Trigger"):
// quando a menina entra nela, a fuga terminou.
public class ZonaDeSaida : MonoBehaviour
{
    [SerializeField] TelaFinal telaFinal;

    void OnTriggerEnter(Collider outro)
    {
        if (OutroLado.Ativo) return; // do Outro Lado, a rua não é a fuga
        var jogador = outro.GetComponentInParent<Interacao>();
        if (jogador != null) telaFinal.Mostrar(jogador);
    }
}
