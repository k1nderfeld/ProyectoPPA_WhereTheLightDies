using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Niveles del juego:
//   Nivel 1: la primera sala del sótano (2 oleadas). Al terminar se abre la puerta y se baja.
//   Nivel 2: las catacumbas (3 oleadas). Los niveles 1 y 2 están armados en la escena Sotano_Jugable.
//   Nivel 3: el pozo, la arena del jefe final. Este lo construye NivelManager por código.
public class NivelManager : MonoBehaviour
{
    public static NivelManager Instancia { get; private set; }

    const int NivelesEnLaEscena = 2;   // los niveles 1 y 2 ya vienen en la escena

    [SerializeField] private int nivelActual = NivelesEnLaEscena; // parte en el último nivel de la escena
    [SerializeField] private int cantidadNiveles = 3;
    [SerializeField] private float profundidadPorNivel = 40f;
    [SerializeField] private float duracionFundido = 0.8f;
    [SerializeField] private float duracionTitulo = 1.6f;
    [SerializeField] private string prefabJefe = "Jefe";
    [SerializeField] private float esperaVictoria = 3f;
    [SerializeField] private float intervaloSuministros = 20f;

    const float AlturaPuntoAparicion = 1.033f;

    public int NivelActual { get { return nivelActual; } }
    public int CantidadNiveles { get { return cantidadNiveles; } }
    public bool HaySiguiente { get { return nivelActual < cantidadNiveles; } }
    public bool EnTransicion { get; private set; }

    class DisenoNivel
    {
        public string titulo;
        public string subtitulo;
        public Vector3 inicio;
        public Vector3 salida;
        public Vector3 zonaInicio;
        public List<Transform> puntos = new List<Transform>();
        public int oleadas;
        public int primeraOleada;
        public int extraPorOleada;
        public int maximoVivos;
        public Color niebla;
        public float densidadNiebla;
        public Color ambiente;
        public bool tieneJefe;
        public Vector3 puntoJefe;
        public float entradaArena;
        public Vector3 puertaArena;
        public Vector3 tamanoPuerta;
        public Vector3[] suministros;
    }

    Protagonista protagonista;
    GestorOleadas oleadas;
    SalidaNivel salida;
    PantallaFinal pantallaFinal;
    EnemigoJefe jefe;
    bool jefeAparecido;
    bool victoriaPendiente;
    float proximoSuministro;
    int suministrosEntregados;
    Material materialParedNivel;
    GameObject plantillaMensaje;
    GameObject nivelConstruido;
    Transform raiz;
    DisenoNivel diseno;

    Material materialPiso;
    Material materialPared;
    Material materialTecho;
    Material materialMueble;
    Material materialSangre;
    Material materialCarne;
    Material materialCadena;

