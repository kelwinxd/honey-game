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

// Os passos da menina e o som da chave. Se soam bem, só uma pessoa pode dizer.
public class PassosDaMeninaTests
{
    const string CaminhoDaCena = "Assets/Scenes/AndarDeCima.unity";

    GameObject player;
    StarterAssetsInputs teclas;
    PassosDaMenina passos;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            CaminhoDaCena, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        player = GameObject.FindWithTag("Player");
        teclas = player.GetComponent<StarterAssetsInputs>();
        passos = player.GetComponent<PassosDaMenina>();
        Colocar(5.5f, 2f); // começo do corredor, com o caminho livre à frente
        yield return new WaitForSeconds(0.5f);
    }

    [UnityTest]
    public IEnumerator ParadaNaoFazSom()
    {
        int antes = passos.Pisadas;
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(antes, passos.Pisadas);
    }

    [UnityTest]
    public IEnumerator AndandoElaPisaNoRitmoDoCaminho()
    {
        int antes = passos.Pisadas;
        float z = player.transform.position.z;
        yield return Andar(1.6f, false);

        float metros = player.transform.position.z - z;
        Assert.Greater(metros, 2.5f, "Ela mal andou: o teste não provou nada.");
        Assert.That(passos.Pisadas - antes, Is.InRange(Mathf.FloorToInt(metros / 1.3f), Mathf.CeilToInt(metros / 1.3f) + 1),
            $"Pisadas demais ou de menos em {metros:0.0} m.");
        var pes = player.GetComponentsInChildren<EmissorDeSom>().First(e => e.name == "Sons_PesDela");
        StringAssert.StartsWith("PassoMenina", pes.UltimoSom.name);

        antes = passos.Pisadas;
        yield return new WaitForSeconds(0.8f);
        Assert.LessOrEqual(passos.Pisadas - antes, 1, "Continuou pisando depois de parar.");
    }

    // Acordar na cama muda a posição de uma vez: não é um passo.
    [UnityTest]
    public IEnumerator SerLevadaDeUmLugarAOutroNaoFazPasso()
    {
        int antes = passos.Pisadas;
        Colocar(5.5f, 8f);
        yield return null;
        yield return null;
        Assert.AreEqual(antes, passos.Pisadas);
    }

    [UnityTest]
    public IEnumerator AChaveGiraAntesDeOPortaozinhoAbrir()
    {
        var portao = Object.FindObjectsOfType<Porta>().First(p => p.name == "Porta_Portaozinho");
        var emissor = portao.GetComponentInChildren<EmissorDeSom>();
        player.GetComponent<Inventario>().Guardar(TipoDeItem.ChaveDoPortaozinho);
        Colocar(7.2f, 2f);
        portao.Interagir(player.GetComponent<Interacao>());

        float limite = Time.time + 2f;
        while (emissor.UltimoSom == null && Time.time < limite) yield return null;
        Assert.AreEqual("Destrancar", emissor.UltimoSom?.name, "A chave não fez som.");
        Assert.IsFalse(portao.Aberta, "Abriu antes de a chave girar.");

        yield return new WaitForSeconds(2f);
        Assert.IsTrue(portao.Aberta);
        Assert.AreNotEqual("Destrancar", emissor.UltimoSom.name, "Abriu sem o som do portão.");
    }

    IEnumerator Andar(float segundos, bool correndo)
    {
        player.transform.rotation = Quaternion.identity; // de frente para o fundo do corredor
        teclas.sprint = correndo;
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            teclas.move = Vector2.up;
            yield return null;
        }
        teclas.move = Vector2.zero;
        teclas.sprint = false;
    }

    void Colocar(float x, float z)
    {
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.position = new Vector3(x, 0.17f, z);
        controller.enabled = true;
        Physics.SyncTransforms();
    }
}
