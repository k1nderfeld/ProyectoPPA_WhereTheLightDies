
using UnityEngine;
using UnityEngine.AI;

public class EnemigoOjoPared : Enemigo
{
    enum Estado
    {
        Paneando,
        Saltando,
        Persiguiendo,
        Regresando
    }

    [Header("Vision")]
    [SerializeField] private Transform ojos;
    [SerializeField] private float separacionRayos = 10f;

    [Header("Paneo")]
    [SerializeField] private float anguloPaneo = 60f;
    [SerializeField] private float velocidadPaneo = 30f;
    [SerializeField] private float pausaExtremo = 1f;

    [Header("Salto")]
    [SerializeField] private float tiempoAviso = 0.4f;
    [SerializeField] private float velocidadSalto = 14f;
    [SerializeField] private float distanciaMas = 2f;
    [SerializeField] private float tiempoMaximoSalto = 1.5f;

    [Header("Persecucion")]
    [SerializeField] private float velocidadVuelo = 3.5f;
    [SerializeField] private float distanciaParaDetenerse = 1.2f;
    [SerializeField] private float alturaObjetivo = 1f;

    [Header("Regreso")]
    [SerializeField] private Transform puntoPared;
    [SerializeField] private float velocidadRegreso = 4f;
    [SerializeField] private float distanciaLlegada = 0.3f;

    [Header("Aleteo")]
    [SerializeField] private Transform modelo;
    [SerializeField] private float amplitudAleteo = 0.3f;
    [SerializeField] private float frecuenciaAleteo = 3f;

    Rigidbody rb;
    Estado estado;

    Vector3 posicionInicial;
    Quaternion rotacionInicial;

    Vector3 posicionModelo;
    Vector3 escalaModelo;

    Vector3 puntoImpacto;

    float anguloActual;
    float temporizador;

    int sentido = 1;

    bool preparandoSalto;
    bool regresandoAPared;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody>();

        NavMeshAgent agente = GetComponent<NavMeshAgent>();