    Image fundido;
    Text titulo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (FindAnyObjectByType<NivelManager>() != null) return;
        if (FindAnyObjectByType<SalidaNivel>() == null) return;
        if (FindAnyObjectByType<Protagonista>() == null) return;
        new GameObject("NivelManager").AddComponent<NivelManager>();
    }

    void Awake()
    {
        Instancia = this;
        protagonista = FindAnyObjectByType<Protagonista>();
        salida = FindAnyObjectByType<SalidaNivel>();
        oleadas = salida.oleadas != null ? salida.oleadas : FindAnyObjectByType<GestorOleadas>();
        pantallaFinal = FindAnyObjectByType<PantallaFinal>();

        MensajePared mensaje = FindAnyObjectByType<MensajePared>();
        if (mensaje != null) plantillaMensaje = mensaje.gameObject;

        materialPiso = MaterialDe("Nivel_Sotano/Estructura/Piso");
        materialPared = MaterialDe("Nivel_Sotano/Estructura/Pared_Este");
        materialTecho = MaterialDe("Nivel_Sotano/Estructura/Techo");
        materialMueble = MaterialDe("Nivel_Sotano/Zona_Entrada/Mesa");
        materialSangre = MaterialPlano(new Color(0.22f, 0.01f, 0.01f), 0.6f);
        materialCarne = MaterialPlano(new Color(0.32f, 0.08f, 0.07f), 0.45f);
        materialCadena = MaterialPlano(new Color(0.12f, 0.11f, 0.1f), 0.3f);

        CrearFundido();
    }

    void Start()
    {
        // Si se murió en el pozo (nivel 3) y apretó "Reintentar", vuelve directo ahí
        if (PuntoDeControl.HayGuardado && PuntoDeControl.Nivel > NivelesEnLaEscena) Reiniciar();
    }

    public void Reiniciar()
    {
        // Los niveles 1 y 2 ya están en la escena: solo se rearma el que se construye por código
        if (EnTransicion || PuntoDeControl.Nivel <= NivelesEnLaEscena) return;
        StartCoroutine(Reaparecer(Mathf.Min(PuntoDeControl.Nivel, cantidadNiveles)));
    }

    IEnumerator Reaparecer(int nivel)
    {
        EnTransicion = true;
        Pintar(1f, 0f);
        PantallaCarga.MostrarIndicador(true);
        yield return null;

        protagonista.enabled = false;
        PuntoDeControl.Cargar(protagonista);
        nivelActual = nivel;
        ConstruirNivel(nivel);
        titulo.text = diseno.titulo + "\n<size=34>" + diseno.subtitulo + "</size>";

        PantallaCarga.MostrarIndicador(false);
        yield return Fundir(1f, 1f, 0f, 1f, 0.4f);
        yield return new WaitForSecondsRealtime(duracionTitulo * 0.6f);
        yield return Fundir(1f, 0f, 1f, 0f, duracionFundido);

        protagonista.enabled = true;
        protagonista.MostrarMensaje("Vuelves al inicio del nivel");
        EnTransicion = false;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void Update()
    {
        if (diseno == null || !diseno.tieneJefe || EnTransicion || victoriaPendiente) return;
        if (protagonista == null || protagonista.EstaMuerto) return;

        if (!jefeAparecido)
        {
            if (raiz.InverseTransformPoint(protagonista.transform.position).z > diseno.entradaArena) AparecerJefe();
            return;
        }

        if (jefe == null || jefe.EstaMuerto)
        {
            StartCoroutine(Victoria());
            return;
        }

        if (Time.time >= proximoSuministro) EntregarSuministro();
    }

    void AparecerJefe()
    {
        jefeAparecido = true;

        GameObject prefab = Resources.Load<GameObject>(prefabJefe);
        if (prefab == null)
        {
            salida.gameObject.SetActive(true);
            victoriaPendiente = true;
            return;
        }

        GameObject objeto = Instantiate(prefab, raiz.TransformPoint(diseno.puntoJefe), raiz.rotation * Quaternion.Euler(0f, 180f, 0f), raiz);
        objeto.name = "Jefe";
        jefe = objeto.GetComponent<EnemigoJefe>();
        if (jefe != null) jefe.Rugir(); // ruge antes de atacar

        Bloque("Puerta_Arena", diseno.puertaArena, diseno.tamanoPuerta, materialParedNivel);
        MusicaFondo.EnCombate = true;
        EfectosCamara.Sacudir(0.6f);
        protagonista.MostrarMensaje("Algo despierta en el fondo del pozo...");

        suministrosEntregados = 0;
        EntregarSuministro();
        EntregarSuministro();
    }

    void EntregarSuministro()
    {
        proximoSuministro = Time.time + intervaloSuministros;
        if (diseno.suministros == null || diseno.suministros.Length == 0) return;

        Vector3 posicion = raiz.TransformPoint(diseno.suministros[suministrosEntregados % diseno.suministros.Length]);
        TipoMunicion tipo = suministrosEntregados % 2 == 0 ? TipoMunicion.Cargador : TipoMunicion.Cartucho;
        Municion.CrearCaja(tipo, tipo == TipoMunicion.Cargador ? 2 : 6, posicion);
        if (suministrosEntregados % 3 == 2) Curacion.Crear(posicion + Vector3.right);
        suministrosEntregados++;
    }

    IEnumerator Victoria()
    {
        victoriaPendiente = true;
        MusicaFondo.EnCombate = false;
        protagonista.MostrarMensaje("El pozo queda en silencio.");
        EfectosCamara.Sacudir(0.8f);
        yield return new WaitForSeconds(esperaVictoria);

        // El final: se abre una luz sobre el altar; al entrar en ella vienen el epílogo y los créditos
        FinalDelJuego final = gameObject.AddComponent<FinalDelJuego>();
        final.Empezar(raiz.TransformPoint(new Vector3(0f, 0f, 1.5f)), protagonista, pantallaFinal); // delante del altar
    }

    public void CargarSiguiente()
    {
        if (EnTransicion || !HaySiguiente || protagonista == null || protagonista.EstaMuerto) return;
        StartCoroutine(Transicion(nivelActual + 1));
    }

    IEnumerator Transicion(int nivel)
    {
        EnTransicion = true;
        protagonista.enabled = false;
        protagonista.MostrarMensaje("Bajas más profundo...");

        yield return Fundir(0f, 1f, 0f, 0f, duracionFundido);
        PantallaCarga.MostrarIndicador(true); // círculo de carga abajo a la derecha
        yield return null;                    // que alcance a dibujarse antes de construir

        nivelActual = nivel;
        ConstruirNivel(nivel);
        PuntoDeControl.GuardarNivel(protagonista, nivel);  // guardado automático al pasar de nivel
        protagonista.MostrarMensaje("Progreso guardado");
        titulo.text = diseno.titulo + "\n<size=34>" + diseno.subtitulo + "</size>";

        yield return Fundir(1f, 1f, 0f, 1f, 0.6f);
        yield return new WaitForSecondsRealtime(duracionTitulo);
        PantallaCarga.MostrarIndicador(false);
        yield return Fundir(1f, 0f, 1f, 0f, duracionFundido);

        protagonista.enabled = true;
        EnTransicion = false;
    }

    void ConstruirNivel(int nivel)
    {
        salida.transform.SetParent(transform, true);
        if (oleadas != null) oleadas.transform.SetParent(transform, true);

        if (nivelConstruido != null) Destroy(nivelConstruido);
        OcultarNivelAnterior();

        nivelConstruido = new GameObject("Nivel_" + nivel);
        raiz = nivelConstruido.transform;
        raiz.position = Vector3.down * profundidadPorNivel * (nivel - NivelesEnLaEscena);

        diseno = new DisenoNivel();
        ConstruirPozo(); // por ahora el único nivel hecho por código es el 3
        ConstruirNavegacion();

        // Optimización: junta las paredes, pisos y adornos que no se mueven en pocas mallas
        // (así la tarjeta de video los dibuja de una vez en vez de uno por uno)
        StaticBatchingUtility.Combine(nivelConstruido);

        salida.transform.SetParent(raiz, false);
        salida.transform.localPosition = diseno.salida;
        salida.transform.localRotation = Quaternion.identity;
        salida.gameObject.SetActive(!diseno.tieneJefe);

        MoverJugador(raiz.TransformPoint(diseno.inicio));
        ConfigurarOleadas();

        RenderSettings.fogColor = diseno.niebla;
        RenderSettings.fogDensity = diseno.densidadNiebla;
        RenderSettings.ambientLight = diseno.ambiente;
    }

    void ConstruirPozo()
    {
        const float alto = 6f;
        const float altoPasillo = 3f;
        Material piso = Colorear(materialPiso, new Color(0.5f, 0.32f, 0.3f));
        Material pared = Colorear(materialPared, new Color(0.55f, 0.33f, 0.3f));
        materialParedNivel = pared;
        Material techo = Colorear(materialTecho, new Color(0.35f, 0.22f, 0.2f));
        Material mueble = Colorear(materialMueble, new Color(0.45f, 0.28f, 0.25f));

        diseno.titulo = "NIVEL 3";
        diseno.subtitulo = "El pozo";
        diseno.inicio = new Vector3(0f, 0.05f, -28f);
        diseno.salida = new Vector3(0f, 1.25f, 13.3f);
        diseno.oleadas = 0;
        diseno.tieneJefe = true;
        diseno.puntoJefe = new Vector3(0f, 0.05f, 2.8f); // en el piso, delante del altar (encima quedaba aislado y se pillaba)
        diseno.entradaArena = -12f;
        diseno.puertaArena = new Vector3(0f, altoPasillo * 0.5f, -14f);
        diseno.tamanoPuerta = new Vector3(4f, altoPasillo, 0.3f);
        diseno.suministros = new[]
        {
            new Vector3(-11f, 0.05f, -11f),
            new Vector3(11f, 0.05f, -11f),
            new Vector3(-11f, 0.05f, 11f),
            new Vector3(11f, 0.05f, 11f)
        };
        diseno.niebla = new Color(0.07f, 0.005f, 0.005f);
        diseno.densidadNiebla = 0.035f;                    // menos niebla: se ve la arena
        diseno.ambiente = new Color(0.24f, 0.15f, 0.14f);  // más luz de ambiente para ver el entorno

        Bloque("Piso_Arena", new Vector3(0f, -0.15f, 0f), new Vector3(28f, 0.3f, 28f), piso);
        Bloque("Piso_Pasillo", new Vector3(0f, -0.15f, -22f), new Vector3(4f, 0.3f, 16f), piso);
        Bloque("Techo_Arena", new Vector3(0f, alto + 0.15f, 0f), new Vector3(28f, 0.3f, 28f), techo);
        Bloque("Techo_Pasillo", new Vector3(0f, altoPasillo + 0.15f, -22f), new Vector3(4f, 0.3f, 16f), techo);

        Pared(-2f, -30f, -2f, -14f, altoPasillo, pared);
        Pared(2f, -30f, 2f, -14f, altoPasillo, pared);
        Pared(-2f, -30f, 2f, -30f, altoPasillo, pared);

        Pared(-14f, -14f, -14f, 14f, alto, pared);
        Pared(14f, -14f, 14f, 14f, alto, pared);
        Pared(-14f, 14f, 14f, 14f, alto, pared);
        Pared(-14f, -14f, -2f, -14f, alto, pared);
        Pared(2f, -14f, 14f, -14f, alto, pared);
        Bloque("Dintel_Pasillo", new Vector3(0f, (alto + altoPasillo) * 0.5f, -14f), new Vector3(4f, alto - altoPasillo, 0.3f), pared);

        Pilar(-8f, -8f, 1.6f, alto, pared);
        Pilar(8f, -8f, 1.6f, alto, pared);
        Pilar(-8f, 8f, 1.6f, alto, pared);
        Pilar(8f, 8f, 1.6f, alto, pared);

        Bloque("Altar", new Vector3(0f, 0.25f, 6f), new Vector3(6f, 0.5f, 4f), mueble);
        Bloque("Restos_Altar", new Vector3(0f, 0.6f, 6f), new Vector3(2.2f, 0.2f, 1.2f), materialCarne);

        Saco(-1.4f, -24f, altoPasillo, 0.3f);
        Saco(-5f, -10f, alto, 2.2f);
        Saco(5f, -11f, alto, 1.8f);
        Saco(-11f, -3f, alto, 2f);
        Saco(11f, 0f, alto, 2.4f);
        Saco(-4f, 1f, alto, 1.6f);
        Saco(4f, 2.5f, alto, 2.1f);
        Saco(-11f, 11f, alto, 1.9f);
        Saco(11f, 11f, alto, 2.2f);
        Saco(-2.5f, 10f, alto, 1.7f);
        Saco(2.5f, 10f, alto, 2f);

        Mancha(0f, -27f, 1f);
        Mancha(0.3f, -23f, 1.2f);
        Mancha(-0.4f, -19f, 1.4f);
        Mancha(0.2f, -15f, 1.6f);
        Mancha(0f, -10f, 2.4f);
        Mancha(-6f, -4f, 2f);
        Mancha(6f, -2f, 1.8f);
        Mancha(0f, 1f, 3f);
        Mancha(-3.5f, 6f, 1.6f);
        Mancha(3.5f, 6.5f, 1.8f);
        Mancha(-9f, 11f, 2.2f);
        Mancha(9f, 10f, 2f);
        ManchaPared(new Vector3(-1.84f, 1.2f, -21f), -90f, new Vector2(1.6f, 1.4f));
        ManchaPared(new Vector3(-6f, 2.4f, 13.84f), 0f, new Vector2(3f, 3.5f));
        ManchaPared(new Vector3(6f, 2f, 13.84f), 0f, new Vector2(2.6f, 3f));
        ManchaPared(new Vector3(13.84f, 2f, -4f), 90f, new Vector2(2.4f, 2.8f));

        Mensaje("ÉL TE ESPERA", new Vector3(1.83f, 1.7f, -24f), 90f);

        Luz(new Vector3(0f, 2.6f, -26f), new Color(1f, 0.4f, 0.3f), 2f, 8f, true);
        Luz(new Vector3(0f, 2.6f, -18f), new Color(1f, 0.3f, 0.25f), 2f, 8f, true);
        Luz(new Vector3(-6f, 5f, -6f), new Color(1f, 0.3f, 0.24f), 4.5f, 16f, false);
        Luz(new Vector3(6f, 5f, -6f), new Color(1f, 0.3f, 0.24f), 4.5f, 16f, true);
        Luz(new Vector3(-6f, 5f, 6f), new Color(1f, 0.3f, 0.24f), 4.5f, 16f, true);
        Luz(new Vector3(6f, 5f, 6f), new Color(1f, 0.3f, 0.24f), 4.5f, 16f, false);
        Luz(new Vector3(0f, 5.2f, 6f), new Color(1f, 0.55f, 0.45f), 5f, 14f, true);
        // Luces bajas junto a las paredes: así se ven los bordes de la arena y la munición del suelo
        Luz(new Vector3(-12.5f, 2f, 0f), new Color(1f, 0.6f, 0.45f), 2.5f, 10f, false);
        Luz(new Vector3(12.5f, 2f, 0f), new Color(1f, 0.6f, 0.45f), 2.5f, 10f, false);
        Luz(new Vector3(0f, 2f, 12.5f), new Color(1f, 0.6f, 0.45f), 2.5f, 10f, false);
        Luz(new Vector3(0f, 2f, -12.5f), new Color(1f, 0.6f, 0.45f), 2.5f, 10f, false);

        // Munición repartida por el suelo (de pistola y de escopeta), para no quedarse sin balas con el jefe
        Caja(TipoMunicion.Cargador, 2, 0.6f, -25f);
        Caja(TipoMunicion.Cartucho, 6, -0.6f, -19f);
        Caja(TipoMunicion.Cargador, 2, -12f, -12f);
        Caja(TipoMunicion.Cartucho, 6, 12f, -12f);
        Caja(TipoMunicion.Cartucho, 6, -12f, 0f);
        Caja(TipoMunicion.Cargador, 2, 12f, 1.5f);
        Caja(TipoMunicion.Cargador, 2, -8f, 10f);
        Caja(TipoMunicion.Cartucho, 6, 8f, 10.5f);
        Caja(TipoMunicion.Cartucho, 6, -5.5f, -8f);
        Caja(TipoMunicion.Cargador, 2, 5.5f, -8f);
    }

    // Una caja de munición en el suelo del nivel (x y z dentro del nivel)
    void Caja(TipoMunicion tipo, int cantidad, float x, float z)
    {
        Municion.CrearCaja(tipo, cantidad, raiz.TransformPoint(new Vector3(x, 0.05f, z)), false); // no desaparece
    }

    void OcultarNivelAnterior()
    {
        foreach (GameObject objeto in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (objeto == gameObject || objeto == nivelConstruido || !objeto.activeSelf) continue;
            if (objeto.GetComponent<Protagonista>() != null) continue;
            if (objeto.GetComponent<Canvas>() != null) continue;
            if (objeto.GetComponent<EventSystem>() != null) continue;
            if (objeto.GetComponent<Volume>() != null) continue;
            if (objeto.GetComponent<MusicaFondo>() != null) continue;
            objeto.SetActive(false);
        }
    }

    void ConstruirNavegacion()
    {
        NavMeshSurface superficie = nivelConstruido.AddComponent<NavMeshSurface>();
        superficie.collectObjects = CollectObjects.Children;
        superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        superficie.BuildNavMesh();
    }

    void MoverJugador(Vector3 posicion)
    {
        CharacterController controlador = protagonista.GetComponent<CharacterController>();
        controlador.enabled = false;
        protagonista.transform.SetPositionAndRotation(posicion, raiz.rotation);
        controlador.enabled = true;
    }

    void ConfigurarOleadas()
    {
        if (oleadas == null) return;

        oleadas.Configurar(diseno.puntos.ToArray(), diseno.oleadas, diseno.primeraOleada, diseno.extraPorOleada, diseno.maximoVivos);
        if (diseno.oleadas <= 0) return;

        GameObject zona = new GameObject("Zona_Inicio_Oleadas");
        zona.transform.SetParent(raiz, false);
        zona.transform.localPosition = diseno.zonaInicio;
        BoxCollider colision = zona.AddComponent<BoxCollider>();
        colision.isTrigger = true;
        colision.size = new Vector3(4f, 2.6f, 0.6f);
        zona.AddComponent<ZonaInicioOleadas>().oleadas = oleadas;
    }

    GameObject Bloque(string nombre, Vector3 centro, Vector3 escala, Material material)
    {
        GameObject bloque = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bloque.name = nombre;
        bloque.transform.SetParent(raiz, false);
        bloque.transform.localPosition = centro;
        bloque.transform.localScale = escala;
        if (material != null) bloque.GetComponent<Renderer>().sharedMaterial = material;
        return bloque;
    }

    void Pared(float x1, float z1, float x2, float z2, float alto, Material material)
    {
        const float grosor = 0.3f;
        Vector3 centro = new Vector3((x1 + x2) * 0.5f, alto * 0.5f, (z1 + z2) * 0.5f);
        Vector3 escala = Mathf.Approximately(x1, x2)
            ? new Vector3(grosor, alto, Mathf.Abs(z2 - z1) + grosor)
            : new Vector3(Mathf.Abs(x2 - x1) + grosor, alto, grosor);
        Bloque("Pared", centro, escala, material);
    }

    void Pilar(float x, float z, float ancho, float alto, Material material)
    {
        Bloque("Pilar", new Vector3(x, alto * 0.5f, z), new Vector3(ancho, alto, ancho), material);
    }

    void Saco(float x, float z, float alto, float largoCadena)
    {
        GameObject cadena = Bloque("Cadena", new Vector3(x, alto - largoCadena * 0.5f, z), new Vector3(0.04f, largoCadena, 0.04f), materialCadena);
        Destroy(cadena.GetComponent<Collider>());

        GameObject saco = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        saco.name = "Saco";
        saco.transform.SetParent(raiz, false);
        saco.transform.localPosition = new Vector3(x, alto - largoCadena - 0.45f, z);
        saco.transform.localRotation = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-6f, 6f));
        saco.transform.localScale = new Vector3(0.4f, 0.45f, 0.4f);
        saco.GetComponent<Renderer>().sharedMaterial = materialCarne;
        Destroy(saco.GetComponent<Collider>());
    }

    void Mancha(float x, float z, float tamano)
    {
        GameObject mancha = GameObject.CreatePrimitive(PrimitiveType.Quad);
        mancha.name = "Mancha";
        mancha.transform.SetParent(raiz, false);
        mancha.transform.localPosition = new Vector3(x, 0.012f, z);
        mancha.transform.localRotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
        mancha.transform.localScale = new Vector3(tamano, tamano * Random.Range(0.55f, 1f), 1f);
        mancha.GetComponent<Renderer>().sharedMaterial = materialSangre;
        Destroy(mancha.GetComponent<Collider>());
    }

    void ManchaPared(Vector3 posicion, float giroY, Vector2 tamano)
    {
        GameObject mancha = GameObject.CreatePrimitive(PrimitiveType.Quad);
        mancha.name = "Mancha_Pared";
        mancha.transform.SetParent(raiz, false);
        mancha.transform.localPosition = posicion;
        mancha.transform.localRotation = Quaternion.Euler(0f, giroY, Random.Range(-15f, 15f));
        mancha.transform.localScale = new Vector3(tamano.x, tamano.y, 1f);
        mancha.GetComponent<Renderer>().sharedMaterial = materialSangre;
        Destroy(mancha.GetComponent<Collider>());
    }

    void Mensaje(string texto, Vector3 posicion, float giroY)
    {
        if (plantillaMensaje == null) return;

        GameObject mensaje = Instantiate(plantillaMensaje, raiz);
        mensaje.name = "Mensaje_Pared";
        mensaje.transform.localPosition = posicion;
        mensaje.transform.localRotation = Quaternion.Euler(0f, giroY, 0f);
        mensaje.GetComponent<TextMesh>().text = texto;
        // La copia traía el texto para mando del tutorial ("Cuadrado recoger..."): se borra
        mensaje.GetComponent<MensajePared>().textoMando = "";
        mensaje.SetActive(true);
    }

    void Luz(Vector3 posicion, Color color, float intensidad, float alcance, bool parpadea)
    {
        GameObject objeto = new GameObject("Luz_Techo");
        objeto.transform.SetParent(raiz, false);
        objeto.transform.localPosition = posicion;

        Light luz = objeto.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = alcance;
        luz.shadows = LightShadows.None;

        if (parpadea) objeto.AddComponent<LuzParpadeo>();
    }

    void Punto(float x, float z)
    {
        GameObject punto = new GameObject("PuntoAparicion_" + (diseno.puntos.Count + 1));
        punto.transform.SetParent(raiz, false);
        punto.transform.localPosition = new Vector3(x, AlturaPuntoAparicion, z);
        diseno.puntos.Add(punto.transform);
    }

    Material MaterialDe(string ruta)
    {
        GameObject objeto = GameObject.Find(ruta);
        if (objeto == null) return null;
        Renderer render = objeto.GetComponent<Renderer>();
        return render != null ? render.sharedMaterial : null;
    }

    Material Colorear(Material original, Color tinte)
    {
        if (original == null) return MaterialPlano(tinte, 0.2f);
        Material copia = new Material(original);
        copia.color = original.color * tinte;
        return copia;
    }

    Material MaterialPlano(Color color, float brillo)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        Material material = shader != null ? new Material(shader) : new Material(materialPiso);
        material.color = color;
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", brillo);
        return material;
    }

    void CrearFundido()
    {
        GameObject lienzo = new GameObject("Canvas_Niveles", typeof(Canvas), typeof(CanvasScaler));
        lienzo.transform.SetParent(transform, false);

        Canvas canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler escalador = lienzo.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);

        fundido = CrearGrafico<Image>("Fundido", lienzo.transform);

        titulo = CrearGrafico<Text>("Titulo", lienzo.transform);
        titulo.font = FuenteJuego.Tenebrosa;
        titulo.fontSize = 72;
        titulo.alignment = TextAnchor.MiddleCenter;
        titulo.horizontalOverflow = HorizontalWrapMode.Overflow;
        titulo.verticalOverflow = VerticalWrapMode.Overflow;
        titulo.supportRichText = true;

        Pintar(0f, 0f);
    }

    T CrearGrafico<T>(string nombre, Transform padre) where T : Graphic
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        T grafico = objeto.GetComponent<T>();
        grafico.raycastTarget = false;
        return grafico;
    }

    IEnumerator Fundir(float fondoDesde, float fondoHasta, float textoDesde, float textoHasta, float duracion)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float avance = t / duracion;
            Pintar(Mathf.Lerp(fondoDesde, fondoHasta, avance), Mathf.Lerp(textoDesde, textoHasta, avance));
            yield return null;
        }
        Pintar(fondoHasta, textoHasta);
    }

    void Pintar(float fondo, float texto)
    {
        fundido.color = new Color(0f, 0f, 0f, fondo);
        titulo.color = new Color(0.7f, 0.04f, 0.04f, texto);
        fundido.enabled = fondo > 0f;
        titulo.enabled = texto > 0f;
    }
}
