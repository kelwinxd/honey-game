using System.Collections;
using NUnit.Framework;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

// Testes do cursor escondido e da câmera seguindo o mouse.
public class MouseTests
{
    GameObject player;
    StarterAssetsInputs entrada;

    [UnitySetUp]
    public IEnumerator CarregarCena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Scenes/AndarDeCima.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
        CenaDeTeste.SemHomem();
        player = GameObject.FindWithTag("Player");
        entrada = player.GetComponent<StarterAssetsInputs>();
        yield return null;
    }

    [Test]
    public void OCursorFicaEscondidoEPreso()
    {
        Assert.IsTrue(player.GetComponent<CursorDoJogo>().Preso);
        Assert.IsFalse(Cursor.visible, "O cursor aparece durante o jogo.");
        Assert.IsTrue(entrada.cursorInputForLook, "O mouse não gira a câmera.");
    }

    // 0,05 é o que chega ao controle quando o mouse anda um pixel só.
    [UnityTest]
    public IEnumerator MouseDevagarTambemGiraACamera()
    {
        entrada.cursorInputForLook = false; // o mouse de verdade não atrapalha o teste
        float antes = player.transform.eulerAngles.y;
        for (int i = 0; i < 20; i++)
        {
            entrada.look = new Vector2(0.05f, 0f);
            yield return null;
        }
        entrada.look = Vector2.zero;
        Assert.Greater(Mathf.DeltaAngle(antes, player.transform.eulerAngles.y), 1.5f, "Ignorou o movimento lento.");
    }
}
