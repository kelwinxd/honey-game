using System.Collections;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Teste da nota de alerta: uma vez por perseguição e nunca duas vezes em 10 segundos.
public class AlertaTests
{
    Homem homem;
    AlertaDePerseguicao alerta;
    GameObject player;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        homem = Object.FindObjectOfType<Homem>();
        alerta = homem.GetComponent<AlertaDePerseguicao>();
        player = GameObject.FindWithTag("Player");
        player.GetComponent<FirstPersonController>().enabled = false;
        player.GetComponent<CharacterController>().enabled = false;
        yield return null;
    }

    [UnityTest]
    public IEnumerator ANotaTocaUmaVezPorPerseguicaoERespeitaAEspera()
    {
        var bordas = GameObject.Find("HUD/BordasDoAlerta").GetComponent<CanvasGroup>();
        var fonte = homem.transform.Find("SomDoAlerta").GetComponent<AudioSource>();
        Assert.AreEqual(0f, fonte.spatialBlend, "A nota tem de ser 2D.");
        Assert.AreEqual(0, alerta.Toques, "Tocou sem perseguição.");
        Assert.AreEqual(0f, bordas.alpha);

        // 1ª perseguição: toca uma vez, e só uma, enquanto ele corre.
        yield return ComecarPerseguicao();
        float primeiroToque = Time.time;
        Assert.AreEqual(1, alerta.Toques, "Não tocou ao começar a perseguição.");
        Assert.IsTrue(fonte.isPlaying, "A fonte ficou muda.");
        float maisEscuro = 0f;
        while (Time.time < primeiroToque + 0.7f)
        {
            maisEscuro = Mathf.Max(maisEscuro, bordas.alpha);
            yield return null;
        }
        Assert.Greater(maisEscuro, 0.5f, "As bordas não escureceram.");
        Assert.Less(bordas.alpha, 0.01f, "As bordas continuaram escuras.");
        Assert.AreEqual(EstadoDoHomem.Perseguindo, homem.Estado);
        Assert.AreEqual(1, alerta.Toques, "Tocou de novo na mesma perseguição.");

        // 2ª perseguição, antes dos 10 segundos: silêncio.
        yield return Despistar();
        yield return ComecarPerseguicao();
        yield return new WaitForSeconds(0.3f);
        Assert.Less(Time.time - primeiroToque, 10f, "O teste demorou demais para provar a espera.");
        Assert.AreEqual(1, alerta.Toques, "Tocou duas vezes em menos de 10 segundos.");

        // 3ª perseguição, depois dos 10 segundos: toca outra vez.
        yield return Despistar();
        while (Time.time < primeiroToque + 10.2f) yield return null;
        yield return ComecarPerseguicao();
        Assert.AreEqual(2, alerta.Toques, "Não voltou a tocar depois da espera.");
    }

    // Frente a frente no corredor, a 7 metros.
    IEnumerator ComecarPerseguicao()
    {
        Colocar(new Vector3(5.5f, 0.17f, 2f));
        homem.GetComponent<NavMeshAgent>().Warp(new Vector3(5.5f, 0f, 9f));
        homem.transform.forward = Vector3.back;
        yield return Esperar(EstadoDoHomem.Perseguindo);
        yield return null; // dá ao alerta o LateUpdate deste frame
    }

    // Ela aparece no térreo: com o portãozinho trancado, ele não a vê nem desce.
    IEnumerator Despistar()
    {
        Colocar(new Vector3(5.5f, -2.8f, 2f));
        yield return Esperar(EstadoDoHomem.Procurando);
    }

    IEnumerator Esperar(EstadoDoHomem estado)
    {
        float limite = Time.time + 3f;
        while (homem.Estado != estado && Time.time < limite) yield return null;
        Assert.AreEqual(estado, homem.Estado);
    }

    void Colocar(Vector3 lugar)
    {
        player.transform.position = lugar;
        Physics.SyncTransforms();
    }
}
