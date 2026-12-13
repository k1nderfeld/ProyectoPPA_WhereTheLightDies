using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

// Efectos del mando:
// - Vibración al disparar, al recibir un golpe y al matar.
// - En el DualSense (PS5), la barra de luz muestra la salud: roja tenue con salud llena,
//   y parpadea en rojo fuerte cuando queda poca. (Sigue sin haber HUD en pantalla.)
// No hay que ponerlo en la escena: se crea solo la primera vez que se pide una vibración.
public class EfectosMando : MonoBehaviour
{
    static EfectosMando instancia;

    float finVibracion;
    Protagonista protagonista;
    float proximaBusqueda;

    static EfectosMando Obtener()
    {
        if (instancia == null)
        {
            GameObject objeto = new GameObject("EfectosMando");
            instancia = objeto.AddComponent<EfectosMando>();
        }
        return instancia;
    }

    // Lo llama el Protagonista al empezar, para que la barra de luz funcione desde el inicio
    public static void Iniciar()
    {
        Obtener();
    }

    // fuerteIzq = motor grande (vibración grave), suaveDer = motor chico (vibración aguda), de 0 a 1
    public static void Vibrar(float fuerteIzq, float suaveDer, float segundos)
    {
        if (Gamepad.current == null) return;
        EfectosMando efectos = Obtener();
        Gamepad.current.SetMotorSpeeds(fuerteIzq, suaveDer);
        efectos.finVibracion = Time.unscaledTime + segundos;
    }

    void Update()
    {
        Gamepad mando = Gamepad.current;
        if (mando == null) return;

        // Corta la vibración cuando se acaba el tiempo, o si el juego está en pausa
        if (Time.unscaledTime > finVibracion || Time.timeScale == 0f)
            mando.SetMotorSpeeds(0f, 0f);

        // Barra de luz del DualSense según la salud
        DualSenseGamepadHID dualSense = mando as DualSenseGamepadHID;
        if (dualSense == null) return;

        // Buscar objetos es lento: se busca al protagonista como máximo una vez por segundo
        if (protagonista == null && Time.unscaledTime >= proximaBusqueda)
        {
            proximaBusqueda = Time.unscaledTime + 1f;
            protagonista = FindAnyObjectByType<Protagonista>();
        }
        if (protagonista == null) return;

        float salud = protagonista.SaludActual / protagonista.SaludMaxima;
        Color color = Color.Lerp(Color.red, new Color(0.25f, 0.02f, 0f), salud);
        if (salud < 0.35f && Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f)
            color = Color.black; // parpadeo: poca vida
        dualSense.SetLightBarColor(color);
    }

    // Al cerrar el juego o cambiar de escena, el mando deja de vibrar
    void OnDisable()
    {
        if (Gamepad.current != null) Gamepad.current.SetMotorSpeeds(0f, 0f);
    }
}
