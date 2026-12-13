using System.Collections.Generic;
using UnityEngine;

public enum EstadoDoVidro { Inteiro, Trincado, Quebrado }

// Um vidro da casa: espelho, janela ou TV. O eixo Z (azul) aponta para dentro do cômodo.
// Trincado, quebra com um objeto jogado. Quebrado, é passagem para o Outro Lado.
[RequireComponent(typeof(BoxCollider))]
public class Vidro : MonoBehaviour, IInteragivel
{
    static readonly List<Vidro> todos = new List<Vidro>();

    [SerializeField] EstadoDoVidro estado = EstadoDoVidro.Inteiro;
    [SerializeField] Vector2 tamanho = new Vector2(0.7f, 0.8f); // metros
    [SerializeField] Vector2 batida; // onde as rachaduras se encontram, a partir do centro
    [SerializeField] int semente = 1; // outro número, outro desenho
    [SerializeField] OutroLado outroLado;
    [SerializeField] Homem homem;
    [SerializeField] float alcanceDoBarulho = 40f; // a casa inteira
    [SerializeField] Collider[] saiQuandoQuebra; // ex.: a área de "olhar o número" no espelho

    [Header("Desenho")]
    [SerializeField] MeshFilter rachaduras;
    [SerializeField] MeshFilter buraco;
    [SerializeField] ParticleSystem cacos;

    [Header("Sons")]
    [SerializeField] EmissorDeSom emissor;
    [SerializeField] AudioClip somDeQuebrar;
    [SerializeField] AudioSource continuo; // zumbido ou vento, que repete
    [SerializeField] AudioClip zumbido;
    [SerializeField] AudioClip vento;

    BoxCollider area;

    public EstadoDoVidro Estado => estado;
    public Vector2 Tamanho => tamanho;
    public string Acao => estado == EstadoDoVidro.Quebrado && !OutroLado.Atravessando ? "atravessar" : "";

    void Awake()
    {
        area = GetComponent<BoxCollider>();
        Mostrar();
    }

    void OnEnable() => todos.Add(this);
    void OnDisable() => todos.Remove(this);

    void OnDestroy()
    {
        Destroy(rachaduras.sharedMesh); // malhas criadas por script não somem sozinhas
        Destroy(buraco.sharedMesh);
    }

    public void Interagir(Interacao jogador)
    {
        if (estado == EstadoDoVidro.Quebrado) outroLado.Atravessar(this);
    }

    // Quem foi jogado avisa onde bateu. Devolve true se algum vidro quebrou.
    public static bool Bater(Vector3 ponto)
    {
        foreach (var vidro in todos)
        {
            if (vidro.estado != EstadoDoVidro.Trincado || !vidro.Contem(ponto)) continue;
            vidro.Quebrar();
            return true;
        }
        return false;
    }

    bool Contem(Vector3 ponto)
    {
        Vector3 p = Quaternion.Inverse(transform.rotation) * (ponto - transform.position);
        return Mathf.Abs(p.x) < tamanho.x / 2f + 0.06f && Mathf.Abs(p.y) < tamanho.y / 2f + 0.06f && Mathf.Abs(p.z) < 0.2f;
    }

    public void Quebrar()
    {
        if (estado != EstadoDoVidro.Trincado) return; // a regra do jogo: só o trincado quebra
        estado = EstadoDoVidro.Quebrado;
        Mostrar();
        cacos.Play();
        emissor.Tocar(somDeQuebrar);
        homem.Ouvir(transform.position, alcanceDoBarulho, null, true); // ouve dos dois lados
    }

    // ---------- Aparência ----------

    void Mostrar()
    {
        bool quebrado = estado == EstadoDoVidro.Quebrado;
        area.enabled = quebrado; // só o quebrado responde à tecla E
        foreach (var c in saiQuandoQuebra) c.enabled = !quebrado;

        rachaduras.gameObject.SetActive(estado != EstadoDoVidro.Inteiro);
        buraco.gameObject.SetActive(quebrado);
        if (estado == EstadoDoVidro.Inteiro) return;

        var sorte = new System.Random(semente); // a mesma semente dá sempre o mesmo desenho
        Vector2[] borda = Borda(sorte);
        Destroy(rachaduras.sharedMesh);
        rachaduras.sharedMesh = Rachaduras(sorte, borda, quebrado);
        if (quebrado) buraco.sharedMesh = Buraco(borda);

        continuo.clip = quebrado ? vento : zumbido;
        if (continuo.clip != null) continuo.Play();
    }

