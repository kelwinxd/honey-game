using UnityEngine;

// Responde a uma pergunta só: o Homem está vendo a menina agora?
public class VisaoDoHomem : MonoBehaviour
{
    [SerializeField] float alturaDosOlhos = 1.65f;
    [SerializeField] float alcance = 9f;
    [SerializeField] float angulo = 110f;       // abertura total do olhar
    [SerializeField] float alcanceDePerto = 1.2f; // colado nele, ele percebe até de costas
    [SerializeField] LayerMask bloqueiam = 1;    // paredes, portas e móveis
    [SerializeField] Collider[] grades;          // corrimão de barras: a luz passa, o olhar dele não

    public Vector3 Olhos => transform.position + Vector3.up * alturaDosOlhos;

    public bool Ve(Esconder jogadora)
    {
        if (jogadora.Escondida) return false;
        if (OutroLado.Ativo || OutroLado.Atravessando) return false; // ela não está mais na casa dele

        Vector3 ate = jogadora.transform.position - transform.position;
        if (ate.magnitude > alcance) return false;

        // O ângulo ignora a altura: ela pode estar mais baixa, na escada.
        ate.y = 0f;
        bool naFrente = Vector3.Angle(transform.forward, ate) < angulo / 2f;
        if (!naFrente && ate.magnitude > alcanceDePerto) return false;

        // Basta uma parte dela aparecer: a cabeça ou a barriga.
        return Livre(jogadora.Olhos) || Livre(jogadora.transform.position + Vector3.up * 0.5f);
    }

    bool Livre(Vector3 ponto)
    {
        // Linecast devolve true quando algo está no meio do caminho.
        if (Physics.Linecast(Olhos, ponto, bloqueiam, QueryTriggerInteraction.Ignore)) return false;

        // As grades ficam em outra camada, então cada uma é testada à parte, com um raio só para ela.
        Vector3 ate = ponto - Olhos;
        var raio = new Ray(Olhos, ate);
        foreach (var grade in grades)
            if (grade.Raycast(raio, out _, ate.magnitude)) return false;
        return true;
    }
}
