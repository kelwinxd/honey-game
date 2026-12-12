using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Testes do modelo do Homem: tamanho, materiais e troca de animações. Ele ainda não tem IA.
public class HomemTests
{
    GameObject homem;
    Animator animator;

    [UnitySetUp]
    public IEnumerator Criar()
    {
#if UNITY_EDITOR
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Homem.prefab");
        Assert.IsNotNull(prefab, "Não achei o prefab do Homem.");
        homem = Object.Instantiate(prefab, new Vector3(0f, 60f, 0f), Quaternion.identity);
#endif
        animator = homem.GetComponentInChildren<Animator>();
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // não há câmera no teste
        yield return null;
    }

    [TearDown]
    public void Apagar() => Object.Destroy(homem);

    [Test]
    public void TemTamanhoDeAdultoETodosOsMateriais()
    {
        var pecas = homem.GetComponentsInChildren<Renderer>();
        Bounds caixa = pecas[0].bounds;
        foreach (var p in pecas)
        {
            caixa.Encapsulate(p.bounds);
            foreach (var m in p.sharedMaterials)
                Assert.IsTrue(m != null && m.shader.name.StartsWith("Universal"), $"{p.name} está sem material do URP.");
        }
        Assert.That(caixa.max.y - 60f, Is.InRange(1.6f, 2f), "Altura estranha.");
    }

    [UnityTest]
    public IEnumerator AVelocidadeEscolheAAnimacao()
    {
        foreach (var (velocidade, nome) in new[] { (0f, "Idle"), (0.7f, "Andar"), (3.15f, "Correr") })
        {
            animator.SetFloat("Velocidade", velocidade);
            yield return null;
            yield return null;
            Assert.AreEqual(nome, Tocando(), $"A {velocidade} m/s.");
        }
    }

    [UnityTest]
    public IEnumerator AtacaEVoltaAoNormalSemSairDoLugar()
    {
        yield return new WaitForSeconds(0.2f);
        animator.SetTrigger("Atacar");
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual("Atacar", Tocando());
        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual("Idle", Tocando(), "Ficou preso no ataque.");
        Assert.AreEqual(Vector3.zero, animator.transform.localPosition, "A animação empurrou o Homem.");
    }

    [UnityTest]
    public IEnumerator AoBeberAGarrafaChegaAoRosto()
    {
        Transform garrafa = Achar("Garrafa"), cabeca = Achar("mixamorig:Head");
        float antes = Vector3.Distance(garrafa.position, cabeca.position);
        animator.SetTrigger("Beber");
        yield return new WaitForSeconds(1.9f);
        Assert.AreEqual("Beber", Tocando());
        Assert.Less(Vector3.Distance(garrafa.position, cabeca.position), antes * 0.6f, "A garrafa não subiu.");
    }

    // Nome do clipe que mais pesa na mistura atual.
    string Tocando() => animator.GetCurrentAnimatorClipInfo(0).OrderByDescending(c => c.weight).First().clip.name;

    Transform Achar(string nome) => homem.GetComponentsInChildren<Transform>().First(t => t.name == nome);
}
