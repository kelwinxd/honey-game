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

// Testes da etapa 2: tecla E, portas, itens e lanterna.
public class InteracaoTests
{
    const string CaminhoDaCena = "Assets/Scenes/AndarDeCima.unity";

    GameObject player;
    CharacterController controller;
    Interacao interacao;
    Lanterna lanterna;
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
        interacao = player.GetComponent<Interacao>();
        lanterna = player.GetComponent<Lanterna>();
        olhos = player.transform.Find("PlayerCameraRoot");

        // Desliga o controle do mouse para o teste decidir para onde ela olha.
        player.GetComponent<FirstPersonController>().enabled = false;
        yield return null;
    }

    [UnityTest]
    public IEnumerator PortaFechadaBloqueiaEAbertaDeixaPassar()
    {
        Porta porta = Achar<Porta>("Porta_Quarto");

        Colocar(2.6f, 3.5f);
        yield return Andar(Vector3.right, 3f);
        Assert.Less(player.transform.position.x, 4f, "Atravessou a porta fechada.");

        Colocar(2.6f, 3.5f);
        olhos.LookAt(new Vector3(4f, 1.1f, 3.5f));
        Assert.IsTrue(interacao.TentarInteragir(), "Não conseguiu acionar a porta.");
        yield return new WaitForSeconds(1.2f);
        Assert.IsTrue(porta.Aberta);

        yield return Andar(Vector3.right, 3f);
        Assert.Greater(player.transform.position.x, 5f, "A porta aberta ainda bloqueia.");
    }

    [UnityTest]
    public IEnumerator PortaNaoPrendeAMenina()
    {
        Porta porta = Achar<Porta>("Porta_Quarto");
        BoxCollider folha = porta.GetComponentInChildren<BoxCollider>();

        // De pé bem no lugar por onde a folha passa.
        Colocar(3.4f, 3.2f);
        porta.Interagir(interacao);
        yield return new WaitForSeconds(1.2f);
        Assert.IsFalse(folha.enabled, "A porta ficou sólida em cima da menina.");

        yield return Andar(new Vector3(-1f, 0f, 1f).normalized, 2f);
        yield return new WaitForSeconds(0.2f);
        Assert.Less(player.transform.position.x, 2.5f, "A menina ficou presa na porta.");
        Assert.IsTrue(folha.enabled, "A porta não voltou a ser sólida.");
    }

    [UnityTest]
    public IEnumerator LanternaEstaDebaixoDoTravesseiro()
    {
        var travesseiro = Achar<MoverAoInteragir>("Travesseiro");
        var item = Achar<ItemColetavel>("Item_Lanterna");

        Colocar(1.9f, 1.8f);
        olhos.LookAt(item.transform.position);
        yield return null;
        Assert.AreSame(travesseiro, interacao.Alvo, "O travesseiro deveria cobrir a lanterna.");

        interacao.TentarInteragir();
        yield return new WaitForSeconds(0.6f);
        Assert.AreSame(item, interacao.Alvo, "A lanterna não apareceu ao mover o travesseiro.");

        interacao.TentarInteragir();
        Assert.IsTrue(lanterna.TemLanterna);
        Assert.IsFalse(item.gameObject.activeSelf, "A lanterna continuou na cama.");
    }

    [UnityTest]
    public IEnumerator TodasAsPilhasPodemSerAlcancadas()
    {
        lanterna.Receber();
        var pilhas = Object.FindObjectsOfType<ItemColetavel>().Where(i => i.name.StartsWith("Item_Pilha")).ToArray();
        Assert.AreEqual(3, pilhas.Length);

        foreach (var pilha in pilhas)
        {
            lanterna.Gastar(60f);
            // Um pouco para dentro do cômodo, na altura dos olhos dela.
            Vector3 p = pilha.transform.position;
            Vector3 centro = new Vector3(p.x < 6f ? 2f : 10f, 0f, p.z < 5f ? 2.5f : p.x < 6f ? 8f : 7.5f);
            Vector3 lado = (new Vector3(centro.x, 0f, centro.z) - new Vector3(p.x, 0f, p.z)).normalized;
            Colocar(p.x + lado.x, p.z + lado.z);
            olhos.LookAt(p);
            yield return null;
            Assert.IsTrue(interacao.TentarInteragir(), $"Não alcança {pilha.name}.");
            Assert.IsFalse(pilha.gameObject.activeSelf, $"{pilha.name} não foi coletada.");
        }
    }

    [UnityTest]
    public IEnumerator NaoInteragePelaParede()
    {
        var caixa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        caixa.transform.position = new Vector3(3.5f, 1.07f, 1.8f);
        caixa.transform.localScale = Vector3.one * 0.3f;
        caixa.AddComponent<MoverAoInteragir>();

        Colocar(4.6f, 1.8f); // no corredor, com a parede no meio
        olhos.LookAt(caixa.transform.position);
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.IsNull(interacao.Alvo, "Enxergou um objeto do outro lado da parede.");
    }

    [Test]
    public void LanternaGastaApagaERecarrega()
    {
        lanterna.Alternar();
        Assert.IsFalse(lanterna.Ligada, "Ligou sem ela ter a lanterna.");

        lanterna.Receber();
        lanterna.Alternar();
        Assert.IsTrue(lanterna.Ligada);

        lanterna.Gastar(60f);
        Assert.That(lanterna.Carga, Is.InRange(0.45f, 0.5f));

        lanterna.Gastar(9999f);
        Assert.AreEqual(0f, lanterna.Carga);
        Assert.IsFalse(lanterna.Ligada, "Continuou acesa sem pilha.");
        lanterna.Alternar();
        Assert.IsFalse(lanterna.Ligada, "Ligou sem pilha.");

        Assert.IsTrue(lanterna.PorPilha());
        lanterna.Alternar();
        Assert.IsTrue(lanterna.Ligada, "Não ligou com pilha nova.");
    }

    T Achar<T>(string nome) where T : Component
    {
        var achado = Object.FindObjectsOfType<T>().FirstOrDefault(o => o.name == nome);
        Assert.IsNotNull(achado, $"Não achei {nome} na cena.");
        return achado;
    }

    void Colocar(float x, float z)
    {
        controller.enabled = false;
        player.transform.position = new Vector3(x, 0.17f, z);
        controller.enabled = true;
        Physics.SyncTransforms();
    }

    IEnumerator Andar(Vector3 direcao, float metros)
    {
        int passos = Mathf.CeilToInt(metros / 0.05f);
        for (int i = 0; i < passos; i++)
        {
            controller.Move(direcao * (metros / passos));
            yield return null;
        }
    }
}
