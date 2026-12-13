using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Um passo a mais no desenho da tela: vira a imagem de ponta-cabeça.
// A casa não muda de lugar; só a imagem é virada: o chão aparece em cima e o teto, embaixo.
public class VirarImagem : ScriptableRenderPass
{
    RTHandle copia;

    // Antes dos efeitos: eles já trabalham com a imagem virada. O HUD é desenhado depois e não vira.
    public VirarImagem() => renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;

    public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData dados)
    {
        RenderTextureDescriptor formato = dados.cameraData.cameraTargetDescriptor;
        formato.depthBufferBits = 0; // só a cor interessa
        formato.msaaSamples = 1;
        RenderingUtils.ReAllocateIfNeeded(ref copia, formato, name: "_ImagemVirada");
    }

    public override void Execute(ScriptableRenderContext contexto, ref RenderingData dados)
    {
        CommandBuffer cmd = CommandBufferPool.Get("VirarImagem");
        RTHandle tela = dados.cameraData.renderer.cameraColorTargetHandle;
        Blitter.BlitCameraTexture(cmd, tela, copia);
        CoreUtils.SetRenderTarget(cmd, tela);
        // Escala -1 e começo em 1 no eixo Y: lê a cópia de cima para baixo.
        Blitter.BlitTexture(cmd, copia, new Vector4(1f, -1f, 0f, 1f), 0f, false);
        contexto.ExecuteCommandBuffer(cmd);
        CommandBufferPool.Release(cmd);
    }

    public void Liberar() => copia?.Release();
}
