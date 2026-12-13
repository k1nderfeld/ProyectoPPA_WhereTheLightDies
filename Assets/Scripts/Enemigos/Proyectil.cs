using UnityEngine;

// Bola de energía que disparan los enemigos voladores.
// Avanza en línea recta; si toca al jugador le hace daño, si toca una pared desaparece.
// Es lenta a propósito: el jugador la puede esquivar.
public class Proyectil : MonoBehaviour
{
    public float velocidad = 12f;
    public float danio = 15f;
    public float vidaMaxima = 5f;       // segundos antes de desaparecer sola

    static Material materialProyectil;  // compartido por todos los proyectiles
    static System.Collections.Generic.List<GameObject> guardados = new System.Collections.Generic.List<GameObject>();
    bool reutilizable;                  // true si salió de Obtener (se apaga en vez de destruirse)

    // Entrega una bola lista para disparar: reutiliza una apagada o crea una nueva
    public static GameObject Obtener(Vector3 posicion, Quaternion giro)
    {
        for (int i = guardados.Count - 1; i >= 0; i--)
        {
            if (guardados[i] == null) { guardados.RemoveAt(i); continue; } // se borró al cambiar de escena
            if (!guardados[i].activeSelf)
            {
                guardados[i].transform.SetPositionAndRotation(posicion, giro);
                guardados[i].SetActive(true);
                return guardados[i];
            }
        }
        GameObject nueva = CrearEsfera(posicion, giro);
        nueva.GetComponent<Proyectil>().reutilizable = true;
        guardados.Add(nueva);
        return nueva;
    }

    // Crea un proyectil simple (esfera roja brillante) sin necesidad de un prefab
    public static GameObject CrearEsfera(Vector3 posicion, Quaternion giro)
    {
        GameObject bala = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bala.name = "Proyectil";
        bala.transform.SetPositionAndRotation(posicion, giro);
        bala.transform.localScale = Vector3.one * 0.3f;
        bala.GetComponent<Collider>().isTrigger = true;

        if (materialProyectil == null)
        {
            materialProyectil = new Material(bala.GetComponent<Renderer>().sharedMaterial);
            materialProyectil.color = new Color(1f, 0.2f, 0.05f);
            materialProyectil.EnableKeyword("_EMISSION");
            materialProyectil.SetColor("_EmissionColor", new Color(3f, 0.4f, 0.05f)); // brilla (bloom)
        }
        bala.GetComponent<Renderer>().sharedMaterial = materialProyectil;

        // Rigidbody cinemático: necesario para que el trigger detecte al jugador
        Rigidbody rb = bala.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        bala.AddComponent<Proyectil>();
        return bala;
    }

    void OnEnable()
    {
        Invoke(nameof(Terminar), vidaMaxima); // si no choca con nada, desaparece sola
    }

    void OnDisable()
    {
        CancelInvoke();
    }

    // Se apaga (para reutilizarla) o se destruye si no es reutilizable
    void Terminar()
    {
        if (reutilizable)
            gameObject.SetActive(false);
        else
            Destroy(gameObject);
    }

    void Update()
    {
        transform.position += transform.forward * velocidad * Time.deltaTime;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (otro.isTrigger) return;                              // zonas invisibles, otros proyectiles
        if (otro.GetComponentInParent<Enemigo>() != null) return; // no se daña a sí mismo ni a otros enemigos

        Protagonista protagonista = otro.GetComponent<Protagonista>();
        if (protagonista != null)
            protagonista.RecibirDanio(danio);

        Terminar(); // chocó con el jugador o con una pared
    }
}
