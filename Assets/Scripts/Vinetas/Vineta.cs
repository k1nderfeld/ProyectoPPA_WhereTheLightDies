using System.Collections;
using UnityEngine;

// Una viñeta de la intro: su dibujo, cómo aparece, sus sonidos y dónde se para la cámara.
// Los adornos (signos "!" y "?", textos como "Mmm...", luces) son objetos hijos.
public class Vineta : MonoBehaviour
{
    // Formas en que puede aparecer la viñeta
    public enum TipoEntrada { Aparecer, Pop, Deslizar, Instantanea }

    // Un sonido que suena cierto tiempo después de que la viñeta empieza a aparecer
    [System.Serializable]
    public class SonidoVineta
    {
        public AudioClip clip;
        public float retraso = 0f;                           // segundos desde que aparece la viñeta
        [Range(0f, 1f)] public float volumen = 1f;
    }

    [Header("Imagen")]
    [SerializeField] private SpriteRenderer imagen;          // aquí va el dibujo (su Sprite)

    [Header("Entrada")]
    [SerializeField] private TipoEntrada entrada = TipoEntrada.Aparecer;
    [SerializeField] private float duracionEntrada = 0.5f;
    [SerializeField] private Vector3 desdeDeslizar = new Vector3(0f, -0.6f, 0f);  // solo para Deslizar: desde dónde llega

    [Header("Cámara")]
    [SerializeField] private Transform puntoCamara;          // dónde se para la cámara (vacío = el centro)
    [SerializeField] private float zoomCamara = 5.4f;        // más chico = más cerca (5.4 = 1080 px de alto)

    [Header("Sonidos")]
    [SerializeField] private SonidoVineta[] sonidos = new SonidoVineta[0];

    [Header("Avance")]
    [SerializeField] private bool avanzarSola = false;       // pasa a la siguiente sin esperar el clic
    [SerializeField] private float esperaParaAvanzar = 1.5f;  // segundos de espera antes de avanzar sola

    // Lo que leen SecuenciaVinetas y CamaraVinetas
    public Transform PuntoCamara => puntoCamara != null ? puntoCamara : transform;
    public float ZoomCamara => zoomCamara;
    public bool AvanzarSola => avanzarSola;
    public float EsperaParaAvanzar => esperaParaAvanzar;
    public bool Animando { get; private set; }   // true mientras aparece ella o alguno de sus adornos

    AdornoVineta[] adornos;
    Vector3 posicionOriginal;    // las animaciones parten y terminan ahí
    Vector3 escalaOriginal;
    Color colorOriginal;
    AudioSource fuente;          // por dónde suenan los sonidos
    Coroutine animacion;
    bool preparada;

    void Awake()
    {
        Preparar();
    }

    // Guarda el estado inicial de la imagen y busca los adornos.
    void Preparar()
    {
        if (preparada) return;
        preparada = true;

        if (imagen == null)
            Debug.LogWarning("La viñeta " + name + " no tiene asignada su Imagen (SpriteRenderer).", this);
        else
        {
            posicionOriginal = imagen.transform.localPosition;
            escalaOriginal = imagen.transform.localScale;
            colorOriginal = imagen.color;
        }

        if (sonidos == null) sonidos = new SonidoVineta[0];
        adornos = GetComponentsInChildren<AdornoVineta>(true); // "true" incluye también los desactivados
    }

    // Deja la viñeta escondida (opacidad 0) o apenas visible hasta que le toque.
    public void Ocultar(float opacidad)
    {
        Preparar();
        Detener();
        if (imagen != null)
        {
            imagen.transform.localPosition = posicionOriginal;
            imagen.transform.localScale = escalaOriginal;
            PonerOpacidad(opacidad);
        }
        foreach (AdornoVineta adorno in adornos) adorno.Ocultar();
        Animando = false;
    }

    // Empieza la animación de entrada, los sonidos y los adornos.
    public void Mostrar(AudioSource fuenteSonidos)
    {
        Preparar();
        fuente = fuenteSonidos;
        Detener();
        animacion = StartCoroutine(Reproducir());
    }

