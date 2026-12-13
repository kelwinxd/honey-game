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

// Testes do modelo da lanterna na mão da menina. A pilha é testada em InteracaoTests.
public class LanternaNaMaoTests
{
    GameObject player;
    Lanterna lanterna;
    Transform modelo, botao;
    GameObject mao;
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
        var visual = Object.FindObjectOfType<LanternaNaMao>().transform;
        mao = visual.Find("Mao").gameObject;
        modelo = visual.GetComponentsInChildren<Transform>(true).First(t => t.name == "Lanterna");
        botao = modelo.Find("Botao");
        luz = modelo.Find("Luz").GetComponent<Light>();
        animator = modelo.GetComponent<Animator>();
        Colocar(5.5f, 1.5f); // no corredor, com espaço na frente
        yield return null;
    }

    [UnityTest]
    public IEnumerator SoApareceDepoisDePegarELigaComOBotao()
    {
        Assert.IsFalse(mao.activeSelf, "A mão apareceu antes de ela pegar a lanterna.");

        lanterna.Receber();
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(mao.activeSelf, "A mão não apareceu.");
        Assert.IsFalse(modelo.gameObject.activeSelf, "A lanterna apareceu antes de a mão chegar nela.");
        yield return new WaitForSeconds(1f);
        Assert.IsTrue(modelo.gameObject.activeSelf);
        Assert.IsFalse(luz.enabled, "Veio ligada.");
        float desligado = botao.localPosition.z;

        lanterna.Alternar();
        yield return new WaitForSeconds(0.1f);
        Assert.IsFalse(luz.enabled, "Acendeu antes de o polegar apertar.");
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
        yield return new WaitForSeconds(2f); // pegar, apertar e acender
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
        yield return new WaitForSeconds(1.5f);
        Assert.IsTrue(Physics.Raycast(Camera.main.transform.position, Vector3.forward, out RaycastHit parede, 2f, 1));
        Assert.Less(luz.transform.position.z, parede.point.z, "A lente atravessou a parede.");
    }

    [UnityTest]
    public IEnumerator FicaPresaNaMaoEApontaParaAFrente()
    {
        lanterna.Receber();
        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual("Encaixe", modelo.parent.name);
        Assert.Less(modelo.localPosition.magnitude, 0.001f);
        Assert.AreEqual(1f, modelo.lossyScale.x, 0.01f);
        Assert.Less(Vector3.Angle(modelo.forward, Camera.main.transform.forward), 10f, "A lanterna está torta na mão.");
    }

    [UnityTest]
    public IEnumerator EnfraquecePertoDaToalhaMasNaoNaEscada()
    {
        lanterna.Receber();
        lanterna.Alternar();
        yield return new WaitForSeconds(2f);
        float cheia = luz.intensity; // no corredor, longe de tudo

        Colocar(2.25f, 5.7f, -2.83f); // de frente para a mesa da cozinha
        player.transform.Find("PlayerCameraRoot").localRotation = Quaternion.Euler(25f, 0f, 0f);
        yield return new WaitForSeconds(0.5f);
        Assert.Less(luz.intensity, cheia * 0.6f, "A toalha ficaria estourada.");

        // De cima da escada, a luz cruza a proteção invisível, que não pode contar.
        Colocar(7f, 4.75f, -2.1f); // aqui não há parede atrás dela
        player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(Physics.Raycast(luz.transform.position, luz.transform.forward, out RaycastHit protecao, 1.2f, 1 << 2, QueryTriggerInteraction.Ignore)
                      && protecao.collider.name.StartsWith("Protecao"), "O teste não mirou na proteção.");
        Assert.Greater(luz.intensity, cheia * 0.8f, "A proteção invisível enfraqueceu a luz.");
    }

    bool Estado(string nome) => animator.GetCurrentAnimatorStateInfo(0).IsName(nome);

    void Colocar(float x, float z, float y = 0.17f)
    {
        player.GetComponent<CharacterController>().enabled = false;
        player.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.identity);
        player.transform.Find("PlayerCameraRoot").localRotation = Quaternion.identity;
        Physics.SyncTransforms();
    }
}
