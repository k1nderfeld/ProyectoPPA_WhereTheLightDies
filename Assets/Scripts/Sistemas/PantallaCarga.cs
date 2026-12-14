using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pantalla de carga: fondo negro, la palabra "Cargando" y un círculo girando abajo a la derecha.
// Se usa en vez de SceneManager.LoadScene:  PantallaCarga.CargarEscena("Sotano_Jugable");
// La escena se carga en segundo plano (LoadSceneAsync), así el círculo sigue girando mientras carga.
// NivelManager también muestra solo el círculo al bajar de nivel (MostrarIndicador).
// Se crea sola la primera vez que se usa y sobrevive a los cambios de escena.
public class PantallaCarga : MonoBehaviour
{
    static PantallaCarga instancia;

    Image fondo;
    GameObject indicador;     // el círculo y el texto
    RectTransform circulo;
    Text texto;
    bool cargando;

    static PantallaCarga Obtener()
    {
        if (instancia == null)
        {
            GameObject objeto = new GameObject("PantallaCarga");
            DontDestroyOnLoad(objeto); // no se borra al cambiar de escena
            instancia = objeto.AddComponent<PantallaCarga>();
            instancia.Crear();
        }
        return instancia;
    }

    // Carga una escena mostrando la pantalla de carga
    public static void CargarEscena(string escena)
    {
        PantallaCarga carga = Obtener();
        if (carga.cargando) return; // ya está cargando otra
        carga.StartCoroutine(carga.Cargar(escena));
    }

    // Muestra u oculta solo el círculo (sin fondo): lo usa NivelManager en su fundido a negro
    public static void MostrarIndicador(bool mostrar)
    {
        PantallaCarga carga = Obtener();
        if (carga.cargando) return;
        carga.indicador.SetActive(mostrar);
    }

    IEnumerator Cargar(string escena)
    {
        cargando = true;
        Time.timeScale = 1f;
        fondo.color = Color.black;
        fondo.enabled = true;
        indicador.SetActive(true);
        yield return null; // que alcance a dibujarse antes de empezar a cargar

        AsyncOperation operacion = SceneManager.LoadSceneAsync(escena);
        while (!operacion.isDone) yield return null;
        yield return null; // un cuadro para que la escena nueva se acomode

        // Se aclara de a poco
        indicador.SetActive(false);
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            fondo.color = new Color(0f, 0f, 0f, 1f - t / 0.5f);
            yield return null;
        }
        fondo.enabled = false;
        cargando = false;
    }

    void Update()
    {
        if (!indicador.activeSelf) return;
        // Usa el tiempo real: sigue girando aunque el juego esté en pausa (Time.timeScale = 0)
        circulo.Rotate(0f, 0f, 320f * Time.unscaledDeltaTime); // gira con la parte brillante adelante
        // La palabra late despacio
        texto.color = new Color(0.75f, 0.08f, 0.08f, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2f)));
    }

    // ---------- Creación de los objetos ----------

    void Crear()
    {
        GameObject lienzo = new GameObject("Canvas_Carga", typeof(Canvas), typeof(CanvasScaler));
        lienzo.transform.SetParent(transform, false);
        Canvas canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500; // encima de todo
        CanvasScaler escalador = lienzo.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        // Fondo negro que tapa toda la pantalla
        GameObject objetoFondo = new GameObject("Fondo", typeof(RectTransform), typeof(Image));
        objetoFondo.transform.SetParent(lienzo.transform, false);
        RectTransform rectFondo = objetoFondo.GetComponent<RectTransform>();
        rectFondo.anchorMin = Vector2.zero;
        rectFondo.anchorMax = Vector2.one;
        rectFondo.offsetMin = Vector2.zero;
        rectFondo.offsetMax = Vector2.zero;
        fondo = objetoFondo.GetComponent<Image>();
        fondo.raycastTarget = true; // mientras carga no se puede hacer clic en nada
        fondo.enabled = false;

        // Indicador abajo a la derecha
        indicador = new GameObject("Indicador", typeof(RectTransform));
        indicador.transform.SetParent(lienzo.transform, false);
        RectTransform rectIndicador = indicador.GetComponent<RectTransform>();
        rectIndicador.anchorMin = new Vector2(1f, 0f);
        rectIndicador.anchorMax = new Vector2(1f, 0f);
        rectIndicador.pivot = new Vector2(1f, 0f);
        rectIndicador.anchoredPosition = new Vector2(-60f, 50f);
        rectIndicador.sizeDelta = new Vector2(420f, 90f);

        GameObject objetoCirculo = new GameObject("Circulo", typeof(RectTransform), typeof(RawImage));
        objetoCirculo.transform.SetParent(indicador.transform, false);
        circulo = objetoCirculo.GetComponent<RectTransform>();
        circulo.anchorMin = new Vector2(1f, 0.5f);
        circulo.anchorMax = new Vector2(1f, 0.5f);
        circulo.pivot = new Vector2(0.5f, 0.5f);
        circulo.anchoredPosition = new Vector2(-36f, 0f);
        circulo.sizeDelta = new Vector2(64f, 64f);
        RawImage imagen = objetoCirculo.GetComponent<RawImage>();
        imagen.texture = CrearTexturaCirculo(128);
        imagen.raycastTarget = false;

        GameObject objetoTexto = new GameObject("Texto", typeof(RectTransform), typeof(Text));
        objetoTexto.transform.SetParent(indicador.transform, false);
        RectTransform rectTexto = objetoTexto.GetComponent<RectTransform>();
        rectTexto.anchorMin = new Vector2(0f, 0f);
        rectTexto.anchorMax = new Vector2(1f, 1f);
        rectTexto.offsetMin = Vector2.zero;
        rectTexto.offsetMax = new Vector2(-90f, 0f);
        texto = objetoTexto.GetComponent<Text>();
        texto.font = FuenteJuego.Tenebrosa;
        texto.fontSize = 44;
        texto.alignment = TextAnchor.MiddleRight;
        texto.text = "Cargando";
        texto.raycastTarget = false;

        indicador.SetActive(false);
    }

    // Un anillo con una cola que se desvanece (como un cometa): al girar parece que da vueltas
    Texture2D CrearTexturaCirculo(int lado)
    {
        Texture2D textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
        textura.wrapMode = TextureWrapMode.Clamp;
        float radio = lado * 0.42f;
        float grosor = lado * 0.07f;

        for (int y = 0; y < lado; y++)
        {
            for (int x = 0; x < lado; x++)
            {
                float dx = x + 0.5f - lado / 2f;
                float dy = y + 0.5f - lado / 2f;
                float distancia = Mathf.Sqrt(dx * dx + dy * dy);

                // Qué tan dentro del anillo está (bordes suaves)
                float anillo = Mathf.Clamp01(1f - Mathf.Abs(distancia - radio) / grosor);

                // Ángulo de 0 a 1 alrededor del centro: la cola se va apagando
                float angulo = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 1f) % 1f;
                float cola = angulo * angulo;

                textura.SetPixel(x, y, new Color(0.75f, 0.06f, 0.06f, anillo * cola));
            }
        }
        textura.Apply();
        return textura;
    }
}
