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

// Testes da etapa 4: esconder embaixo da cama, da mesa e dentro do armário.
public class EsconderTests
{
    const string CaminhoDaCena = "Assets/Scenes/AndarDeCima.unity";

    GameObject player;
    CharacterController controller;
    FirstPersonController controle;
    Interacao interacao;
    Esconder esconder;
    Transform olhos;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            CaminhoDaCena, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        player = GameObject.FindWithTag("Player");
        controller = player.GetComponent<CharacterController>();
        controle = player.GetComponent<FirstPersonController>();
        interacao = player.GetComponent<Interacao>();
        esconder = player.GetComponent<Esconder>();
        olhos = player.transform.Find("PlayerCameraRoot");
        yield return null;
    }

    [UnityTest]
    public IEnumerator EscondeEmbaixoDaCamaEVolta()
    {
        yield return EntrarESair("Cama", new Vector3(2f, 0.17f, 1f), new Vector3(1.3f, 0.6f, 1f),
            new Bounds(new Vector3(0.85f, 0.25f, 1.2f), new Vector3(1.1f, 0.5f, 1.8f)));
    }

    [UnityTest]
    public IEnumerator EscondeNoArmarioEVolta()
    {
        yield return EntrarESair("Armario", new Vector3(0.8f, 0.17f, 4.2f), new Vector3(0.8f, 1f, 5.3f),
            new Bounds(new Vector3(0.8f, 1f, 5.575f), new Vector3(1.4f, 2f, 0.65f)));
    }

    [UnityTest]
    public IEnumerator EscondeEmbaixoDaMesaEVolta()
    {
        yield return EntrarESair("Mesa", new Vector3(2.25f, -2.83f, 5.8f), new Vector3(2.25f, -2.6f, 6.6f),
            new Bounds(new Vector3(2.25f, -2.67f, 7.05f), new Vector3(1.5f, 0.66f, 0.9f)));
    }

    [UnityTest]
    public IEnumerator EscondeEmbaixoDaMesaDaCaixinhaEVolta()
    {
        yield return EntrarESair("MesaQuadrada", new Vector3(9.4f, 0.17f, 2.8f), new Vector3(10.3f, 0.45f, 2.8f),
            new Bounds(new Vector3(10.8f, 0.33f, 2.8f), new Vector3(0.94f, 0.66f, 0.94f)));
    }

    [UnityTest]
    public IEnumerator OTampoDaMesaDaCaixinhaNaoEsconde()
    {
        // Um erro de mira ao lado da caixinha não pode levá-la para baixo da mesa.
        controle.enabled = false;
        Colocar(new Vector3(9.8f, 0.17f, 2.8f));
        olhos.LookAt(new Vector3(10.6f, 0.769f, 3.15f));
        yield return null;
        Assert.AreNotSame(Achar("MesaQuadrada"), interacao.Alvo);
    }

    [UnityTest]
    public IEnumerator SemATeclaENaoEntraEmbaixoDaMesa()
    {
        controle.enabled = false;
        Colocar(new Vector3(2.25f, -2.83f, 5.8f));
        for (int i = 0; i < 60; i++)
        {
            controller.Move(Vector3.forward * 0.03f); // anda contra a mesa
            yield return null;
        }
        Assert.Less(player.transform.position.z, 6.6f, "Andou para baixo da mesa.");
    }

    [UnityTest]
    public IEnumerator EscondidaOOlharTemLimite()
    {
        var cama = Achar("Cama");
        Colocar(new Vector3(2f, 0.17f, 1f));
        esconder.Entrar(cama);
        yield return new WaitForSeconds(0.9f);

        var entrada = player.GetComponent<StarterAssetsInputs>();
        for (int i = 0; i < 30; i++)
        {
            entrada.look = new Vector2(40f, 40f); // mouse puxado com força
            yield return null;
        }
        entrada.look = Vector2.zero;

        float angulo = Quaternion.Angle(olhos.rotation, cama.OlhosEscondidos.rotation);
        Assert.Greater(angulo, 10f, "O olhar nem se mexeu: o teste não provou nada.");
        Assert.Less(angulo, cama.GiroMaximo + cama.InclinacaoMaxima, "O olhar passou do limite.");
    }

    [UnityTest]
    public IEnumerator DepoisDeMoverOTravesseiroACamaAindaEsconde()
    {
        var travesseiro = Object.FindObjectOfType<MoverAoInteragir>();
        controle.enabled = false;
        Colocar(new Vector3(1.9f, 0.17f, 1.3f));
        travesseiro.Interagir(interacao);
        yield return new WaitForSeconds(0.6f);

        olhos.LookAt(travesseiro.GetComponent<Renderer>().bounds.center);
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.AreSame(Achar("Cama"), interacao.Alvo);
    }

    // O armário é raso: a lanterna e o ursinho não podem aparecer do lado de fora da porta.
    [UnityTest]
    public IEnumerator NoArmarioALanternaEOUrsinhoNaoAtravessamAPorta()
    {
        var armario = Achar("Armario");
        var lanterna = Object.FindObjectsOfType<ItemColetavel>().First(i => i.name.Contains("Lanterna"));
        lanterna.Interagir(interacao);
        var urso = Object.FindObjectOfType<Ursinho>();
        Colocar(new Vector3(0.8f, 0.17f, 4.2f));
        urso.Interagir(interacao);
        yield return new WaitForSeconds(1.5f);
        Assert.IsTrue(urso.NaMao);

        esconder.Entrar(armario);
        yield return new WaitForSeconds(1.2f);
        Assert.IsTrue(esconder.Escondida);
        const float porta = 5.27f; // o lado de dentro das folhas
        foreach (float giro in new[] { -40f, 0f, 40f })
        {
            esconder.enabled = false; // para o teste escolher para onde ela olha
            olhos.rotation = armario.OlhosEscondidos.rotation * Quaternion.Euler(12f, giro, 0f);
            yield return new WaitForSeconds(0.5f);
            var pecas = GameObject.FindWithTag("MainCamera").GetComponentsInChildren<Renderer>()
                .Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
            Assert.Greater(pecas.Length, 2, "A lanterna e o urso deveriam estar com ela.");
            foreach (var r in pecas)
                Assert.Greater(Frente(r), porta, $"{r.name} atravessou a porta com a cabeça a {giro} graus.");
        }
        esconder.enabled = true;

        // Ao sair, as mãos voltam ao lugar.
        esconder.Sair();
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(Vector3.zero, esconder.RecuoDasMaos);
    }

    // O canto da caixa da peça que está mais perto da porta.
    static float Frente(Renderer r)
    {
        Bounds caixa = r.localBounds;
        float menor = float.MaxValue;
        for (int i = 0; i < 8; i++) // os 8 cantos: cada bit de i escolhe um lado
        {
            var lado = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
            Vector3 canto = caixa.center + Vector3.Scale(caixa.extents, lado);
            menor = Mathf.Min(menor, r.transform.TransformPoint(canto).z);
        }
        return menor;
    }

    IEnumerator EntrarESair(string nome, Vector3 pe, Vector3 mira, Bounds dentro)
    {
        var lugar = Achar(nome);
        Colocar(pe);
        controle.enabled = false;
        olhos.LookAt(mira);
        yield return null;

        Assert.AreSame(lugar, interacao.Alvo, $"Não dá para se esconder em {nome}.");
        interacao.TentarInteragir();
        Assert.IsFalse(esconder.Escondida, "Ficou escondida antes de terminar de entrar.");
        yield return new WaitForSeconds(0.9f);

        Assert.IsTrue(esconder.Escondida);
        Assert.IsTrue(dentro.Contains(olhos.position), $"Os olhos ficaram fora: {olhos.position}");
        Assert.IsFalse(controller.enabled, "Ainda consegue andar escondida.");
        Assert.AreEqual("sair", interacao.Alvo.Acao);

        interacao.TentarInteragir();
        yield return new WaitForSeconds(0.9f);
        Assert.IsFalse(esconder.Escondida);
        Assert.Less(Vector3.Distance(player.transform.position, pe), 0.1f, "Não voltou para o mesmo lugar.");
        Assert.IsTrue(controller.enabled && controle.enabled, "Não voltou a andar.");
    }

    Esconderijo Achar(string nome)
    {
        var achado = Object.FindObjectsOfType<Esconderijo>().FirstOrDefault(e => e.name == nome);
        Assert.IsNotNull(achado, $"Não achei o esconderijo {nome}.");
        return achado;
    }

    void Colocar(Vector3 posicao)
    {
        controller.enabled = false;
        player.transform.position = posicao;
        controller.enabled = true;
        Physics.SyncTransforms();
    }
}
