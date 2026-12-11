using System.Collections;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes da Etapa 1: o jogador nasce dentro da casa, fica em pé no chão
// e não atravessa as paredes.
public class PlayerNaCasaTests
{
    const string CaminhoDaCena = "Assets/Scenes/casamyhoney.unity";

    GameObject player;
    CharacterController controller;

    // Roda antes de CADA teste: carrega a cena e espera a física assentar.
    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        // Carrega a cena pelo caminho do arquivo, sem precisar dela no Build Settings.
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            CaminhoDaCena, new LoadSceneParameters(LoadSceneMode.Single));
#else
        Assert.Ignore("Este teste só roda dentro do Editor.");
        yield break;
#endif
        player = GameObject.FindWithTag("Player");
        Assert.IsNotNull(player, "Não achei nenhum objeto com a tag Player na cena.");
        controller = player.GetComponent<CharacterController>();

        // Espera meio segundo de jogo para a gravidade agir.
        yield return new WaitForSeconds(0.5f);
    }

    [UnityTest]
    public IEnumerator PlayerNasceDentroDaCasaEFicaNoChao()
    {
        // A casa é o Structure_Prefab: pego a caixa (bounds) que envolve a malha dela.
        var casa = GameObject.Find("Structure_Prefab");
        Assert.IsNotNull(casa, "Structure_Prefab sumiu da cena.");
        Bounds limites = casa.GetComponent<Renderer>().bounds;

        Vector3 pos = player.transform.position;
        Assert.IsTrue(pos.x > limites.min.x && pos.x < limites.max.x &&
                      pos.z > limites.min.z && pos.z < limites.max.z,
                      $"O jogador está fora da casa: {pos}");

        // Mais um segundo caindo: se não houvesse colisão com o chão, ele afundaria.
        yield return new WaitForSeconds(1f);

        Assert.IsTrue(player.GetComponent<FirstPersonController>().Grounded,
                      "O FirstPersonController diz que o jogador não está no chão.");
        Assert.Greater(player.transform.position.y, -0.1f,
                       "O jogador atravessou o chão.");
    }

    // Empurra o jogador 6 metros numa direção, um pouco por frame,
    // e confere que uma parede o parou antes do limite indicado.
    [UnityTest]
    public IEnumerator ParedeDaEsquerdaBloqueiaOPlayer()
    {
        float xInicial = player.transform.position.x;
        yield return Empurrar(Vector3.left, 6f);

        float x = player.transform.position.x;
        Assert.Less(x, xInicial - 1f, "O jogador nem se mexeu: o teste não provou nada.");
        Assert.Greater(x, -3.5f, $"O jogador atravessou a parede da esquerda (x = {x}).");
    }

    [UnityTest]
    public IEnumerator ParedeDaFrenteDoSalaoBloqueiaOPlayer()
    {
        float zInicial = player.transform.position.z;
        yield return Empurrar(Vector3.back, 6f);

        float z = player.transform.position.z;
        Assert.Less(z, zInicial - 1f, "O jogador nem se mexeu: o teste não provou nada.");
        Assert.Greater(z, 12.5f, $"O jogador atravessou a parede (z = {z}).");
    }

    IEnumerator Empurrar(Vector3 direcao, float metros)
    {
        const int passos = 60;
        for (int i = 0; i < passos; i++)
        {
            // Move() faz o CharacterController andar e PARAR quando bate num colisor.
            controller.Move(direcao * (metros / passos));
            yield return null; // espera o próximo frame
        }
    }
}
