using UnityEngine;
using UnityEngine.InputSystem;

// Lanterna de brinquedo: liga e desliga na tecla F e gasta pilha enquanto está acesa.
public class Lanterna : MonoBehaviour
{
    [SerializeField] Light luz;
    [SerializeField] float segundosDePilha = 120f;
    [SerializeField, Range(0f, 1f)] float cargaPorPilha = 0.6f;
    [SerializeField, Range(0f, 1f)] float cargaFraca = 0.2f;
    [SerializeField] InputAction tecla = new InputAction("Lanterna", InputActionType.Button, "<Keyboard>/f");

    float intensidadeCheia;

    public bool TemLanterna { get; private set; }
    public bool Ligada { get; private set; }
    public float Carga { get; private set; } = 1f; // 1 = cheia, 0 = vazia

    void Awake()
    {
        intensidadeCheia = luz.intensity;
        luz.enabled = false;
    }

    void OnEnable() => tecla.Enable();
    void OnDisable() => tecla.Disable();

    void Update()
    {
        if (tecla.WasPressedThisFrame()) Alternar();
        if (Ligada) Gastar(Time.deltaTime);
    }

    public void Receber() => TemLanterna = true;

    public void Alternar()
    {
        if (!TemLanterna || Carga <= 0f) return;
        Ligada = !Ligada;
        luz.enabled = Ligada;
    }

    public void Gastar(float segundos)
    {
        Carga = Mathf.Max(0f, Carga - segundos / segundosDePilha);

        // Com a pilha fraca, a luz treme. PerlinNoise dá um sorteio suave, sem saltos.
        float tremor = Carga < cargaFraca ? Mathf.Lerp(0.3f, 1f, Mathf.PerlinNoise(Time.time * 8f, 0f)) : 1f;
        luz.intensity = intensidadeCheia * tremor;

        if (Carga <= 0f)
        {
            Ligada = false;
            luz.enabled = false;
        }
    }

    // Devolve false se a pilha não foi usada.
    public bool PorPilha()
    {
        if (!TemLanterna || Carga > 0.95f) return false;
        Carga = Mathf.Min(1f, Carga + cargaPorPilha);
        return true;
    }
}
