using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes da mãe deitada no quarto de visita. Se a cena comove ou assusta, só uma pessoa pode dizer.
public class MaeTests
{
    Transform cama, mae;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        cama = GameObject.Find("Terreo/Moveis/Escritorio/CamaDeVisita").transform;
        mae = cama.Find("Mae");
        yield return null;
    }

    [UnityTest]
    public IEnumerator EstaDesmaiadaNaCamaSemSeMexer()
    {
        var animator = mae.GetComponent<Animator>();
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // no jogo ela só anima quando aparece na tela
        yield return null;

        var ossos = mae.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name == "Corpo").bones;
        Vector3[] antes = ossos.Select(o => o.position).ToArray();
        float maior = 0f;
        for (float t = 0f; t < 2.5f; t += Time.deltaTime)
        {
            for (int i = 0; i < ossos.Length; i++)
                maior = Mathf.Max(maior, Vector3.Distance(antes[i], ossos[i].position));
            yield return null;
        }
        Assert.Less(maior, 0.0005f, "Ela está desmaiada: nada no corpo pode se mexer.");

        // O clipe precisa estar mesmo tocando: sem ele, o modelo ficaria em pé, com os braços abertos.
        Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Deitada"));

        // A cabeça fica do lado da cabeceira, acima do colchão.
        Transform cabeca = ossos.First(o => o.name.EndsWith("Head"));
        Assert.Less(cabeca.position.z, cama.position.z - 0.4f);
        Assert.Greater(cabeca.position.y, cama.position.y + 0.7f);
    }

    [UnityTest]
    public IEnumerator OHomemEntraNoQuartoSemAtravessarACama()
    {
        Assert.IsFalse(NavMesh.SamplePosition(cama.position, out _, 0.15f, NavMesh.AllAreas), "Ele passaria pela cama.");

        var rota = new NavMeshPath();
        NavMesh.CalculatePath(new Vector3(5.9f, -3f, 6.2f), new Vector3(2.6f, -3f, 2.4f), NavMesh.AllAreas, rota);
        Assert.AreEqual(NavMeshPathStatus.PathComplete, rota.status, "A cama fechou a passagem.");
        yield return null;
    }
}
