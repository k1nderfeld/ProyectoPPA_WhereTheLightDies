using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class NivelManager : MonoBehaviour
{
    public static NivelManager Instancia { get; private set; }

    [SerializeField] private int nivelActual = 1;
    [SerializeField] private int cantidadNiveles = 3;
    [SerializeField] private float profundidadPorNivel = 40f;
    [SerializeField] private float duracionFundido = 0.8f;
    [SerializeField] private float duracionTitulo = 1.6f;
    [SerializeField] private string prefabJefe = "Jefe";
    [SerializeField] private float esperaVictoria = 3f;
    [SerializeField] private float intervaloSuministros = 30f;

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
        if (PuntoDeControl.HayGuardado && PuntoDeControl.Nivel > 1) Reiniciar();
    }

    public void Reiniciar()
    {
        if (EnTransicion || PuntoDeControl.Nivel <= 1) return;
        StartCoroutine(Reaparecer(Mathf.Min(PuntoDeControl.Nivel, cantidadNiveles)));
    }

    IEnumerator Reaparecer(int nivel)
    {
        EnTransicion = true;
        Pintar(1f, 0f);
        yield return null;

        protagonista.enabled = false;
        PuntoDeControl.Cargar(protagonista);
        nivelActual = nivel;
        ConstruirNivel(nivel);
        titulo.text = diseno.titulo + "\n<size=34>" + diseno.subtitulo + "</size>";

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
        yield return new WaitForSeconds(esperaVictoria);
        if (pantallaFinal != null) pantallaFinal.Ganar();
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

        nivelActual = nivel;
        ConstruirNivel(nivel);
        PuntoDeControl.GuardarNivel(protagonista, nivel);
        titulo.text = diseno.titulo + "\n<size=34>" + diseno.subtitulo + "</size>";

        yield return Fundir(1f, 1f, 0f, 1f, 0.6f);
        yield return new WaitForSecondsRealtime(duracionTitulo);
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
        raiz.position = Vector3.down * profundidadPorNivel * (nivel - 1);

        diseno = new DisenoNivel();
        if (nivel >= cantidadNiveles) ConstruirPozo();
        else ConstruirGalerias();
        ConstruirNavegacion();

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

    void ConstruirGalerias()
    {
        const float alto = 2.8f;
        Material piso = Colorear(materialPiso, new Color(0.62f, 0.45f, 0.42f));
        Material pared = Colorear(materialPared, new Color(0.7f, 0.5f, 0.46f));
        Material techo = Colorear(materialTecho, new Color(0.5f, 0.38f, 0.36f));
        Material mueble = Colorear(materialMueble, new Color(0.55f, 0.4f, 0.36f));

        diseno.titulo = "NIVEL 2";
        diseno.subtitulo = "Las galerías";
        diseno.inicio = new Vector3(0f, 0.05f, -25f);
        diseno.salida = new Vector3(0f, 1.25f, 27.3f);
        diseno.zonaInicio = new Vector3(0f, 1.3f, -19.4f);
        diseno.oleadas = 5;
        diseno.primeraOleada = 4;
        diseno.extraPorOleada = 2;
        diseno.maximoVivos = 9;
        diseno.niebla = new Color(0.06f, 0.01f, 0.01f);
        diseno.densidadNiebla = 0.085f;
        diseno.ambiente = new Color(0.14f, 0.1f, 0.1f);

        Bloque("Piso", new Vector3(0f, -0.15f, 0f), new Vector3(24f, 0.3f, 56f), piso);
        Bloque("Techo", new Vector3(0f, alto + 0.15f, 0f), new Vector3(24f, 0.3f, 56f), techo);

        Pared(-12f, -28f, -12f, 28f, alto, pared);
        Pared(12f, -28f, 12f, 28f, alto, pared);
        Pared(-12f, -28f, 12f, -28f, alto, pared);
        Pared(-12f, 28f, 12f, 28f, alto, pared);

        Pared(-12f, -20f, -1.5f, -20f, alto, pared);
        Pared(1.5f, -20f, 12f, -20f, alto, pared);

        Pared(-12f, -6f, -10f, -6f, alto, pared);
        Pared(-7f, -6f, 7f, -6f, alto, pared);
        Pared(10f, -6f, 12f, -6f, alto, pared);

        Pared(-12f, 10f, -2f, 10f, alto, pared);
        Pared(2f, 10f, 12f, 10f, alto, pared);

        Pilar(-6f, -13f, 0.8f, alto, pared);
        Pilar(6f, -13f, 0.8f, alto, pared);
        Bloque("Mesa_Carniceria", new Vector3(0f, 0.45f, -13f), new Vector3(2.4f, 0.9f, 1f), mueble);
        Bloque("Restos", new Vector3(0.3f, 0.97f, -13f), new Vector3(0.9f, 0.14f, 0.5f), materialCarne);

        Pilar(-6f, 2f, 0.8f, alto, pared);
        Pilar(6f, 2f, 0.8f, alto, pared);
        Bloque("Muro_Bajo", new Vector3(0f, 0.55f, 0.5f), new Vector3(6f, 1.1f, 0.3f), pared);

        Pilar(-5f, 16f, 1f, alto, pared);
        Pilar(5f, 16f, 1f, alto, pared);
        Pilar(-5f, 22f, 1f, alto, pared);
        Pilar(5f, 22f, 1f, alto, pared);

        Saco(-10f, -24f, alto, 0.35f);
        Saco(-9.5f, -16f, alto, 0.35f);
        Saco(10f, -10f, alto, 0.35f);
        Saco(-10.5f, 6f, alto, 0.35f);
        Saco(-10.5f, 14f, alto, 0.35f);
        Saco(10.5f, 19f, alto, 0.35f);
        Saco(-10.5f, 24.5f, alto, 0.35f);
        Saco(9f, 25f, alto, 0.35f);

        Mancha(0.5f, -22f, 1.4f);
        Mancha(-0.6f, -17.5f, 1f);
        Mancha(0.2f, -13.8f, 1.8f);
        Mancha(8.5f, -8f, 1.2f);
        Mancha(-8f, -3f, 1.5f);
        Mancha(-1f, 4f, 1.1f);
        Mancha(0f, 11f, 1.6f);
        Mancha(-2f, 18f, 2.2f);
        Mancha(3f, 23f, 1.7f);
        Mancha(0f, 26f, 2.4f);
        ManchaPared(new Vector3(-7f, 1.3f, -20.16f), 0f, new Vector2(1.4f, 2f));
        ManchaPared(new Vector3(-11.84f, 1.2f, 3f), -90f, new Vector2(2.2f, 1.6f));
        ManchaPared(new Vector3(4f, 1.4f, 27.84f), 0f, new Vector2(1.8f, 2.2f));

        Mensaje("NO HAY VUELTA ATRÁS", new Vector3(-4f, 1.9f, -20.17f), 0f);
        Mensaje("MÁS ABAJO", new Vector3(-6.5f, 1.8f, 27.83f), 0f);

        Luz(new Vector3(0f, 2.45f, -24f), new Color(1f, 0.45f, 0.35f), 2.5f, 9f, true);
        Luz(new Vector3(0f, 2.45f, -13f), new Color(1f, 0.3f, 0.25f), 3f, 10f, true);
        Luz(new Vector3(-8f, 2.45f, 2f), new Color(1f, 0.35f, 0.3f), 2.5f, 9f, false);
        Luz(new Vector3(8f, 2.45f, 2f), new Color(1f, 0.35f, 0.3f), 2.5f, 9f, true);
        Luz(new Vector3(0f, 2.45f, 16f), new Color(1f, 0.25f, 0.2f), 3f, 10f, false);
        Luz(new Vector3(0f, 2.45f, 24f), new Color(1f, 0.2f, 0.15f), 3.5f, 10f, true);

        Punto(9f, -13f);
        Punto(-9f, 2f);
        Punto(9f, 4f);
        Punto(-7f, 19f);
        Punto(7f, 19f);
        Punto(0f, 25f);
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
        diseno.puntoJefe = new Vector3(0f, 0.55f, 6f);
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
        diseno.densidadNiebla = 0.06f;
        diseno.ambiente = new Color(0.12f, 0.07f, 0.07f);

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
        Luz(new Vector3(-6f, 5f, -6f), new Color(1f, 0.22f, 0.18f), 3f, 13f, false);
        Luz(new Vector3(6f, 5f, -6f), new Color(1f, 0.22f, 0.18f), 3f, 13f, true);
        Luz(new Vector3(-6f, 5f, 6f), new Color(1f, 0.22f, 0.18f), 3f, 13f, true);
        Luz(new Vector3(6f, 5f, 6f), new Color(1f, 0.22f, 0.18f), 3f, 13f, false);
        Luz(new Vector3(0f, 5.2f, 6f), new Color(1f, 0.55f, 0.45f), 4.5f, 12f, true);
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
        titulo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
