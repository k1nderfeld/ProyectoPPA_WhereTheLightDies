using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Sangre en la pantalla al recibir daño (RF-08, sin HUD).
// - Con cada golpe caen gotas desde los bordes que se escurren hacia abajo y después se secan.
// - Mientras menos salud, más sangre queda pegada en los bordes. Con poca salud, late como un corazón.
// - El centro de la pantalla siempre queda limpio, para poder apuntar.
// Las imágenes se dibujan por código al empezar (no usa texturas del proyecto).
// La agrega EfectoDanio al empezar la partida. En los créditos finales se usa solo para las gotas
// de los costados (seguirAlJugador = false y FinalDelJuego llama a SoltarGotaCostado).
public class SangrePantalla : MonoBehaviour
{
    public int gotasPorGolpe = 3;
    public int maximoGotas = 14;
    public float duracionGota = 4f;        // segundos desde que cae hasta que se seca
    public float bordeMaximo = 0.85f;      // opacidad de los bordes con la salud casi en 0
    public float saludParaLatido = 0.35f;  // bajo este porcentaje de salud los bordes laten
    public bool seguirAlJugador = true;    // false en los créditos: sin bordes, solo gotas
    public int ordenDibujo = -10;          // en qué orden se dibuja el lienzo (más alto = más adelante)

    // Una gota: la cabeza redonda y el rastro que va dejando hacia arriba
    class Gota
    {
        public RectTransform rastro;
        public RectTransform cabeza;
        public RawImage imagenRastro;
        public RawImage imagenCabeza;
        public float tamano;        // tamaño de la cabeza en píxeles
        public float largo;         // largo actual del rastro
        public float largoMaximo;   // hasta dónde alcanza a escurrir
        public float velocidad;
        public float semilla;       // para que cada gota avance a su propio ritmo
        public float tiempo;        // segundos desde que cayó
        public float duracion;      // segundos hasta que se seca
        public float acumulado;     // 0 a 1: sangre que se junta en la punta antes de soltarse
        public float giro;          // inclinación con la que cayó
        public bool activa;
    }

    Protagonista protagonista;
    RawImage bordes;
    Transform lienzo;
    List<Gota> gotas = new List<Gota>();
    Texture2D texturaCabeza;
    Texture2D texturaRastro;
    float ultimoGolpe = -10f;
    float opacidadBordes;

    void Start()
    {
        protagonista = FindAnyObjectByType<Protagonista>();
        if (protagonista != null) ultimoGolpe = protagonista.TiempoUltimoDanio;

        CrearLienzo();
        texturaCabeza = CrearTexturaCabeza(32);
        texturaRastro = CrearTexturaRastro(16, 64);

        // Todas las gotas se crean al empezar y se reutilizan (así no se crean objetos en plena pelea)
        for (int i = 0; i < maximoGotas; i++) gotas.Add(CrearGota());
    }

    void Update()
    {
        if (seguirAlJugador && protagonista != null)
        {
            // ¿Recibió un golpe nuevo? Caen gotas (más si le queda poca salud)
            if (protagonista.TiempoUltimoDanio > ultimoGolpe)
            {
                ultimoGolpe = protagonista.TiempoUltimoDanio;
                int cantidad = gotasPorGolpe + (SaludPerdida() > 0.6f ? 2 : 0);
                for (int i = 0; i < cantidad; i++) SoltarGota();
            }
            ActualizarBordes();
        }

        foreach (Gota gota in gotas)
            if (gota.activa) MoverGota(gota);
    }

    float SaludPerdida()
    {
        return 1f - protagonista.SaludActual / protagonista.SaludMaxima;
    }

    // ---------- Bordes ----------

