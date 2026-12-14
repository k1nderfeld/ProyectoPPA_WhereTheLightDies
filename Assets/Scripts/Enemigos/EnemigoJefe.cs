using UnityEngine;

// Jefe final. Está solo con el jugador en un cuarto, así que siempre sabe dónde está (no patrulla).
// Normalmente persigue y pega cuerpo a cuerpo (lo hace la clase Enemigo).
// Cada cierto tiempo hace un sprint con ataque:
//   - si acierta: hace daño y empuja al jugador
//   - si falla (se acaba el sprint o choca con una pared): queda cansado y se activa puntoDebilActivo
// Con la mitad de la vida entra en fase 2: todo más rápido, el sprint es más seguido y cambia de color.
// Ruge al aparecer y al entrar en fase 2 (se queda quieto mientras ruge).
// Para no pillarse con los pilares, camina siguiendo el mapa de navegación (SiguientePunto, en Enemigo).
// Animator (opcional): float "Velocidad", trigger "Sprint", trigger "Rugir", bool "Cansado" (más los de Enemigo).
public class EnemigoJefe : Enemigo
{
    enum Estado
    {
        Rugiendo,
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

    [Header("Rugido")]
    [SerializeField] private float duracionRugido = 2.2f;      // segundos que se queda quieto rugiendo

    [Header("Fase 2")]
    [SerializeField, Range(0.05f, 1f)] private float porcentajeVidaFase2 = 0.5f;
    [SerializeField] private float multiplicadorFase2 = 1.4f;  // velocidades y rapidez de ataque
    [SerializeField] private Color colorFase2 = new Color(1f, 0.35f, 0.1f);

    Rigidbody rb;

    // Más cerca que esto del jugador no puede estar (se detiene a 1,2 para golpear)
    protected override float DistanciaMinima { get { return 1.1f; } }
    Estado estado = Estado.Normal;
    float temporizador;
    float tiempoDesdeSprint;
    float saludMaxima;
    bool enFase2;
    bool rugidoPendiente;

    // El modelo trae dos esqueletos (uno detallado y uno para lejos), cada uno con su Animator.
    // Solo uno tiene el JefeAnimator: ese es el que se deja; el otro se apaga (ver ElegirModelo).
    SkinnedMeshRenderer cuerpo;    // la malla que se ve
    int cuadrosParaApoyar = 8;     // espera unos cuadros a que empiece la animación y lo apoya en el suelo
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
        rb.interpolation = RigidbodyInterpolation.Interpolate; // se mueve suave, sin tirones
        saludMaxima = salud;
        dejarCuerpo = true; // su cuerpo se queda en el pozo para el final

        ElegirModelo();
    }

    // Arreglo del modelo (antes caminaba "flotando", sin animación, y a veces desaparecía):
    // el modelo tiene dos versiones con su propio esqueleto y Animator, y el LODGroup cambiaba
    // de una a otra según la distancia. Solo una versión recibía las órdenes de animación.
    // Aquí se deja SOLO la versión que tiene el JefeAnimator y se apaga todo lo demás.
    void ElegirModelo()
    {
        Animator[] animadores = GetComponentsInChildren<Animator>();
        Animator elegido = null;
        foreach (Animator a in animadores)
        {
            if (a.runtimeAnimatorController != null && a.runtimeAnimatorController.name == "JefeAnimator")
                elegido = a;
        }
        if (elegido == null) return; // no se encontró: se deja como estaba

        // Ya no cambia de versión según la distancia (ni se esconde cuando está lejos)
        LODGroup niveles = GetComponentInChildren<LODGroup>();
        if (niveles != null) niveles.enabled = false;

        // Apaga los otros Animator y las mallas que no son del esqueleto elegido
        foreach (Animator a in animadores)
            if (a != elegido) a.enabled = false;
        foreach (SkinnedMeshRenderer malla in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            bool esDelElegido = malla.transform.IsChildOf(elegido.transform);
            malla.enabled = esDelElegido;
            if (esDelElegido)
            {
                cuerpo = malla;
                malla.updateWhenOffscreen = true; // no se esconde al quedar en el borde de la pantalla
            }
        }

        // La cabeza (punto débil) iba pegada a un hueso del esqueleto que ahora está apagado:
        // se pasa al mismo hueso del esqueleto que sí se mueve
        if (cabeza != null && !cabeza.IsChildOf(elegido.transform) && cabeza.parent != null)
        {
            Transform hueso = BuscarHueso(elegido.transform, cabeza.parent.name);
            if (hueso != null) cabeza.SetParent(hueso, false); // false: queda igual que estaba en su hueso
        }

        animador = elegido;
        animador.applyRootMotion = false;                         // lo mueve el script, no la animación
        animador.cullingMode = AnimatorCullingMode.AlwaysAnimate; // siempre animado
    }

