using System.Collections;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// A escada de ferro é aberta por baixo: o vão não pode prender a menina nem salvá-la do Homem.
public class EscadaTests
{
    const float Terreo = -3f;

    GameObject player;
    CharacterController controller;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        player = GameObject.FindWithTag("Player");
        player.GetComponent<FirstPersonController>().enabled = false;
        controller = player.GetComponent<CharacterController>();
        yield return null;
    }

    [UnityTest]
    public IEnumerator EntraESaiDebaixoDaEscadaSemFicarPresa()
    {
        CenaDeTeste.SemHomem();
        yield return EntrarNoVao();
        Vector3 fundo = player.transform.position;
        Assert.Greater(fundo.z, 3.7f, "Há uma parede invisível embaixo da escada.");
        Assert.Less(fundo.z, 5.2f, "Atravessou a escada por baixo.");
        Assert.Less(fundo.y, Terreo + 0.4f, "O vão empurrou a menina para cima.");

        yield return Andar(Vector3.back, 3f);
        Assert.Less(player.transform.position.z, 3f, $"Ficou presa em {player.transform.position}.");
    }

    [UnityTest]
    public IEnumerator DebaixoDaEscadaOHomemAindaAAlcanca()
    {
        var homem = Object.FindObjectOfType<Homem>();
        homem.FicarManso(false);
        yield return EntrarNoVao();

        Assert.IsTrue(homem.GetComponent<NavMeshAgent>().Warp(new Vector3(6.2f, Terreo, 1.6f)));
        Vector3 d = player.transform.position - homem.transform.position;
        homem.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z));
        float limite = Time.time + 8f;
        while (homem.Estado != EstadoDoHomem.Capturou && Time.time < limite) yield return null;
        Assert.AreEqual(EstadoDoHomem.Capturou, homem.Estado,
            $"Ele parou em {homem.transform.position} e ela está em {player.transform.position}.");
    }

    // Decisão do autor: as barras escondem a menina, tanto as de madeira quanto as de ferro.
    [UnityTest]
    public IEnumerator AsBarrasEscondemAMeninaMasOVaoAbertoNao()
    {
        var homem = Object.FindObjectOfType<Homem>();
        var visao = homem.GetComponent<VisaoDoHomem>();
        homem.enabled = false; // só a visão interessa aqui
        homem.GetComponent<NavMeshAgent>().enabled = false;

        // Homem no corredor, menina no alto da escada, atrás da grade de madeira.
        yield return Posicionar(homem, new Vector3(4.6f, 0f, 4.2f), new Vector3(7.35f, -0.1f, 3.35f));
        Assert.IsFalse(visao.Ve(player.GetComponent<Esconder>()), "Viu por entre as barras de madeira.");

        // Homem na sala, menina no meio da escada, atrás do corrimão de ferro, degrau por degrau.
        for (float z = 4.3f; z <= 5.31f; z += 0.1f)
        {
            float altura = -(z - 3.2f) / 0.27f * 0.25f;
            yield return Posicionar(homem, new Vector3(4.6f, Terreo, z), new Vector3(7.35f, altura, z));
            Assert.IsFalse(visao.Ve(player.GetComponent<Esconder>()), $"Viu por entre as barras de ferro em z = {z}.");
        }

        // Prova de que o teste enxerga: sem nada no meio, ele vê.
        yield return Posicionar(homem, new Vector3(4.6f, Terreo, 2f), new Vector3(7.35f, Terreo, 2f));
        Assert.IsTrue(visao.Ve(player.GetComponent<Esconder>()), "Não viu a menina em campo aberto.");
    }

    IEnumerator Posicionar(Homem homem, Vector3 dele, Vector3 dela)
    {
        controller.enabled = false;
        player.transform.position = dela;
        Vector3 d = dela - dele;
        homem.transform.SetPositionAndRotation(dele, Quaternion.LookRotation(new Vector3(d.x, 0f, d.z)));
        Physics.SyncTransforms();
        yield return null;
    }

    IEnumerator EntrarNoVao()
    {
        controller.enabled = false;
        player.transform.position = new Vector3(7.35f, Terreo + 0.17f, 2.4f);
        controller.enabled = true;
        Physics.SyncTransforms();
        yield return Andar(Vector3.forward, 4f);
    }

    // Passos de 5 cm, com um pouco de gravidade, até percorrer a distância ou bater em algo.
    IEnumerator Andar(Vector3 direcao, float metros)
    {
        for (float m = 0f; m < metros; m += 0.05f)
        {
            controller.Move(direcao * 0.05f + Vector3.down * 0.03f);
            yield return null;
        }
    }
}
