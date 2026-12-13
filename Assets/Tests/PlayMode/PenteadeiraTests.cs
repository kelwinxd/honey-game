using System.Collections;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Penteadeira do quarto da menina: é sólida e a gaveta abre e fecha pela mira.
public class PenteadeiraTests
{
    [UnityTest]
    public IEnumerator AGavetaAbreEFechaEOMovelESolido()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        var player = GameObject.FindWithTag("Player");
        var corpo = player.GetComponent<CharacterController>();
        var interacao = player.GetComponent<Interacao>();
        var gaveta = Object.FindObjectOfType<Gaveta>();
        Vector3 fechada = gaveta.transform.position;

        // Anda contra o móvel: ela tem de parar antes da parede.
        player.GetComponent<FirstPersonController>().enabled = false;
        corpo.enabled = false;
        player.transform.position = new Vector3(2.75f, 0.17f, 4.4f);
        corpo.enabled = true;
        for (int i = 0; i < 40; i++)
        {
            corpo.Move(Vector3.forward * 0.05f);
            yield return null;
        }
        Assert.Less(player.transform.position.z, 5.3f, "Atravessou a penteadeira.");

        yield return Mirar(player, gaveta);
        Assert.AreSame(gaveta, interacao.Alvo, "Não consegue mirar na gaveta fechada.");
        interacao.TentarInteragir();
        yield return new WaitForSeconds(0.9f);
        Assert.IsTrue(gaveta.Aberta);
        Assert.AreEqual(0.24f, fechada.z - gaveta.transform.position.z, 0.01f, "Não abriu para o lado do quarto.");

        yield return Mirar(player, gaveta);
        Assert.AreSame(gaveta, interacao.Alvo, "Não consegue mirar na gaveta aberta.");
        interacao.TentarInteragir();
        yield return new WaitForSeconds(0.9f);
        Assert.IsFalse(gaveta.Aberta);
        Assert.Less(Vector3.Distance(fechada, gaveta.transform.position), 0.001f, "Não voltou ao lugar.");
    }

    static IEnumerator Mirar(GameObject player, Gaveta gaveta)
    {
        Transform olhos = player.transform.Find("PlayerCameraRoot");
        Vector3 alvo = gaveta.GetComponent<Collider>().bounds.center;
        player.transform.rotation = Quaternion.identity;
        olhos.LookAt(alvo);
        yield return new WaitForSeconds(0.1f);
    }
}
