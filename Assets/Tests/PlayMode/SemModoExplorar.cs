using NUnit.Framework;
using UnityEngine;

// Roda uma vez, antes de todos os testes: eles precisam do Homem normal,
// mesmo que a perseguição esteja desligada para explorar a casa. No fim, devolve a escolha.
[SetUpFixture]
public class SemModoExplorar
{
    int antes;

    [OneTimeSetUp]
    public void Guardar()
    {
        antes = PlayerPrefs.GetInt(ModoExplorar.Lembrar, 0);
        PlayerPrefs.SetInt(ModoExplorar.Lembrar, 0);
    }

    [OneTimeTearDown]
    public void Devolver() => PlayerPrefs.SetInt(ModoExplorar.Lembrar, antes);
}
