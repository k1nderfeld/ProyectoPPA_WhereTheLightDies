using UnityEngine;

// La salida del sótano. Si el jugador entra cuando ya no quedan enemigos, gana el nivel.
// Si todavía quedan, se muestra un aviso en pantalla.
// Necesita un Collider marcado como "Is Trigger".
// Al empezar se arma la puerta por código contra el fondo del nicho: un marco de piedra y dos hojas
// de madera con herrajes de metal. Mientras quedan oleadas está cerrada; al terminarlas se abre sola
// y deja ver la oscuridad. El cubo original se esconde, pero su trigger sigue funcionando.
// Los materiales están en Recursos/Resources/Puerta (texturas de Poly Haven y AmbientCG del proyecto).
public class SalidaNivel : MonoBehaviour
{
    public PantallaFinal pantallaFinal;
    public GestorOleadas oleadas;   // si hay oleadas, la salida se abre al terminarlas
    public bool decorar = true;     // false: se ve el cubo de siempre

    [Header("Puerta decorada (en metros, desde el centro del cubo)")]
    public float fondo = 1.3f;          // dónde está la pared del fondo del nicho
    public float anchoPuerta = 1.5f;
    public float altoPuerta = 2.2f;
    public float anguloAbierta = 75f;

    Light luzPuerta;
    TextMesh letrero;
    Transform bisagraIzquierda;
    Transform bisagraDerecha;
    float apertura;                 // 0 = cerrada, 1 = abierta del todo

    void Start()
    {
        if (decorar) ArmarPuerta();
    }

    void Update()
    {
        if (luzPuerta == null) return;
        bool abierta = oleadas == null || oleadas.Terminado;

        // Las hojas se abren despacio (tardan 2 segundos)
        apertura = Mathf.MoveTowards(apertura, abierta ? 1f : 0f, Time.deltaTime / 2f);
        float angulo = Mathf.SmoothStep(0f, anguloAbierta, apertura);
        bisagraIzquierda.localRotation = Quaternion.Euler(0f, angulo, 0f);
        bisagraDerecha.localRotation = Quaternion.Euler(0f, -angulo, 0f);

        // Cerrada: luz roja que parpadea nerviosa. Abierta: más fuerte y "respira" despacio.
        float ruido = Mathf.PerlinNoise(Time.time * 6f, 0.3f);
        if (abierta)
        {
            luzPuerta.color = new Color(1f, 0.25f, 0.1f);
            luzPuerta.intensity = 1.8f + Mathf.Sin(Time.time * 2f) * 0.4f + ruido * 0.3f;
            letrero.text = "MÁS ABAJO";
        }
        else
        {
            luzPuerta.color = new Color(0.8f, 0.05f, 0.05f);
            luzPuerta.intensity = ruido < 0.35f ? 0.15f : 1.1f * ruido;
            letrero.text = "SOBREVIVE";
        }
    }

    // ---------- La puerta ----------

