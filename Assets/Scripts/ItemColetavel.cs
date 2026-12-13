using UnityEngine;

// Itens novos entram sempre no fim: a cena guarda o número, não o nome.
public enum TipoDeItem { Lanterna, Pilha, ChaveDoPortaozinho, Alicate, ChaveDoCadeado }

// Item que some da cena e vai para a jogadora.
public class ItemColetavel : MonoBehaviour, IInteragivel
{
    [SerializeField] TipoDeItem tipo;

    public string Acao
    {
        get
        {
            switch (tipo)
            {
                case TipoDeItem.Lanterna: return "pegar a lanterna";
                case TipoDeItem.Pilha: return "pegar a pilha";
                case TipoDeItem.Alicate: return "pegar o alicate";
                default: return "pegar a chave";
            }
        }
    }

    public void Interagir(Interacao jogador)
    {
        if (!Entregar(jogador)) return;
        if (tipo != TipoDeItem.Lanterna) // a lanterna vai para a mão direita, que já tem a sua animação
            jogador.GetComponent<MaoEsquerda>().PegarItem(gameObject);
        gameObject.SetActive(false);
    }

    // Devolve false quando ela não pode usar o item agora: ele continua na cena.
    bool Entregar(Interacao jogador)
    {
        var lanterna = jogador.GetComponent<Lanterna>();

        switch (tipo)
        {
            case TipoDeItem.Lanterna:
                lanterna.Receber();
                jogador.Avisar("Lanterna de brinquedo: aperte F para ligar");
                return true;

            case TipoDeItem.Pilha:
                bool usou = lanterna.PorPilha();
                jogador.Avisar(usou ? "Pilha nova na lanterna"
                    : lanterna.TemLanterna ? "A pilha ainda está cheia"
                    : "Preciso de uma lanterna primeiro");
                return usou;

            default:
                jogador.GetComponent<Inventario>().Guardar(tipo);
                jogador.Avisar(tipo == TipoDeItem.Alicate ? "Um alicate! Corta até corrente"
                    : tipo == TipoDeItem.ChaveDoCadeado ? "Uma chave pequena. Deve ser do cadeado da porta"
                    : "A chave do portãozinho!");
                return true;
        }
    }
}
