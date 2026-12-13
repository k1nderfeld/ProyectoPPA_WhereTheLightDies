using UnityEngine;

// Resplandor suave alrededor de un objeto que se puede recoger (armas en el suelo),
// para que el jugador lo note en la oscuridad. La luz "respira": sube y baja despacio.
// Cuando el arma ya está en la mano del jugador, el brillo se apaga.
// Se agrega al objeto del arma; la luz se crea sola.
public class BrilloRecogible : MonoBehaviour
{
    public Color color = new Color(1f, 0.85f, 0.55f);   // dorado cálido
    public float intensidad = 0.25f;  // muy suave: solo para notar que está ahí
    public float alcance = 0.8f;
    public float velocidadPulso = 1.8f;

    Light luz;
    Arma arma;

    void Start()
    {
        arma = GetComponent<Arma>();

        GameObject objeto = new GameObject("Brillo");
        objeto.transform.SetParent(transform, false);
        objeto.transform.localPosition = Vector3.up * 0.25f;
        luz = objeto.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.range = alcance;
        luz.shadows = LightShadows.None;   // sin sombras: casi no cuesta rendimiento
    }

    void Update()
    {
        // En la mano del jugador no brilla
        bool enElSuelo = (arma == null || !arma.EnLaMano) && GetComponentInParent<Protagonista>() == null;
        luz.enabled = enElSuelo;
        if (!enElSuelo) return;

        // Pulso suave entre 75% y 100% de la intensidad
        float pulso = 0.875f + 0.125f * Mathf.Sin(Time.time * velocidadPulso);
        luz.intensity = intensidad * pulso;
    }
}