    // Termina todo de golpe: la viñeta y sus adornos quedan como al final (sin los sonidos pendientes).
    // Se usa cuando el jugador hace clic antes de que termine la animación.
    public void Completar()
    {
        if (!Animando) return;
        Detener();
        AplicarEntrada(1f);
        foreach (AdornoVineta adorno in adornos) adorno.Completar();
        Animando = false;
    }

    // En cada cuadro revisa qué sonido o adorno ya le toca.
    IEnumerator Reproducir()
    {
        Animando = true;
        bool[] sonidoListo = new bool[sonidos.Length];
        bool[] adornoListo = new bool[adornos.Length];
        float duracionTotal = CalcularDuracion();
        float tiempo = 0f;

        while (true)
        {
            // 1) La entrada de la viñeta (de 0 a 1)
            AplicarEntrada(duracionEntrada > 0f ? Mathf.Clamp01(tiempo / duracionEntrada) : 1f);

            // 2) Los sonidos cuyo retraso ya pasó
            for (int i = 0; i < sonidos.Length; i++)
            {
                if (sonidoListo[i] || tiempo < sonidos[i].retraso) continue;
                sonidoListo[i] = true;
                if (sonidos[i].clip != null && fuente != null)
                    fuente.PlayOneShot(sonidos[i].clip, sonidos[i].volumen);
            }

            // 3) Los adornos cada uno trae su propio sonido
            for (int i = 0; i < adornos.Length; i++)
            {
                if (adornoListo[i] || tiempo < adornos[i].Retraso) continue;
                adornoListo[i] = true;
                adornos[i].Mostrar(fuente);
            }

            if (tiempo >= duracionTotal) break;
            yield return null;
            tiempo += Time.deltaTime;
        }

        Animando = false;
        animacion = null;
    }

    // Lo que dura la viñeta completa, su entrada, el último sonido o el último adorno.
    float CalcularDuracion()
    {
        float duracion = entrada == TipoEntrada.Instantanea ? 0f : duracionEntrada;
        foreach (SonidoVineta sonido in sonidos)
            duracion = Mathf.Max(duracion, sonido.retraso);
        foreach (AdornoVineta adorno in adornos)
            duracion = Mathf.Max(duracion, adorno.Retraso + adorno.DuracionEntrada);
        return duracion;
    }

    // 0 = recién empieza, 1 = ya quedó en su lugar.
    void AplicarEntrada(float t)
    {
        if (imagen == null) return;
        Transform figura = imagen.transform;

        // Por defecto, la posición y el tamaño finales
        figura.localPosition = posicionOriginal;
        figura.localScale = escalaOriginal;

        switch (entrada)
        {
            case TipoEntrada.Aparecer:
                PonerOpacidad(t);
                break;
            case TipoEntrada.Pop:
                figura.localScale = escalaOriginal * CurvaPop(t);   // crece desde 0 y se pasa un poco
                PonerOpacidad(Mathf.Clamp01(t * 4f));
                break;
            case TipoEntrada.Deslizar:
                float suave = 1f - Mathf.Pow(1f - t, 3f);            // rápido al inicio, frena al llegar
                figura.localPosition = Vector3.Lerp(posicionOriginal + desdeDeslizar, posicionOriginal, suave);
                PonerOpacidad(t);
                break;
            default: // Instantanea
                PonerOpacidad(1f);
                break;
        }
    }

    void PonerOpacidad(float opacidad)
    {
        Color color = colorOriginal;
        color.a = colorOriginal.a * opacidad;
        imagen.color = color;
    }

    void Detener()
    {
        if (animacion != null) StopCoroutine(animacion);
        animacion = null;
    }

    // La usan también los adornos.
    public static float CurvaPop(float t)
    {
        const float rebote = 1.70158f;
        float x = t - 1f;
        return 1f + (rebote + 1f) * x * x * x + rebote * x * x;
    }
}
