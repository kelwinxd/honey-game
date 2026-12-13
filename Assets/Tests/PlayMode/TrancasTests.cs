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

// Testes das três trancas da porta da frente. Tudo é acionado pela mira da menina, como no jogo.
public class TrancasTests
{
    GameObject player;
    Interacao interacao;
    Inventario inventario;
    StarterAssetsInputs comandos;
    Transform olhos;
    Homem homem;
    Porta frente;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        homem = Object.FindObjectOfType<Homem>();
        player = GameObject.FindWithTag("Player");
        interacao = player.GetComponent<Interacao>();
        inventario = player.GetComponent<Inventario>();
        comandos = player.GetComponent<StarterAssetsInputs>();
        olhos = player.transform.Find("PlayerCameraRoot");
        frente = Object.FindObjectsOfType<Porta>().First(p => p.name == "Porta_Frente");
        yield return null;
    }

    [TearDown]
    public void Parar()
    {
        if (comandos != null) comandos.MoveInput(Vector2.zero);
    }

    [UnityTest]
    public IEnumerator ACorrenteSoAbreComOAlicateEFazBarulho()
    {
        var corrente = Achar("Tranca_Corrente");
        // Parado no térreo, perto da porta: ele precisa ouvir a corrente.
        homem.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(6f, -3f, 6f));
        homem.transform.forward = Vector3.forward;

        yield return Usar(corrente, 8.3f, 0.9f);
        Assert.IsFalse(corrente.Aberta, "Cortou sem o alicate.");
        Assert.IsNotEmpty(interacao.Aviso);
        Assert.AreNotEqual(EstadoDoHomem.Procurando, homem.Estado);

        var alicate = GameObject.Find("Item_Alicate").GetComponent<ItemColetavel>();
        yield return Usar(alicate, 10.3f, 6.3f);
        Assert.IsTrue(inventario.Tem(TipoDeItem.Alicate), "Não alcança o alicate na bancada.");

        yield return Usar(corrente, 8.3f, 0.9f);
        Assert.IsTrue(corrente.Aberta);
        Assert.IsFalse(Peca("Corrente_Inteira").activeSelf);
        Assert.IsTrue(Peca("Corrente_PontaPorta").activeSelf);
        Assert.AreEqual(EstadoDoHomem.Procurando, homem.Estado, "O Homem não ouviu a corrente.");
    }

    [UnityTest]
    public IEnumerator OTrincoAltoPrecisaDoBanquinho()
    {
        CenaDeTeste.SemHomem();
        var trinco = Achar("Tranca_TrincoAlto");
        var banquinho = Object.FindObjectOfType<Banquinho>();

        yield return Usar(trinco, 8.3f, 0.9f);
        Assert.IsFalse(trinco.Aberta, "Alcançou o trinco do chão.");

        // Arrasta de verdade, andando, do meio da sala até a porta.
        banquinho.transform.position = new Vector3(8.4f, -3f, 2.2f);
        Physics.SyncTransforms();
        yield return Usar(banquinho, 8.4f, 3.1f);
        Assert.IsTrue(banquinho.Arrastando);
        yield return Andar(Vector3.back, 1.6f);
        Assert.Less(banquinho.transform.position.z, 0.5f, "Não arrastou o banquinho até a porta.");
        Assert.Greater(banquinho.transform.position.z, 0.1f, "O banquinho entrou na porta.");
        interacao.TentarInteragir();
        Assert.IsFalse(banquinho.Arrastando, "Não soltou.");

        // Pula em cima dele.
        yield return new WaitForSeconds(0.3f);
        player.GetComponent<FirstPersonController>().enabled = true;
        comandos.JumpInput(true);
        comandos.MoveInput(Vector2.up);
        for (float t = 0f; t < 2f && !banquinho.Segura(player.transform); t += Time.deltaTime) yield return null;
        comandos.MoveInput(Vector2.zero);
        comandos.JumpInput(false);
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(banquinho.Segura(player.transform), $"Não subiu: ela está em {player.transform.position}.");

        yield return Mirar(trinco);
        interacao.TentarInteragir();
        Assert.IsTrue(trinco.Aberta, "Não alcançou o trinco de cima do banquinho.");
    }

    [UnityTest]
    public IEnumerator OCofreAbreComOsTresNumerosEDaAChaveDoCadeado()
    {
        CenaDeTeste.SemHomem();
        var cofre = Object.FindObjectOfType<Cofre>();
        var cadeado = Achar("Tranca_Cadeado");

        yield return Usar(cadeado, 8.3f, 0.9f);
        Assert.IsFalse(cadeado.Aberta, "Abriu sem a chave.");

        yield return Usar(cofre, 0.6f, 1.7f);
        Assert.IsFalse(cofre.Aberto, "Abriu com a senha errada.");

        // Lê as três pistas de onde a menina consegue ficar.
        var pistas = new[] { "Pista_Espelho", "Pista_Geladeira", "Pista_Lavanderia" }
            .Select(n => GameObject.Find(n).GetComponent<Pista>()).ToArray();
        yield return Usar(pistas[0], 2f, 8.9f, 0.17f);
        StringAssert.Contains(pistas[0].Numero.ToString(), interacao.Aviso);
        yield return Usar(pistas[1], 0.5f, 8.6f);
        StringAssert.Contains(pistas[1].Numero.ToString(), interacao.Aviso);
        yield return Usar(pistas[2], 5.8f, 9f);
        StringAssert.Contains(pistas[2].Numero.ToString(), interacao.Aviso);

        for (int i = 0; i < 3; i++)
        {
            var disco = GameObject.Find("Disco_" + (i + 1)).GetComponent<DiscoDoCofre>();
            while (disco.Numero != pistas[i].Numero)
            {
                yield return Usar(disco, 0.6f, 1.5f);
                yield return new WaitForSeconds(0.3f);
            }
        }
        yield return Usar(cofre, 0.6f, 1.7f);
        Assert.IsTrue(cofre.Aberto, "Não abriu com a senha certa.");
        yield return new WaitForSeconds(1.2f);

        var chave = GameObject.Find("Item_ChaveCadeado").GetComponent<ItemColetavel>();
        yield return Usar(chave, 0.7f, 1.6f);
        Assert.IsTrue(inventario.Tem(TipoDeItem.ChaveDoCadeado), "Não alcança a chave dentro do cofre.");

        yield return Usar(cadeado, 8.3f, 0.9f);
        Assert.IsTrue(cadeado.Aberta);
        Assert.IsFalse(Peca("Cadeado_Corpo").activeSelf);
    }

    [UnityTest]
    public IEnumerator APortaSoAbreSemNenhumaTranca()
    {
        CenaDeTeste.SemHomem();
        var trancas = Object.FindObjectsOfType<Tranca>();
        Assert.AreEqual(3, trancas.Length);
        foreach (var t in trancas)
        {
            frente.Interagir(interacao);
            frente.Abrir(); // o Homem também não consegue
            yield return null;
            Assert.IsFalse(frente.Aberta, "Abriu com tranca fechada.");
            t.Abrir();
        }
        yield return new WaitForSeconds(0.8f);
        yield return Usar(frente, 8.1f, 1.1f, -2.83f, new Vector3(8.4f, -2.05f, -0.05f));
        yield return new WaitForSeconds(1.5f);
        Assert.IsTrue(frente.Aberta, "Sem trancas, a porta não abriu.");
    }

    // ---------- Ajudantes ----------

    static Tranca Achar(string nome) => GameObject.Find(nome).GetComponent<Tranca>();

    GameObject Peca(string nome) =>
        frente.transform.parent.GetComponentsInChildren<Transform>(true).First(t => t.name == nome).gameObject;

    // Põe a menina num lugar, mira na coisa e aperta E.
    IEnumerator Usar(MonoBehaviour coisa, float x, float z, float y = -2.83f, Vector3? ponto = null)
    {
        var corpo = player.GetComponent<CharacterController>();
        player.GetComponent<FirstPersonController>().enabled = false;
        corpo.enabled = false;
        player.transform.position = new Vector3(x, y, z);
        corpo.enabled = true;
        Physics.SyncTransforms();
        yield return Mirar(coisa, ponto);
        interacao.TentarInteragir();
        yield return null;
    }

    IEnumerator Mirar(MonoBehaviour coisa, Vector3? ponto = null)
    {
        player.GetComponent<FirstPersonController>().enabled = false;
        var alvo = ponto ?? coisa.GetComponent<Collider>().bounds.center;
        Vector3 d = alvo - olhos.position;
        player.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z));
        olhos.LookAt(alvo);
        yield return null;
        Assert.AreSame(coisa, interacao.Alvo, $"Não consegue mirar em {coisa.name}.");
    }

    IEnumerator Andar(Vector3 rumo, float segundos)
    {
        player.transform.rotation = Quaternion.LookRotation(rumo);
        player.GetComponent<FirstPersonController>().enabled = true;
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            comandos.MoveInput(Vector2.up);
            yield return null;
        }
        comandos.MoveInput(Vector2.zero);
        yield return null;
    }
}
