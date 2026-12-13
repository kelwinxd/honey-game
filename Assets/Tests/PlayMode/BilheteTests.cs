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

// Testes do bilhete da mãe: pegar, ler com o jogo pausado e guardar.
// Pausado, o relógio do jogo não anda: as esperas usam WaitForSecondsRealtime.
public class BilheteTests
{
    GameObject player, mao;
    Interacao interacao;
    MaoEsquerda esquerda;
    Transform olhos;
    Bilhete bilhete;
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
        esquerda = player.GetComponent<MaoEsquerda>();
        olhos = player.transform.Find("PlayerCameraRoot");
        mao = Camera.main.transform.Find("MaoEsquerda").gameObject;
        bilhete = Object.FindObjectOfType<Bilhete>();
        homem = Object.FindObjectOfType<Homem>();
        yield return null;
    }

    // Se um teste falhar no meio da leitura, os próximos não podem começar pausados.
    [TearDown]
    public void Despausar()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    [UnityTest]
    public IEnumerator PegaLeGuardaEPodeReler()
    {
        CenaDeTeste.SemHomem();
        FicarDiante();
        yield return null;
        Assert.AreSame(bilhete, interacao.Alvo, "Não consegue mirar no bilhete.");

        for (int vez = 0; vez < 2; vez++)
        {
            interacao.TentarInteragir();
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsTrue(bilhete.Lendo, "Não abriu o bilhete.");
            Assert.IsTrue(mao.activeSelf);
            Transform encaixe = mao.GetComponentsInChildren<Transform>().First(t => t.name == "EncaixeItem");
            Assert.AreEqual(1, encaixe.childCount, "O papel não está na mão.");
            Assert.Less(encaixe.GetChild(0).localPosition.magnitude, 0.001f);

            interacao.TentarInteragir();
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(bilhete.Lendo);
            Assert.IsFalse(mao.activeSelf, "A mão ficou na tela.");
            Assert.AreEqual(1f, Time.timeScale, "O jogo continuou pausado.");
            Assert.IsFalse(AudioListener.pause, "O som continuou pausado.");
            Assert.IsTrue(player.GetComponent<FirstPersonController>().enabled, "Ela não volta a andar.");
            FicarDiante(); // o controle da câmera voltou: um toque no mouse de verdade desviaria a mira
            yield return null;
            Assert.AreSame(bilhete, interacao.Alvo, "Não dá para reler.");
        }
        Assert.IsTrue(bilhete.Lido);
    }

    [UnityTest]
    public IEnumerator LendoOHomemFicaParadoEDepoisVoltaAAndar()
    {
        FicarDiante();
        interacao.enabled = false; // um E digitado no teclado durante o teste guardaria o bilhete
        homem.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(5.5f, 0f, 2f)); // longe, no corredor
        // Mudá-lo de lugar apaga a rota: ele faz a pausa do ponto (ou bebe) e só então anda.
        var agente = homem.GetComponent<UnityEngine.AI.NavMeshAgent>();
        for (float t = 0f; t < 10f && agente.velocity.magnitude < 0.5f; t += Time.deltaTime) yield return null;
        Assert.Greater(agente.velocity.magnitude, 0.4f, "Não começou a andar.");

        bilhete.Interagir(interacao);
        Vector3 lugar = homem.transform.position;
        int passos = homem.GetComponent<SonsDoHomem>().PassosDados;
        yield return new WaitForSecondsRealtime(2.5f);
        Assert.IsTrue(bilhete.Lendo, $"Não está lendo (ts {Time.timeScale}, Homem {homem.Estado}).");
        Assert.Less(Vector3.Distance(lugar, homem.transform.position), 0.01f, "Andou durante a leitura.");
        Assert.AreEqual(passos, homem.GetComponent<SonsDoHomem>().PassosDados, "Deu passos durante a leitura.");
        Assert.IsTrue(AudioListener.pause, "Os sons não pararam.");

        bilhete.Interagir(interacao);
        yield return new WaitForSecondsRealtime(2f);
        Assert.Greater(Vector3.Distance(lugar, homem.transform.position), 0.2f, "Não voltou a andar.");
    }

    [UnityTest]
    public IEnumerator ComOUrsinhoNaMaoElaNaoLe()
    {
        CenaDeTeste.SemHomem();
        esquerda.Pegar(Object.FindObjectOfType<Ursinho>());
        yield return new WaitForSeconds(1.3f);
        bilhete.Interagir(interacao);
        yield return null;
        Assert.AreEqual(1f, Time.timeScale, "Pausou sem ler.");
        Assert.IsFalse(bilhete.Lendo);
        Assert.IsNotEmpty(interacao.Aviso, "Não explicou por quê.");
        Assert.IsNotNull(esquerda.Urso);
    }

    [UnityTest]
    public IEnumerator DepoisDoBilheteOsItensVoltamAoLugarCertoNaMao()
    {
        CenaDeTeste.SemHomem();
        var pilha = Object.FindObjectsOfType<ItemColetavel>().First(i => i.name == "Item_Pilha_Casal").gameObject;
        Transform encaixe = mao.GetComponentsInChildren<Transform>(true).First(t => t.name == "EncaixeItem");

        esquerda.PegarItem(pilha);
        yield return new WaitForSeconds(0.6f);
        Vector3 p = encaixe.localPosition;
        Quaternion r = encaixe.localRotation;
        yield return new WaitForSeconds(0.8f);

        bilhete.Interagir(interacao);
        yield return new WaitForSecondsRealtime(1.5f);
        bilhete.Interagir(interacao);
        yield return new WaitForSecondsRealtime(1f);

        esquerda.PegarItem(pilha);
        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(1, encaixe.childCount);
        Assert.Less(Vector3.Distance(p, encaixe.localPosition), 0.002f, "O encaixe ficou deslocado.");
        Assert.Less(Quaternion.Angle(r, encaixe.localRotation), 1f, "O encaixe ficou girado.");
    }

    void FicarDiante()
    {
        var corpo = player.GetComponent<CharacterController>();
        corpo.enabled = false;
        Vector3 alvo = bilhete.GetComponent<Collider>().bounds.center;
        // Cabeça e corpo na mesma direção: o controle da menina continua ligado neste teste.
        Vector3 pe = new Vector3(9.5f, 0.17f, alvo.z);
        player.transform.SetPositionAndRotation(pe, Quaternion.Euler(0f, 90f, 0f));
        olhos.LookAt(alvo);
        corpo.enabled = true;
        Physics.SyncTransforms();
        player.GetComponent<FirstPersonController>().enabled = false;
    }
}
