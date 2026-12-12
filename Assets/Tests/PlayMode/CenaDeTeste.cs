using UnityEngine;

// Ajuda compartilhada pelos testes.
public static class CenaDeTeste
{
    // Os testes de portas, itens e cômodos não podem ser interrompidos por uma captura.
    public static void SemHomem()
    {
        var homem = Object.FindObjectOfType<Homem>();
        if (homem != null) homem.gameObject.SetActive(false);
    }
}
