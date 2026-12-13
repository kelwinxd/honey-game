using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public enum EstadoDoHomem { Patrulhando, Perseguindo, Procurando, Capturou }

// O cérebro do Homem. Está sempre em um estado, e cada estado tem o seu método.
// Quem acha o caminho e move o corpo é o NavMeshAgent.
[RequireComponent(typeof(NavMeshAgent), typeof(VisaoDoHomem))]
public class Homem : MonoBehaviour
{
    [SerializeField] Esconder jogadora;
    [SerializeField] TelaFinal tela;
    [SerializeField] SegundaChance chance;
    [SerializeField] Animator animator;

    [Header("Patrulha")]
    [SerializeField] Porta portaozinho; // trancado, ele fica só no andar de cima
    [SerializeField] Transform[] pontosDeCima;
    [SerializeField] Transform[] pontosDoTerreo;
    [SerializeField] float pausaNoPonto = 2.5f;
    [SerializeField] int bebeACada = 3; // a cada quantos pontos ele para e bebe

    [Header("Velocidades (m/s)")]
    [SerializeField] float patrulhando = 1f;
    [SerializeField] float procurando = 1.4f;
    [SerializeField] float perseguindo = 3.15f;

    [Header("Perseguição")]
    [SerializeField] float segundosParaNotar = 0.6f;
    [SerializeField] float memoria = 0.8f; // ainda sabe onde ela está logo depois de perdê-la de vista
    [SerializeField] float alcanceDaCaptura = 0.9f;
    [SerializeField] float distanciaMinima = 0.75f; // pegando a menina, não fica mais perto que isto
    [SerializeField] float segundosProcurando = 12f;
    [SerializeField] float raioDaBusca = 4f;
    [SerializeField] float segundosInvestigando = 7f; // depois de chegar a um barulho

    [Header("Ursinho")]
    [SerializeField] CabecaDoHomem cabeca;
    [SerializeField] float segundosEncarando = 6f;
    [SerializeField] float distanciaDoUrso = 1f;       // para a esta distância dele
    [SerializeField] float percebeEncarando = 1.5f;    // encarando, só nota a menina mais perto que isto

    NavMeshAgent agente;
    VisaoDoHomem visao;

    int proximoPonto, pontosVisitados;
    float esperarAte, notando, viuEm = -99f, fimDaBusca, portaAte;
    bool esperando, bebendo, investigando; // investigando: a caminho de um barulho
    Vector3 ultimoLugar, lugarInicial;
    Quaternion viradoInicial;
    Ursinho urso; // o ursinho que fez o barulho (null = nenhum)
    float encararAte;
    Esconderijo lugarVisto; // esconderijo em que ele a viu entrar

