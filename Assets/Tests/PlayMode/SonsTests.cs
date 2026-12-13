using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes dos sons das portas, do armário e da lanterna. Conferem qual som toca e quando:
// se ele é bom de ouvir, só uma pessoa pode dizer.
public class SonsTests
{
    const string CaminhoDaCena = "Assets/Scenes/AndarDeCima.unity";

    Interacao interacao;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            CaminhoDaCena, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        interacao = GameObject.FindWithTag("Player").GetComponent<Interacao>();
        yield return null;
    }

    [UnityTest]
    public IEnumerator TodaPortaFazBarulhoAoAbrirEAoFechar()
    {
        interacao.GetComponent<Inventario>().Guardar(TipoDeItem.ChaveDoPortaozinho);
        CenaDeTeste.SemTrancas();
        var portas = Object.FindObjectsOfType<Porta>();
        Assert.AreEqual(11, portas.Length, "Mudou o número de portas na cena.");

        foreach (var p in portas) p.Interagir(interacao);
        yield return new WaitForSeconds(0.45f); // numa delas, a mão precisa chegar à maçaneta
        foreach (var p in portas)
        {
            Assert.IsNotNull(Emissor(p).UltimoSom, $"{p.name} abriu em silêncio.");
            Assert.IsTrue(Emissor(p).GetComponent<AudioSource>().isPlaying, $"O som de {p.name} não está tocando.");
        }
        yield return new WaitForSeconds(1.2f);

        var aoAbrir = portas.ToDictionary(p => p, p => Emissor(p).UltimoSom);
        foreach (var p in portas) p.Interagir(interacao);
        yield return new WaitForSeconds(0.3f);
        Porta quarto = portas.First(p => p.name == "Porta_Quarto");
        Assert.AreSame(aoAbrir[quarto], Emissor(quarto).UltimoSom, "A batida tocou antes de a porta encostar.");
        yield return new WaitForSeconds(0.6f);
        Assert.AreNotSame(aoAbrir[quarto], Emissor(quarto).UltimoSom, "A porta fechou sem batida.");
    }

    [UnityTest]
    public IEnumerator LanternaFazTiqueAoLigarEAoDesligar()
    {
        var lanterna = interacao.GetComponent<Lanterna>();
        var som = Object.FindObjectOfType<LanternaNaMao>().GetComponent<EmissorDeSom>();
        lanterna.Receber();
        yield return new WaitForSeconds(1.3f); // ela acaba de pegar
        Assert.IsNull(som.UltimoSom, "Fez tique sem apertar o botão.");

        lanterna.Alternar();
        yield return new WaitForSeconds(0.7f);
        AudioClip aoLigar = som.UltimoSom;
        Assert.IsNotNull(aoLigar, "Ligou em silêncio.");

        lanterna.Alternar();
        yield return new WaitForSeconds(0.7f);
        AudioClip aoDesligar = som.UltimoSom;
        Assert.AreNotSame(aoLigar, aoDesligar, "Desligou sem o som de desligar.");

        // A pilha acaba sozinha: ninguém apertou o botão, então não há tique.
        lanterna.Alternar();
        yield return new WaitForSeconds(0.7f);
        lanterna.Gastar(9999f);
        yield return new WaitForSeconds(0.7f);
        Assert.AreSame(aoLigar, som.UltimoSom, "Fez tique quando a pilha acabou.");
    }

    [UnityTest]
    public IEnumerator PortaozinhoTrancadoFazBarulhoDeTranca()
    {
        var portao = Object.FindObjectsOfType<Porta>().First(p => p.name == "Porta_Portaozinho");
        portao.Interagir(interacao);
        yield return new WaitForSeconds(0.4f); // a mão força o portão primeiro
        Assert.IsFalse(portao.Aberta);
        Assert.IsNotNull(Emissor(portao).UltimoSom, "Trancado e em silêncio.");
    }

    [UnityTest]
    public IEnumerator ArmarioFazBarulhoAoEntrarEAoSair()
    {
        var armario = Object.FindObjectsOfType<Esconderijo>().First(e => e.name == "Armario");
        var emissor = Emissor(armario);

        armario.Interagir(interacao);
        yield return null;
        AudioClip abrir = emissor.UltimoSom;
        Assert.IsNotNull(abrir, "Entrou em silêncio.");
        yield return new WaitForSeconds(0.9f);
        AudioClip fechar = emissor.UltimoSom;
        Assert.AreNotSame(abrir, fechar, "As portas do armário não bateram.");

        armario.Interagir(interacao);
        yield return null;
        Assert.AreSame(abrir, emissor.UltimoSom, "Saiu em silêncio.");
    }

    static EmissorDeSom Emissor(Component dono)
    {
        var emissor = dono.GetComponentInChildren<EmissorDeSom>();
        Assert.IsNotNull(emissor, $"{dono.name} não tem emissor de som.");
        return emissor;
    }
}
