using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes dos móveis com modelo: nenhum bloco à vista, e o que era sólido continua sólido.
public class MoveisTests
{
    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        yield return null;
    }

    [UnityTest]
    public IEnumerator TodoMovelTemModeloEContinuaSolido()
    {
        var modelos = Object.FindObjectsOfType<Transform>().Where(t => t.name.StartsWith("Modelo_")).ToArray();
        Assert.AreEqual(26, modelos.Length);

        foreach (string andar in new[] { "AndarDeCima/Moveis", "Terreo/Moveis" })
            foreach (var r in GameObject.Find(andar).GetComponentsInChildren<MeshRenderer>())
                if (r.enabled)
                    Assert.IsFalse(r.sharedMaterial.name.StartsWith("Bloco_"), $"{r.name} ainda é um bloco.");

        // Os blocos ficaram invisíveis, mas são eles que impedem a menina de atravessar o móvel.
        foreach (string movel in new[] { "AndarDeCima/Moveis/QuartoDoCasal/CamaDeCasal", "Terreo/Moveis/Sala/Sofa_Assento",
                                         "Terreo/Moveis/Cozinha/Geladeira", "Terreo/Moveis/Escritorio/Cofre" })
            Assert.IsTrue(GameObject.Find(movel).GetComponent<Collider>().enabled, $"Dá para atravessar {movel}.");
        yield return null;
    }

    [UnityTest]
    public IEnumerator OPortaozinhoNovoGiraComAPorta()
    {
        var porta = Object.FindObjectsOfType<Porta>().First(p => p.name == "Porta_Portaozinho");
        var player = GameObject.FindWithTag("Player");
        Transform modelo = porta.transform.Find("Modelo_Portaozinho");
        Quaternion antes = modelo.rotation;

        player.GetComponent<Inventario>().Guardar(TipoDeItem.ChaveDoPortaozinho);
        porta.Interagir(player.GetComponent<Interacao>());
        yield return new WaitForSeconds(2.5f);
        Assert.IsTrue(porta.Aberta);
        Assert.AreEqual(90f, Quaternion.Angle(antes, modelo.rotation), 1f, "O modelo não abriu junto.");
    }
}
