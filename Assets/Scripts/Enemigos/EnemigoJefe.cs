using UnityEngine;

// Jefe final. Está solo con el jugador en un cuarto, así que siempre sabe dónde está (no patrulla).
// Normalmente persigue y pega cuerpo a cuerpo (lo hace la clase Enemigo).
// Cada cierto tiempo hace un sprint con ataque:
//   - si acierta: hace daño y empuja al jugador
//   - si falla (se acaba el sprint o choca con una pared): queda cansado y se activa puntoDebilActivo
// Con la mitad de la vida entra en fase 2: todo más rápido, el sprint es más seguido y cambia de color.
// Animator (opcional): float "Velocidad", trigger "Sprint", bool "Cansado" (más los de Enemigo).
public class EnemigoJefe : Enemigo
{
    enum Estado
    {
        Normal,
        Preparando,
        Sprint,
        Cansado
    }

    [Header("Punto debil")]
    public bool puntoDebilActivo;                              // true mientras está cansado
    [SerializeField] private Transform cabeza;                 // objeto hijo de la cabeza (con Collider): arrástralo aquí
    [SerializeField] private float multiplicadorCabeza = 2.5f; // daño x esto si le pegan en la cabeza con el punto débil activo

    [Header("Movimiento")]
    [SerializeField] private float velocidadPersecucion = 3f;
    [SerializeField] private float distanciaParaDetenerse = 1.2f; // menor que el rango de ataque

    [Header("Sprint")]
    [SerializeField] private float cooldownSprint = 15f;
    [SerializeField] private float cooldownSprintFase2 = 10f;
    [SerializeField] private float tiempoAviso = 0.8f;         // se queda mirando al jugador antes de lanzarse
    [SerializeField] private float velocidadSprint = 12f;
    [SerializeField] private float duracionMaximaSprint = 1.5f;
    [SerializeField] private float radioImpactoSprint = 1.8f;
    [SerializeField] private float danioSprint = 50f;
    [SerializeField] private float fuerzaEmpuje = 12f;
    [SerializeField] private float tiempoCansado = 4f;

    [Header("Fase 2")]
    [SerializeField, Range(0.05f, 1f)] private float porcentajeVidaFase2 = 0.5f;
    [SerializeField] private float multiplicadorFase2 = 1.4f;  // velocidades y rapidez de ataque
    [SerializeField] private Color colorFase2 = new Color(1f, 0.35f, 0.1f);

    Rigidbody rb;
    Estado estado = Estado.Normal;
    float temporizador;
    float tiempoDesdeSprint;
    float saludMaxima;
    bool enFase2;
    Vector3 direccionSprint;

    float Mult => enFase2 ? multiplicadorFase2 : 1f;
    float CooldownActual => enFase2 ? cooldownSprintFase2 : cooldownSprint;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody>();

