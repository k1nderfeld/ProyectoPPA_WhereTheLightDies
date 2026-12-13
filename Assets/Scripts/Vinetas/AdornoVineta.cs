using UnityEngine;

// Un adorno de una viñeta: un signo ("!", "?"), un texto ("Mmm...", "No-No-No...").
[RequireComponent(typeof(SpriteRenderer))]
public class AdornoVineta : MonoBehaviour
{
    public enum TipoEntrada { Pop, Aparecer, Instantanea }

    public enum TipoEfecto { Ninguno, Temblor, Flotar, Latido, Parpadeo, Brillo }

    [Header("Aparición")]
    [SerializeField] private float retraso = 0.5f;           // segundos después de que aparece la viñeta
    [SerializeField] private TipoEntrada entrada = TipoEntrada.Pop;
    [SerializeField] private float duracionEntrada = 0.25f;  // más alto = aparece más lento (para luces, 1.5)

    [Header("Sonido")]
    [SerializeField] private AudioClip sonido;
    [Range(0f, 1f)]
    [SerializeField] private float volumen = 1f;

    [Header("Efecto mientras está en pantalla")]
    [SerializeField] private TipoEfecto efecto = TipoEfecto.Ninguno;  // Temblor/Flotar para signos, Parpadeo/Brillo para luces
    [SerializeField] private float intensidad = 1f;   // cuánto se nota el efecto
    [SerializeField] private float velocidad = 1f;    // qué tan rápido va

    public float Retraso => retraso;
    public float DuracionEntrada => entrada == TipoEntrada.Instantanea ? 0f : duracionEntrada;

    SpriteRenderer sprite;
    Vector3 posicionOriginal;  
    Vector3 escalaOriginal;
    Color colorOriginal;
    bool visible;
    float tiempoVisible;        
    float semilla;     
    bool preparado;

    void Awake()
    {
        Preparar();
    }

    void Preparar()
    {
        if (preparado) return;
        preparado = true;
        sprite = GetComponent<SpriteRenderer>();
        posicionOriginal = transform.localPosition;
        escalaOriginal = transform.localScale;
        colorOriginal = sprite.color;
        semilla = Random.Range(0f, 100f);
    }

    public void Ocultar()
    {
        Preparar();
        visible = false;
        sprite.enabled = false;
        transform.localPosition = posicionOriginal;
        transform.localScale = escalaOriginal;
        sprite.color = colorOriginal;
    }

    public void Mostrar(AudioSource fuente)
    {
        Preparar();
        visible = true;
        tiempoVisible = 0f;
        sprite.enabled = true;
        if (sonido != null && fuente != null) fuente.PlayOneShot(sonido, volumen);
        Actualizar();
    }

    public void Completar()
    {
        Preparar();
        visible = true;
        sprite.enabled = true;
        tiempoVisible = Mathf.Max(tiempoVisible, DuracionEntrada);
        Actualizar();
    }

    void Update()
    {
        if (!visible) return;
        tiempoVisible += Time.deltaTime;
        Actualizar();
    }

    void Actualizar()
    {
        float t = DuracionEntrada > 0f ? Mathf.Clamp01(tiempoVisible / DuracionEntrada) : 1f;
        float escala = 1f;
        float opacidad = 1f;
        Vector3 desplazamiento = Vector3.zero;

        // 1) Entrada
        if (entrada == TipoEntrada.Pop)
        {
            escala = Vineta.CurvaPop(t);
            opacidad = Mathf.Clamp01(t * 4f);
        }
        else if (entrada == TipoEntrada.Aparecer)
        {
            opacidad = t;
        }

        // 2) Efecto
        if (t >= 1f)
        {
            float te = (tiempoVisible - DuracionEntrada) * velocidad;   // tiempo del efecto
            switch (efecto)
            {
                case TipoEfecto.Temblor:
                    float x = Mathf.PerlinNoise(te * 25f, semilla) - 0.5f;
                    float y = Mathf.PerlinNoise(semilla, te * 25f) - 0.5f;
                    desplazamiento = new Vector3(x, y, 0f) * 0.08f * intensidad;
                    break;
                case TipoEfecto.Flotar:
                    desplazamiento = new Vector3(0f, Mathf.Sin(te * 3f) * 0.08f * intensidad, 0f);
                    break;
                case TipoEfecto.Latido:
                    escala = 1f + Mathf.Sin(te * 5f) * 0.06f * intensidad;
                    break;
                case TipoEfecto.Parpadeo:
                    float ruido = Mathf.PerlinNoise(te * 8f, semilla);
                    opacidad = ruido < 0.3f ? 1f - 0.7f * Mathf.Clamp01(intensidad) : 1f;
                    break;
                case TipoEfecto.Brillo:
                    float onda = (Mathf.Sin(te * 2f) + 1f) * 0.5f;     
                    opacidad = Mathf.Lerp(1f - 0.4f * Mathf.Clamp01(intensidad), 1f, onda);
                    break;
            }
        }

        transform.localPosition = posicionOriginal + desplazamiento;
        transform.localScale = escalaOriginal * escala;
        Color color = colorOriginal;
        color.a = colorOriginal.a * opacidad;
        sprite.color = color;
    }
}
