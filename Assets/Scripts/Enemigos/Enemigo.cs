using UnityEngine;

// Clase base de todos los enemigos (basada en la de Pablo).
// Ve al jugador con rayos en un cono, lo persigue, lo ataca cuando está cerca y muere al quedar sin salud.
// Cada tipo de enemigo (terrestre, volador) decide cómo patrulla y cómo persigue.
// Si el enemigo tiene un modelo con Animator (hijo), se le avisan las acciones:
//   trigger "Atacar", trigger "Golpeado", trigger "Morir" y el float "Velocidad".
public abstract class Enemigo : MonoBehaviour
{
    [SerializeField] protected float salud = 50f;
    [SerializeField] protected float rangoDeteccion = 10f;
    [SerializeField] protected float rangoAtaque = 1.5f;
    [SerializeField] protected float danio = 34f;              // 3 golpes matan al jugador (salud 100)
    [SerializeField] protected float tiempoEntreAtaques = 1f;
    [SerializeField] protected float tiempoMemoria = 3f;       // segundos que sigue persiguiendo después de perderlo de vista
    [SerializeField] protected float distanciaOido = 3f;       // a esta distancia lo nota aunque esté a su espalda
    [SerializeField] protected float distanciaOidoCorriendo = 8f; // si corre, lo oye desde más lejos
    [SerializeField] protected Color colorAtaque = Color.red;  // se pone de este color al golpear

    [Header("Drops al morir")]
    [SerializeField] [Range(0f, 1f)] private float probMunicion = 0.55f;  // probabilidad de soltar munición
    [SerializeField] [Range(0f, 1f)] private float probCuracion = 0.15f;  // probabilidad de soltar un botiquín

    public bool EstaMuerto { get; private set; }
    protected bool VeAlJugadorAhora { get; private set; }       // si lo ve en este cuadro
    protected Vector3 UltimaPosicionVista { get; private set; } // donde lo vio por última vez

    protected Transform jugador;
    protected Protagonista protagonista;
    protected Animator animador;   // del modelo 3D; puede no tener
    float contadorAtaque;
    float ultimaVezVisto = -100f;
    Renderer[] partes;             // las mallas del enemigo, para pintarlas al atacar
    Color[] coloresNormales;
    float finDestello;
    SonidosEnemigo sonidos;        // puede no tener (entonces es un enemigo mudo)
    bool persiguiendoAntes;
    float proximaRevision;         // cuándo vuelve a lanzar los rayos de visión
    bool resultadoVision;          // lo que vio en la última revisión
    bool cazador;                  // si es true, siempre sabe dónde está el jugador (enemigos de oleada)
    float saludInicial;            // para volver a llenarla al reutilizar el enemigo

    // Reutilización (lo usa el GestorOleadas): al morir se apaga en vez de destruirse,
    // y después se vuelve a usar para otra oleada. Así no se crean y destruyen enemigos todo el rato.
    [HideInInspector] public bool reciclable;
    [HideInInspector] public GameObject origen;   // el prefab del que salió

    protected virtual void Start()
    {
        protagonista = FindAnyObjectByType<Protagonista>();
        saludInicial = salud;
        sonidos = GetComponent<SonidosEnemigo>();
        animador = GetComponentInChildren<Animator>();
        if (protagonista != null)
            jugador = protagonista.transform;

        // Guarda el color original de cada parte para volver a él después del golpe
        partes = GetComponentsInChildren<Renderer>();
        coloresNormales = new Color[partes.Length];
        for (int i = 0; i < partes.Length; i++)
            coloresNormales[i] = partes[i].material.color;

        // Para que no ataquen todos al mismo tiempo apenas llegan
        contadorAtaque = tiempoEntreAtaques * 0.5f;
    }

