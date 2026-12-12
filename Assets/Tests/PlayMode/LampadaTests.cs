using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes das lâmpadas de teto: lugar, piscar, apagar e acender.
public class LampadaTests
{
    const string CaminhoDaCena = "Assets/Scenes/AndarDeCima.unity";

    Lampada[] lampadas;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            CaminhoDaCena, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        lampadas = Object.FindObjectsOfType<Lampada>();
        yield return null;
    }

    [Test]
    public void SaoDezEEncostamNoTetoSemAtrapalharACabeca()
    {
        Assert.AreEqual(10, lampadas.Length);
        foreach (var l in lampadas)
        {
            Vector3 topo = l.transform.position;
            Assert.IsTrue(Physics.Raycast(topo + Vector3.down * 0.5f, Vector3.up, out RaycastHit teto, 1f),
                $"{l.name} não tem teto em cima.");
            Assert.AreEqual(teto.point.y, topo.y, 0.02f, $"{l.name} não encosta no teto.");

            float chao = topo.y - 2.8f;
            float base_ = l.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y);
            Assert.Greater(base_ - chao, 2.1f, $"O Homem bate em {l.name}.");
            Assert.AreEqual(1, Object.FindObjectsOfType<Light>().Count(
                x => Vector3.Distance(x.transform.position, topo + Vector3.down * 0.395f) < 0.03f),
                $"A luz não sai do bulbo de {l.name}.");
        }
    }

    [UnityTest]
    public IEnumerator ApagaFicaApagadaEAcende()
    {
        var l = Achar("Lampada_Quarto"); // onde a menina começa
        Light luz = LuzDe(l);
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(luz.enabled && luz.intensity > 0f, "Não começou acesa.");

        Assert.Greater(EmissaoDoFilamento(l), 1f, "O filamento não brilha.");

        l.Apagar();
        yield return new WaitForSeconds(1.5f);
        Assert.IsFalse(luz.enabled, "Não apagou.");
        Assert.Less(EmissaoDoFilamento(l), 0.1f, "O filamento continuou aceso.");
        yield return new WaitForSeconds(1.5f);
        Assert.IsFalse(luz.enabled, "Acendeu sozinha.");

        l.Acender();
        yield return new WaitForSeconds(1.6f);
        Assert.IsTrue(luz.enabled);
        Assert.Greater(l.Brilho, 0.5f, "Não voltou ao brilho normal.");
    }

    [UnityTest]
    public IEnumerator PiscaSozinhaECadaUmaNoSeuTempo()
    {
        Time.timeScale = 4f;
        var primeira = lampadas.ToDictionary(l => l, l => -1f);
        float inicio = Time.time;
        while (Time.time < inicio + 32f && primeira.ContainsValue(-1f))
        {
            foreach (var l in lampadas)
                if (primeira[l] < 0f && l.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Piscando"))
                    primeira[l] = Time.time - inicio;
            yield return null;
        }
        Assert.IsFalse(primeira.ContainsValue(-1f), "Alguma lâmpada nunca piscou.");
        Assert.Greater(primeira.Values.Max() - primeira.Values.Min(), 1f, "Piscaram todas juntas.");
    }

    [TearDown]
    public void VelocidadeNormal() => Time.timeScale = 1f;

    [UnityTest]
    public IEnumerator SoGastaLuzNoAndarDaMenina()
    {
        yield return null;
        Assert.IsFalse(LuzDe(Achar("Lampada_Cozinha")).enabled, "A cozinha gasta luz com ela em cima.");
        Assert.IsTrue(LuzDe(Achar("Lampada_Sala")).enabled, "A sala aparece pela escada e ficou escura.");

        var player = GameObject.FindWithTag("Player");
        player.GetComponent<CharacterController>().enabled = false;
        player.GetComponent<StarterAssets.FirstPersonController>().enabled = false;
        player.transform.position = new Vector3(9f, -2.83f, 1f);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(LuzDe(Achar("Lampada_Cozinha")).enabled, "A cozinha ficou escura com ela embaixo.");
        Assert.IsFalse(LuzDe(Achar("Lampada_Quarto")).enabled, "O quarto gasta luz com ela embaixo.");
    }

    Lampada Achar(string nome) => lampadas.First(l => l.name == nome);

    static float EmissaoDoFilamento(Lampada l)
    {
        var r = l.GetComponentsInChildren<Renderer>().First(x => x.name == "Filamento");
        int i = System.Array.FindIndex(r.sharedMaterials, m => m.name == "Lampada_Filamento");
        var bloco = new MaterialPropertyBlock();
        r.GetPropertyBlock(bloco, i);
        return bloco.GetVector("_EmissionColor").x;
    }

    static Light LuzDe(Lampada l) => Object.FindObjectsOfType<Light>()
        .OrderBy(x => Vector3.Distance(x.transform.position, l.transform.position)).First();
}
