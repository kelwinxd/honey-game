// Contrato de tudo que reage à tecla E (portas, itens, travesseiro...).
// Quem "assina" o contrato é obrigado a ter estes dois membros.
public interface IInteragivel
{
    // O que aparece depois de "Aperte E para". Vazio = não dá para interagir agora.
    string Acao { get; }

    void Interagir(Interacao jogador);
}