    // O contorno irregular do buraco: pontas alternadas, perto e longe do centro.
    Vector2[] Borda(System.Random sorte)
    {
        var pontos = new Vector2[18];
        for (int i = 0; i < pontos.Length; i++)
        {
            float angulo = (i + 0.6f * (float)sorte.NextDouble()) / pontos.Length * Mathf.PI * 2f;
            float ate = i % 2 == 0 ? Entre(sorte, 0.82f, 0.97f) : Entre(sorte, 0.6f, 0.8f);
            pontos[i] = AteAMoldura(angulo) * ate + batida * (1f - ate);
        }
        return pontos;
    }

    // Onde uma reta que sai do centro, neste ângulo, encontra a moldura.
    Vector2 AteAMoldura(float angulo)
    {
        var rumo = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo));
        float x = tamanho.x / 2f / Mathf.Max(0.001f, Mathf.Abs(rumo.x));
        float y = tamanho.y / 2f / Mathf.Max(0.001f, Mathf.Abs(rumo.y));
        return rumo * Mathf.Min(x, y);
    }

    static float Entre(System.Random sorte, float de, float ate) => Mathf.Lerp(de, ate, (float)sorte.NextDouble());

    Mesh Rachaduras(System.Random sorte, Vector2[] borda, bool quebrado)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        int n = borda.Length;

        if (quebrado) // só o contorno do buraco brilha
            for (int i = 0; i < n; i++) Linha(vertices, indices, borda[i], borda[(i + 1) % n], 0.003f, 0.003f);
        else
        {
            for (int i = 0; i < n; i += 2) // raios: do ponto da batida até a moldura, quebrados no meio
            {
                Vector2 fim = AteAMoldura(Mathf.Atan2(borda[i].y, borda[i].x));
                Vector2 desvio = Vector2.Perpendicular(fim - batida) * Entre(sorte, -0.12f, 0.12f);
                Vector2 meio = Vector2.Lerp(batida, fim, 0.5f) + desvio;
                Linha(vertices, indices, batida, meio, 0.004f, 0.003f);
                Linha(vertices, indices, meio, fim, 0.003f, 0.001f);
            }
            for (int i = 0; i < n; i += 2) // pedaços de anel ligando os raios
            {
                float perto = Entre(sorte, 0.25f, 0.45f);
                Linha(vertices, indices, Vector2.Lerp(batida, borda[i], perto),
                      Vector2.Lerp(batida, borda[(i + 2) % n], perto), 0.002f, 0.002f);
            }
        }
        return Montar(vertices, indices);
    }

    // Uma linha é um retângulo fino: dois triângulos.
    static void Linha(List<Vector3> vertices, List<int> indices, Vector2 de, Vector2 ate, float largura, float larguraFim)
    {
        Vector2 lado = Vector2.Perpendicular((ate - de).normalized);
        int i = vertices.Count;
        vertices.Add(de - lado * largura / 2f);
        vertices.Add(de + lado * largura / 2f);
        vertices.Add(ate + lado * larguraFim / 2f);
        vertices.Add(ate - lado * larguraFim / 2f);
        indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
    }

    // Um leque de triângulos, do ponto da batida até o contorno.
    Mesh Buraco(Vector2[] borda)
    {
        var vertices = new List<Vector3> { batida };
        var indices = new List<int>();
        for (int i = 0; i < borda.Length; i++)
        {
            vertices.Add(borda[i]);
            indices.AddRange(new[] { 0, i + 1, (i + 1) % borda.Length + 1 });
        }
        return Montar(vertices, indices);
    }

    static Mesh Montar(List<Vector3> vertices, List<int> indices)
    {
        var malha = new Mesh { name = "DesenhoDoVidro" };
        malha.SetVertices(vertices);
        malha.SetTriangles(indices, 0);
        malha.RecalculateNormals();
        malha.RecalculateBounds();
        return malha;
    }

    // No editor: o retângulo do vidro e uma seta para o cômodo.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, tamanho);
        Gizmos.DrawLine(Vector3.zero, Vector3.forward * 0.3f);
    }
}
