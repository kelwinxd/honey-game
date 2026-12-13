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

// O Outro Lado: atravessar um vidro quebrado, o que muda lá, e os três estados do vidro.
public class OutroLadoTests
{
    GameObject player;
    Interacao interacao;
    StarterAssetsInputs entrada;
    Homem homem;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        player = GameObject.FindWithTag("Player");
        interacao = player.GetComponent<Interacao>();
        entrada = player.GetComponent<StarterAssetsInputs>();
        homem = Object.FindObjectOfType<Homem>();
        yield return null;
    }

    [UnityTest]
    public IEnumerator AtravessaEVoltaPeloVidroQuebrado()
    {
        homem.gameObject.SetActive(false);
        Color ambiente = RenderSettings.ambientLight;
        int luzes = LuzesDaCasa();
        Assert.Greater(luzes, 0);

        yield return Usar(Quebrado());
        Assert.IsTrue(OutroLado.Ativo, "Não atravessou.");
        Assert.AreEqual(0, LuzesDaCasa(), "Ficou alguma luz acesa do Outro Lado.");
        Assert.AreNotEqual(ambiente, RenderSettings.ambientLight);
        entrada.MoveInput(new Vector2(1f, 1f));
        entrada.LookInput(new Vector2(1f, 1f));
        Assert.AreEqual(new Vector2(1f, 1f), entrada.move, "Andar para os lados não muda.");
        Assert.AreEqual(new Vector2(1f, -1f), entrada.look, "Com a imagem virada, o mouse vertical deveria trocar.");
        // A mão é virada junto com a imagem; somando as duas viradas, ela aparece normal na tela.
        var mao = Object.FindObjectOfType<LanternaNaMao>().transform;
        Assert.Less(mao.lossyScale.y, 0f);
        entrada.MoveInput(Vector2.zero);
        entrada.LookInput(Vector2.zero);

        yield return Usar(Quebrado());
        Assert.IsFalse(OutroLado.Ativo, "Não voltou.");
        Assert.AreEqual(luzes, LuzesDaCasa(), "A casa real não voltou como era.");
        Assert.AreEqual(ambiente, RenderSettings.ambientLight);
        Assert.IsFalse(entrada.DePontaCabeca);
        Assert.Greater(mao.lossyScale.y, 0f);
        Assert.IsTrue(player.GetComponent<FirstPersonController>().enabled, "Não voltou a andar.");
    }

    [UnityTest]
    public IEnumerator OUrsinhoPassaDeUmLadoParaOOutroSemVirarDoAvesso()
    {
        homem.gameObject.SetActive(false);
        var urso = Object.FindObjectOfType<Ursinho>();
        Vector3 escala = urso.transform.lossyScale;
        urso.Interagir(interacao);
        yield return new WaitForSeconds(1.5f);
        Assert.IsTrue(urso.NaMao);

        yield return Usar(Quebrado());
        Assert.IsTrue(OutroLado.Ativo);
        player.GetComponent<MaoEsquerda>().Jogar();
        yield return new WaitForSeconds(2f);
        Assert.IsFalse(urso.NaMao);
        Assert.Less(Vector3.Distance(escala, urso.transform.lossyScale), 0.001f, "O ursinho ficou virado do avesso.");
        Assert.Greater(urso.transform.position.y, -0.1f, "O ursinho caiu para fora da casa.");
    }

    [UnityTest]
    public IEnumerator DoOutroLadoOHomemNaoVeNemOuve()
    {
        yield return Usar(Quebrado());
        Assert.IsTrue(OutroLado.Ativo);

        homem.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(player.transform.position + new Vector3(0f, 0f, 1.5f));
        homem.transform.forward = Vector3.back;
        homem.Ouvir(player.transform.position, 20f);
        for (float t = 0f; t < 2f; t += Time.deltaTime)
        {
            Assert.AreEqual(EstadoDoHomem.Patrulhando, homem.Estado, "Ele percebeu a menina do Outro Lado.");
            yield return null;
        }
        Assert.IsTrue(homem.GetComponentsInChildren<Renderer>().All(r => r.forceRenderingOff), "Dá para vê-lo.");
    }

    [UnityTest]
    public IEnumerator SoOTrincadoQuebraEQuebrarChamaOHomem()
    {
        var vidro = Object.FindObjectsOfType<Vidro>().First(v => v.Estado == EstadoDoVidro.Trincado && v.transform.position.y > 0f);
        Assert.AreEqual("", vidro.Acao, "Trincado ainda não é passagem.");

        // Joga o ursinho de verdade, de frente para o vidro.
        Vector3 chao = vidro.transform.position + vidro.transform.forward * 1.4f;
        chao.y = 0.17f;
        Colocar(chao);
        player.GetComponent<FirstPersonController>().enabled = false;
        var urso = Object.FindObjectOfType<Ursinho>();
        urso.Segurar();
        Vector3 olhos = player.GetComponent<Esconder>().Olhos;
        urso.transform.position = olhos + (vidro.transform.position - olhos).normalized * 0.3f;
        urso.Soltar(olhos, (vidro.transform.position - olhos).normalized * 7f);

        for (float t = 0f; t < 2f && vidro.Estado != EstadoDoVidro.Quebrado; t += Time.deltaTime) yield return null;
        Assert.AreEqual(EstadoDoVidro.Quebrado, vidro.Estado, "O ursinho não quebrou o vidro.");
        Assert.AreEqual("atravessar", vidro.Acao);
        Assert.AreEqual(EstadoDoHomem.Procurando, homem.Estado, "O Homem não ouviu.");
        Assert.IsTrue(homem.Investigando);
    }

    [UnityTest]
    public IEnumerator TodoVidroDaCasaPodeSerAtravessado()
    {
        homem.gameObject.SetActive(false);
        var vidros = Object.FindObjectsOfType<Vidro>();
        Assert.AreEqual(5, vidros.Length); // penteadeira, banheiro, TV e duas janelas
        foreach (var vidro in vidros)
        {
            if (vidro.Estado == EstadoDoVidro.Trincado) vidro.Quebrar();
            Assert.AreEqual(EstadoDoVidro.Quebrado, vidro.Estado, vidro.transform.parent.name);
            bool antes = OutroLado.Ativo;
            yield return Usar(vidro);
            Assert.AreNotEqual(antes, OutroLado.Ativo, $"Não atravessou: {vidro.transform.parent.name}");
        }
    }

    // ---------- Ajudas ----------

    static Vidro Quebrado() => Object.FindObjectsOfType<Vidro>().First(v => v.Estado == EstadoDoVidro.Quebrado);

    static int LuzesDaCasa() => Object.FindObjectsOfType<Light>().Count(l => l.enabled && l.GetComponentInParent<Camera>() == null);

    // Chega perto do vidro, mira nele e aperta E, como no jogo.
    IEnumerator Usar(Vidro vidro)
    {
        var controle = player.GetComponent<FirstPersonController>();
        controle.enabled = false;
        Vector3 chao = vidro.transform.position + vidro.transform.forward * 1.1f;
        chao.y = vidro.transform.position.y > 0f ? 0.17f : -2.83f;
        Colocar(chao);
        yield return new WaitForSeconds(0.1f);
        var olhos = player.transform.Find("PlayerCameraRoot");
        olhos.LookAt(vidro.transform.position);
        yield return null;
        olhos.LookAt(vidro.transform.position);

        Assert.IsTrue(interacao.TentarInteragir(), $"Nada para usar em {vidro.transform.parent.name}.");
        yield return new WaitForSeconds(1.6f);
        Assert.IsFalse(OutroLado.Atravessando);
    }

    void Colocar(Vector3 posicao)
    {
        var corpo = player.GetComponent<CharacterController>();
        corpo.enabled = false;
        player.transform.position = posicao;
        corpo.enabled = true;
        Physics.SyncTransforms();
    }
}
