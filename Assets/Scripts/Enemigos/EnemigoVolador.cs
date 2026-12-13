using UnityEngine;

// Enemigo que vuela (el "EnemigoVolador" del diagrama de clases).
// - Flota a cierta altura sobre el jugador, subiendo y bajando un poco.
// - Se mantiene a distancia y dispara proyectiles.
// - Cada cierto tiempo se lanza en picada contra el jugador para golpearlo.
// Se mueve con un Rigidbody sin gravedad, así choca con paredes y pilares.
public class EnemigoVolador : Enemigo
{
    [Header("Vuelo")]
    [SerializeField] private float velocidad = 2.7f;      // más lento que el jugador caminando (3)
    [SerializeField] private float alturaSobreJugador = 2.5f;  // a qué altura flota
    [SerializeField] private float distanciaPreferida = 7f;    // distancia a la que dispara

    [Header("Disparo")]
    [SerializeField] private GameObject prefabProyectil;       // si está vacío, crea una esfera simple
    [SerializeField] private float tiempoEntreDisparos = 2f;
    [SerializeField] private float danioProyectil = 15f;

    [Header("Picada")]
    [SerializeField] private float tiempoEntrePicadas = 6f;
    [SerializeField] private float velocidadPicada = 6.5f; // si el jugador se mueve, la picada se puede esquivar
    [SerializeField] private float duracionPicada = 1.2f;

    Rigidbody rb;
    float contadorDisparo;
    float contadorPicada;
    float finPicada;
    Vector3 puntoInicial;
    AnimacionOjo animacion;   // el cuerpo de carne (aleteo, tentáculos y brillo del iris)

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.freezeRotation = true;
        animacion = GetComponent<AnimacionOjo>();
    }

    protected override void Start()
    {
        base.Start();
        puntoInicial = transform.position;
        contadorDisparo = Random.Range(0f, tiempoEntreDisparos);   // que no disparen todos juntos
        contadorPicada = Random.Range(0f, tiempoEntrePicadas * 0.5f);
    }

    public override void Reiniciar(Vector3 posicion, Quaternion giro)
    {
        base.Reiniciar(posicion, giro);
        puntoInicial = posicion;
        rb.useGravity = false;
        finPicada = 0f;
    }

    // Sin el jugador a la vista: flota en su lugar subiendo y bajando
    protected override void Patrullar()
    {
        Vector3 objetivo = puntoInicial + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.4f;
        rb.linearVelocity = (objetivo - transform.position) * 2f;
        transform.Rotate(0f, 30f * Time.deltaTime, 0f);
    }

    protected override void Perseguir()
    {
        Vector3 cabezaJugador = jugador.position + Vector3.up * 1.5f;
        MirarHacia(cabezaJugador);

        // En picada: va directo al jugador muy rápido (el golpe lo hace Atacar() de la clase base)
        if (Time.time < finPicada)
        {
            rb.linearVelocity = (cabezaJugador - transform.position).normalized * velocidadPicada;
            return;
        }

        // Busca un punto a "distanciaPreferida" del jugador, flotando por encima de él
        Vector3 desdeJugador = transform.position - jugador.position;
        desdeJugador.y = 0f;
        if (desdeJugador.magnitude < 0.1f) desdeJugador = transform.forward;
        Vector3 objetivo = jugador.position + desdeJugador.normalized * distanciaPreferida;
        objetivo.y = jugador.position.y + alturaSobreJugador + Mathf.Sin(Time.time * 2f) * 0.4f;

        Vector3 hacia = objetivo - transform.position;
        rb.linearVelocity = Vector3.ClampMagnitude(hacia * 2f, velocidad);

        // Disparo cada cierto tiempo, solo si no hay una pared en medio
        contadorDisparo += Time.deltaTime;
        // El último 0,7 s antes de disparar el iris se enciende (aviso para el jugador)
        if (animacion != null)
            animacion.Cargando(Mathf.InverseLerp(tiempoEntreDisparos - 0.7f, tiempoEntreDisparos, contadorDisparo));
        if (contadorDisparo >= tiempoEntreDisparos && LoVeDirecto(cabezaJugador))
        {
            contadorDisparo = 0f;
            Disparar(cabezaJugador);
        }

        // De vez en cuando se lanza en picada
        contadorPicada += Time.deltaTime;
        if (contadorPicada >= tiempoEntrePicadas)
        {
            contadorPicada = 0f;
            finPicada = Time.time + duracionPicada;
        }
    }

    void MirarHacia(Vector3 punto)
    {
        Vector3 direccion = punto - transform.position;
        if (direccion.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direccion), 6f * Time.deltaTime);
    }

    // ¿Hay línea directa (sin paredes) hasta el jugador?
    bool LoVeDirecto(Vector3 punto)
    {
        Vector3 direccion = punto - transform.position;
        RaycastHit golpe;
        if (Physics.Raycast(transform.position, direccion.normalized, out golpe, direccion.magnitude + 1f, ~4, QueryTriggerInteraction.Ignore))
            return golpe.transform == jugador;
        return false;
    }

    void Disparar(Vector3 punto)
    {
        Vector3 salida = transform.position + transform.forward * 0.6f;
        Quaternion giro = Quaternion.LookRotation(punto - salida);
        GameObject bala;
        if (prefabProyectil != null)
            bala = Instantiate(prefabProyectil, salida, giro);
        else
            bala = Proyectil.Obtener(salida, giro); // reutiliza una bola apagada si hay

        Proyectil proyectil = bala.GetComponent<Proyectil>();
        if (proyectil != null) proyectil.danio = danioProyectil;
    }
}
