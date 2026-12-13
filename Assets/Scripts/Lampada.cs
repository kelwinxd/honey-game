using UnityEngine;

// Uma lâmpada velha: fica acesa, pisca de vez em quando e pode ser apagada por outro script.
// O Animator decide o ritmo; este script passa esse ritmo para a luz e para o vidro.
public class Lampada : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] Transform brilho;     // o tamanho dele é a força da luz: 1 = acesa, 0 = apagada
    [SerializeField] Light luz;
    [SerializeField] Renderer[] brilhantes; // o vidro e o filamento
    [SerializeField] Vector2 pausaEntrePiscadas = new Vector2(8f, 25f);

    [Tooltip("Marque nas lâmpadas que dá para ver pela escada: elas não apagam quando a menina muda de andar.")]
    [SerializeField] bool vistaPelaEscada;

    static readonly int CorDaEmissao = Shader.PropertyToID("_EmissionColor");

    MaterialPropertyBlock bloco;
    float forcaDaLuz;
    float proximaPiscada;
    Transform camera_;

    public bool Acesa { get; private set; } = true;
    public float Brilho => Mathf.Max(0f, brilho.localScale.x); // nunca abaixo de zero

    void Awake()
    {
        bloco = new MaterialPropertyBlock();
        forcaDaLuz = luz.intensity; // a força escolhida na cena é o máximo
    }

    void Start()
    {
        // Cada lâmpada começa em um ponto diferente da animação, para não ficarem iguais.
        animator.Play("Ligada", 0, Random.value);
        SortearPiscada();
        camera_ = Camera.main.transform;
    }

    void Update()
    {
        if (Acesa && Time.time > proximaPiscada)
        {
            animator.SetTrigger("Piscar");
            SortearPiscada();
        }
    }

    // LateUpdate roda depois do Animator: o brilho já é o deste frame.
    void LateUpdate()
    {
        float b = OutroLado.Ativo ? 0f : Brilho; // do Outro Lado, nenhuma lâmpada funciona
        luz.intensity = forcaDaLuz * b;
        luz.enabled = b > 0.01f && DaParaVer(); // desligada, não gasta processamento

        foreach (Renderer r in brilhantes)
        {
            // Uma peça pode ter vários materiais (o filamento tem arame e fio aceso): cuida de cada um.
            Material[] materiais = r.sharedMaterials;
            for (int i = 0; i < materiais.Length; i++)
            {
                // O bloco muda a cor só nesta lâmpada, sem criar uma cópia do material.
                Color cor = materiais[i].GetColor(CorDaEmissao) * b;
                bloco.SetVector(CorDaEmissao, cor);
                r.SetPropertyBlock(bloco, i);
            }
        }
    }

    // Calcular sombras custa caro: a luz do outro andar fica desligada, porque ninguém a vê.
    bool DaParaVer()
    {
        if (vistaPelaEscada) return true;
        float acimaDosOlhos = luz.transform.position.y - camera_.position.y;
        return acimaDosOlhos > -0.5f && acimaDosOlhos < 2.8f; // mesmo andar
    }

    public void Apagar() => Mudar(false);
    public void Acender() => Mudar(true);

    void Mudar(bool acesa)
    {
        Acesa = acesa;
        animator.ResetTrigger("Piscar");
        animator.SetBool("Acesa", acesa);
        SortearPiscada();
    }

    void SortearPiscada() => proximaPiscada = Time.time + Random.Range(pausaEntrePiscadas.x, pausaEntrePiscadas.y);
}