    void ActualizarBordes()
    {
        float perdida = SaludPerdida();
        float objetivo = Mathf.Pow(perdida, 1.3f) * bordeMaximo;

        // Destello del golpe: los bordes se ven más fuertes un momento
        float desdeGolpe = Time.time - protagonista.TiempoUltimoDanio;
        if (desdeGolpe < 0.6f) objetivo += 0.3f * (1f - desdeGolpe / 0.6f);

        // Latido con poca salud: dos golpes seguidos, como un corazón
        if (!protagonista.EstaMuerto && 1f - perdida < saludParaLatido)
            objetivo += 0.15f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * 3.2f)), 12f);

        // Sube rápido con el golpe y baja lento al curarse
        float rapidez = objetivo > opacidadBordes ? 3f : 0.4f;
        opacidadBordes = Mathf.MoveTowards(opacidadBordes, Mathf.Clamp01(objetivo), rapidez * Time.deltaTime);

        bordes.color = new Color(1f, 1f, 1f, opacidadBordes);
        bordes.enabled = opacidadBordes > 0.01f;
    }

    // ---------- Gotas ----------

    // Para los créditos: una gota larga que cae desde arriba por el costado izquierdo o derecho
    public void SoltarGotaCostado()
    {
        Gota gota = SoltarGota();
        float x = Random.value < 0.5f ? Random.Range(0.01f, 0.15f) : Random.Range(0.85f, 0.99f);
        gota.rastro.anchorMin = new Vector2(x, 1f); // desde el borde de arriba de la pantalla
        gota.rastro.anchorMax = new Vector2(x, 1f);
        gota.tamano = Random.Range(22f, 40f);

        // Casi la mitad escurre por toda la pantalla hasta abajo; las otras se quedan a medio camino
        if (Random.value < 0.45f)
        {
            gota.largoMaximo = 1200f;
            gota.velocidad = Random.Range(200f, 300f);
        }
        else
        {
            gota.largoMaximo = Random.Range(250f, 750f);
            gota.velocidad = Random.Range(120f, 220f);
        }
        // Avanza a tirones (en promedio a la mitad de su velocidad): dura lo que tarda en llegar y un poco más
        gota.duracion = gota.largoMaximo / (gota.velocidad * 0.5f) + 3f;
    }

    Gota SoltarGota()
    {
        // Busca una gota libre; si no hay, reutiliza la más vieja
        Gota elegida = null;
        foreach (Gota gota in gotas)
        {
            if (!gota.activa) { elegida = gota; break; }
            if (elegida == null || gota.tiempo > elegida.tiempo) elegida = gota;
        }

        // Cae en los costados o arriba, nunca en el centro
        float x, y;
        int lado = Random.Range(0, 3);
        if (lado == 0) { x = Random.Range(0.02f, 0.2f); y = Random.Range(0.45f, 0.97f); }
        else if (lado == 1) { x = Random.Range(0.8f, 0.98f); y = Random.Range(0.45f, 0.97f); }
        else { x = Random.Range(0.08f, 0.92f); y = Random.Range(0.9f, 0.99f); }

        elegida.rastro.anchorMin = new Vector2(x, y);
        elegida.rastro.anchorMax = new Vector2(x, y);
        elegida.giro = Random.Range(-4f, 4f); // no caen perfectamente rectas
        elegida.rastro.localRotation = Quaternion.Euler(0f, 0f, elegida.giro);
        elegida.acumulado = 0f;

        elegida.tamano = Random.Range(18f, 34f);
        elegida.largo = 0f;
        elegida.largoMaximo = Random.Range(120f, 380f);
        elegida.velocidad = Random.Range(50f, 110f);
        elegida.semilla = Random.Range(0f, 100f);
        elegida.tiempo = 0f;
        elegida.duracion = duracionGota;
        elegida.activa = true;
        elegida.rastro.gameObject.SetActive(true);
        return elegida;
    }

    void MoverGota(Gota gota)
    {
        gota.tiempo += Time.deltaTime;

        // Como la sangre de verdad: se frena, se junta en la punta (se hincha)
        // y cuando pesa lo suficiente se suelta de golpe y corre rápido un tramo.
        float empuje = Mathf.PerlinNoise(gota.semilla, gota.tiempo * 1.2f);
        float avance;
        if (empuje < 0.42f && gota.acumulado < 1f)
        {
            gota.acumulado = Mathf.Min(1f, gota.acumulado + Time.deltaTime * 0.9f); // se va juntando
            avance = gota.velocidad * 0.08f;                                          // casi quieta
        }
        else
        {
            avance = gota.velocidad * (0.5f + gota.acumulado * 1.8f);                 // mientras más juntó, más rápido corre
            gota.acumulado = Mathf.Max(0f, gota.acumulado - Time.deltaTime * 1.4f);
        }
        gota.largo = Mathf.Min(gota.largo + avance * Time.deltaTime, gota.largoMaximo);

        // La cabeza se achica a medida que deja sangre en el camino, y se hincha cuando se junta
        float gastado = gota.largo / gota.largoMaximo;
        float tamano = gota.tamano * Mathf.Lerp(1f, 0.6f, gastado);
        float hinchada = tamano * (1f + gota.acumulado * 0.35f);
        gota.cabeza.sizeDelta = new Vector2(hinchada, hinchada * (1.1f + gota.acumulado * 0.25f)); // se alarga al pesar
        gota.cabeza.anchoredPosition = new Vector2(0f, -gota.largo);

        // El rastro es más fino que la cabeza y se adelgaza a medida que se seca
        float vidaRastro = gota.tiempo / gota.duracion;
        gota.rastro.sizeDelta = new Vector2(tamano * Mathf.Lerp(0.5f, 0.3f, vidaRastro), gota.largo + tamano * 0.3f);

        // No baja en línea perfecta: serpentea un poco, como si siguiera las marcas del vidrio
        float serpenteo = (Mathf.PerlinNoise(gota.semilla + 7f, gota.tiempo * 0.5f) - 0.5f) * 5f;
        gota.rastro.localRotation = Quaternion.Euler(0f, 0f, gota.giro + serpenteo);

        // Se ve entera los primeros segundos y después se seca (se desvanece)
        float vida = gota.tiempo / gota.duracion;
        float opacidad = vida < 0.6f ? 0.9f : Mathf.Lerp(0.9f, 0f, (vida - 0.6f) / 0.4f);
        gota.imagenRastro.color = new Color(1f, 1f, 1f, opacidad);
        gota.imagenCabeza.color = new Color(1f, 1f, 1f, opacidad);

        if (vida >= 1f)
        {
            gota.activa = false;
            gota.rastro.gameObject.SetActive(false);
        }
    }

    // ---------- Creación de los objetos ----------

    void CrearLienzo()
    {
        GameObject objeto = new GameObject("Canvas_Sangre", typeof(Canvas), typeof(CanvasScaler));
        objeto.transform.SetParent(transform, false);
        lienzo = objeto.transform;

        Canvas canvas = objeto.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ordenDibujo; // -10: detrás de los menús, la pausa y el inventario

        CanvasScaler escalador = objeto.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        // Los bordes ocupan toda la pantalla (el centro de la textura es transparente)
        bordes = CrearImagen("Bordes", lienzo, CrearTexturaBordes(320, 180));
        RectTransform rect = bordes.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        bordes.enabled = false;
    }

    Gota CrearGota()
    {
        Gota gota = new Gota();

        // El rastro cuelga desde el punto donde cayó la gota (pivote arriba)
        gota.imagenRastro = CrearImagen("Gota", lienzo, texturaRastro);
        gota.rastro = gota.imagenRastro.rectTransform;
        gota.rastro.pivot = new Vector2(0.5f, 1f);

        // La cabeza va en la punta de abajo del rastro
        gota.imagenCabeza = CrearImagen("Cabeza", gota.rastro, texturaCabeza);
        gota.cabeza = gota.imagenCabeza.rectTransform;
        gota.cabeza.anchorMin = new Vector2(0.5f, 1f);
        gota.cabeza.anchorMax = new Vector2(0.5f, 1f);
        gota.cabeza.pivot = new Vector2(0.5f, 0.5f);

        gota.rastro.gameObject.SetActive(false);
        return gota;
    }

    RawImage CrearImagen(string nombre, Transform padre, Texture2D textura)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        objeto.transform.SetParent(padre, false);
        RawImage imagen = objeto.GetComponent<RawImage>();
        imagen.texture = textura;
        imagen.raycastTarget = false; // no tapa los clics de los menús
        return imagen;
    }

    // ---------- Texturas dibujadas por código ----------

    // Sangre pegada en los bordes: manchas irregulares (ruido Perlin), más gruesas en las esquinas.
    Texture2D CrearTexturaBordes(int ancho, int alto)
    {
        Texture2D textura = NuevaTextura(ancho, alto);
        float desfase = Random.Range(0f, 50f); // cada partida las manchas salen distintas

        for (int y = 0; y < alto; y++)
        {
            for (int x = 0; x < ancho; x++)
            {
                float u = (float)x / (ancho - 1);
                float v = (float)y / (alto - 1);

                // Distancia al borde más cercano (0 en el borde, 0,5 en el centro)
                float distancia = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));

                // Ruido grande (manchas) y chico (bordes rotos)
                float ruido = Mathf.PerlinNoise(u * 5f + desfase, v * 3f + desfase) * 0.65f
                            + Mathf.PerlinNoise(u * 22f + desfase, v * 13f) * 0.35f;

                float borde = distancia - (ruido - 0.5f) * 0.16f;
                float alfa = 1f - Suave(0.03f, 0.2f, borde);

                // Más oscura donde es más espesa
                float rojo = Mathf.Lerp(0.55f, 0.22f, alfa);
                textura.SetPixel(x, y, new Color(rojo, 0.01f, 0.01f, alfa * 0.95f));
            }
        }
        textura.Apply();
        return textura;
    }

    // Cabeza de la gota: redonda, con el borde más oscuro y un brillo chico (se ve mojada)
    Texture2D CrearTexturaCabeza(int lado)
    {
        Texture2D textura = NuevaTextura(lado, lado);
        Vector2 centro = new Vector2(0.5f, 0.5f);
        Vector2 brillo = new Vector2(0.38f, 0.62f);

        for (int y = 0; y < lado; y++)
        {
            for (int x = 0; x < lado; x++)
            {
                Vector2 punto = new Vector2((x + 0.5f) / lado, (y + 0.5f) / lado);
                float distancia = Vector2.Distance(punto, centro) * 2f; // 0 al centro, 1 en el borde

                float alfa = 1f - Suave(0.8f, 1f, distancia);
                float rojo = Mathf.Lerp(0.5f, 0.25f, distancia);
                float reflejo = 1f - Suave(0f, 0.14f, Vector2.Distance(punto, brillo));

                Color color = new Color(rojo, 0.01f, 0.01f, alfa);
                color = Color.Lerp(color, new Color(0.95f, 0.6f, 0.6f, alfa), reflejo * 0.6f);
                textura.SetPixel(x, y, color);
            }
        }
        textura.Apply();
        return textura;
    }

    // Rastro: una línea con los costados suaves que se adelgaza y se aclara hacia arriba (lo más viejo)
    Texture2D CrearTexturaRastro(int ancho, int alto)
    {
        Texture2D textura = NuevaTextura(ancho, alto);

        for (int y = 0; y < alto; y++)
        {
            float v = (float)y / (alto - 1);      // 0 abajo (junto a la cabeza), 1 arriba
            float grosor = Mathf.Lerp(1f, 0.45f, v);

            for (int x = 0; x < ancho; x++)
            {
                float lado = Mathf.Abs((x + 0.5f) / ancho - 0.5f) * 2f; // 0 al centro, 1 en el costado
                float alfa = 1f - Suave(grosor * 0.55f, grosor, lado);
                alfa *= Mathf.Lerp(0.95f, 0.45f, v);
                textura.SetPixel(x, y, new Color(Mathf.Lerp(0.42f, 0.3f, v), 0.01f, 0.01f, alfa));
            }
        }
        textura.Apply();
        return textura;
    }

    Texture2D NuevaTextura(int ancho, int alto)
    {
        Texture2D textura = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        textura.wrapMode = TextureWrapMode.Clamp;
        textura.filterMode = FilterMode.Bilinear;
        return textura;
    }

    // Transición suave de 0 a 1 entre "desde" y "hasta" (como smoothstep de los shaders)
    float Suave(float desde, float hasta, float valor)
    {
        float t = Mathf.Clamp01((valor - desde) / (hasta - desde));
        return t * t * (3f - 2f * t);
    }

    void OnDestroy()
    {
        // Las texturas creadas por código no se borran solas
        if (texturaCabeza != null) Destroy(texturaCabeza);
        if (texturaRastro != null) Destroy(texturaRastro);
        if (bordes != null && bordes.texture != null) Destroy(bordes.texture);
    }
}
