using System.Collections.Generic;
using UnityEngine;

// Guarda as chaves que a menina achou.
public class Inventario : MonoBehaviour
{
    // HashSet = lista sem repetidos, ótima para perguntar "ela tem isto?".
    readonly HashSet<TipoDeItem> itens = new HashSet<TipoDeItem>();

    public void Guardar(TipoDeItem item) => itens.Add(item);
    public bool Tem(TipoDeItem item) => itens.Contains(item);
}
