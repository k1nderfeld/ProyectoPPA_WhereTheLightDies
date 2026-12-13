using UnityEngine;

// Texto escrito en la pared (tutorial sin HUD).
// Está invisible y aparece de a poco, con un parpadeo, cuando el jugador se acerca.
// Se agrega a un objeto con TextMesh (texto 3D).
[RequireComponent(typeof(TextMesh))]
public class MensajePared : MonoBehaviour
{
    public float distanciaAparicion = 7f;   // a esta distancia empieza a verse
    public float velocidadAparicion = 1.5f; // qué tan rápido aparece
    [TextArea] public string textoMando;    // si se juega con mando, se muestra este (vacío = el mismo)

    TextMesh texto;
    string textoTeclado;
    Transform jugador;
    Color colorBase;
    float visible;                          // 0 = invisible, 1 = se ve completo
    Material material;                      // material que respeta las paredes

    void Start()
    {
        texto = GetComponent<TextMesh>();
        colorBase = texto.color;

        // El material normal de los textos 3D se dibuja encima de todo (atraviesa las paredes).
        // Este shader respeta la profundidad: si hay una pared delante, el texto queda tapado.
        Shader shader = Shader.Find("GotyDevs/TextoEnPared");
        if (shader != null)
        {
            material = new Material(shader);
            material.mainTexture = texto.font.material.mainTexture;
            GetComponent<MeshRenderer>().sharedMaterial = material;
            Font.textureRebuilt += AlCambiarTexturaFuente;
        }
        textoTeclado = texto.text;
        Protagonista protagonista = FindAnyObjectByType<Protagonista>();
        if (protagonista != null) jugador = protagonista.transform;
        Pintar(0f);
    }

    void Update()
    {
        if (jugador == null) return;

        // Una vez que apareció, se queda (sube hasta 1 y no vuelve a bajar)
        if (Vector3.Distance(jugador.position, transform.position) <= distanciaAparicion)
            visible = Mathf.MoveTowards(visible, 1f, velocidadAparicion * Time.deltaTime);

        // Con mando se muestran los botones del mando
        if (!string.IsNullOrEmpty(textoMando))
            texto.text = Controles.UsandoMando ? textoMando : textoTeclado;

        // Parpadeo: de vez en cuando el texto baja de golpe, como una luz que falla
        float parpadeo = Random.value < 0.03f ? 0.3f : 1f;
        Pintar(visible * parpadeo);
    }

    // La fuente arma su textura de letras a medida que se usan; si la rehace, se actualiza aquí
    void AlCambiarTexturaFuente(Font fuente)
    {
        if (material != null && fuente == texto.font)
            material.mainTexture = fuente.material.mainTexture;
    }

    void OnDestroy()
    {
        Font.textureRebuilt -= AlCambiarTexturaFuente;
    }

    void Pintar(float alfa)
    {
        texto.color = new Color(colorBase.r, colorBase.g, colorBase.b, alfa);
    }
}
