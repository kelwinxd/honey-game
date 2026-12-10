using NUnit.Framework;
using UnityEngine;

public class CameraFollowTests
{
    private static readonly Vector3 Deslocamento = new Vector3(0f, 1f, -10f);

    [Test]
    public void SemTempoPassado_CameraNaoSeMexe()
    {
        Vector3 atual = new Vector3(0f, 0f, -10f);

        Vector3 nova = CameraFollow.CalcularPosicao(atual, new Vector3(5f, 0f, 0f), Deslocamento, 5f, 0f);

        Assert.AreEqual(atual, nova);
    }

    [Test]
    public void ComTempoSuficiente_CameraChegaNoAlvoMaisDeslocamento()
    {
        Vector3 alvo = new Vector3(5f, 2f, 0f);

        Vector3 nova = CameraFollow.CalcularPosicao(Vector3.zero, alvo, Deslocamento, 5f, 1f);

        Assert.AreEqual(new Vector3(5f, 3f, -10f), nova);
    }

    [Test]
    public void NumFrameNormal_CameraAndaUmPedacoNaDirecaoDoAlvo()
    {
        Vector3 atual = new Vector3(0f, 1f, -10f);

        Vector3 nova = CameraFollow.CalcularPosicao(atual, new Vector3(10f, 0f, 0f), Deslocamento, 5f, 0.02f);

        Assert.Greater(nova.x, 0f);
        Assert.Less(nova.x, 10f);
        Assert.AreEqual(-10f, nova.z, 0.0001f);
    }
}
