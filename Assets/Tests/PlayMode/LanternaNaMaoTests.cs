using System.Collections;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes do modelo da lanterna na mão da menina. A pilha é testada em InteracaoTests.
public class LanternaNaMaoTests
{
    GameObject player;
    Lanterna lanterna;
    Transform modelo, botao;
    Light luz;
    Animator animator;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        player = GameObject.FindWithTag("Player");
        player.GetComponent<FirstPersonController>().enabled = false;
        lanterna = player.GetComponent<Lanterna>();
        modelo = Object.FindObjectOfType<LanternaNaMao>().transform.Find("Lanterna");
        botao = modelo.Find("Botao");
        luz = modelo.Find("Luz").GetComponent<Light>();
        animator = modelo.GetComponent<Animator>();
        Colocar(5.5f, 1.5f); // no corredor, com espaço na frente
        yield return null;
    }

    [UnityTest]
    public IEnumerator SoApareceDepoisDePegarELigaComOBotao()
    {
        Assert.IsFalse(modelo.gameObject.activeSelf, "Apareceu na mão antes de ela pegar.");

        lanterna.Receber();
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(modelo.gameObject.activeSelf);
        Assert.IsFalse(luz.enabled, "Veio ligada.");
        float desligado = botao.localPosition.z;

        lanterna.Alternar();
        yield return new WaitForSeconds(0.8f);
        Assert.IsTrue(luz.enabled, "Não iluminou.");
        Assert.AreEqual(0.0058f, botao.localPosition.z - desligado, 0.0005f, "O botão não deslizou.");

        lanterna.Alternar();
        yield return new WaitForSeconds(0.8f);
        Assert.IsFalse(luz.enabled, "Não apagou.");
        Assert.AreEqual(desligado, botao.localPosition.z, 0.0005f, "O botão não voltou.");
    }

    [UnityTest]
    public IEnumerator PiscaComPilhaFracaEVoltaComPilhaNova()
    {
        lanterna.Receber();
        lanterna.Alternar();
        yield return new WaitForSeconds(0.8f);
        Assert.IsTrue(Estado("Acesa"));

        lanterna.Gastar(100f);
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(Estado("Piscando"), "Não piscou com a pilha fraca.");

        lanterna.PorPilha();
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(Estado("Acesa"), "Continuou piscando com pilha nova.");

        lanterna.Gastar(9999f);
        yield return new WaitForSeconds(0.8f);
        Assert.IsFalse(luz.enabled, "Iluminou sem pilha.");
    }

    [UnityTest]
    public IEnumerator NaoEntraNaParede()
    {
        lanterna.Receber();
        Colocar(5.5f, 9.5f); // quase encostada na parede do fundo
        yield return new WaitForSeconds(1f);
        Assert.IsTrue(Physics.Raycast(Camera.main.transform.position, Vector3.forward, out RaycastHit parede, 2f, 1));
        Assert.Less(luz.transform.position.z, parede.point.z, "A lente atravessou a parede.");
    }

    bool Estado(string nome) => animator.GetCurrentAnimatorStateInfo(0).IsName(nome);

    void Colocar(float x, float z)
    {
        player.GetComponent<CharacterController>().enabled = false;
        player.transform.SetPositionAndRotation(new Vector3(x, 0.17f, z), Quaternion.identity);
        player.transform.Find("PlayerCameraRoot").localRotation = Quaternion.identity;
        Physics.SyncTransforms();
    }
}
