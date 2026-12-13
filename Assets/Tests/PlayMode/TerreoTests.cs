using System.Collections;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes do térreo: descer e subir a escada, entrar em todos os cômodos e sair pela frente.
// A menina anda pelo FirstPersonController, com gravidade, como no jogo.
public class TerreoTests
{
    const string CaminhoDaCena = "Assets/Scenes/AndarDeCima.unity";
    const float ChaoDoTerreo = -3f;

    GameObject player;
    CharacterController controller;
    StarterAssetsInputs comandos;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            CaminhoDaCena, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        player = GameObject.FindWithTag("Player");
        controller = player.GetComponent<CharacterController>();
        comandos = player.GetComponent<StarterAssetsInputs>();

        CenaDeTeste.SemTrancas();
        // Abre todas as portas; a do portãozinho precisa da chave.
        player.GetComponent<Inventario>().Guardar(TipoDeItem.ChaveDoPortaozinho);
        foreach (var porta in Object.FindObjectsOfType<Porta>())
            porta.Interagir(player.GetComponent<Interacao>());
        yield return new WaitForSeconds(1.2f);
    }

    [TearDown]
    public void Parar()
    {
        if (comandos != null) comandos.MoveInput(Vector2.zero);
    }

    [UnityTest]
    public IEnumerator DesceESobeAEscadaAndando()
    {
        Colocar(7.3f, 2.2f, 0.17f);
        yield return IrAte(7.3f, 6.5f, "pé da escada");
        yield return new WaitForSeconds(0.3f);
        Assert.That(player.transform.position.y, Is.InRange(ChaoDoTerreo, ChaoDoTerreo + 0.4f), "Não desceu até o térreo.");
        Assert.IsTrue(player.GetComponent<FirstPersonController>().Grounded, "Não está no chão do térreo.");

        yield return IrAte(7.3f, 2.2f, "alto da escada");
        yield return new WaitForSeconds(0.3f);
        Assert.That(player.transform.position.y, Is.InRange(0f, 0.4f), "Não subiu de volta.");
    }

    [UnityTest]
    public IEnumerator DaParaEntrarEmTodosOsComodosESairDaCasa()
    {
        var tela = Object.FindObjectOfType<TelaFinal>();
        Colocar(7.35f, 6.55f, ChaoDoTerreo + 0.17f);

        yield return IrAte(5.8f, 6.3f, "pé da escada, em frente à lavanderia");
        yield return IrAte(5.8f, 7.9f, "lavanderia");
        yield return IrAte(6.6f, 8.5f, "lavanderia, em frente à garagem");
        yield return IrAte(9.5f, 8.6f, "garagem");
        yield return IrAte(6.6f, 8.45f, "lavanderia, na volta");
        yield return IrAte(3.5f, 8.4f, "cozinha");
        yield return IrAte(4.55f, 6f, "cozinha, em frente à sala");
        yield return IrAte(4.55f, 4f, "sala");
        yield return IrAte(5.2f, 2.5f, "sala, em frente ao escritório");
        yield return IrAte(2.6f, 2.45f, "escritório");
        yield return IrAte(5.2f, 2.5f, "sala, na volta");
        yield return IrAte(8.05f, 1.2f, "porta da frente");
        Assert.IsFalse(tela.Ativa, "A tela final apareceu dentro da casa.");

        // Anda para fora até a tela final aparecer. Ela trava os controles, então não há um ponto exato.
        player.transform.rotation = Quaternion.LookRotation(Vector3.back);
        for (float t = 0f; t < 4f && !tela.Ativa; t += Time.deltaTime)
        {
            comandos.MoveInput(Vector2.up);
            yield return null;
        }
        comandos.MoveInput(Vector2.zero);
        Assert.IsTrue(tela.Ativa, "Saiu pela porta da frente e a tela final não apareceu.");
    }

    [Test]
    public void PortaoDaGaragemEPortinhaEstaoFechados()
    {
        Assert.IsTrue(Physics.Raycast(new Vector3(11f, -2f, 7.5f), Vector3.right, 1.3f), "O portão da garagem está aberto.");
        Assert.IsTrue(Physics.Raycast(new Vector3(7.3f, -2.8f, 9.5f), Vector3.forward, 0.8f), "A portinha de cachorro está aberta.");
    }

    // Vira para o ponto e segura "para a frente" até chegar, ou falha por tempo.
    IEnumerator IrAte(float x, float z, string lugar)
    {
        var alvo = new Vector2(x, z);
        float distancia = Vector2.Distance(NoChao(), alvo);
        float limite = Time.time + distancia / 3f * 2f + 2f;
        while (distancia > 0.12f && Time.time < limite)
        {
            Vector2 d = alvo - NoChao();
            player.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
            comandos.MoveInput(Vector2.up);
            yield return null;
            distancia = Vector2.Distance(NoChao(), alvo);
        }
        comandos.MoveInput(Vector2.zero);
        Assert.Less(distancia, 0.2f, $"Não chegou em: {lugar}. Parou em {player.transform.position}.");
        Assert.Greater(player.transform.position.y, ChaoDoTerreo - 0.1f, $"Caiu a caminho de: {lugar}.");
    }

    Vector2 NoChao() => new Vector2(player.transform.position.x, player.transform.position.z);

    void Colocar(float x, float z, float y)
    {
        controller.enabled = false;
        player.transform.position = new Vector3(x, y, z);
        controller.enabled = true;
        Physics.SyncTransforms();
    }
}
