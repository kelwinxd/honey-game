using StarterAssets;
using UnityEngine;

// O banquinho da cozinha. Com E ela o arrasta; com E de novo, solta. Para subir, é só pular em cima.
public class Banquinho : MonoBehaviour, IInteragivel
{
    [SerializeField] BoxCollider corpo;
    [SerializeField] float distancia = 0.75f;  // fica a esta distância, na frente dela
    [SerializeField] float ritmo = 0.6f;       // arrastando, ela anda a 60% da velocidade
    [SerializeField] float soltaA = 1.3f;      // preso em algum lugar, escapa da mão dela
    [SerializeField] LayerMask obstaculos = 1; // paredes e móveis

    Interacao quem;
    FirstPersonController andar;
    float velocidade, corrida;

    public bool Arrastando => quem != null;
    public string Acao => Arrastando ? "soltar o banquinho" : "arrastar o banquinho";

    public void Interagir(Interacao jogador)
    {
        if (Arrastando) { Soltar(); return; }
        if (Segura(jogador.transform)) return; // não dá para arrastar com ela em cima
        quem = jogador;
        quem.AlvoFixo = this; // para onde quer que ela olhe, a tecla E solta
        andar = jogador.GetComponent<FirstPersonController>();
        velocidade = andar.MoveSpeed;
        corrida = andar.SprintSpeed;
        andar.MoveSpeed = andar.SprintSpeed = velocidade * ritmo;
        corpo.enabled = false; // senão ele a empurraria de volta
    }

    public void Soltar()
    {
        if (!Arrastando) return;
        andar.MoveSpeed = velocidade;
        andar.SprintSpeed = corrida;
        if (ReferenceEquals(quem.AlvoFixo, this)) quem.AlvoFixo = null;
        if (quem.enabled) quem.Avisar("Aperte Espaço para subir no banquinho");
        quem = null;
        corpo.enabled = true;
    }

    // Ela está de pé em cima dele?
    public bool Segura(Transform jogadora)
    {
        Vector3 d = jogadora.position - transform.position;
        float topo = corpo.size.y;
        return !Arrastando && new Vector2(d.x, d.z).magnitude < 0.45f && d.y > topo - 0.05f && d.y < topo + 0.35f;
    }

    void LateUpdate()
    {
        if (!Arrastando) return;

        Transform dela = quem.transform;
        Vector3 falta = dela.position + dela.forward * distancia - transform.position;
        falta.y = 0f;
        // Tenta os dois eixos separados: encostado numa parede, ele ainda escorrega ao longo dela.
        Mover(new Vector3(falta.x, 0f, 0f));
        Mover(new Vector3(0f, 0f, falta.z));

        Vector3 longe = transform.position - dela.position;
        longe.y = 0f;
        // quem.enabled fica false quando o Homem a pega.
        if (!quem.enabled || longe.magnitude > soltaA || Mathf.Abs(dela.position.y - transform.position.y) > 0.6f) Soltar();
    }

    void Mover(Vector3 passo)
    {
        passo = Vector3.ClampMagnitude(passo, 4f * Time.deltaTime);
        if (passo == Vector3.zero) return;
        Vector3 destino = transform.position + passo;
        Vector3 meio = corpo.size / 2f;
        bool livre = !Physics.CheckBox(destino + Vector3.up * (meio.y + 0.03f), meio * 0.95f, transform.rotation,
                                       obstaculos, QueryTriggerInteraction.Ignore);
        // Sem chão logo abaixo (uma escada, por exemplo), ele não vai.
        bool temChao = Physics.Raycast(destino + Vector3.up * 0.1f, Vector3.down, 0.15f, obstaculos,
                                       QueryTriggerInteraction.Ignore);
        if (livre && temChao) transform.position = destino;
    }
}
