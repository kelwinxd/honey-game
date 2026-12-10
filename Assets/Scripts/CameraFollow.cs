using UnityEngine;

// Faz a câmera seguir um alvo (o Player) com um pequeno atraso suave.
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform alvo;
    [SerializeField] private Vector3 deslocamento = new Vector3(0f, 1f, -10f);
    [SerializeField] private float suavidade = 5f;

    public Transform Alvo
    {
        get => alvo;
        set => alvo = value;
    }

    // LateUpdate roda depois de todos os Update: o Player já se moveu neste frame.
    private void LateUpdate()
    {
        if (alvo == null) return;

        transform.position = CalcularPosicao(
            transform.position, alvo.position, deslocamento, suavidade, Time.deltaTime);
    }

    // Conta pura (sem depender da cena), por isso dá para testar no Edit Mode.
    public static Vector3 CalcularPosicao(
        Vector3 atual, Vector3 posicaoAlvo, Vector3 deslocamento, float suavidade, float deltaTime)
    {
        Vector3 destino = posicaoAlvo + deslocamento;
        return Vector3.Lerp(atual, destino, suavidade * deltaTime);
    }
}
