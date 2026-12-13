using System.Collections;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Modo de exploração: sem perseguição, o Homem só bebe; ligando de novo, ele volta ao normal.
public class ModoExplorarTests
{
    // A escolha fica guardada: sem isto, o próximo teste começaria sem perseguição.
    [TearDown]
    public void Esquecer() => PlayerPrefs.SetInt(ModoExplorar.Lembrar, 0);

    [UnityTest]
    public IEnumerator SemPerseguicaoEleSoBebeEComElaVoltaAPerseguir()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        var homem = Object.FindObjectOfType<Homem>();
        var animator = homem.GetComponentInChildren<Animator>();
        var modo = Object.FindObjectOfType<ModoExplorar>();
        var player = GameObject.FindWithTag("Player");
        player.GetComponent<FirstPersonController>().enabled = false;
        yield return null;
        Assert.IsTrue(modo.Perseguicao, "O jogo tem de começar com a perseguição ligada.");

        modo.Alternar();
        yield return null;
        Assert.IsFalse(modo.Perseguicao);
        Vector3 lugar = homem.transform.position;

        // Ela fica bem na cara dele, e ainda cai um barulho ao lado.
        Colocar(player, homem.transform.position + homem.transform.forward * 1f);
        Assert.IsTrue(homem.GetComponent<VisaoDoHomem>().Ve(player.GetComponent<Esconder>()), "O teste precisa dela à vista.");
        homem.Ouvir(player.transform.position, 20f);
        bool bebeu = false;
        for (float t = 0f; t < 4f; t += Time.deltaTime)
        {
            bebeu |= animator.GetCurrentAnimatorStateInfo(0).IsName("Beber");
            Assert.AreEqual(EstadoDoHomem.Patrulhando, homem.Estado, "Reagiu à menina.");
            yield return null;
        }
        Assert.IsTrue(bebeu, "Não bebeu.");
        Assert.Less(Vector3.Distance(lugar, homem.transform.position), 0.1f, "Saiu do lugar.");

        // Ligando de novo, no mesmo lugar, ele a nota.
        modo.Alternar();
        Assert.IsTrue(modo.Perseguicao);
        for (float t = 0f; t < 4f && homem.Estado != EstadoDoHomem.Perseguindo; t += Time.deltaTime) yield return null;
        Assert.AreEqual(EstadoDoHomem.Perseguindo, homem.Estado, "Não voltou a perseguir.");
    }

    [UnityTest]
    public IEnumerator DesligarNoMeioDaPerseguicaoSalvaAMenina()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        var homem = Object.FindObjectOfType<Homem>();
        var player = GameObject.FindWithTag("Player");
        player.GetComponent<FirstPersonController>().enabled = false;
        yield return null; // deixa o Homem começar a ronda
        Colocar(player, new Vector3(5.5f, 0f, 2f));
        homem.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(5.5f, 0f, 6f));
        homem.transform.forward = Vector3.back;
        for (float t = 0f; t < 2f && homem.Estado != EstadoDoHomem.Perseguindo; t += Time.deltaTime) yield return null;
        Assert.AreEqual(EstadoDoHomem.Perseguindo, homem.Estado);

        Object.FindObjectOfType<ModoExplorar>().Alternar();
        for (float t = 0f; t < 4f; t += Time.deltaTime)
        {
            Assert.AreEqual(EstadoDoHomem.Patrulhando, homem.Estado, "Continuou atrás dela.");
            yield return null;
        }
        Assert.AreEqual(1, PlayerPrefs.GetInt(ModoExplorar.Lembrar), "Não guardou a escolha.");
    }

    static void Colocar(GameObject player, Vector3 lugar)
    {
        var corpo = player.GetComponent<CharacterController>();
        corpo.enabled = false;
        player.transform.position = new Vector3(lugar.x, 0.17f, lugar.z);
        corpo.enabled = true;
        Physics.SyncTransforms();
    }
}
