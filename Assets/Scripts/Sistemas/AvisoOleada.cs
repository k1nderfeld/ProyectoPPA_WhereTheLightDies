using UnityEngine;
using UnityEngine.UI;

// Aviso grande al empezar cada oleada: "OLEADA 3" en rojo, con un subtítulo pequeño ("3 de 5").
// Entra un poco más grande, se achica (golpe) y después se desvanece. Puede sonar un golpe grave.
// Es "static": se llama con AvisoOleada.Mostrar(...) y el texto se crea solo la primera vez.
public class AvisoOleada : MonoBehaviour
{
    const float Duracion = 2.8f;

    static AvisoOleada instancia;
    Text titulo;
    Text subtitulo;
    AudioSource fuente;
    float inicio = -10f;

    public static void Mostrar(string textoTitulo, string textoSubtitulo, AudioClip sonido)
    {
        if (instancia == null)
        {
            GameObject objeto = new GameObject("AvisoOleada");
            instancia = objeto.AddComponent<AvisoOleada>();
            instancia.Crear();
        }
        instancia.titulo.text = textoTitulo;
        instancia.subtitulo.text = textoSubtitulo;
        instancia.inicio = Time.time;
        if (sonido != null) instancia.fuente.PlayOneShot(sonido, Ajustes.VolumenEfectos);
        EfectosCamara.Sacudir(0.25f);         // un golpe que se siente
        EfectosMando.Vibrar(0.6f, 0.2f, 0.25f);
    }

    void Crear()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 6;
        CanvasScaler escala = gameObject.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);

        titulo = CrearTexto("Titulo", 110, new Vector2(0f, 230f), FontStyle.Bold);
        subtitulo = CrearTexto("Subtitulo", 34, new Vector2(0f, 150f), FontStyle.Normal);

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
    }

    Text CrearTexto(string nombre, int tamano, Vector2 posicion, FontStyle estilo)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(transform, false);
        Text t = objeto.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = tamano;
        t.fontStyle = estilo;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.rectTransform.anchoredPosition = posicion;
        t.rectTransform.sizeDelta = new Vector2(1400f, tamano * 1.4f);
        Outline borde = objeto.AddComponent<Outline>();   // borde negro para que se lea sobre lo claro
        borde.effectColor = new Color(0f, 0f, 0f, 0.8f);
        return t;
    }

    void Update()
    {
        float pasado = Time.time - inicio;
        float alfa = pasado < Duracion - 0.8f ? 1f : Mathf.Clamp01((Duracion - pasado) / 0.8f);
        if (Time.timeScale == 0f) alfa = 0f; // en pausa no tapa el menú

        // Golpe: empieza al 140% y baja al 100% en 0,25 s
        float tamano = Mathf.Lerp(1.4f, 1f, Mathf.Clamp01(pasado / 0.25f));
        titulo.transform.localScale = Vector3.one * tamano;

        titulo.color = new Color(0.75f, 0.05f, 0.03f, alfa);
        subtitulo.color = new Color(0.85f, 0.8f, 0.75f, alfa * 0.8f);
    }
}
