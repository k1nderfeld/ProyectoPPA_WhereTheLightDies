using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Dirige la intro en viñetas: con cada clic (o Espacio / Enter / flecha derecha) la cámara pasa a la siguiente viñeta y esta aparece con sus adornos y sonidos.
// Al terminar la última (o al pulsar "Saltar") hace un fundido a negro y carga el nivel.

public class SecuenciaVinetas : MonoBehaviour
{
    [Header("Viñetas (en el orden en que se muestran)")]
    [SerializeField] private Vineta[] vinetas = new Vineta[0];
    [SerializeField] private CamaraVinetas camara;
    [Range(0f, 1f)]
    [SerializeField] private float opacidadPendientes = 0f;  // las que aún no salen: 0 = ocultas, 0.15 = se adivinan

    [Header("Escena siguiente")]
    [SerializeField] private string escenaSiguiente = "Sotano_Jugable";
    [SerializeField] private bool precargar = true;          // carga el nivel mientras se ven las viñetas

    [Header("Audio")]
    [SerializeField] private AudioSource efectos;            // por aquí suenan las viñetas y adornos
    [SerializeField] private AudioSource musica;             // música de fondo

    [Header("Interfaz")]
    [SerializeField] private CanvasGroup fundido;            // pantalla negra para entrar y salir
    [SerializeField] private float duracionFundido = 1f;
    [SerializeField] private GameObject avisoContinuar;      // "Clic para continuar"

    [Header("Imagen")]
    [SerializeField] private bool resolucionCompleta = true;  // sin borrosidad aunque la calidad sea Media o Baja

    int indice = -1;          // viñeta actual (-1 = todavía ninguna)
    bool cambiando;           // true mientras la cámara va de una viñeta a otra o hay un fundido
    bool terminando;          // true cuando ya se está yendo al nivel
    float esperaAutomatica;   // tiempo acumulado para las viñetas que avanzan solas
    float volumenMusica;      // volumen de la música ya multiplicado por las opciones
    AsyncOperation carga;     // la carga del nivel en segundo plano (si "precargar" está marcado)

    // Textos que cambian según se juegue con teclado o con mando
    Text textoSaltar;         // el del botón "Saltar"
    Text textoContinuar;      // el de "Clic para continuar"
    string saltarTeclado;     // lo que decían al empezar (lo que puso el que armó la escena)
    string continuarTeclado;

    void Start()
    {
        // Igual que en el menú: el cursor se ve y el tiempo corre normal.
        // Al entrar al nivel, CamaraJugador lo vuelve a ocultar.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        // Volúmenes guardados en las opciones
        AudioListener.volume = Ajustes.VolumenGeneral;
        if (efectos != null) efectos.volume = Ajustes.VolumenEfectos;
        if (musica != null)
        {
            volumenMusica = musica.volume * Ajustes.VolumenMusica;  // el volumen del AudioSource se toma como base
            musica.volume = volumenMusica;
            if (musica.clip != null && !musica.isPlaying) musica.Play();
        }

        if (resolucionCompleta) PonerResolucionCompleta();

        // Todas las viñetas parten escondidas
        foreach (Vineta vineta in vinetas)
            if (vineta != null) vineta.Ocultar(opacidadPendientes);
        if (avisoContinuar != null) avisoContinuar.SetActive(false);

        if (precargar) EmpezarPrecarga();

        // La navegación de menús con mando (SeleccionConMando) elegía sola el botón "Saltar"
        // y la X lo apretaba: aquí no hay menú, así que se apaga. La X solo pasa viñetas.
        SeleccionConMando seleccion = FindAnyObjectByType<SeleccionConMando>();
        if (seleccion != null) seleccion.enabled = false;

        // Busca los textos para cambiarlos si se juega con mando (no hace falta tocar la escena)
        GameObject botonSaltar = GameObject.Find("Boton_Saltar");
        if (botonSaltar != null)
        {
            // Que el botón no se pueda elegir con el mando (con el mouse se sigue pudiendo hacer clic)
            Button boton = botonSaltar.GetComponent<Button>();
            if (boton != null)
            {
                Navigation sinNavegacion = new Navigation();
                sinNavegacion.mode = Navigation.Mode.None;
                boton.navigation = sinNavegacion;
            }
        }
        if (botonSaltar != null) textoSaltar = botonSaltar.GetComponentInChildren<Text>();
        if (textoSaltar != null)
        {
            saltarTeclado = textoSaltar.text;
            // "Triángulo: saltar" es más largo: la letra se achica sola si no cabe en el botón
            textoSaltar.resizeTextForBestFit = true;
            textoSaltar.resizeTextMinSize = 14;
            textoSaltar.resizeTextMaxSize = textoSaltar.fontSize;
        }
        if (avisoContinuar != null) textoContinuar = avisoContinuar.GetComponentInChildren<Text>(true);
        if (textoContinuar != null) continuarTeclado = textoContinuar.text;

        StartCoroutine(Empezar());
    }

    // Con mando: X pasa las viñetas y Triángulo salta todo.
    // El botón "Saltar" no debe quedar seleccionado: si lo está, la X del mando lo "aprieta"
    // y se salta la escena entera. Con el mouse se sigue pudiendo hacer clic en él.
    void RevisarMando()
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            EventSystem.current.SetSelectedGameObject(null);

