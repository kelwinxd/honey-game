using System.Collections;
using System.Linq;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes da etapa 6: qual som o Homem faz, e quando. Se assusta, só uma pessoa pode dizer.
public class SonsDoHomemTests
{
    const string CaminhoDaCena = "Assets/Scenes/AndarDeCima.unity";

    Homem homem;
    SonsDoHomem sons;
    NavMeshAgent agente;
    EmissorDeSom pes, boca;
    GameObject player;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            CaminhoDaCena, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        homem = Object.FindObjectOfType<Homem>();
        sons = homem.GetComponent<SonsDoHomem>();
        agente = homem.GetComponent<NavMeshAgent>();
        var emissores = homem.GetComponentsInChildren<EmissorDeSom>();
        pes = emissores.First(e => e.name == "Sons_Pes");
        boca = emissores.First(e => e.name == "Sons_Boca");
        player = GameObject.FindWithTag("Player");
        player.GetComponent<FirstPersonController>().enabled = false;
        yield return null;
    }

    // Ela está no quarto, sem ver o Homem: os passos precisam soar assim mesmo.
    [UnityTest]
    public IEnumerator PisaNaMadeiraMesmoForaDaVista()
    {
        yield return new WaitForSeconds(5f);
        Assert.That(sons.PassosDados, Is.InRange(4, 14), "Passos demais ou de menos em 5 segundos.");
        StringAssert.StartsWith("Passo", pes.UltimoSom.name);
        Assert.AreEqual(1f, pes.GetComponent<AudioSource>().spatialBlend, "O som precisa vir do lugar dele.");
    }

    [UnityTest]
    public IEnumerator ParadoNaoFazPassos()
    {
        homem.enabled = false;
        agente.ResetPath();
        agente.velocity = Vector3.zero;
        // Com o Homem desligado, ninguém mais atualiza a animação: sem isto ela continuaria andando.
        homem.GetComponentInChildren<Animator>().SetFloat("Velocidade", 0f);
        yield return new WaitForSeconds(1.5f);
        int antes = sons.PassosDados;
        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual(antes, sons.PassosDados);
    }

    [UnityTest]
    public IEnumerator ResmungaPatrulhandoEGritaAoVerAMenina()
    {
        yield return new WaitForSeconds(3.5f);
        StringAssert.StartsWith("Resmungo", boca.UltimoSom.name);

        Colocar(5.5f, 2f);
        agente.Warp(new Vector3(5.5f, 0f, 9f));
        homem.transform.forward = Vector3.back;
        float limite = Time.time + 2f;
        while (homem.Estado != EstadoDoHomem.Perseguindo && Time.time < limite) yield return null;
        yield return null;
        StringAssert.StartsWith("Viu", boca.UltimoSom.name);

        // Ela some da frente dele: ele chama por ela.
        Colocar(0.8f, 4.2f);
        yield return new WaitForSeconds(0.6f);
        player.GetComponent<Esconder>().Entrar(Object.FindObjectsOfType<Esconderijo>().First(e => e.name == "Armario"));
        yield return EsperarSom("Procura", 5f);
    }

    [UnityTest]
    public IEnumerator PatrulhandoEleChamaMyHoneyNoTomGravado()
    {
        player.GetComponent<Esconder>().Entrar(Object.FindObjectsOfType<Esconderijo>().First(e => e.name == "Armario"));
        Time.timeScale = 4f;
        float limite = Time.time + 60f;
        while (!Disse("Honey") && !Disse("Patrulha") && Time.time < limite) yield return null;
        Assert.IsTrue(Disse("Honey") || Disse("Patrulha"), "Um minuto de patrulha sem falar nada.");
        Assert.AreEqual(1f, boca.GetComponent<AudioSource>().pitch, "A fala mudou de tom.");
    }

    [UnityTest]
    public IEnumerator OuvindoUmBarulhoElePergunta()
    {
        player.GetComponent<Esconder>().Entrar(Object.FindObjectsOfType<Esconderijo>().First(e => e.name == "Armario"));
        homem.Ouvir(new Vector3(5.5f, 0f, 3.5f), 50f);
        Assert.IsTrue(homem.Investigando);
        yield return EsperarSom("Barulho", 3f);
    }

    [UnityTest]
    public IEnumerator NasCapturasAFalaTocaInteiraAntesDeEscurecer()
    {
        var chance = Object.FindObjectOfType<SegundaChance>();
        var escuro = GameObject.Find("HUD/EscuroDaCaptura").GetComponent<CanvasGroup>();
        yield return SerPega();
        Assert.IsTrue(chance.JaFoiPega);
        Assert.AreEqual("Aviso", boca.UltimoSom.name);
        yield return new WaitForSeconds(boca.UltimoSom.length - 0.1f);
        Assert.AreEqual(0f, escuro.alpha, "A tela escureceu no meio da fala.");
        Assert.AreEqual("Aviso", boca.UltimoSom.name, "Outro som tomou o lugar do aviso.");
        Assert.IsFalse(sons.Abafado);

        float limite = Time.time + 8f;
        while (chance.EmCena && Time.time < limite) yield return null;
        player.GetComponent<FirstPersonController>().enabled = false;
        yield return SerPega();
        Assert.AreEqual("Fim", boca.UltimoSom.name);
    }

    IEnumerator SerPega()
    {
        Colocar(5.5f, 3.5f);
        agente.Warp(new Vector3(5.5f, 0f, 6f));
        homem.transform.forward = Vector3.back;
        float limite = Time.time + 8f;
        while (homem.Estado != EstadoDoHomem.Capturou && Time.time < limite) yield return null;
        Assert.AreEqual(EstadoDoHomem.Capturou, homem.Estado, "Ele não a pegou.");
    }

    IEnumerator EsperarSom(string nome, float segundos)
    {
        float limite = Time.time + segundos;
        while (!Disse(nome) && Time.time < limite) yield return null;
        Assert.IsTrue(Disse(nome), $"Esperava uma fala {nome}; a última foi {boca.UltimoSom?.name}.");
    }

    bool Disse(string nome) => boca.UltimoSom != null && boca.UltimoSom.name.StartsWith(nome);

    [UnityTest]
    public IEnumerator OsGolesSoamQuandoAGarrafaEstaNaBoca()
    {
        homem.enabled = false; // parado, para só beber
        agente.ResetPath();
        agente.velocity = Vector3.zero;
        yield return new WaitForSeconds(0.5f);
        var animator = homem.GetComponentInChildren<Animator>();
        animator.SetFloat("Velocidade", 0f); // com a IA desligada, ninguém zera por nós
        animator.SetTrigger("Beber");

        yield return new WaitForSeconds(1.3f);
        Assert.IsFalse(Engoliu(), "Engoliu antes de a garrafa chegar à boca.");
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(Engoliu(), "Bebeu em silêncio.");
    }

    [UnityTest]
    public IEnumerator NaPatrulhaEleParaEBebeDeVerdade()
    {
        // No armário, ela não é vista e a patrulha segue.
        player.GetComponent<Esconder>().Entrar(Object.FindObjectsOfType<Esconderijo>().First(e => e.name == "Armario"));
        Time.timeScale = 3f;
        float limite = Time.time + 45f;
        while (!Engoliu() && Time.time < limite) yield return null;
        Assert.IsTrue(Engoliu(), "Passou pelo ponto de beber sem dar um gole.");
    }

    [TearDown]
    public void VelocidadeNormal() => Time.timeScale = 1f;

    [UnityTest]
    public IEnumerator AParedeAbafaOSom()
    {
        homem.enabled = false;
        agente.enabled = false;

        Colocar(5.5f, 3.5f);
        homem.transform.position = new Vector3(5.5f, 0f, 7f);
        yield return new WaitForSeconds(1f);
        Assert.IsFalse(sons.Abafado, "Abafou no corredor, sem nada no meio.");

        Colocar(2.3f, 1.2f); // no quarto, de porta fechada
        yield return new WaitForSeconds(1f);
        Assert.IsTrue(sons.Abafado, "A parede não abafou.");
        Assert.Less(boca.GetComponent<AudioLowPassFilter>().cutoffFrequency, 2000f);
    }

    bool Engoliu() => boca.UltimoSom != null && boca.UltimoSom.name.StartsWith("Gole");

    void Colocar(float x, float z)
    {
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.position = new Vector3(x, 0.17f, z);
        controller.enabled = true;
        Physics.SyncTransforms();
    }
}
