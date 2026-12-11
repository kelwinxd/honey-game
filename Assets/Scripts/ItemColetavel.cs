using UnityEngine;

public enum TipoDeItem { Lanterna, Pilha }

// Item que some da cena e vai para a jogadora.
public class ItemColetavel : MonoBehaviour, IInteragivel
{
    [SerializeField] TipoDeItem tipo;

    public string Acao => tipo == TipoDeItem.Lanterna ? "pegar a lanterna" : "pegar a pilha";

    public void Interagir(Interacao jogador)
    {
        var lanterna = jogador.GetComponent<Lanterna>();

        if (tipo == TipoDeItem.Lanterna)
        {
            lanterna.Receber();
            jogador.Avisar("Lanterna de brinquedo: aperte F para ligar");
        }
        else if (lanterna.PorPilha())
        {
            jogador.Avisar("Pilha nova na lanterna");
        }
        else
        {
            // Não gasta a pilha à toa: ela continua na cena.
            jogador.Avisar(lanterna.TemLanterna ? "A pilha ainda está cheia" : "Preciso de uma lanterna primeiro");
            return;
        }

        gameObject.SetActive(false);
    }
}
