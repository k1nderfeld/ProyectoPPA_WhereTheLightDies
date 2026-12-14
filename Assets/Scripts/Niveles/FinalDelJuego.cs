using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// El final del juego, después de matar al jefe:
// 1. Se abre un haz de luz frente al altar del pozo.
// 2. Cuando el jugador entra en la luz, la pantalla se pone blanca y después negra.
// 3. Aparece un epílogo corto y el título del juego.
// 4. Suben los créditos en perspectiva (como en las películas) mientras caen gotas
//    de sangre por los costados. Terminan dando las gracias.
// 5. Al terminar (o al saltarlos con Esc) vuelve al menú principal.
// Todo usa la fuente del juego (FuenteJuego). Lo agrega NivelManager cuando muere el jefe.
public class FinalDelJuego : MonoBehaviour
{
    public string escenaMenu = "MenuPrincipal";
    public float radioLuz = 2.2f;            // qué tan cerca del centro de la luz hay que llegar
    public float velocidadCreditos = 125f;   // qué tan rápido suben los créditos

    // Las líneas del epílogo (una a la vez)
    string[] epilogo =
    {
        "El pozo quedó en silencio.",
        "Subiste hacia la luz sin mirar atrás.",
        "Allá abajo, la oscuridad sigue esperando..."
    };

    Vector3 centroLuz;
    Protagonista protagonista;
    Transform haz;
    Light luzArriba;
    Light luzAbajo;
    bool jugadorLlego;

    // Pantalla que tapa todo (blanca o negra) y el texto del epílogo encima
    Image cortina;
    Text textoCentro;

    // ---------- 1. La luz ----------

    public void Empezar(Vector3 centro, Protagonista jugador, PantallaFinal pantallaFinal)
    {
        centroLuz = centro;
        protagonista = jugador;
        if (pantallaFinal != null) pantallaFinal.TerminarJuego(); // ya no se puede pausar ni perder
        StartCoroutine(AbrirLuz());
    }

    IEnumerator AbrirLuz()
    {
        CrearHaz();
        protagonista.MostrarMensaje("Una luz cae desde arriba...");

        // El haz se ensancha y las luces suben de a poco
        for (float t = 0f; t < 2.5f; t += Time.deltaTime)
        {
            float avance = t / 2.5f;
            haz.localScale = new Vector3(2.6f * avance, 30f, 2.6f * avance);
            luzArriba.intensity = 6f * avance;
            luzAbajo.intensity = 3f * avance;
            yield return null;
        }
        protagonista.MostrarMensaje("Entra en la luz");

        // Espera a que el jugador llegue al centro de la luz
        while (!jugadorLlego)
        {
            Vector3 distancia = protagonista.transform.position - centroLuz;
            distancia.y = 0f;
            if (distancia.magnitude <= radioLuz) jugadorLlego = true;

            // La luz "respira" despacio para llamar la atención
            luzAbajo.intensity = 3f + Mathf.Sin(Time.time * 2f) * 0.6f;
            yield return null;
        }

        StartCoroutine(Terminar());
    }

    void CrearHaz()
    {
        // Un cilindro largo y transparente que atraviesa el techo
        GameObject cilindro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cilindro.name = "Haz_De_Luz";
        Destroy(cilindro.GetComponent<Collider>()); // no choca con nada
        cilindro.transform.SetParent(transform, true);
        cilindro.transform.position = centroLuz + Vector3.up * 15f;
        cilindro.transform.localScale = new Vector3(0f, 30f, 0f);
        Material material = Resources.Load<Material>("Final/HazDeLuz");
        Renderer render = cilindro.GetComponent<Renderer>();
        if (material != null) render.sharedMaterial = material;
        render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        haz = cilindro.transform;

        // Un foco desde arriba y una luz cálida en el piso
        luzArriba = CrearLuz("Luz_Final_Arriba", LightType.Spot, centroLuz + Vector3.up * 5.5f, 14f);
        luzArriba.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // apunta hacia abajo
        luzArriba.spotAngle = 55f;
        luzAbajo = CrearLuz("Luz_Final_Abajo", LightType.Point, centroLuz + Vector3.up * 1.2f, 9f);
    }