    protected virtual void Update()
    {
        if (jugador == null || EstaMuerto) return;

        // Cuando termina el destello del golpe, vuelve a su color
        if (finDestello > 0f && Time.time >= finDestello)
        {
            finDestello = 0f;
            PintarPartes(false);
        }

        // Si lo ve, guarda el momento. Sigue persiguiendo un rato aunque lo pierda de vista
        // (así no se "olvida" del jugador cuando un rayo deja de tocarlo por un instante).
        // Optimización: los 19 rayos se lanzan solo cada 0,1 segundos (no en cada cuadro).
        // Para el jugador no se nota, y con muchos enemigos ahorra bastante.
        if (Time.time >= proximaRevision)
        {
            proximaRevision = Time.time + 0.1f;
            resultadoVision = VeAlJugador() || OyeAlJugador();
        }
        VeAlJugadorAhora = !protagonista.EstaMuerto && resultadoVision;
        if (VeAlJugadorAhora)
        {
            ultimaVezVisto = Time.time;
            UltimaPosicionVista = jugador.position;
        }
        // Los enemigos de las oleadas no patrullan: van directo a buscar al jugador
        if (cazador)
        {
            ultimaVezVisto = Time.time;
            UltimaPosicionVista = jugador.position;
        }
        bool persiguiendo = !protagonista.EstaMuerto && Time.time - ultimaVezVisto <= tiempoMemoria;

        if (sonidos != null)
        {
            if (persiguiendo && !persiguiendoAntes) sonidos.Alerta(); // recién lo encontró: ruge
            sonidos.Persiguiendo = persiguiendo;
        }
        persiguiendoAntes = persiguiendo;

        if (!persiguiendo)
        {
            Patrullar();
            return;
        }

        Perseguir();

        // Distancia sin contar la altura
        Vector3 alJugador = jugador.position - transform.position;
        alJugador.y = 0f;
        if (alJugador.magnitude <= rangoAtaque)
            Atacar();
    }

    protected abstract void Patrullar();
    protected abstract void Perseguir();

    // Hace daño cada cierto tiempo mientras el jugador esté al alcance (RF-06)
    protected virtual void Atacar()
    {
        contadorAtaque += Time.deltaTime;
        if (contadorAtaque >= tiempoEntreAtaques)
        {
            contadorAtaque = 0f;
            Debug.Log($"[ENEMIGO] cuerpo a cuerpo, danio={danio}, t={Time.time:F2}");
            protagonista.RecibirDanio(danio);
            if (sonidos != null) sonidos.Golpe();
            if (animador != null) animador.SetTrigger("Atacar");

            // Se nota el golpe: el enemigo se pone rojo un instante
            PintarPartes(true);
            finDestello = Time.time + 0.2f;
        }
    }

    void PintarPartes(bool rojo)
    {
        for (int i = 0; i < partes.Length; i++)
        {
            if (partes[i] == null) continue;
            partes[i].material.color = rojo ? colorAtaque : coloresNormales[i];
        }
    }

    // Lo llaman las armas al acertar
    public void RecibirDanio(float cantidad)
    {
        if (EstaMuerto) return;

        salud -= cantidad;
        ultimaVezVisto = Time.time; // si le disparan, sabe dónde está el jugador
        if (jugador != null) UltimaPosicionVista = jugador.position;
        if (salud <= 0f)
            Morir();
        else if (animador != null)
            animador.SetTrigger("Golpeado");
    }

    // true si es un enemigo de oleada (siempre sabe dónde está el jugador)
    protected bool EsCazador { get { return cazador; } }

    // Lo llama el GestorOleadas al crear un enemigo: sale directo a cazar al jugador
    public void Alertar()
    {
        cazador = true;
    }

    // Al morir puede soltar munición o un botiquín (así el jugador sigue peleando)
    void SoltarObjeto()
    {
        Vector3 suelo = BuscarSuelo(transform.position);
        float azar = Random.value;
        if (azar < probCuracion)
            Curacion.Crear(suelo);
        else if (azar < probCuracion + probMunicion)
        {
            // Solo munición de las armas que el jugador ya tiene (si no, no le sirve de nada)
            Inventario inventario = protagonista != null ? protagonista.GetComponent<Inventario>() : null;
            bool tienePistola = inventario == null || inventario.TieneArmaQueUsa(TipoMunicion.Cargador);
            bool tieneEscopeta = inventario != null && inventario.TieneArmaQueUsa(TipoMunicion.Cartucho);

            if (tienePistola && tieneEscopeta)
                Municion.CrearCaja(Random.value < 0.6f ? TipoMunicion.Cargador : TipoMunicion.Cartucho, Random.Range(2, 4), suelo);
            else if (tienePistola)
                Municion.CrearCaja(TipoMunicion.Cargador, Random.Range(2, 4), suelo);
            else if (tieneEscopeta)
                Municion.CrearCaja(TipoMunicion.Cartucho, Random.Range(2, 4), suelo);
            // solo con la palanca no suelta munición
        }
    }

