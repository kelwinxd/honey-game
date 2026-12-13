using UnityEngine;
using UnityEngine.InputSystem;

// Fica na jogadora. Descobre para o que ela está olhando e aciona com a tecla E.
public class Interacao : MonoBehaviour
{
    [SerializeField] Transform olhos;
    [SerializeField] float alcance = 1.8f;
    [SerializeField] float raio = 0.08f;
    [SerializeField] LayerMask camadas = ~(1 << 8); // tudo, menos a própria jogadora
    [SerializeField] InputAction tecla = new InputAction("Interagir", InputActionType.Button, "<Keyboard>/e");

    float avisoAte;
    string aviso = "";

    public IInteragivel Alvo { get; private set; }
    public IInteragivel AlvoFixo { get; set; } // usado no lugar da mira (ex.: escondida)
    public bool Travada { get; set; }          // true durante animações: ignora a tecla E
    public string Aviso => Time.time < avisoAte ? aviso : "";

    void OnEnable() => tecla.Enable();
    void OnDisable()
    {
        tecla.Disable();
        Alvo = null; // senão o "Aperte E para..." ficaria parado na tela
    }

    void Update()
    {
        Alvo = Procurar();
        if (tecla.WasPressedThisFrame()) TentarInteragir();
    }

    public bool TentarInteragir()
    {
        Alvo = Procurar();
        if (Alvo == null) return false;

        Alvo.Interagir(this);
        return true;
    }

    public void Avisar(string texto, float segundos = 3f)
    {
        aviso = texto;
        avisoAte = Time.time + segundos;
    }

    IInteragivel Procurar()
    {
        if (Travada) return null;
        if (AlvoFixo != null) return AlvoFixo;

        // 1º: raio fino, exatamente no centro da tela.
        if (Physics.Raycast(olhos.position, olhos.forward, out RaycastHit batida,
                            alcance, camadas, QueryTriggerInteraction.Ignore))
        {
            var exato = PegarInteragivel(batida);
            if (exato != null) return exato;
        }

        // 2º: raio "grosso", que perdoa uma mira um pouco torta em itens pequenos.
        // Os dois param no primeiro colisor, então não dá para pegar nada através da parede.
        if (Physics.SphereCast(olhos.position, raio, olhos.forward, out batida,
                               alcance, camadas, QueryTriggerInteraction.Ignore))
            return PegarInteragivel(batida);

        return null;
    }

    static IInteragivel PegarInteragivel(RaycastHit batida)
    {
        // InParent: o colisor pode estar num filho (a folha) e o script no pai (a dobradiça).
        // Do mais próximo ao mais distante, fica com o primeiro que tem algo a fazer agora.
        foreach (var achado in batida.collider.GetComponentsInParent<IInteragivel>())
            if (achado.Acao != "") return achado;
        return null;
    }
}