        if (agente != null)
            agente.enabled = false;
    }

    protected override void Start()
    {
        base.Start();

        rb.useGravity = false;
        rb.freezeRotation = true;
        rb.isKinematic = true;

        posicionInicial = transform.position;
        rotacionInicial = transform.rotation;

        if (modelo != null)
        {
            posicionModelo = modelo.localPosition;
            escalaModelo = modelo.localScale;
        }

        estado = Estado.Paneando;
    }

    protected override void Update()
    {
        base.Update();

        // Movimiento suave arriba y abajo.
        if (modelo != null)
        {
            if (estado == Estado.Saltando && !preparandoSalto ||
                estado == Estado.Persiguiendo ||
                estado == Estado.Regresando)
            {
                float altura = Mathf.Sin(Time.time * frecuenciaAleteo)
                    * amplitudAleteo;

                modelo.localPosition = posicionModelo + Vector3.up * altura;
            }
            else
            {
                modelo.localPosition = posicionModelo;
            }
        }
    }

    // --------------------------------
    // DETECCION: SOLO DOS RAYCASTS
    // --------------------------------

    protected override bool VeAlJugador()
    {
        Vector3 origen = ojos != null
            ? ojos.position
            : transform.position + Vector3.up;

        bool detectado = false;

        for (int i = -1; i <= 1; i += 2)
        {
            Vector3 direccion = Quaternion.Euler(
                0f,
                i * separacionRayos,
                0f
            ) * transform.forward;

            RaycastHit golpe;

            Color color = Color.green;
            float distancia = rangoDeteccion;

            if (Physics.Raycast(
                origen,
                direccion,
                out golpe,
                rangoDeteccion,
                ~0,
                QueryTriggerInteraction.Ignore))
            {
                distancia = golpe.distance;

                Protagonista objetivo =
                    golpe.collider.GetComponentInParent<Protagonista>();

                if (objetivo == protagonista)
                {
                    color = Color.yellow;
                    detectado = true;
                }
                else
                {
                    color = Color.red;
                }
            }

            Debug.DrawRay(
                origen,
                direccion * distancia,
                color
            );
        }

        return detectado;
    }

    // El volador no escucha: solamente ve.
    protected override bool OyeAlJugador()
    {
        return false;
    }

    // --------------------------------
    // PANEAR
    // --------------------------------

    protected override void Patrullar()
    {
        switch (estado)
        {
            case Estado.Paneando:
                Panear();
                break;

            case Estado.Saltando:
                Saltar();
                break;

            case Estado.Persiguiendo:
                // Se terminó el tiempo de memoria de la clase base.
                OlvidarJugador();
                estado = Estado.Regresando;
                regresandoAPared = false;
                break;

            case Estado.Regresando:
                Regresar();
                break;
        }
    }

    void Panear()
    {
        if (temporizador > 0f)
        {
            temporizador -= Time.deltaTime;
            return;
        }

        anguloActual += sentido * velocidadPaneo * Time.deltaTime;

        if (Mathf.Abs(anguloActual) >= anguloPaneo)
        {
            anguloActual = Mathf.Clamp(
                anguloActual,
                -anguloPaneo,
                anguloPaneo
            );

            sentido *= -1;
            temporizador = pausaExtremo;
        }

        transform.rotation = rotacionInicial *
            Quaternion.Euler(0f, anguloActual, 0f);
    }

    // --------------------------------
    // SALTAR
    // --------------------------------

    protected override void Perseguir()
    {
        if (estado == Estado.Paneando || estado == Estado.Regresando)
        {
            estado = Estado.Saltando;
            preparandoSalto = true;
            temporizador = tiempoAviso;

            regresandoAPared = false;

            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;

            return;
        }

        if (estado == Estado.Saltando)
            Saltar();

        else if (estado == Estado.Persiguiendo)
            PerseguirJugador();
    }

    void Saltar()
    {
        // Preparacion.
        if (preparandoSalto)
        {
            temporizador -= Time.deltaTime;

            if (jugador != null)
                Mirar(jugador.position);

            if (modelo != null)
            {
                float avance = 1f - Mathf.Clamp01(
                    temporizador / tiempoAviso
                );

                float compresion = Mathf.Lerp(1f, 0.6f, avance);

                modelo.localScale = new Vector3(
                    escalaModelo.x,
                    escalaModelo.y * compresion,
                    escalaModelo.z
                );
            }

            if (temporizador <= 0f)
            {
                if (jugador == null)
                {
                    estado = Estado.Persiguiendo;
                    preparandoSalto = false;
                    return;
                }

                Vector3 pecho = jugador.position +
                    Vector3.up * alturaObjetivo;

                Vector3 direccion = (pecho - transform.position).normalized;

                puntoImpacto = pecho + direccion * distanciaMas;

                preparandoSalto = false;
                temporizador = 0f;

                rb.isKinematic = false;

                if (modelo != null)
                    modelo.localScale = escalaModelo;
            }

            return;
        }

        // Vuelo del salto.
        temporizador += Time.deltaTime;

        Vector3 direccionSalto = puntoImpacto - transform.position;

        bool llego = direccionSalto.magnitude <= 0.5f;

        bool impacto = jugador != null &&
            Vector3.Distance(transform.position, jugador.position)
            <= rangoAtaque;

        if (llego || impacto || temporizador >= tiempoMaximoSalto)
        {
            rb.linearVelocity = Vector3.zero;
            estado = Estado.Persiguiendo;
            return;
        }

        rb.linearVelocity = direccionSalto.normalized * velocidadSalto;
    }

    // --------------------------------
    // PERSEGUIR
    // --------------------------------

    void PerseguirJugador()
    {
        Vector3 objetivo;

        if (VeAlJugadorAhora && jugador != null)
            objetivo = jugador.position + Vector3.up * alturaObjetivo;
        else
            objetivo = UltimaPosicionVista + Vector3.up * alturaObjetivo;

        Mirar(objetivo);

        Vector3 direccion = objetivo - transform.position;

        if (direccion.magnitude <= distanciaParaDetenerse)
            rb.linearVelocity = Vector3.zero;
        else
            rb.linearVelocity = direccion.normalized * velocidadVuelo;
    }

    // --------------------------------
    // REGRESAR A LA PARED
    // --------------------------------

    void Regresar()
    {
        Vector3 objetivo;

        if (puntoPared != null && !regresandoAPared)
            objetivo = puntoPared.position;
        else
        {
            regresandoAPared = true;
            objetivo = posicionInicial;
        }

        Vector3 direccion = objetivo - transform.position;

        if (direccion.magnitude <= distanciaLlegada)
        {
            rb.linearVelocity = Vector3.zero;

            if (!regresandoAPared)
            {
                regresandoAPared = true;
                return;
            }

            transform.position = posicionInicial;
            transform.rotation = rotacionInicial;

            anguloActual = 0f;
            sentido = 1;
            temporizador = 0f;

            estado = Estado.Paneando;
            rb.isKinematic = true;

            return;
        }

        Mirar(objetivo);

        rb.linearVelocity = direccion.normalized * velocidadRegreso;
    }

    // --------------------------------
    // AUXILIAR
    // --------------------------------

    void Mirar(Vector3 punto)
    {
        Vector3 direccion = punto - transform.position;
        direccion.y = 0f;

        if (direccion.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(direccion);
    }
}