    void ArmarPuerta()
    {
        MeshRenderer cubo = GetComponent<MeshRenderer>();
        if (cubo == null) return;
        cubo.enabled = false; // el cubo ya no se ve; el trigger sigue

        // Un objeto hijo que deshace la escala del cubo: así todo se mide en metros
        Transform puerta = new GameObject("Puerta_Decorada").transform;
        puerta.SetParent(transform, false);
        Vector3 escala = transform.lossyScale;
        puerta.localScale = new Vector3(1f / escala.x, 1f / escala.y, 1f / escala.z);

        float piso = -escala.y / 2f;    // altura del suelo (el centro del cubo es 0)
        float medio = anchoPuerta / 2f;

        Material madera = CargarMaterial("Puerta/PuertaMadera", new Color(0.3f, 0.2f, 0.14f));
        Material metal = CargarMaterial("Puerta/PuertaMetal", new Color(0.2f, 0.2f, 0.2f));
        Material piedra = CargarMaterial("Puerta/MarcoPiedra", new Color(0.3f, 0.28f, 0.27f));
        Material negro = CargarMaterial("", Color.black);

        // Lo que hay detrás: oscuridad
        Bloque("Oscuridad", puerta, new Vector3(0f, piso + altoPuerta / 2f, fondo - 0.02f), new Vector3(anchoPuerta, altoPuerta, 0.02f), negro);

        // Marco de piedra: dos jambas, el dintel y un escalón
        Bloque("Jamba_Izq", puerta, new Vector3(-medio - 0.17f, piso + (altoPuerta + 0.3f) / 2f, fondo - 0.15f), new Vector3(0.34f, altoPuerta + 0.3f, 0.3f), piedra);
        Bloque("Jamba_Der", puerta, new Vector3(medio + 0.17f, piso + (altoPuerta + 0.3f) / 2f, fondo - 0.15f), new Vector3(0.34f, altoPuerta + 0.3f, 0.3f), piedra);
        Bloque("Dintel", puerta, new Vector3(0f, piso + altoPuerta + 0.17f, fondo - 0.17f), new Vector3(anchoPuerta + 0.9f, 0.34f, 0.34f), piedra);
        Bloque("Escalon", puerta, new Vector3(0f, piso + 0.04f, fondo - 0.25f), new Vector3(anchoPuerta + 0.5f, 0.08f, 0.5f), piedra);

        // Las dos hojas de madera, cada una con su bisagra (el punto donde gira)
        bisagraIzquierda = Hoja("Izquierda", puerta, new Vector3(-medio, piso + 0.02f, fondo - 0.1f), 1f, madera, metal);
        bisagraDerecha = Hoja("Derecha", puerta, new Vector3(medio, piso + 0.02f, fondo - 0.1f), -1f, madera, metal);

        // Sangre en el suelo, saliendo de la puerta
        Material sangre = Resources.Load<Material>("Sangre/Charco_2");
        if (sangre != null)
        {
            GameObject charco = GameObject.CreatePrimitive(PrimitiveType.Quad);
            charco.name = "Sangre_Puerta";
            Destroy(charco.GetComponent<Collider>());
            charco.transform.SetParent(puerta, false);
            charco.transform.localPosition = new Vector3(0.2f, piso + 0.012f, fondo - 0.9f);
            charco.transform.localRotation = Quaternion.Euler(90f, 20f, 0f);
            charco.transform.localScale = new Vector3(1.3f, 1.6f, 1f);
            charco.GetComponent<MeshRenderer>().sharedMaterial = sangre;
        }

        // Luz roja delante de la puerta
        GameObject objetoLuz = new GameObject("Luz_Puerta");
        objetoLuz.transform.SetParent(puerta, false);
        objetoLuz.transform.localPosition = new Vector3(0f, piso + altoPuerta - 0.1f, fondo - 0.9f);
        luzPuerta = objetoLuz.AddComponent<Light>();
        luzPuerta.type = LightType.Point;
        luzPuerta.range = 4f;
        luzPuerta.shadows = LightShadows.None;

        // Letrero en el dintel, con la fuente de las paredes (aparece al acercarse, como los otros)
        GameObject objetoTexto = new GameObject("Letrero");
        objetoTexto.transform.SetParent(puerta, false);
        objetoTexto.transform.localPosition = new Vector3(0f, piso + altoPuerta + 0.17f, fondo - 0.35f);
        letrero = objetoTexto.AddComponent<TextMesh>();
        letrero.font = FuenteJuego.Tenebrosa;
        objetoTexto.GetComponent<MeshRenderer>().sharedMaterial = letrero.font.material;
        letrero.fontSize = 64;
        letrero.characterSize = 0.035f;
        letrero.anchor = TextAnchor.MiddleCenter;
        letrero.alignment = TextAlignment.Center;
        letrero.color = new Color(0.75f, 0.06f, 0.06f);
        letrero.text = "SOBREVIVE";
        objetoTexto.AddComponent<MensajePared>(); // no se ve a través de las paredes y parpadea
    }

