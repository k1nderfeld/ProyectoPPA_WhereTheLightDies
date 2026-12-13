using UnityEngine;

// Hace que un objeto tirado en el suelo (munición o botiquín que soltó un enemigo) desaparezca
// después de un rato. Los últimos segundos parpadea para avisar al jugador que se va a perder.
// Así no se acumulan objetos en el nivel (más liviano) y la munición no sobra.
// Lo agregan por código Municion.CrearCaja y Curacion.Crear.
public class DesaparecerConParpadeo : MonoBehaviour
{
    public float vida = 120f;          // segundos en el suelo
    public float avisoParpadeo = 5f;  // los últimos segundos parpadea

    float tiempo;
    Renderer[] partes;

    void Start()
    {
        partes = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        tiempo += Time.deltaTime;
        float quedan = vida - tiempo;

        if (quedan <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        // Parpadeo: se ve y no se ve, cada vez más rápido
        if (quedan < avisoParpadeo)
        {
            float velocidad = quedan < 2f ? 12f : 6f;
            bool visible = Mathf.Repeat(tiempo * velocidad, 1f) > 0.35f;
            foreach (Renderer parte in partes)
                if (parte != null) parte.enabled = visible;
        }
    }
}
