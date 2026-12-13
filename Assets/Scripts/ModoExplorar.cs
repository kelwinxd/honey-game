using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ferramenta de quem faz o jogo: liga e desliga a perseguição, para andar pela casa em paz.
// Fica no botão do canto da tela. Na versão final do jogo (sem "Development Build") ele some sozinho.
public class ModoExplorar : MonoBehaviour
{
    [SerializeField] Homem homem;
    [SerializeField] Text texto;
    [SerializeField] Image trilho;
    [SerializeField] RectTransform bolinha;
    [SerializeField] InputAction tecla = new InputAction("Perseguicao", InputActionType.Button, "<Keyboard>/p");
    [SerializeField] Color ligada = new Color(0.7f, 0.15f, 0.12f);
    [SerializeField] Color desligada = new Color(0.2f, 0.5f, 0.25f);

    // PlayerPrefs guarda no computador: a escolha continua valendo no próximo Play.
    public const string Lembrar = "Dev.SemPerseguicao";

    bool cursorSolto; // como estava no quadro anterior

    public bool Perseguicao => !homem.Manso;

    void Awake()
    {
        // isDebugBuild é verdadeiro no editor e nas versões de teste.
        if (!Debug.isDebugBuild) gameObject.SetActive(false);
    }

    void OnEnable() => tecla.Enable();
    void OnDisable() => tecla.Disable();

    void Start()
    {
        homem.FicarManso(PlayerPrefs.GetInt(Lembrar, 0) == 1);
        Desenhar();
    }

    void Update()
    {
        if (tecla.WasPressedThisFrame() || Clicou()) Alternar();
        cursorSolto = Cursor.lockState != CursorLockMode.Locked;
    }

    // Jogando, o cursor fica preso no meio da tela: Esc solta, e aí dá para clicar.
    bool Clicou()
    {
        var mouse = Mouse.current;
        return cursorSolto && mouse != null && mouse.leftButton.wasPressedThisFrame
            && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, mouse.position.ReadValue());
    }

    public void Alternar()
    {
        homem.FicarManso(!homem.Manso);
        PlayerPrefs.SetInt(Lembrar, homem.Manso ? 1 : 0);
        Desenhar();
    }

    void Desenhar()
    {
        texto.text = Perseguicao ? "Perseguição ligada (P)" : "Perseguição desligada (P)";
        trilho.color = Perseguicao ? ligada : desligada;
        float lado = Mathf.Abs(bolinha.anchoredPosition.x);
        bolinha.anchoredPosition = new Vector2(Perseguicao ? lado : -lado, 0f);
    }
}