        Controles.DetectarDispositivo();
        if (textoSaltar != null) textoSaltar.text = Controles.UsandoMando ? "Triángulo: saltar  »" : saltarTeclado;
        if (textoContinuar != null) textoContinuar.text = Controles.UsandoMando ? "X para continuar" : continuarTeclado;
    }

    void Update()
    {
        RevisarMando();
        if (terminando) return;
        if (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame)
        {
            Saltar(); // Triángulo
            return;
        }
        if (cambiando || indice < 0) return;

        Vineta actual = vinetas[indice];
        if (avisoContinuar != null) avisoContinuar.SetActive(!actual.Animando);

        if (actual.AvanzarSola && !actual.Animando)
        {
            esperaAutomatica += Time.deltaTime;
            if (esperaAutomatica >= actual.EsperaParaAvanzar)
            {
                Avanzar();
                return;
            }
        }

        if (PidioAvanzar()) Avanzar();
    }

    // Lo llama el botón "Saltar", se va directo al nivel.
    public void Saltar()
    {
        Terminar();
    }

    // Primer clic sobre una viñeta que se está animando: la completa al instante.
    // Si ya terminó: pasa a la siguiente o, si era la última, se va al nivel.
    void Avanzar()
    {
        Vineta actual = vinetas[indice];
        if (actual.Animando)
        {
            actual.Completar();
            return;
        }

        if (indice >= vinetas.Length - 1) Terminar();
        else StartCoroutine(PasarA(indice + 1));
    }

    // Clic izquierdo o Espacio, Enter o flecha derecha. Con mando: X (abajo) o cruceta a la derecha.
    // (Triángulo salta todas las viñetas: eso se revisa en Update.)
    bool PidioAvanzar()
    {
        bool clic = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !SobreInterfaz();
        bool tecla = Keyboard.current != null &&
                     (Keyboard.current.spaceKey.wasPressedThisFrame ||
                      Keyboard.current.enterKey.wasPressedThisFrame ||
                      Keyboard.current.rightArrowKey.wasPressedThisFrame);
        bool mando = Gamepad.current != null &&
                     (Gamepad.current.buttonSouth.wasPressedThisFrame ||
                      Gamepad.current.dpad.right.wasPressedThisFrame);
        return clic || tecla || mando;
    }

    // True si el mouse está encima de algo de la interfaz (el botón Saltar), para no avanzar al pulsarlo.
    bool SobreInterfaz()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    // Al abrir la escena pone la cámara en la primera viñeta, aclara la pantalla y la muestra.
    IEnumerator Empezar()
    {
        cambiando = true;
        if (vinetas.Length == 0)
        {
            Debug.LogWarning("SecuenciaVinetas no tiene viñetas: se pasa directo al nivel.", this);
            cambiando = false;
            Terminar();
            yield break;
        }

        camara.Colocar(vinetas[0]);
        indice = 0;
        yield return Fundir(1f, 0f);          // de negro a normal
        vinetas[0].Mostrar(efectos);
        cambiando = false;
    }

    // Mueve la cámara a la viñeta "nueva" y, al llegar, la hace aparecer.
    IEnumerator PasarA(int nueva)
    {
        cambiando = true;
        if (avisoContinuar != null) avisoContinuar.SetActive(false);
        indice = nueva;
        esperaAutomatica = 0f;

        yield return camara.IrA(vinetas[nueva]);   // la anterior queda donde estaba, fuera de cuadro
        vinetas[nueva].Mostrar(efectos);
        cambiando = false;
    }

    // Empieza la salida hacia el nivel.
    void Terminar()
    {
        if (terminando) return;
        terminando = true;
        StopAllCoroutines();   // corta la entrada o el movimiento de cámara que estuviera en curso
        StartCoroutine(IrAlNivel());
    }

    // Oscurece la pantalla y baja la música y después entra al nivel.
    IEnumerator IrAlNivel()
    {
        if (avisoContinuar != null) avisoContinuar.SetActive(false);
        yield return Fundir(fundido != null ? fundido.alpha : 0f, 1f, true);

        Ajustes.AplicarCalidad();   // devuelve la resolución que eligió el jugador en las opciones

        if (carga != null) carga.allowSceneActivation = true; 
        else SceneManager.LoadScene(escenaSiguiente);
    }

    // Empieza a cargar el nivel en segundo plano, sin mostrarlo todavía.
    void EmpezarPrecarga()
    {
        if (!Application.CanStreamedLevelBeLoaded(escenaSiguiente))
        {
            Debug.LogWarning("La escena \"" + escenaSiguiente + "\" no está en Build Settings: no se puede cargar.", this);
            return;
        }
        carga = SceneManager.LoadSceneAsync(escenaSiguiente);
        carga.allowSceneActivation = false;   // la deja lista al 90 % y espera a que la activemos
    }

    // Cambia la opacidad del fundido de un valor a otro en "duracionFundido" segundos.
    IEnumerator Fundir(float desde, float hasta, bool bajarMusica = false)
    {
        if (fundido == null) yield break;
        float tiempo = 0f;
        fundido.blocksRaycasts = true;
        while (tiempo < duracionFundido)
        {
            tiempo += Time.deltaTime;
            float t = tiempo / duracionFundido;
            fundido.alpha = Mathf.Lerp(desde, hasta, t);
            if (bajarMusica && musica != null) musica.volume = Mathf.Lerp(volumenMusica, 0f, t);
            yield return null;
        }
        fundido.alpha = hasta;
        fundido.blocksRaycasts = hasta > 0.5f; // si ya está transparente, no bloquea los clics
    }

    // Sube la resolución interna a 1.
    void PonerResolucionCompleta()
    {
        UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null) urp.renderScale = 1f;
    }

    // Por si se sale de la escena de otra forma.
    void OnDestroy()
    {
        if (resolucionCompleta) Ajustes.AplicarCalidad();
    }
}
