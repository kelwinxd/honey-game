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

// Testes das janelas: mirar, abrir, fechar e nunca cair por elas.
public class JanelaTests
{
    GameObject player, mao;
    CharacterController corpo;
    Interacao interacao;
    Transform olhos;
    Janela[] janelas;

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
        corpo = player.GetComponent<CharacterController>();
        interacao = player.GetComponent<Interacao>();
        olhos = player.transform.Find("PlayerCameraRoot");
        mao = Camera.main.transform.Find("MaoEsquerda").gameObject;
        janelas = Object.FindObjectsOfType<Janela>();
        Assert.AreEqual(2, janelas.Length);
        yield return null;
    }

    // O vidro (passagem para o Outro Lado) também tem um emissor: aqui interessa o da janela.
    static EmissorDeSom Som(Janela janela) =>
        System.Array.Find(janela.GetComponentsInChildren<EmissorDeSom>(), e => e.GetComponent<Vidro>() == null);

    [UnityTest]
    public IEnumerator AbreEFechaComAMao()
    {
        foreach (var janela in janelas)
        {
            Transform folha = Folha(janela);
            float fechada = folha.position.y;
            FicarDiante(janela);
            yield return null;
            Assert.AreSame(janela, interacao.Alvo, $"Não consegue mirar em {janela.name}.");

            interacao.TentarInteragir();
            yield return null;
            Assert.IsTrue(mao.activeSelf, "A mão não apareceu.");
            yield return new WaitForSeconds(1.6f);
            Assert.IsTrue(janela.Aberta);
            Assert.AreEqual(0.5f, folha.position.y - fechada, 0.01f, "A folha não subiu meio metro.");
            Assert.IsFalse(mao.activeSelf, "A mão ficou na tela.");
            AudioClip aoAbrir = Som(janela).UltimoSom;
            Assert.IsNotNull(aoAbrir, "Abriu em silêncio.");

            interacao.TentarInteragir();
            yield return new WaitForSeconds(1.6f);
            Assert.IsFalse(janela.Aberta);
            Assert.AreEqual(fechada, folha.position.y, 0.01f, "A folha não desceu.");
            Assert.AreNotSame(aoAbrir, Som(janela).UltimoSom);
        }
    }

    [UnityTest]
    public IEnumerator AbertaElaNaoDeixaAMeninaCair()
    {
        foreach (var janela in janelas)
        {
            FicarDiante(janela);
            janela.Interagir(null); // sem jogador, abre sem a mão
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(janela.Aberta);

            // Um segundo e meio empurrando contra o vão, aos pulinhos.
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                Vector3 pulo = Vector3.up * Mathf.Sin(t * 8f) * 3f;
                corpo.Move((-janela.transform.forward * 4f + pulo) * Time.deltaTime);
                yield return null;
            }
            Vector3 p = player.transform.position;
            Assert.That(p.x, Is.InRange(0f, 12f), "Saiu pela janela.");
            Assert.Greater(p.y, -0.1f, "Caiu.");
        }
    }

    [Test]
    public void LaForaApareceOCeuNoturno()
    {
        Assert.AreEqual(CameraClearFlags.Skybox, Camera.main.clearFlags, "A câmera não desenha o céu.");
        Assert.IsNotNull(RenderSettings.skybox);
        Assert.AreEqual("MyHoney/CeuNoturno", RenderSettings.skybox.shader.name);
        Assert.IsTrue(RenderSettings.skybox.shader.isSupported, "A placa de vídeo não roda o shader.");
    }

    static Transform Folha(Janela janela) =>
        janela.GetComponentsInChildren<Transform>().First(t => t.name == "FolhaBaixo");

    void FicarDiante(Janela janela)
    {
        corpo.enabled = false;
        Vector3 frente = janela.transform.position + janela.transform.forward * 0.9f;
        player.transform.SetPositionAndRotation(new Vector3(frente.x, 0.17f, frente.z), Quaternion.identity);
        olhos.LookAt(janela.transform.position + Vector3.up * 0.5f);
        corpo.enabled = true;
        Physics.SyncTransforms();
    }
}