    public EstadoDoHomem Estado { get; private set; }
    public bool Encarando { get; private set; } // parado, olhando para o ursinho
    public bool Investigando => investigando;   // a caminho de um barulho que ouviu
    public bool Manso { get; private set; }     // modo de exploração: fica parado bebendo e não persegue

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        visao = GetComponent<VisaoDoHomem>();
        lugarInicial = transform.position;
        viradoInicial = transform.rotation;
    }

    void Start() => IrAoProximoPonto();

    void Update()
    {
        if (tela.Ativa) // ela foi pega ou fugiu
        {
            agente.isStopped = true;
            Animar();
            return;
        }

        if (Manso && Estado != EstadoDoHomem.Capturou)
        {
            SoBeber();
            Animar();
            return; // daqui para baixo é que ele vê, ouve e anda
        }

        bool ve = visao.Ve(jogadora);
        if (Encarando && Vector3.Distance(transform.position, jogadora.transform.position) > percebeEncarando)
            ve = false; // distraído: é a chance de ela fugir
        if (ve)
        {
            viuEm = Time.time;
            ultimoLugar = jogadora.transform.position;
        }

        switch (Estado)
        {
            case EstadoDoHomem.Patrulhando: Notar(ve); Patrulhar(); break;
            case EstadoDoHomem.Procurando:  Notar(ve); Procurar();  break;
            case EstadoDoHomem.Perseguindo: Perseguir(ve);          break;
        }

        AbrirPortaNoCaminho();
        Animar();
    }

    // ---------- Modo de exploração (só para quem faz o jogo) ----------

    public void FicarManso(bool manso)
    {
        if (Manso == manso) return;
        Manso = manso;
        animator.ResetTrigger("Beber");
        // No meio de uma captura, quem o leva de volta é a SegundaChance.
        if (Estado == EstadoDoHomem.Capturou) return;
        VoltarAoComeco();
        if (manso) transform.Rotate(0f, 180f, 0f); // ele começa virado para a parede: aqui, vira para o quarto
    }

    void SoBeber()
    {
        agente.isStopped = true;
        agente.velocity = Vector3.zero;
        bool parado = animator.GetCurrentAnimatorStateInfo(0).IsName("Locomocao") && !animator.IsInTransition(0);
        if (!parado || Time.time < esperarAte) return;
        animator.SetTrigger("Beber");
        esperarAte = Time.time + 7f; // a animação dura 5 s; sobram 2 s de descanso
    }

    // ---------- Patrulhar ----------

    void Patrulhar()
    {
        if (Estado != EstadoDoHomem.Patrulhando || !Chegou()) return;
        if (animator.GetFloat("Velocidade") > 0.1f) return; // ainda freando: andando, ele não bebe

        if (!esperando)
        {
            esperando = true;
            pontosVisitados++;
            bebendo = pontosVisitados % bebeACada == 0;
            if (bebendo) animator.SetTrigger("Beber");
            esperarAte = Time.time + (bebendo ? 5f : pausaNoPonto);
        }
        else if (Time.time > esperarAte) IrAoProximoPonto();
        else if (!bebendo) OlharEmVolta(); // bebendo, ele fica distraído
    }

    void IrAoProximoPonto()
    {
        EsquecerBarulho();
        Estado = EstadoDoHomem.Patrulhando;
        int total = pontosDeCima.Length + (portaozinho.Trancada ? 0 : pontosDoTerreo.Length);
        int i = proximoPonto % total; // % faz a volta: depois do último vem o primeiro
        proximoPonto = i + 1;
        Transform ponto = i < pontosDeCima.Length ? pontosDeCima[i] : pontosDoTerreo[i - pontosDeCima.Length];
        Ir(ponto.position, patrulhando);
    }

    // ---------- Perseguir ----------

    // Ele não reage na hora: precisa vê-la por um instante. De perto, nota mais rápido.
    void Notar(bool ve)
    {
        float ritmo = Vector3.Distance(transform.position, jogadora.transform.position) < 3f ? 3f : 1f;
        notando = Mathf.Max(0f, notando + (ve ? ritmo : -0.5f) * Time.deltaTime);
        if (notando < segundosParaNotar) return;

        notando = 0f;
        EsquecerBarulho();
        lugarVisto = null;
        Estado = EstadoDoHomem.Perseguindo;
        animator.ResetTrigger("Beber");
    }

    void Perseguir(bool ve)
    {
        // Ela entrou num esconderijo na frente dele? Então ele sabe onde procurar.
        if (jogadora.Lugar == null) lugarVisto = null;
        else if (Time.time - viuEm < 0.5f) lugarVisto = jogadora.Lugar;

        if (lugarVisto != null)
        {
            Ir(jogadora.PontoDeEntrada, perseguindo);
            if (Perto(jogadora.PontoDeEntrada)) Capturar();
        }
        else if (Time.time - viuEm < memoria)
        {
            Ir(jogadora.transform.position, perseguindo);
            if (ve && Perto(jogadora.transform.position)) Capturar();
        }
        else ComecarBusca();
    }

    bool Perto(Vector3 ponto)
    {
        Vector3 d = ponto - transform.position;
        return new Vector2(d.x, d.z).magnitude < alcanceDaCaptura && Mathf.Abs(d.y) < 1.3f;
    }

    void Capturar()
    {
        Estado = EstadoDoHomem.Capturou;
        agente.ResetPath();
        agente.velocity = Vector3.zero; // para na hora; freando aos poucos, ele atravessaria a menina
        if (lugarVisto == null) Recuar();
        jogadora.SerPega();
        if (chance.JaFoiPega)
        {
            chance.DizerFim();
            tela.Mostrar(jogadora.GetComponent<Interacao>(), "Já era, mocinha. Fim de jogo.");
        }
        else chance.Usar();
        StartCoroutine(Encarar());
    }

    // Se o jogo engasgar, ele anda mais de meio metro num quadro só e para em cima dela: dá um passo atrás.
    void Recuar()
    {
        Vector3 d = transform.position - jogadora.transform.position;
        d.y = 0f;
        float falta = distanciaMinima - d.magnitude;
        if (falta <= 0f) return;
        Vector3 rumo = d.sqrMagnitude > 0.0001f ? d.normalized : -transform.forward;
        agente.Move(rumo * falta); // Move respeita paredes e móveis
    }

    // Depois do aviso, ele volta para o quarto dele e recomeça a ronda, sem lembrar de nada.
    public void VoltarAoComeco()
    {
        agente.Warp(lugarInicial); // Warp: o jeito certo de "teletransportar" um NavMeshAgent
        transform.rotation = viradoInicial;
        notando = 0f;
        viuEm = -99f;
        lugarVisto = null;
        proximoPonto = 0;
        IrAoProximoPonto();
    }

    // Os dois se viram um para o outro enquanto a tela escurece. Nada além disso é mostrado.
    IEnumerator Encarar()
    {
        cabeca.Alvo = jogadora.PontoDosOlhos; // ela é pequena: ele abaixa a cabeça para olhá-la
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            Vector3 d = jogadora.transform.position - transform.position;
            d.y = 0f;
            if (d != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 8f * Time.deltaTime);
            jogadora.OlharPara(visao.Olhos, 6f * Time.deltaTime);
            yield return null;
        }
    }

    // ---------- Procurar ----------

    void ComecarBusca()
    {
        Estado = EstadoDoHomem.Procurando;
        fimDaBusca = Time.time + segundosProcurando;
        Ir(ultimoLugar, procurando);
    }

    // Um barulho na casa. Vendo a menina, ele não se distrai.
    // atravessa: um vidro quebrando se ouve dos dois lados; o resto do que ela faz no Outro Lado, não.
    public void Ouvir(Vector3 lugar, float alcance, Ursinho deQuem = null, bool atravessa = false)
    {
        if (OutroLado.Ativo && !atravessa) return;
        if (!isActiveAndEnabled || tela.Ativa || Manso) return;
        if (Estado == EstadoDoHomem.Perseguindo || Estado == EstadoDoHomem.Capturou) return;
        if (Vector3.Distance(transform.position, lugar) > alcance) return;
        if (!NavMesh.SamplePosition(lugar, out NavMeshHit chao, 2f, NavMesh.AllAreas)) return;

        EsquecerBarulho();
        ultimoLugar = chao.position;
        ComecarBusca();
        investigando = true;
        urso = deQuem;
        fimDaBusca = Time.time + 30f; // limite, caso ele não consiga chegar
        animator.ResetTrigger("Beber");
    }

    void Procurar()
    {
        if (Estado != EstadoDoHomem.Procurando) return;
        if (urso != null && urso.NaMao) // ela o pegou de volta: não há mais o que olhar
        {
            EsquecerBarulho();
            fimDaBusca = Time.time + segundosInvestigando;
        }
        if (Encarando) { EncararUrso(); return; }
        if (investigando)
        {
            if (urso != null) SeguirUrso();
            if (Chegou() || (urso != null && PertoDoUrso()))
            {
                investigando = false;
                fimDaBusca = Time.time + segundosInvestigando;
                if (urso != null) { ComecarAEncarar(); return; }
            }
        }
        if (Time.time > fimDaBusca) { IrAoProximoPonto(); return; }
        if (!Chegou()) return;

        if (!esperando)
        {
            esperando = true;
            esperarAte = Time.time + 1.5f;
        }
        else if (Time.time > esperarAte) Ir(PontoPertoDe(ultimoLugar), procurando);
        else OlharEmVolta();
    }

    // ---------- Ursinho ----------

    // Depois da batida ele ainda quica e rola: o destino acompanha.
    void SeguirUrso()
    {
        if (!NavMesh.SamplePosition(urso.transform.position, out NavMeshHit chao, 2f, NavMesh.AllAreas)) return;
        if (Vector3.Distance(chao.position, ultimoLugar) < 0.3f) return;
        ultimoLugar = chao.position;
        Ir(ultimoLugar, procurando);
    }

    bool PertoDoUrso()
    {
        Vector3 d = urso.transform.position - transform.position;
        if (new Vector2(d.x, d.z).magnitude > distanciaDoUrso || Mathf.Abs(d.y) > 1.3f) return false;
        // Com uma parede no meio, ainda não dá para vê-lo: continua andando.
        return !Physics.Linecast(visao.Olhos, urso.transform.position + Vector3.up * 0.1f, 1,
                                 QueryTriggerInteraction.Ignore);
    }

    void ComecarAEncarar()
    {
        Encarando = true;
        encararAte = Time.time + segundosEncarando;
        agente.ResetPath(); // para de andar
        cabeca.Alvo = urso.transform;
    }

    void EncararUrso()
    {
        Vector3 d = urso.transform.position - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.01f) // 150 graus por segundo
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 150f * Time.deltaTime);
        if (Time.time > encararAte) IrAoProximoPonto(); // perdeu o interesse
    }

    void EsquecerBarulho()
    {
        investigando = Encarando = false;
        urso = null;
        cabeca.Alvo = null;
    }

    Vector3 PontoPertoDe(Vector3 centro)
    {
        for (int tentativa = 0; tentativa < 10; tentativa++)
        {
            Vector2 sorte = Random.insideUnitCircle * raioDaBusca;
            Vector3 p = centro + new Vector3(sorte.x, 0f, sorte.y);
            // SamplePosition acha o chão andável mais próximo do ponto sorteado.
            if (NavMesh.SamplePosition(p, out NavMeshHit chao, 0.6f, NavMesh.AllAreas)
                && Mathf.Abs(chao.position.y - centro.y) < 0.4f)
                return chao.position;
        }
        return centro;
    }

    // ---------- Corpo ----------

    void OlharEmVolta() => transform.Rotate(0f, 60f * Time.deltaTime, 0f); // 60 graus por segundo

    void Ir(Vector3 destino, float velocidade)
    {
        esperando = false;
        agente.speed = velocidade;
        agente.SetDestination(destino);
    }

    bool Chegou() => !agente.pathPending && agente.remainingDistance <= 0.3f;

    void AbrirPortaNoCaminho()
    {
        agente.isStopped = Time.time < portaAte; // espera a folha sair da frente
        if (agente.isStopped || Chegou()) return;

        // Um raio na altura da cintura, na direção em que ele quer andar.
        Vector3 rumo = agente.steeringTarget - transform.position;
        rumo.y = 0f;
        if (!Physics.Raycast(transform.position + Vector3.up * 0.9f, rumo, out RaycastHit batida, 1f, 1,
                             QueryTriggerInteraction.Ignore)) return;

        var porta = batida.collider.GetComponentInParent<Porta>();
        if (porta == null || porta.Aberta) return;

        if (porta.Trancada) IrAoProximoPonto();
        else
        {
            porta.Abrir();
            portaAte = Time.time + 0.8f;
        }
    }

    void Animar()
    {
        float v = agente.velocity.magnitude;
        animator.SetFloat("Velocidade", v, 0.15f, Time.deltaTime); // 0,15 s para suavizar
    }
}
