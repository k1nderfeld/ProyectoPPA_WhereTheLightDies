using UnityEngine;
using UnityEngine.InputSystem;

// Linterna pegada al arma/cámara. Se prende y apaga con F (o flecha arriba en el mando).
// Ilumina hacia donde mira el jugador, sin sombras (así no pesa en PC de gama baja).
// Se agrega al objeto "Jugador". Si no se asigna una luz, la crea sola en la cámara.
public class Linterna : MonoBehaviour
{
    public Light luz;                       // luz tipo Spot (puede quedar vacía)
    public float intensidad = 8f;
    public float alcance = 30f;
    public float angulo = 80f;
    public Color color = new Color(1f, 0.82f, 0.55f);  // amarillo cálido (como una linterna de pilas vieja)
    public AudioClip sonidoClic;            // opcional

    Light luzArma;   // luz muy suave pegada al arma, para ver el arma y la animación de recarga

    void Start()
    {
        if (luz == null) luz = CrearLuz();
        luzArma = CrearLuzArma();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;   // en pausa no se usa
        if (Controles.Linterna())
        {
            luz.enabled = !luz.enabled;
            luzArma.intensity = luz.enabled ? 0.9f : 0.35f; // sin linterna el arma se ve, pero apenas
            if (sonidoClic != null)
                AudioSource.PlayClipAtPoint(sonidoClic, transform.position, 0.5f * Ajustes.VolumenEfectos);
        }
    }

    // Crea la luz como hija de la cámara, delante del arma
    Light CrearLuz()
    {
        GameObject objeto = new GameObject("Linterna_Luz");
        objeto.transform.SetParent(Camera.main.transform, false);
        // Va un poco más adelante que la boca del arma: así alumbra el camino pero no el arma
        // (si estuviera pegada al arma la dejaría blanca)
        objeto.transform.localPosition = new Vector3(0.15f, -0.1f, 0.9f);

        Light nueva = objeto.AddComponent<Light>();
        nueva.type = LightType.Spot;
        nueva.intensity = intensidad;
        nueva.range = alcance;
        nueva.spotAngle = angulo;
        nueva.innerSpotAngle = angulo * 0.6f;  // borde suave
        nueva.color = color;
        nueva.shadows = LightShadows.None;
        return nueva;
    }

    // Luz puntual chica y cálida al lado del arma. Su alcance es tan corto (1 m) que solo ilumina
    // el arma y las manos, no el escenario. Así el arma no se pierde en la oscuridad.
    Light CrearLuzArma()
    {
        GameObject objeto = new GameObject("Luz_Arma");
        objeto.transform.SetParent(Camera.main.transform, false);
        objeto.transform.localPosition = new Vector3(0.05f, 0.1f, 0.15f);

        Light nueva = objeto.AddComponent<Light>();
        nueva.type = LightType.Point;
        nueva.range = 1f;
        nueva.intensity = luz.enabled ? 0.9f : 0.35f;
        nueva.color = color;
        nueva.shadows = LightShadows.None;
        return nueva;
    }
}
