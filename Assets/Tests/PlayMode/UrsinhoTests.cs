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

// Testes da mão esquerda e do ursinho: pegar, segurar, jogar e atrair o Homem.
public class UrsinhoTests
{
    GameObject player, mao;
    Interacao interacao;
    MaoEsquerda esquerda;
    Transform olhos;
    Ursinho urso;
    Homem homem;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        player = GameObject.FindWithTag("Player");
        player.GetComponent<FirstPersonController>().enabled = false;
        interacao = player.GetComponent<Interacao>();
        esquerda = player.GetComponent<MaoEsquerda>();
        olhos = player.transform.Find("PlayerCameraRoot");
        mao = Camera.main.transform.Find("MaoEsquerda").gameObject;
        urso = Object.FindObjectOfType<Ursinho>();
        homem = Object.FindObjectOfType<Homem>();
        yield return null;
    }

    [TearDown]
    public void VelocidadeNormal() => Time.timeScale = 1f;

    [UnityTest]
    public IEnumerator PegaSeguraEJoga()
    {
        CenaDeTeste.SemHomem();
        Colocar(2f, 0.9f, urso.transform.position + Vector3.up * 0.1f);
        yield return null;
        Assert.IsFalse(mao.activeSelf, "A mão apareceu sem fazer nada.");
        Assert.AreSame(urso, interacao.Alvo, "Não consegue mirar no ursinho.");

        interacao.TentarInteragir();
        yield return new WaitForSeconds(1.3f);
        Assert.AreSame(urso, esquerda.Urso);
        Assert.AreEqual("EncaixeUrso", urso.transform.parent.name);
        Assert.Less(urso.transform.localPosition.magnitude, 0.001f, "Não ficou preso na mão.");
        Assert.IsTrue(mao.activeSelf);

        Colocar(5.5f, 3.6f, new Vector3(5.5f, 1.07f, 9f)); // no corredor
        yield return new WaitForSeconds(0.2f);
        Assert.Less(urso.transform.localPosition.magnitude, 0.001f, "Saiu da mão quando ela andou.");
        esquerda.Jogar();
        yield return new WaitForSeconds(2.5f);
        Assert.IsNull(esquerda.Urso);
        Assert.IsFalse(mao.activeSelf, "A mão vazia ficou na tela.");
        Vector3 p = urso.transform.position;
        Assert.That(p.y, Is.InRange(0f, 0.3f), "Não caiu no chão.");
        Assert.Greater(p.z, 6f, "Caiu perto demais.");
        // "Jogar" toca ao sair da mão: para provar a batida, o último som tem de ser outro.
        string som = urso.GetComponent<EmissorDeSom>().UltimoSom.name;
        Assert.That(som.StartsWith("Batida") || som == "Quique", $"Bateu em silêncio (último som: {som}).");
        Assert.IsNotNull(urso.ApitoTocado, "Bateu sem o som fino de pelúcia.");

        Colocar(p.x, p.z - 0.9f, p);
        yield return null;
        Assert.AreSame(urso, interacao.Alvo, "Não dá para buscar o ursinho no chão.");
    }

    [UnityTest]
    public IEnumerator JogadoColadoNaParedeNaoAtravessa()
    {
        CenaDeTeste.SemHomem();
        esquerda.Pegar(urso);
        yield return new WaitForSeconds(1.3f);
        Colocar(5.5f, 9.55f, new Vector3(5.5f, 1.07f, 12f)); // de cara para a parede do fundo
        yield return null;
        esquerda.Jogar();
        yield return new WaitForSeconds(2f);
        Assert.Less(urso.transform.position.z, 10f, "Atravessou a parede.");
        Assert.Greater(urso.transform.position.y, -0.1f, "Atravessou o chão.");
    }

    [UnityTest]
    public IEnumerator ComOUrsinhoNaMaoAPortaAbreEEleContinuaNela()
    {
        CenaDeTeste.SemHomem();
        esquerda.Pegar(urso);
        yield return new WaitForSeconds(1.3f);
        var porta = Object.FindObjectsOfType<Porta>().First(p => p.name == "Porta_Quarto");
        porta.Interagir(interacao);
        yield return new WaitForSeconds(0.9f);
        Assert.IsTrue(porta.Aberta);
        Assert.AreSame(urso, esquerda.Urso);
    }

    [UnityTest]
    public IEnumerator AMaoAbreAMacanetaEDepoisSome()
    {
        CenaDeTeste.SemHomem();
        var porta = Object.FindObjectsOfType<Porta>().First(p => p.name == "Porta_Quarto");
        Colocar(3.15f, 3.6f, new Vector3(4f, 0.95f, 3.86f));
        yield return null;
        porta.Interagir(interacao);
        yield return null;
        Assert.IsTrue(mao.activeSelf, "A mão não apareceu.");
        Assert.IsFalse(porta.Aberta, "A porta girou antes de a mão chegar.");
        yield return new WaitForSeconds(1.2f);
        Assert.IsTrue(porta.Aberta);
        Assert.IsFalse(mao.activeSelf, "A mão ficou na tela.");
    }

    [UnityTest]
    public IEnumerator OBarulhoAtraiOHomemAteABatida()
    {
        // Ela fica no quarto, fora da vista; o ursinho bate no fim do corredor.
        Colocar(2.3f, 1.2f, new Vector3(2.3f, 1.07f, 5f));
        homem.GetComponent<NavMeshAgent>().Warp(new Vector3(5.5f, 0f, 3f));
        yield return null;

        urso.transform.position = new Vector3(5.5f, 1f, 8f);
        urso.Soltar(urso.transform.position, Vector3.down * 2f);
        yield return new WaitForSeconds(0.8f);
        Assert.AreEqual(EstadoDoHomem.Procurando, homem.Estado, "Não ouviu.");

        Time.timeScale = 3f;
        float limite = Time.time + 12f;
        while (Time.time < limite && !homem.Encarando) yield return null;
        Assert.IsTrue(homem.Encarando, "Não parou para olhar o ursinho.");
        Assert.Less(Distancia(), 1.2f, "Parou longe dele.");

        // Um segundo para virar; depois, fica parado e de frente para o ursinho.
        float comeco = Time.time;
        yield return new WaitForSeconds(1.5f);
        Vector3 lugar = homem.transform.position;
        while (homem.Encarando && Time.time < comeco + 20f)
        {
            Vector3 rumo = urso.transform.position - homem.transform.position;
            rumo.y = 0f;
            Assert.Less(Vector3.Angle(homem.transform.forward, rumo), 10f, "Não está olhando para o ursinho.");
            Assert.Less(Vector3.Distance(lugar, homem.transform.position), 0.1f, "Saiu andando.");
            yield return null;
        }
        Assert.That(Time.time - comeco, Is.InRange(5f, 8f), "Olhou por pouco tempo, ou não parou mais.");
        Assert.AreEqual(EstadoDoHomem.Patrulhando, homem.Estado, "Não voltou a patrulhar.");
    }

    [UnityTest]
    public IEnumerator EncarandoOUrsinhoEleSoNotaAMeninaDePerto()
    {
        Colocar(2.3f, 1.2f, new Vector3(2.3f, 1.07f, 5f));
        homem.GetComponent<NavMeshAgent>().Warp(new Vector3(5.5f, 0f, 5f));
        yield return null;
        urso.transform.position = new Vector3(5.5f, 0.6f, 6.5f);
        urso.Soltar(urso.transform.position, Vector3.down * 3f);
        float limite = Time.time + 6f;
        while (Time.time < limite && !homem.Encarando) yield return null;
        Assert.IsTrue(homem.Encarando);
        yield return new WaitForSeconds(1f);

        // Bem na frente dele, a 3 metros: ele continua hipnotizado.
        Vector3 h = homem.transform.position, f = homem.transform.forward;
        Colocar(h.x + f.x * 3f, h.z + f.z * 3f, h);
        yield return new WaitForSeconds(2f);
        Assert.IsTrue(homem.Encarando, "Largou o ursinho ao vê-la de longe.");

        Colocar(h.x + f.x * 1.3f, h.z + f.z * 1.3f, h); // colada nele, aí não tem jeito
        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(homem.Encarando);
        Assert.That(homem.Estado, Is.EqualTo(EstadoDoHomem.Perseguindo).Or.EqualTo(EstadoDoHomem.Capturou));
    }

    float Distancia()
    {
        Vector3 d = urso.transform.position - homem.transform.position;
        return new Vector2(d.x, d.z).magnitude;
    }

    [UnityTest]
    public IEnumerator DeLongeOuPerseguindoEleNaoSeDistrai()
    {
        Colocar(5.5f, 2f, new Vector3(5.5f, 1.07f, 9f));
        homem.GetComponent<NavMeshAgent>().Warp(new Vector3(5.5f, 0f, 9f));
        homem.transform.forward = Vector3.back;
        yield return null;

        homem.Ouvir(homem.transform.position + Vector3.forward * 20f, 8f);
        Assert.AreEqual(EstadoDoHomem.Patrulhando, homem.Estado, "Ouviu longe demais.");

        float limite = Time.time + 2f;
        while (Time.time < limite && homem.Estado != EstadoDoHomem.Perseguindo) yield return null;
        Assert.AreEqual(EstadoDoHomem.Perseguindo, homem.Estado);
        homem.Ouvir(homem.transform.position, 8f);
        Assert.AreEqual(EstadoDoHomem.Perseguindo, homem.Estado, "Largou a menina por causa do barulho.");
    }

    void Colocar(float x, float z, Vector3 mira)
    {
        player.GetComponent<CharacterController>().enabled = false;
        player.transform.SetPositionAndRotation(new Vector3(x, 0.17f, z), Quaternion.identity);
        olhos.LookAt(mira);
        Physics.SyncTransforms();
    }
}