    // Una hoja de la puerta: tablones, dos franjas de metal, clavos y una argolla.
    // lado = 1 para la izquierda (crece hacia la derecha), -1 para la derecha.
    Transform Hoja(string nombre, Transform padre, Vector3 posicionBisagra, float lado, Material madera, Material metal)
    {
        Transform bisagra = new GameObject("Bisagra_" + nombre).transform;
        bisagra.SetParent(padre, false);
        bisagra.localPosition = posicionBisagra;

        float ancho = anchoPuerta / 2f - 0.01f;
        float centro = lado * ancho / 2f;
        Bloque("Hoja_" + nombre, bisagra, new Vector3(centro, altoPuerta / 2f, 0f), new Vector3(ancho, altoPuerta - 0.04f, 0.07f), madera);
        Bloque("Franja_Abajo", bisagra, new Vector3(centro, 0.45f, -0.045f), new Vector3(ancho, 0.1f, 0.02f), metal);
        Bloque("Franja_Arriba", bisagra, new Vector3(centro, altoPuerta - 0.45f, -0.045f), new Vector3(ancho, 0.1f, 0.02f), metal);
        Bloque("Clavo_1", bisagra, new Vector3(centro - 0.2f, 0.45f, -0.06f), Vector3.one * 0.035f, metal);
        Bloque("Clavo_2", bisagra, new Vector3(centro + 0.2f, 0.45f, -0.06f), Vector3.one * 0.035f, metal);
        Bloque("Clavo_3", bisagra, new Vector3(centro - 0.2f, altoPuerta - 0.45f, -0.06f), Vector3.one * 0.035f, metal);
        Bloque("Clavo_4", bisagra, new Vector3(centro + 0.2f, altoPuerta - 0.45f, -0.06f), Vector3.one * 0.035f, metal);

        // Argolla cerca del borde que se junta con la otra hoja
        Transform argolla = Bloque("Argolla", bisagra, new Vector3(lado * (ancho - 0.12f), 1.05f, -0.07f), new Vector3(0.12f, 0.12f, 0.02f), metal);
        argolla.localRotation = Quaternion.Euler(0f, 0f, 45f);
        return bisagra;
    }

    // Carga un material de Resources; si no está (o no se pide uno), crea uno simple del color dado
    Material CargarMaterial(string ruta, Color color)
    {
        Material material = ruta != "" ? Resources.Load<Material>(ruta) : null;
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = color;
        return material;
    }

    // Un cubo sin choque (el trigger de la salida es el que importa)
    Transform Bloque(string nombre, Transform padre, Vector3 posicion, Vector3 tamano, Material material)
    {
        GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubo.name = nombre;
        Destroy(cubo.GetComponent<Collider>());
        cubo.transform.SetParent(padre, false);
        cubo.transform.localPosition = posicion;
        cubo.transform.localScale = tamano;
        cubo.GetComponent<MeshRenderer>().sharedMaterial = material;
        return cubo.transform;
    }

    void OnTriggerEnter(Collider otro)
    {
        Protagonista protagonista = otro.GetComponent<Protagonista>();
        if (protagonista == null) return; // solo cuenta el jugador

        if (oleadas != null && !oleadas.Terminado)
        {
            protagonista.MostrarMensaje("La salida está bloqueada. Sobrevive a las oleadas");
            return;
        }

        int enemigosVivos = 0;
        foreach (Enemigo enemigo in FindObjectsByType<Enemigo>())
            if (!enemigo.EstaMuerto) enemigosVivos++; // los que están cayendo muertos no cuentan
        if (enemigosVivos > 0)
        {
            protagonista.MostrarMensaje("Aún quedan " + enemigosVivos + " enemigos en el sótano");
            return;
        }

        NivelManager niveles = NivelManager.Instancia;
        if (niveles != null && niveles.HaySiguiente)
        {
            niveles.CargarSiguiente();
            return;
        }

        pantallaFinal.Ganar();
    }
}