    // Busca un hueso del esqueleto por su nombre (revisa todos los hijos, uno por uno)
    Transform BuscarHueso(Transform padre, string nombre)
    {
        foreach (Transform hijo in padre)
        {
            if (hijo.name == nombre) return hijo;
            Transform encontrado = BuscarHueso(hijo, nombre);
            if (encontrado != null) return encontrado;
        }
        return null;
    }

    // Unos cuadros después de aparecer, baja (o sube) el modelo para que sus pies toquen el piso.
    // El piso está a la altura del objeto Jefe (ahí termina su cápsula). Se hace una sola vez.
    void LateUpdate()
    {
        if (cuerpo == null || cuadrosParaApoyar <= 0) return;
        cuadrosParaApoyar--;
        if (cuadrosParaApoyar > 0) return;

        float sobreElPiso = cuerpo.bounds.min.y - transform.position.y; // el punto más bajo de la malla
        Transform modelo = animador.transform;
        modelo.position -= Vector3.up * sobreElPiso;
    }

    // La animación de morir de este modelo tiene otro nombre
    protected override string EstadoMuerte { get { return "Creep|Death_Action"; } }

    // Ruge y se queda quieto un momento (al aparecer y al entrar en fase 2).
    // El rugido se hace en el siguiente cuadro: al aparecer, todavía no tiene listo su Animator.
    public void Rugir()
    {
        estado = Estado.Rugiendo;
        temporizador = duracionRugido;
        puntoDebilActivo = false;
        rugidoPendiente = true;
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
        if (animador != null) animador.SetBool("Cansado", false);
    }

    // --------------------------------
    // ESTADOS
    // --------------------------------

    protected override void Perseguir()
    {
        switch (estado)
        {
            case Estado.Rugiendo: RugirQuieto(); break;
            case Estado.Normal: PerseguirNormal(); break;
            case Estado.Preparando: Preparar(); break;
            case Estado.Sprint: HacerSprint(); break;
            case Estado.Cansado: Descansar(); break;
        }
    }

    void RugirQuieto()
    {
        if (rugidoPendiente)
        {
            rugidoPendiente = false;
            if (animador != null)
            {
                animador.SetBool("Cansado", false);
                animador.SetTrigger("Rugir");
            }
            if (sonidos != null) sonidos.Rugido();
            EfectosCamara.Sacudir(0.5f);
        }
        Detener();
        Mirar(AlJugadorPlano());
        temporizador -= Time.deltaTime;
        if (temporizador <= 0f) estado = Estado.Normal;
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

        // Va hacia la siguiente esquina del camino (rodeando pilares y el altar), no en línea recta
        Vector3 direccion = SiguientePunto(jugador.position) - transform.position;
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.01f) direccion = alJugador;
        Mover(direccion.normalized, velocidadPersecucion * Mult);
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
        protagonista.RecibirDanio(danioSprint);
        if (sonidos != null) sonidos.Golpe();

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
        Rugir(); // avisa que ahora va en serio
    }

    protected override void Morir()
    {
        puntoDebilActivo = false;
        Detener();
        if (animador != null)
        {
            // Si moría cansado o a mitad de un sprint, el Animator se iba a otra animación en vez de caerse
            animador.SetBool("Cansado", false);
            animador.ResetTrigger("Sprint");
            animador.ResetTrigger("Rugir");
            animador.speed = 1f; // la caída a velocidad normal (en fase 2 iba más rápido)
        }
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
        if (direccion.sqrMagnitude < 0.0001f) return;
        Quaternion mirar = Quaternion.LookRotation(direccion);
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, mirar, 8f * Time.deltaTime));
        rb.linearVelocity = new Vector3(direccion.x * velocidad, rb.linearVelocity.y, direccion.z * velocidad);
    }

    void Mirar(Vector3 direccion)
    {
        // Gira de a poco (antes giraba de golpe y parecía que "saltaba" hacia el jugador)
        if (direccion.sqrMagnitude > 0.01f)
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, Quaternion.LookRotation(direccion.normalized), 6f * Time.deltaTime));
    }

    void Detener()
    {
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
    }

    bool ChocaConPared()
    {
        RaycastHit golpe;
        // El rayo sale a la altura de la cintura (desde los pies chocaba con el borde del piso)
        return Physics.Raycast(transform.position + Vector3.up, direccionSprint, out golpe, 1.4f, ~0, QueryTriggerInteraction.Ignore)
            && golpe.transform != jugador && !golpe.transform.IsChildOf(transform);
    }
}