    // Busca el piso justo debajo del enemigo, para que lo que suelta quede en el suelo
    // (los voladores mueren en el aire y los terrestres tienen su centro a la altura de la cintura).
    Vector3 BuscarSuelo(Vector3 desde)
    {
        RaycastHit[] golpes = Physics.RaycastAll(desde + Vector3.up * 0.5f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore);
        float masCerca = float.MaxValue;
        Vector3 punto = desde;
        foreach (RaycastHit golpe in golpes)
        {
            // El cuerpo de los enemigos y del jugador no es el piso
            if (golpe.collider.GetComponentInParent<Enemigo>() != null) continue;
            if (golpe.collider.GetComponentInParent<Protagonista>() != null) continue;
            if (golpe.distance < masCerca)
            {
                masCerca = golpe.distance;
                punto = golpe.point;
            }
        }
        return punto;
    }

    protected virtual void Morir()
    {
        EstaMuerto = true;
        SoltarObjeto();
        Sangre.Muerte(transform.position);   // estallido de sangre y charco
        EfectosCamara.Congelar(0.06f);       // pausa mínima: cada muerte se siente
        EfectosMando.Vibrar(0.5f, 0.3f, 0.15f);
        if (sonidos != null)
        {
            sonidos.Muerte();
            sonidos.enabled = false; // ya no gruñe ni camina
        }

        // Sin modelo animado desaparece al tiro; con modelo, se cae y desaparece después
        if (animador == null)
        {
            Desaparecer(0f);
            return;
        }

        animador.SetTrigger("Morir");
        foreach (Collider colision in GetComponentsInChildren<Collider>())
            colision.enabled = false; // las balas y el jugador ya no chocan con el cuerpo
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true; // se queda quieto en el suelo
        Desaparecer(4f);
    }

    // Después de unos segundos el cuerpo desaparece: se apaga (para reutilizarlo) o se destruye
    void Desaparecer(float segundos)
    {
        if (reciclable)
            Invoke(nameof(Guardar), segundos);
        else
            Destroy(gameObject, segundos);
    }

    void Guardar()
    {
        gameObject.SetActive(false);
    }

    // Deja al enemigo como nuevo en otro lugar (lo llama el GestorOleadas al reutilizarlo)
    public virtual void Reiniciar(Vector3 posicion, Quaternion giro)
    {
        transform.SetPositionAndRotation(posicion, giro);
        gameObject.SetActive(true);

        if (saludInicial > 0f) salud = saludInicial;
        EstaMuerto = false;
        foreach (Collider colision in GetComponentsInChildren<Collider>())
            colision.enabled = true;
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
        }
        if (animador != null)
        {
            animador.Rebind();     // vuelve a la animación inicial (deja de estar "muerto")
            animador.Update(0f);
        }
        if (sonidos != null) sonidos.enabled = true;
        if (partes != null) PintarPartes(false);
        finDestello = 0f;
        persiguiendoAntes = false;
        contadorAtaque = tiempoEntreAtaques * 0.5f;
    }

    // Lo "oye" si está muy cerca (aunque esté a su espalda) o si corre cerca.
    // Tiene que haber camino libre entre los dos: a través de una pared no lo oye.
    protected virtual bool OyeAlJugador()
    {
        Vector3 alJugador = jugador.position - transform.position;
        alJugador.y = 0f;
        float distancia = alJugador.magnitude;
        float alcance = protagonista.EstaCorriendo ? distanciaOidoCorriendo : distanciaOido;
        if (distancia > alcance) return false;

        RaycastHit golpe;
        if (Physics.Raycast(transform.position, alJugador.normalized, out golpe, distancia + 0.5f, ~0, QueryTriggerInteraction.Ignore))
            return golpe.transform == jugador;
        return false;
    }

    // Se rinde: deja de perseguir (lo usa el enemigo cuando no puede llegar al último lugar visto)
    protected void OlvidarJugador()
    {
        ultimaVezVisto = -100f;
    }

    // Lanza 19 rayos de -45° a 45° (cada 5°). Si alguno toca al jugador, lo ve.
    // Los rayos ignoran los triggers (zonas invisibles como la salida o los objetos para recoger).
    protected virtual bool VeAlJugador()
    {
        for (int i = 0; i < 19; i++)
        {
            float angulo = -45f + i * 5f;
            Vector3 direccion = Quaternion.Euler(0f, angulo, 0f) * transform.forward;

            RaycastHit golpe;
            if (Physics.Raycast(transform.position, direccion, out golpe, rangoDeteccion, ~0, QueryTriggerInteraction.Ignore)
                && golpe.transform == jugador)
                return true;
        }
        return false;
    }


    protected void CambiarColorNormal(Color nuevo)
    {
        for (int i = 0; i < partes.Length; i++)
        {
            coloresNormales[i] = nuevo;
            if (partes[i] != null) partes[i].material.color = nuevo;
        }
    }

}
