using UnityEngine;

// Vira a cabeça do Homem para alguma coisa. Quem escolhe a coisa é o script Homem.
public class CabecaDoHomem : MonoBehaviour
{
    [SerializeField] Transform pescoco;
    [SerializeField] Transform cabeca;
    [SerializeField] float anguloMaximo = 55f; // mais que isto, o pescoço entortaria
    [SerializeField] float rapidez = 3f;

    float peso; // 0 = só a animação, 1 = olhando para o alvo
    Vector3 lugar;

    public Transform Alvo { get; set; } // null = cabeça solta, como na animação

    // LateUpdate roda depois do Animator: soma o giro por cima da pose que ele acabou de aplicar.
    void LateUpdate()
    {
        peso = Mathf.MoveTowards(peso, Alvo != null ? 1f : 0f, rapidez * Time.deltaTime);
        if (Alvo != null) lugar = Alvo.position; // ao soltar o alvo, a cabeça volta de onde estava
        if (peso <= 0f) return;

        // O giro que leva "para a frente do corpo" até "para o alvo", dividido entre pescoço e cabeça.
        Quaternion giro = Quaternion.FromToRotation(transform.forward, lugar - cabeca.position);
        giro = Quaternion.RotateTowards(Quaternion.identity, giro, anguloMaximo);
        Quaternion metade = Quaternion.Slerp(Quaternion.identity, giro, 0.5f * Mathf.SmoothStep(0f, 1f, peso));
        pescoco.rotation = metade * pescoco.rotation;
        cabeca.rotation = metade * cabeca.rotation; // a cabeça é filha do pescoço: os dois giros se somam
    }
}
