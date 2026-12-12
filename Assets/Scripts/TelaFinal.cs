using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escurece a tela quando a menina sai da casa ou é pega, e deixa recomeçar com R.
public class TelaFinal : MonoBehaviour
{
    [SerializeField] CanvasGroup painel;
    [SerializeField] Text titulo;
    [SerializeField] float segundos = 1.5f;
    [SerializeField] InputAction tecla = new InputAction("Recomecar", InputActionType.Button, "<Keyboard>/r");

    public bool Ativa { get; private set; }

    void Awake() => painel.alpha = 0f;
    void OnDisable() => tecla.Disable();

    void Update()
    {
        if (Ativa && tecla.WasPressedThisFrame()) Recomecar();
    }

    // Sem "texto", fica o título escrito na cena, que é o da fuga.
    public void Mostrar(Interacao jogador, string texto = null)
    {
        if (Ativa) return;
        Ativa = true;
        if (texto != null) titulo.text = texto;
        tecla.Enable(); // a tecla R só funciona com a tela aberta

        // A menina para de andar, olhar e interagir.
        jogador.enabled = false;
        jogador.GetComponent<FirstPersonController>().enabled = false;
        StartCoroutine(Escurecer());
    }

    // Recarregar a cena devolve tudo ao começo. Ela precisa estar no Build Settings.
    public void Recomecar() => SceneManager.LoadScene(SceneManager.GetActiveScene().path);

    IEnumerator Escurecer()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
        {
            painel.alpha = t;
            yield return null;
        }
        painel.alpha = 1f;
    }
}
