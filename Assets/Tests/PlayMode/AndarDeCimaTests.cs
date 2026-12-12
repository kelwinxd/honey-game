using System.Collections;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes do andar de cima: dá para entrar em todos os cômodos
// e não dá para sair do mapa.
public class AndarDeCimaTests
{
    const string CaminhoDaCena = "Assets/Scenes/AndarDeCima.unity";

    GameObject player;
    CharacterController controller;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            CaminhoDaCena, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        player = GameObject.FindWithTag("Player");
        Assert.IsNotNull(player, "Não achei nenhum objeto com a tag Player na cena.");
        controller = player.GetComponent<CharacterController>();
        yield return new WaitForSeconds(0.5f);
    }

    [UnityTest]
    public IEnumerator MeninaComecaNoQuartoEFicaNoChao()
    {
        yield return new WaitForSeconds(1f);

        Vector3 pos = player.transform.position;
        Assert.That(pos.x, Is.InRange(0f, 4f), "Começou fora do quarto da criança.");
        Assert.That(pos.z, Is.InRange(0f, 6f), "Começou fora do quarto da criança.");
        Assert.IsTrue(player.GetComponent<FirstPersonController>().Grounded, "Não está no chão.");
        Assert.Greater(pos.y, -0.1f, "Atravessou o chão.");
    }

    [UnityTest]
    public IEnumerator DaParaEntrarEmTodosOsComodos()
    {
        // As portas começam fechadas: abre todas antes de andar.
        foreach (var porta in Object.FindObjectsOfType<Porta>()) porta.Interagir(null);
        yield return new WaitForSeconds(1f);

        // Cada ponto é (x, z) na planta. A menina anda em linha reta de um ao outro.
        yield return IrAte(2.2f, 3.5f, "quarto, contornando a porta aberta");
        yield return IrAte(3.2f, 3.5f, "porta do quarto");
        yield return IrAte(5.5f, 3.5f, "corredor");
        yield return IrAte(5.5f, 2.5f, "corredor, em frente aos brinquedos");
        yield return IrAte(9f, 2.5f, "quarto de brinquedos");
        yield return IrAte(5.5f, 2.5f, "corredor, na volta");
        yield return IrAte(5.5f, 8f, "corredor, em frente ao banheiro");
        yield return IrAte(2.5f, 8f, "banheiro");
        yield return IrAte(5.5f, 8f, "corredor, na volta do banheiro");
        yield return IrAte(5.5f, 7.5f, "corredor, em frente ao casal");
        yield return IrAte(9f, 7.5f, "quarto do casal");
    }

    [UnityTest]
    public IEnumerator PortaozinhoFechadoBloqueiaAEscada()
    {
        yield return Teleportar(7.35f, 1.5f);
        yield return Andar(Vector3.forward, 3f);

        Vector3 pos = player.transform.position;
        Assert.Greater(pos.z, 2.3f, "A menina nem se mexeu: o teste não provou nada.");
        Assert.Less(pos.z, 3.2f, "A menina atravessou o portãozinho.");
        Assert.Greater(pos.y, -0.1f, "A menina caiu na escada.");
    }

    [UnityTest]
    public IEnumerator GuardaCorpoNaoDeixaCairNaEscada([Values(4f, 6f)] float z)
    {
        yield return Teleportar(5.5f, z);
        yield return Andar(Vector3.right, 3f);

        Vector3 pos = player.transform.position;
        Assert.Greater(pos.x, 6f, "A menina nem se mexeu: o teste não provou nada.");
        Assert.Less(pos.x, 6.8f, "A menina atravessou o guarda-corpo.");
        Assert.Greater(pos.y, -0.1f, "A menina caiu na escada.");
    }

    [Test]
    public void JanelasTemColisorInvisivel()
    {
        // Um raio na altura da janela precisa bater em algo antes de sair da casa.
        Assert.IsTrue(Physics.Raycast(new Vector3(2f, 1.5f, 4.6f), Vector3.left, 2.2f),
                      "A janela do quarto está aberta.");
        Assert.IsTrue(Physics.Raycast(new Vector3(11f, 1.5f, 1.6f), Vector3.right, 1.3f),
                      "A janela dos brinquedos está aberta.");
    }

    // Anda em linha reta até (x, z) e falha se algo bloquear o caminho.
    IEnumerator IrAte(float x, float z, string lugar)
    {
        Vector3 falta = new Vector3(x, 0f, z) - player.transform.position;
        falta.y = 0f;
        yield return Andar(falta.normalized, falta.magnitude);

        Vector3 pos = player.transform.position;
        float erro = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(x, z));
        Assert.Less(erro, 0.15f, $"Não chegou em: {lugar}. Parou em {pos}.");
        Assert.Greater(pos.y, -0.1f, $"Caiu a caminho de: {lugar}.");
    }

    IEnumerator Andar(Vector3 direcao, float metros)
    {
        // Passos de 5 cm, um por frame: perto da velocidade real da menina.
        int passos = Mathf.CeilToInt(metros / 0.05f);
        for (int i = 0; i < passos; i++)
        {
            controller.Move(direcao * (metros / passos));
            yield return null;
        }
    }

    IEnumerator Teleportar(float x, float z)
    {
        // O CharacterController ignora mudanças diretas de posição enquanto está ligado.
        controller.enabled = false;
        player.transform.position = new Vector3(x, 0.17f, z);
        controller.enabled = true;
        yield return null;
    }
}