    Light CrearLuz(string nombre, LightType tipo, Vector3 posicion, float alcance)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(transform, true);
        objeto.transform.position = posicion;
        Light luz = objeto.AddComponent<Light>();
        luz.type = tipo;
        luz.color = new Color(1f, 0.92f, 0.78f);
        luz.range = alcance;
        luz.intensity = 0f;
        luz.shadows = LightShadows.None;
        return luz;
    }

    // ---------- 2 y 3. Blanco, negro y epílogo ----------

    IEnumerator Terminar()
    {
        protagonista.enabled = false; // ya no se mueve
        MusicaFondo.EnCombate = false;
        CrearCortina();

        // Se pone blanca mientras la luz se hace más fuerte
        for (float t = 0f; t < 2.5f; t += Time.deltaTime)
        {
            float avance = t / 2.5f;
            cortina.color = new Color(1f, 1f, 1f, avance);
            luzArriba.intensity = 6f + 20f * avance;
            yield return null;
        }
        cortina.color = Color.white;
        yield return new WaitForSeconds(0.8f);

        // De blanco a negro
        for (float t = 0f; t < 1.5f; t += Time.deltaTime)
        {
            cortina.color = Color.Lerp(Color.white, Color.black, t / 1.5f);
            yield return null;
        }
        cortina.color = Color.black;

        // El epílogo, una línea a la vez
        textoCentro.fontSize = 56;
        foreach (string linea in epilogo)
            yield return MostrarTexto(linea, new Color(0.8f, 0.78f, 0.75f), 2.6f);

        // El título
        textoCentro.fontSize = 110;
        yield return MostrarTexto("WHERE THE LIGHT DIES", new Color(0.75f, 0.05f, 0.05f), 2.4f);

        yield return Creditos();
    }

    // Aparece, se queda un rato y se va
    IEnumerator MostrarTexto(string texto, Color color, float segundos)
    {
        textoCentro.text = texto;
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            textoCentro.color = new Color(color.r, color.g, color.b, t);
            yield return null;
        }
        textoCentro.color = color;
        yield return new WaitForSeconds(segundos);
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            textoCentro.color = new Color(color.r, color.g, color.b, 1f - t / 0.8f);
            yield return null;
        }
        textoCentro.text = "";
        yield return new WaitForSeconds(0.4f);
    }

    // ---------- 4. Créditos ----------

    IEnumerator Creditos()
    {
        RectTransform rodillo = CrearCreditos();

        // Gotas de sangre por los costados (las mismas de cuando el jugador recibe daño)
        SangrePantalla sangre = gameObject.AddComponent<SangrePantalla>();
        sangre.seguirAlJugador = false;
        sangre.ordenDibujo = 350;
        sangre.duracionGota = 7f;
        sangre.maximoGotas = 30;
        yield return null; // espera a que la sangre termine de crearse (su Start)

        // Se quita la cortina negra: detrás está la cámara de los créditos
        cortina.color = new Color(0f, 0f, 0f, 0f);

        float recorrido = rodillo.GetComponent<Text>().preferredHeight + 3300f;
        float avance = 0f;
        float proximaGota = 0f;
        float tiempo = 0f;

        while (avance < recorrido)
        {
            avance += velocidadCreditos * Time.deltaTime;
            tiempo += Time.deltaTime;
            rodillo.anchoredPosition = new Vector2(0f, -550f + avance);

            if (tiempo >= proximaGota)
            {
                sangre.SoltarGotaCostado();
                proximaGota = tiempo + Random.Range(0.45f, 1.1f);
            }

            // Se pueden saltar (después de un par de segundos, para no saltarlos sin querer)
            if (tiempo > 2f && (Controles.Pausa() || Controles.Volver())) break;
            yield return null;
        }

        // Negro y al menú principal
        for (float t = 0f; t < 1.2f; t += Time.deltaTime)
        {
            cortina.color = new Color(0f, 0f, 0f, t / 1.2f);
            yield return null;
        }
        PantallaCarga.CargarEscena(escenaMenu);
    }

    // Una cámara aparte, lejos del nivel, que mira un lienzo inclinado:
    // así el texto se aleja y se achica al subir, como en las películas.
    RectTransform CrearCreditos()
    {
        Vector3 lugar = new Vector3(0f, 5000f, 0f); // lejos de todo, para que no se vea el nivel

        GameObject objetoCamara = new GameObject("Camara_Creditos");
        objetoCamara.transform.SetParent(transform, false);
        objetoCamara.transform.position = lugar;
        objetoCamara.transform.rotation = Quaternion.Euler(15f, 0f, 0f); // mira un poco hacia abajo
        Camera camara = objetoCamara.AddComponent<Camera>();
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = Color.black;
        camara.fieldOfView = 60f;
        camara.nearClipPlane = 0.1f;
        camara.farClipPlane = 300f;
        camara.depth = 50f;
        // Recién ahora se apaga la cámara del jugador (si se apaga antes, no queda ninguna cámara)
        if (Camera.main != null && Camera.main != camara) Camera.main.enabled = false;

        GameObject objetoLienzo = new GameObject("Lienzo_Creditos", typeof(Canvas), typeof(CanvasScaler));
        objetoLienzo.transform.SetParent(transform, false);
        Canvas lienzo = objetoLienzo.GetComponent<Canvas>();
        lienzo.renderMode = RenderMode.WorldSpace;
        lienzo.worldCamera = camara;
        objetoLienzo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f; // letras más nítidas

        RectTransform rectLienzo = objetoLienzo.GetComponent<RectTransform>();
        rectLienzo.sizeDelta = new Vector2(1000f, 3000f);
        rectLienzo.localScale = Vector3.one * 0.01f;          // 1000 unidades = 10 metros
        rectLienzo.position = lugar + new Vector3(0f, -3f, 9f);
        rectLienzo.rotation = Quaternion.Euler(62f, 0f, 0f);  // inclinado: la parte de arriba se aleja

        // El texto de los créditos (se mueve hacia "arriba" del lienzo, o sea, alejándose)
        GameObject objetoTexto = new GameObject("Rodillo", typeof(RectTransform), typeof(Text));
        objetoTexto.transform.SetParent(objetoLienzo.transform, false);
        RectTransform rodillo = objetoTexto.GetComponent<RectTransform>();
        rodillo.anchorMin = new Vector2(0.5f, 0.5f);
        rodillo.anchorMax = new Vector2(0.5f, 0.5f);
        rodillo.pivot = new Vector2(0.5f, 1f); // la primera línea arriba
        rodillo.sizeDelta = new Vector2(1000f, 100f);
        rodillo.anchoredPosition = new Vector2(0f, -550f); // parte justo debajo de la pantalla

        Text texto = objetoTexto.GetComponent<Text>();
        texto.font = FuenteJuego.Tenebrosa;
        texto.fontSize = 60;
        texto.alignment = TextAnchor.UpperCenter;
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.lineSpacing = 1.1f;
        texto.supportRichText = true;
        texto.color = new Color(0.85f, 0.82f, 0.78f);
        texto.text = TextoCreditos();

        // Arriba la pantalla se oscurece: el texto se pierde en la oscuridad al alejarse
        CrearSombraArriba();
        CrearAvisoSaltar();
        return rodillo;
    }

    string TextoCreditos()
    {
        string rojo = "<color=#B01010>";
        string fin = "</color>";
        string gris = "<color=#8A8580>";
        return
            "<size=110>" + rojo + "WHERE THE LIGHT DIES" + fin + "</size>\n\n\n" +
            "Un juego de\n<size=90>" + rojo + "GOTY DEVS" + fin + "</size>\n\n\n" +
            rojo + "Líder del proyecto" + fin + "\nBaltazar Rodríguez\n\n" +
            rojo + "Programador líder" + fin + "\nPablo Velásquez\n\n" +
            rojo + "Programador asistente y control de versiones" + fin + "\nGeancarlo Bisquett\n\n" +
            rojo + "Arte y sonido" + fin + "\nLuis Leyton\n\n" +
            rojo + "Viñetas de la introducción" + fin + "\nLuis Leyton\n\n\n" +
            rojo + "Programación Avanzada" + fin + "\nUniversidad Católica del Norte\n2026\n\n\n" +

            "<size=80>" + rojo + "RECURSOS DE TERCEROS" + fin + "</size>\n\n" +
            rojo + "Armas, brazos y sonidos de armas" + fin + "\nLow Poly Shooter Pack - Free Sample\nInfima Games\n" + gris + "Unity Asset Store" + fin + "\n\n" +
            rojo + "Jefe final" + fin + "\nCreep Horror Creature\n" + gris + "Unity Asset Store" + fin + "\n\n" +
            rojo + "Mutante" + fin + "\nMonster Mutant 7\n" + gris + "Unity Asset Store" + fin + "\n\n" +
            rojo + "Palanca" + fin + "\nCrowbar Free - Wrecking bar\n" + gris + "Unity Asset Store" + fin + "\n\n" +
            rojo + "Texturas" + fin + "\nambientCG\nConcrete031, Concrete034, Concrete035,\nPaintedPlaster017, Bricks076C, Metal046A,\nMetal046B, Rust007, Asphalt025C\n" + gris + "ambientcg.com - CC0" + fin + "\n\n" +
            rojo + "Modelos y texturas" + fin + "\nPoly Haven\nBarriles, estante, mesa, cajas,\nlámpara colgante, cajón de munición,\ncajonera, tablones y concreto agrietado\n" + gris + "polyhaven.com - CC0" + fin + "\n\n" +
            rojo + "Botiquín" + fin + "\nFirst Aid Kit 3D - GGBotNet\n" + gris + "OpenGameArt - CC0" + fin + "\n\n" +
            rojo + "Manchas de sangre" + fin + "\nBlood Splatter - ExileGL\n" + gris + "OpenGameArt - CC0" + fin + "\n\n" +
            rojo + "Fuente de los textos" + fin + "\nHelp Me - GGBotNet\n" + gris + "SIL Open Font License 1.1\ntildes y eñe agregadas por Goty Devs" + fin + "\n\n" +
            rojo + "Fuente Special Elite" + fin + "\nAstigmatic\n" + gris + "Google Fonts - Apache 2.0" + fin + "\n\n" +
            rojo + "Efectos de sonido y música" + fin + "\nPixabay\n" + gris + "pixabay.com - Licencia de contenido de Pixabay\nseleccionados y editados por Luis Leyton" + fin + "\n\n" +
            rojo + "Motor" + fin + "\nUnity 6\n\n\n\n" +

            "<size=100>" + rojo + "GRACIAS POR JUGAR" + fin + "</size>\n\n" +
            "Gracias a nuestros profesores y compañeros,\na quienes probaron el juego\ny a todos los autores que comparten su trabajo.\n\n" +
            "Gracias por llegar hasta la luz.";
    }

    // ---------- Objetos de pantalla ----------

    void CrearCortina()
    {
        GameObject objeto = new GameObject("Canvas_Final", typeof(Canvas), typeof(CanvasScaler));
        objeto.transform.SetParent(transform, false);
        Canvas canvas = objeto.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 360; // encima de las gotas de sangre
        CanvasScaler escalador = objeto.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        cortina = CrearPantallaCompleta("Cortina", objeto.transform).AddComponent<Image>();
        cortina.raycastTarget = false;
        cortina.color = new Color(1f, 1f, 1f, 0f);

        textoCentro = CrearPantallaCompleta("Epilogo", objeto.transform).AddComponent<Text>();
        textoCentro.raycastTarget = false;
        textoCentro.font = FuenteJuego.Tenebrosa;
        textoCentro.alignment = TextAnchor.MiddleCenter;
        textoCentro.horizontalOverflow = HorizontalWrapMode.Wrap;
        textoCentro.verticalOverflow = VerticalWrapMode.Overflow;
        textoCentro.text = "";
    }

    void CrearSombraArriba()
    {
        GameObject objeto = new GameObject("Canvas_Sombra", typeof(Canvas));
        objeto.transform.SetParent(transform, false);
        Canvas canvas = objeto.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 340; // debajo de las gotas

        RawImage sombra = CrearPantallaCompleta("Sombra", objeto.transform).AddComponent<RawImage>();
        sombra.raycastTarget = false;
        RectTransform rect = sombra.rectTransform;
        rect.anchorMin = new Vector2(0f, 0.5f); // la mitad de arriba de la pantalla
        rect.anchorMax = Vector2.one;

        // Degradado: transparente abajo y negro arriba
        Texture2D degradado = new Texture2D(1, 64, TextureFormat.RGBA32, false);
        degradado.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 64; y++)
        {
            float alfa = Mathf.Pow(y / 63f, 1.5f);
            degradado.SetPixel(0, y, new Color(0f, 0f, 0f, alfa));
        }
        degradado.Apply();
        sombra.texture = degradado;
    }

    void CrearAvisoSaltar()
    {
        Text aviso = CrearPantallaCompleta("Aviso_Saltar", cortina.transform.parent).AddComponent<Text>();
        aviso.raycastTarget = false;
        RectTransform rect = aviso.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0.4f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.offsetMin = new Vector2(40f, 30f);
        rect.offsetMax = new Vector2(0f, 80f);
        aviso.font = FuenteJuego.Tenebrosa;
        aviso.fontSize = 30;
        aviso.alignment = TextAnchor.LowerLeft;
        aviso.color = new Color(0.5f, 0.5f, 0.5f, 0.7f);
        aviso.text = Controles.UsandoMando ? "Options: saltar" : "Esc: saltar";
    }

    // Crea un objeto de interfaz que ocupa toda la pantalla (después se le agrega la imagen o el texto)
    GameObject CrearPantallaCompleta(string nombre, Transform padre)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform));
        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return objeto;
    }
}
