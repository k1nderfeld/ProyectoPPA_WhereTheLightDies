using System.Collections.Generic;
using UnityEngine;

// Anima el cuerpo del enemigo volador (el ojo de carne) sin necesidad de un Animator:
// - Las membranas de los lados aletean.
// - Los tentáculos de abajo se mecen como si colgaran.
// - El iris brilla más fuerte justo antes de disparar (aviso para que el jugador se cubra).
// Busca sus partes por nombre: "Ala_Izq", "Ala_Der", "Tentaculo..." (y sus "Segmento"), "Iris" y "Luz_Ojo".
// Se agrega a la raíz del prefab EnemigoVolador.
public class AnimacionOjo : MonoBehaviour
{
    public float velocidadAleteo = 9f;
    public float anguloAleteo = 35f;
    public Color colorBrillo = new Color(1f, 0.15f, 0.05f);

    Transform alaIzq, alaDer;
    List<Transform> segmentos = new List<Transform>();
    Material materialIris;
    Light luzOjo;
    Enemigo enemigo;
    float desfase;       // cada ojo se mueve un poco distinto
    float carga;         // 0 = tranquilo, 1 = a punto de disparar

    void Start()
    {
        enemigo = GetComponent<Enemigo>();
        desfase = Random.Range(0f, 10f);
        alaIzq = transform.Find("Ala_Izq");
        alaDer = transform.Find("Ala_Der");

        foreach (Transform parte in GetComponentsInChildren<Transform>())
            if (parte.name.StartsWith("Segmento")) segmentos.Add(parte);

        Transform iris = transform.Find("Iris");
        if (iris != null) materialIris = iris.GetComponent<Renderer>().material; // copia propia de este ojo
        Transform luz = transform.Find("Luz_Ojo");
        if (luz != null) luzOjo = luz.GetComponent<Light>();
    }

    // La llama EnemigoVolador: avance de 0 a 1 mientras se prepara para disparar
    public void Cargando(float avance)
    {
        carga = Mathf.Clamp01(avance);
    }

    void Update()
    {
        bool muerto = enemigo != null && enemigo.EstaMuerto;
        if (luzOjo != null) luzOjo.enabled = !muerto;
        if (muerto) carga = 0f;

        float t = Time.time + desfase;

        // Aleteo (más lento si está muerto: cae sin fuerza)
        if (!muerto)
        {
            float angulo = Mathf.Sin(t * velocidadAleteo) * anguloAleteo;
            if (alaIzq != null) alaIzq.localRotation = Quaternion.Euler(0f, 0f, -angulo);
            if (alaDer != null) alaDer.localRotation = Quaternion.Euler(0f, 0f, angulo);
        }

        // Tentáculos: cada segmento se dobla un poco, con retraso respecto del anterior (parece una ola)
        for (int i = 0; i < segmentos.Count; i++)
        {
            float doblez = Mathf.Sin(t * 3f + i * 0.7f) * 14f;
            segmentos[i].localRotation = Quaternion.Euler(doblez, 0f, doblez * 0.5f);
        }

        // Iris: brillo suave siempre (se ve en la oscuridad) y fuerte al cargar el disparo
        float brillo = 0.4f + carga * carga * 4f;
        if (materialIris != null) materialIris.SetColor("_EmissionColor", colorBrillo * brillo);
        if (luzOjo != null) luzOjo.intensity = 0.5f + carga * 2.5f;
    }
}