        UnityEngine.AI.NavMeshAgent agente = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agente != null)
            agente.enabled = false;
    }

    protected override void Start()
    {
        base.Start();
        rb.freezeRotation = true;
        saludMaxima = salud;
    }

    protected override void Update()
    {
        base.Update();
        if (EstaMuerto) return;

        if (!enFase2 && salud <= saludMaxima * porcentajeVidaFase2)
            EntrarFase2();

        if (animador != null)
            animador.SetFloat("Velocidad", new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude);
    }

    // --------------------------------
    // SIEMPRE SABE DONDE ESTA EL JUGADOR
    // --------------------------------

    protected override bool VeAlJugador() { return true; }
    protected override bool OyeAlJugador() { return true; }

    // Solo se llama si el jugador murió: se queda quieto y reinicia
    protected override void Patrullar()
    {
        Detener();
        estado = Estado.Normal;
        puntoDebilActivo = false;
        tiempoDesdeSprint = 0f;
    }

    // --------------------------------
    // ESTADOS
    // --------------------------------

    protected override void Perseguir()
    {
        switch (estado)
        {
            case Estado.Normal: PerseguirNormal(); break;
            case Estado.Preparando: Preparar(); break;
            case Estado.Sprint: HacerSprint(); break;
            case Estado.Cansado: Descansar(); break;
        }
    }

    void PerseguirNormal()
    {
        tiempoDesdeSprint += Time.deltaTime;
        Vector3 alJugador = AlJugadorPlano();

        if (tiempoDesdeSprint >= CooldownActual)
        {
            estado = Estado.Preparando;
            temporizador = tiempoAviso;
            Detener();
            return;
        }

        if (alJugador.magnitude <= distanciaParaDetenerse)
        {
            Mirar(alJugador);
            Detener();
            return;
        }

        Mover(alJugador.normalized, velocidadPersecucion * Mult);
    }

    void Preparar()
    {
        Detener();
        Mirar(AlJugadorPlano());
        temporizador -= Time.deltaTime;

        if (temporizador <= 0f)
        {
            direccionSprint = AlJugadorPlano().normalized; // la dirección queda fija: se puede esquivar
            temporizador = 0f;
            estado = Estado.Sprint;
            if (animador != null) animador.SetTrigger("Sprint");
        }
    }

    void HacerSprint()
    {
        temporizador += Time.deltaTime;
        rb.linearVelocity = new Vector3(
            direccionSprint.x * velocidadSprint * Mult,
            rb.linearVelocity.y,
            direccionSprint.z * velocidadSprint * Mult);

        // Acierta
        if (AlJugadorPlano().magnitude <= radioImpactoSprint)
        {
            GolpearConSprint();
            return;
        }

        // Falla: se acabó el sprint o chocó con una pared
        if (temporizador >= duracionMaximaSprint || ChocaConPared())
            Fallar();
    }

    void GolpearConSprint()
    {
        Debug.Log("[JEFE] GOLPE SPRINT, vida jugador antes del golpe");
        protagonista.RecibirDanio(danioSprint);

        Vector3 empuje = AlJugadorPlano().normalized + Vector3.up * 0.3f;
        Rigidbody rbJugador = jugador.GetComponent<Rigidbody>();
        if (rbJugador != null && !rbJugador.isKinematic)
            rbJugador.AddForce(empuje.normalized * fuerzaEmpuje, ForceMode.VelocityChange);

        Detener();
        estado = Estado.Normal;
        tiempoDesdeSprint = 0f;
    }
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position + Vector3.up, transform.forward * 3f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioImpactoSprint);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, distanciaParaDetenerse);
    }

    void Fallar()
    {
        Detener();
        estado = Estado.Cansado;
        temporizador = tiempoCansado;
        puntoDebilActivo = true;
        if (animador != null) animador.SetBool("Cansado", true);
    }

    void Descansar()
    {
        Detener();
        temporizador -= Time.deltaTime;

        if (temporizador <= 0f)
        {
            puntoDebilActivo = false;
            estado = Estado.Normal;
            tiempoDesdeSprint = 0f;
            if (animador != null) animador.SetBool("Cansado", false);
        }
    }

    // --------------------------------
    // ATAQUE CUERPO A CUERPO: solo en estado normal
    // --------------------------------

    protected override void Atacar()
    {
        if (estado != Estado.Normal) return;
        base.Atacar();
    }

    // --------------------------------
    // DANIO EN LA CABEZA
    // --------------------------------

    // Lo llaman las armas pasando el collider que acertaron.
    // Si es la cabeza y el punto débil está activo, el daño se multiplica.
    public void RecibirDanio(float cantidad, Collider golpeado)
    {
        bool fueCabeza = cabeza != null && golpeado != null
            && (golpeado.transform == cabeza || golpeado.transform.IsChildOf(cabeza));

        if (fueCabeza && puntoDebilActivo)
            cantidad *= multiplicadorCabeza;

        RecibirDanio(cantidad);
    }

    // --------------------------------
    // FASE 2
    // --------------------------------

    void EntrarFase2()
    {
        enFase2 = true;
        tiempoEntreAtaques /= multiplicadorFase2;
        CambiarColorNormal(colorFase2);
        if (animador != null) animador.speed = multiplicadorFase2;
    }

    protected override void Morir()
    {
        puntoDebilActivo = false;
        base.Morir();
    }

    // --------------------------------
    // AUXILIARES
    // --------------------------------

    Vector3 AlJugadorPlano()
    {
        Vector3 v = jugador.position - transform.position;
        v.y = 0f;
        return v;
    }

    void Mover(Vector3 direccion, float velocidad)
    {
        Quaternion mirar = Quaternion.LookRotation(direccion);
        transform.rotation = Quaternion.Slerp(transform.rotation, mirar, 8f * Time.deltaTime);
        rb.linearVelocity = new Vector3(direccion.x * velocidad, rb.linearVelocity.y, direccion.z * velocidad);
    }

    void Mirar(Vector3 direccion)
    {
        if (direccion.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(direccion.normalized);
    }

    void Detener()
    {
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
    }

    bool ChocaConPared()
    {
        RaycastHit golpe;
        return Physics.Raycast(transform.position, direccionSprint, out golpe, 1.2f, ~0, QueryTriggerInteraction.Ignore)
            && golpe.transform != jugador && !golpe.transform.IsChildOf(transform);
    }
}