using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// O Outro Lado: a mesma casa de ponta-cabeça, sem luz nenhuma além da lanterna.
// Este script faz a travessia e troca o "clima" do mundo. Quem a chama é o Vidro.
public class OutroLado : MonoBehaviour
{
    [SerializeField] Esconder jogadora;
    [SerializeField] Homem homem;
    [SerializeField] Camera camera_;
    [SerializeField] Transform[] maos; // na tela elas continuam normais: quem vira é a casa

    [Header("Travessia")]
    [SerializeField] CanvasGroup veu; // imagem que cobre a tela no meio da passagem
    [SerializeField] float segundosEscurecendo = 0.35f;
    [SerializeField] float segundosClareando = 0.8f;
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip somDeAtravessar;

    [Header("Clima")]
    [SerializeField] Volume efeitos; // cor fria, bordas escuras, granulado
    [SerializeField] Color luzAmbiente = new Color(0.012f, 0.017f, 0.019f);
    [SerializeField] Color neblina = new Color(0.018f, 0.028f, 0.03f);
    [SerializeField] float densidade = 0.14f;
    [SerializeField] float homemAbafado = 500f; // só passam os sons mais graves que isto (Hz)

    // static: vale para o jogo todo, e qualquer script pode perguntar sem ter uma referência.
    public static bool Ativo { get; private set; }
    public static bool Atravessando { get; private set; }

    readonly List<Light> apagadas = new List<Light>();
    StarterAssetsInputs entrada;
    UniversalAdditionalCameraData dadosDaCamera;
    VirarImagem virar;
    Transform suporteDasMaos;
    LensDistortion distorcao;

    // Como a casa real estava, para devolver igual.
    Color ambienteAntes, neblinaAntes, fundoAntes;
    float densidadeAntes, reflexoAntes;
    CameraClearFlags ceuAntes;
    LightProbes luzGravadaAntes;

    void Awake()
    {
        Ativo = Atravessando = false; // variáveis static sobrevivem à troca de cena: recomeça do zero
        entrada = jogadora.GetComponent<StarterAssetsInputs>();
        dadosDaCamera = camera_.GetUniversalAdditionalCameraData();
        virar = new VirarImagem();
        efeitos.enabled = false;
        efeitos.profile.TryGet(out distorcao); // "profile" é uma cópia: o arquivo original não muda
        veu.alpha = 0f;

        // Um suporte de ponta-cabeça, onde as mãos ficam penduradas enquanto ela está lá.
        suporteDasMaos = new GameObject("SuporteDasMaos").transform;
        suporteDasMaos.SetParent(camera_.transform, false);
        suporteDasMaos.localScale = new Vector3(1f, -1f, 1f);
    }

    void OnEnable() => RenderPipelineManager.beginCameraRendering += AntesDeDesenhar;
    void OnDisable() => RenderPipelineManager.beginCameraRendering -= AntesDeDesenhar;

    void OnDestroy()
    {
        Ativo = Atravessando = false;
        virar.Liberar();
    }

    void AntesDeDesenhar(ScriptableRenderContext contexto, Camera qual)
    {
        if (Ativo && qual == camera_) dadosDaCamera.scriptableRenderer.EnqueuePass(virar);
    }

    public void Atravessar(Vidro vidro)
    {
        if (!Atravessando && jogadora.Lugar == null) StartCoroutine(Passar(vidro));
    }

    IEnumerator Passar(Vidro vidro)
    {
        Atravessando = true;
        Controles(false);
        emissor.Tocar(somDeAtravessar);
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundosEscurecendo)
        {
            veu.alpha = t;
            yield return null;
        }
        veu.alpha = 1f;

        // Com a tela coberta: troca de mundo e a vira de costas para o vidro, como quem acabou de sair dele.
        Mudar(!Ativo);
        Vector3 frente = vidro.transform.forward;
        frente.y = 0f;
        jogadora.transform.rotation = Quaternion.LookRotation(frente);
        yield return null;

        Controles(true);
        Atravessando = false;
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundosClareando)
        {
            veu.alpha = 1f - t;
            distorcao.intensity.value = -0.7f * (1f - t); // a imagem chega torta e se ajeita
            yield return null;
        }
        veu.alpha = 0f;
        distorcao.intensity.value = 0f;
    }

    void Controles(bool ligados)
    {
        jogadora.GetComponent<FirstPersonController>().enabled = ligados;
        jogadora.GetComponent<Interacao>().Travada = !ligados;
    }

    void Mudar(bool ativo)
    {
        Ativo = ativo;
        entrada.DePontaCabeca = ativo; // mouse para cima continua olhando para cima na tela
        // Viradas aqui e viradas de novo com a imagem, as mãos aparecem normais.
        foreach (var mao in maos) mao.SetParent(ativo ? suporteDasMaos : camera_.transform, false);
        efeitos.enabled = ativo;
        dadosDaCamera.renderPostProcessing = ativo; // na casa real os efeitos ficam desligados
        if (ativo) Escurecer(); else Devolver();

        // Ele continua andando pela casa real. Daqui não se vê, mas se ouve, como de dentro das paredes.
        foreach (var r in homem.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = ativo;
        foreach (var fonte in homem.GetComponentsInChildren<AudioSource>(true)) Abafar(fonte, ativo);
    }

    void Escurecer()
    {
        ambienteAntes = RenderSettings.ambientLight;
        neblinaAntes = RenderSettings.fogColor;
        densidadeAntes = RenderSettings.fogDensity;
        reflexoAntes = RenderSettings.reflectionIntensity;
        ceuAntes = camera_.clearFlags;
        fundoAntes = camera_.backgroundColor;

        RenderSettings.ambientLight = luzAmbiente;
        RenderSettings.fogColor = neblina;
        RenderSettings.fogDensity = densidade;
        RenderSettings.reflectionIntensity = 0.02f;
        luzGravadaAntes = LightmapSettings.lightProbes;
        LightmapSettings.lightProbes = null; // a claridade da casa real, gravada na cena
        camera_.clearFlags = CameraClearFlags.SolidColor; // sem céu nas janelas
        camera_.backgroundColor = neblina;

        // Apaga a lua e o abajur. As lâmpadas do teto se apagam sozinhas (script Lampada).
        foreach (var luz in FindObjectsOfType<Light>())
        {
            if (!luz.enabled || luz.transform.IsChildOf(camera_.transform)) continue; // a lanterna fica
            luz.enabled = false;
            apagadas.Add(luz);
        }
    }

    void Devolver()
    {
        RenderSettings.ambientLight = ambienteAntes;
        RenderSettings.fogColor = neblinaAntes;
        RenderSettings.fogDensity = densidadeAntes;
        RenderSettings.reflectionIntensity = reflexoAntes;
        LightmapSettings.lightProbes = luzGravadaAntes;
        camera_.clearFlags = ceuAntes;
        camera_.backgroundColor = fundoAntes;
        foreach (var luz in apagadas) luz.enabled = true;
        apagadas.Clear();
    }

    void Abafar(AudioSource fonte, bool abafar)
    {
        if (!fonte.TryGetComponent(out AudioLowPassFilter filtro)) filtro = fonte.gameObject.AddComponent<AudioLowPassFilter>();
        filtro.cutoffFrequency = homemAbafado;
        filtro.enabled = abafar;
    }
}
