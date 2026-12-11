using UnityEngine;
using UnityEngine.UI;

// Só mostra informações: lê a Interacao e a Lanterna e escreve na tela.
public class Hud : MonoBehaviour
{
    [SerializeField] Interacao interacao;
    [SerializeField] Lanterna lanterna;
    [SerializeField] Text textoInteragir;
    [SerializeField] Text textoAviso;
    [SerializeField] GameObject painelBateria;
    [SerializeField] RectTransform barraBateria;

    // LateUpdate roda depois de todos os Update: os valores já são os deste frame.
    void LateUpdate()
    {
        textoInteragir.text = interacao.Alvo != null ? $"Aperte E para {interacao.Alvo.Acao}" : "";
        textoAviso.text = interacao.Aviso;

        painelBateria.SetActive(lanterna.TemLanterna);
        barraBateria.anchorMax = new Vector2(lanterna.Carga, 1f);
    }
}
