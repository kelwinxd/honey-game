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

// Testes da etapa 5: o Homem patrulha, vê, persegue, procura e captura.
public class HomemIATests
{
    const string CaminhoDaCena = "Assets/Scenes/AndarDeCima.unity";

    Homem homem;
    NavMeshAgent agente;
    VisaoDoHomem visao;
    TelaFinal tela;
    GameObject player;
    CharacterController controller;
    Esconder esconder;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            CaminhoDaCena, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        homem = Object.FindObjectOfType<Homem>();
        agente = homem.GetComponent<NavMeshAgent>();
        visao = homem.GetComponent<VisaoDoHomem>();
        tela = Object.FindObjectOfType<TelaFinal>();
        player = GameObject.FindWithTag("Player");
        controller = player.GetComponent<CharacterController>();
        esconder = player.GetComponent<Esconder>();
        player.GetComponent<FirstPersonController>().enabled = false;
        yield return null;
    }

    [TearDown]
    public void VelocidadeNormal() => Time.timeScale = 1f;

    [UnityTest]
    public IEnumerator PatrulhaOAndarDeCimaAbrindoAsPortasSemDescer()
    {
        // Dentro do armário, ela não é vista e a patrulha segue.
        esconder.Entrar(Achar("Armario"));
        yield return new WaitForSeconds(0.8f);

        Time.timeScale = 4f;
        bool foiAoBanheiro = false, foiAosBrinquedos = false, foiAoQuarto = false;
        float limite = Time.time + 100f;
        while (Time.time < limite && !(foiAoBanheiro && foiAosBrinquedos && foiAoQuarto))
        {
            Vector3 p = homem.transform.position;
            Assert.Greater(p.y, -0.5f, "Desceu com o portãozinho trancado.");
            foiAoBanheiro |= p.x < 3.7f && p.z > 6.2f;
            foiAosBrinquedos |= p.x > 8.3f && p.z < 4.8f;
            foiAoQuarto |= p.x < 3.7f && p.z < 5.8f;
            yield return null;
        }
        Assert.IsTrue(foiAoBanheiro, "Não entrou no banheiro.");
        Assert.IsTrue(foiAosBrinquedos, "Não entrou nos brinquedos.");
        Assert.IsTrue(foiAoQuarto, "Não entrou no quarto da criança.");
        Assert.IsFalse(tela.Ativa, "Pegou a menina escondida sem ter visto onde ela entrou.");
    }

    [UnityTest]
    public IEnumerator ComOPortaoAbertoDesceAteOTerreo()
    {
        esconder.Entrar(Achar("Armario"));
        yield return new WaitForSeconds(0.8f);
        player.GetComponent<Inventario>().Guardar(TipoDeItem.ChaveDoPortaozinho);
        Object.FindObjectsOfType<Porta>().First(p => p.name == "Porta_Portaozinho")
            .Interagir(player.GetComponent<Interacao>());

        Time.timeScale = 4f;
        bool escritorio = false, garagem = false;
        float limite = Time.time + 220f;
        while (Time.time < limite && !(escritorio && garagem))
        {
            Vector3 p = homem.transform.position;
            escritorio |= p.y < -2.5f && p.x < 3.7f && p.z < 4.8f;
            garagem |= p.y < -2.5f && p.x > 8.3f && p.z > 5.2f;
            yield return null;
        }
        Assert.IsTrue(garagem, "Não chegou à garagem.");
        Assert.IsTrue(escritorio, "Não chegou ao escritório.");
    }

    [UnityTest]
    public IEnumerator SoVeAFrenteESemParedeNoMeio()
    {
        homem.enabled = false; // só a visão interessa aqui
        agente.enabled = false;

        Colocar(5.5f, 3.5f);
        Virar(new Vector3(5.5f, 0f, 8.5f), Vector3.back);
        yield return null;
        Assert.IsTrue(visao.Ve(esconder), "Não viu a menina no corredor, de frente.");

        Virar(new Vector3(5.5f, 0f, 8.5f), Vector3.forward);
        Assert.IsFalse(visao.Ve(esconder), "Viu pelas costas.");

        Colocar(2.6f, 3.5f); // dentro do quarto, com a porta fechada
        Virar(new Vector3(5.5f, 0f, 3.5f), Vector3.left);
        Assert.IsFalse(visao.Ve(esconder), "Viu através da porta fechada.");
    }

    [UnityTest]
    public IEnumerator PersegueCapturaEDaParaRecomecar()
    {
        Colocar(5.5f, 2f);
        agente.Warp(new Vector3(5.5f, 0f, 8f));
        homem.transform.forward = Vector3.back;

        yield return EsperarEstado(EstadoDoHomem.Perseguindo, 2f);
        Assert.IsFalse(tela.Ativa, "Capturou de longe.");
        yield return EsperarEstado(EstadoDoHomem.Capturou, 5f);
        Assert.IsTrue(tela.Ativa);
        yield return new WaitForSeconds(1f);
        Assert.Greater(Vector3.Distance(homem.transform.position, player.transform.position), 0.6f,
            "Atravessou a menina ao capturar.");

        tela.Recomecar();
        yield return null;
        yield return null;
        Assert.Less(GameObject.FindWithTag("Player").transform.position.x, 4f, "Não acordou no quarto.");
        Assert.AreEqual(EstadoDoHomem.Patrulhando, Object.FindObjectOfType<Homem>().Estado);
    }

    [UnityTest]
    public IEnumerator PerdeAMeninaDeVistaProcuraEVoltaAPatrulhar()
    {
        Colocar(5.5f, 2f);
        agente.Warp(new Vector3(5.5f, 0f, 9f));
        homem.transform.forward = Vector3.back;
        yield return EsperarEstado(EstadoDoHomem.Perseguindo, 2f);

        // Some da frente dele: aparece dentro do armário, sem ele ver a entrada.
        Colocar(0.8f, 4.2f);
        yield return new WaitForSeconds(0.6f);
        esconder.Entrar(Achar("Armario"));
        yield return EsperarEstado(EstadoDoHomem.Procurando, 3f);

        Time.timeScale = 3f;
        yield return EsperarEstado(EstadoDoHomem.Patrulhando, 20f);
        Assert.IsFalse(tela.Ativa);
    }

    [UnityTest]
    public IEnumerator SeVeElaEntrarNoArmarioVaiBuscar()
    {
        Colocar(0.8f, 4.2f);
        agente.Warp(new Vector3(3.2f, 0f, 1.2f));
        homem.transform.rotation = Quaternion.LookRotation(new Vector3(-2.4f, 0f, 3f));
        yield return EsperarEstado(EstadoDoHomem.Perseguindo, 2f);

        esconder.Entrar(Achar("Armario"));
        yield return EsperarEstado(EstadoDoHomem.Capturou, 5f);
        Assert.IsTrue(tela.Ativa);
    }

    IEnumerator EsperarEstado(EstadoDoHomem estado, float segundos)
    {
        float limite = Time.time + segundos;
        while (homem.Estado != estado && Time.time < limite) yield return null;
        Assert.AreEqual(estado, homem.Estado, $"Ele está em {homem.transform.position}.");
    }

    void Virar(Vector3 posicao, Vector3 frente) =>
        homem.transform.SetPositionAndRotation(posicao, Quaternion.LookRotation(frente));

    Esconderijo Achar(string nome) => Object.FindObjectsOfType<Esconderijo>().First(e => e.name == nome);

    void Colocar(float x, float z)
    {
        controller.enabled = false;
        player.transform.position = new Vector3(x, 0.17f, z);
        controller.enabled = true;
        Physics.SyncTransforms();
    }
}
