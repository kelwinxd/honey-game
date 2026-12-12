using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

// Esconde o cursor e o prende no meio da tela enquanto se joga.
// Esc solta o cursor; clicar na tela prende de novo.
[RequireComponent(typeof(StarterAssetsInputs))]
public class CursorDoJogo : MonoBehaviour
{
    StarterAssetsInputs entrada;

    public bool Preso { get; private set; }

    void Awake() => entrada = GetComponent<StarterAssetsInputs>();

    void OnEnable() => Prender(true);

    // Ao sair da cena ou parar o jogo, devolve o cursor.
    void OnDisable() => Prender(false);

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Prender(false);
        else if (!Preso && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Prender(true);
    }

    // A Unity chama quando a janela ganha ou perde o foco (Alt+Tab, por exemplo).
    void OnApplicationFocus(bool comFoco)
    {
        if (comFoco && Preso) Prender(true);
    }

    void Prender(bool preso)
    {
        Preso = preso;
        Cursor.lockState = preso ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !preso;

        // Com o cursor solto, mexer o mouse não gira a câmera.
        entrada.cursorLocked = preso;
        entrada.cursorInputForLook = preso;
        if (!preso) entrada.look = Vector2.zero;
    }
}
