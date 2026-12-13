using System.Collections;
using System.Linq;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes da etapa 3: caixinha de música, chave, portãozinho e tela final.
public class PortaozinhoTests
{
    const string CaminhoDaCena = "Assets/Scenes/AndarDeCima.unity";

    GameObject player;
    CharacterController controller;
    Interacao interacao;
    Inventario inventario;
    Transform olhos;
    Porta portaozinho;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            CaminhoDaCena, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        Buscar();
        player.GetComponent<FirstPersonController>().enabled = false;
        yield return null;
    }

    [TearDown]
    public void VelocidadeNormal() => Time.timeScale = 1f;

    [UnityTest]
    public IEnumerator SemChaveOPortaozinhoNaoAbre()
    {
        Colocar(7.3f, 2.2f);
        olhos.LookAt(new Vector3(7.3f, 0.6f, 3.2f));
        yield return null;

        Assert.AreSame(portaozinho, interacao.Alvo);
        interacao.TentarInteragir();
        yield return new WaitForSeconds(1f);

        Assert.IsTrue(portaozinho.Trancada);
        Assert.IsFalse(portaozinho.Aberta);
        Assert.AreNotEqual("", interacao.Aviso, "Faltou avisar que está trancado.");
    }

    [UnityTest]
    public IEnumerator CaixinhaSoEntregaAChaveDepoisDaMusica()
    {
        var caixinha = Object.FindObjectOfType<CaixinhaDeMusica>();
        var chave = Object.FindObjectsOfType<ItemColetavel>().First(i => i.name == "Item_Chave");

        Colocar(9.9f, 2.8f);
        olhos.LookAt(caixinha.transform.position + Vector3.up * 0.08f);
        yield return null;
        Assert.AreSame(caixinha, interacao.Alvo, "Não consegue dar corda na caixinha.");
        interacao.TentarInteragir();

        yield return new WaitForSeconds(1f);
        Assert.IsTrue(caixinha.Tocando);
        olhos.LookAt(chave.transform.position);
        yield return null;
        Assert.IsNull(interacao.Alvo, "Dá para pegar a chave antes de a música acabar.");

        Time.timeScale = 5f; // acelera a espera
        yield return new WaitForSeconds(caixinha.Duracao + 1f);
        Time.timeScale = 1f;

        Assert.IsTrue(caixinha.GavetaAberta);
        olhos.LookAt(chave.transform.position);
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.AreSame(chave, interacao.Alvo, "A chave não ficou ao alcance.");
        interacao.TentarInteragir();
        Assert.IsTrue(inventario.Tem(TipoDeItem.ChaveDoPortaozinho));
    }

    [UnityTest]
    public IEnumerator ComAChaveElaAbreOPortaoSaiDaCasaEPodeRecomecar()
    {
        var tela = Object.FindObjectOfType<TelaFinal>();
        inventario.Guardar(TipoDeItem.ChaveDoPortaozinho);

        Colocar(7.2f, 2f);
        portaozinho.Interagir(interacao);
        yield return new WaitForSeconds(2.4f); // a mão, a chave girando e o portão
        Assert.IsTrue(portaozinho.Aberta);
        Assert.IsFalse(tela.Ativa, "A tela final apareceu cedo demais.");

        // A descida da escada é testada em TerreoTests: aqui ela já começa perto da porta da frente.
        Colocar(8.05f, 1.5f, -2.83f);
        CenaDeTeste.SemTrancas();
        Object.FindObjectsOfType<Porta>().First(p => p.name == "Porta_Frente").Interagir(interacao);
        yield return new WaitForSeconds(1.2f);
        Assert.IsFalse(tela.Ativa, "A tela final apareceu antes de ela sair.");
        for (int i = 0; i < 50; i++)
        {
            controller.Move(Vector3.back * 0.05f);
            yield return null;
        }
        yield return new WaitForSeconds(0.1f); // gatilhos disparam no passo da física
        Assert.IsTrue(tela.Ativa, $"Não saiu pela porta da frente. Parou em {player.transform.position}.");

        tela.Recomecar();
        yield return null;
        yield return null;
        Buscar();
        Assert.Less(player.transform.position.x, 4f, "Não voltou para o quarto.");
        Assert.IsTrue(portaozinho.Trancada, "O portãozinho deveria estar trancado de novo.");
        Assert.IsFalse(inventario.Tem(TipoDeItem.ChaveDoPortaozinho), "Ficou com a chave depois de recomeçar.");
    }

    void Buscar()
    {
        player = GameObject.FindWithTag("Player");
        controller = player.GetComponent<CharacterController>();
        interacao = player.GetComponent<Interacao>();
        inventario = player.GetComponent<Inventario>();
        olhos = player.transform.Find("PlayerCameraRoot");
        portaozinho = Object.FindObjectsOfType<Porta>().First(p => p.name == "Porta_Portaozinho");
    }

    void Colocar(float x, float z, float y = 0.17f)
    {
        controller.enabled = false;
        player.transform.position = new Vector3(x, y, z);
        controller.enabled = true;
        Physics.SyncTransforms();
    }
}
