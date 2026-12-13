using System.Collections.Generic;
using UnityEngine;

// Efectos de sangre (sin HUD, todo se ve en el mundo):
// - Impacto: salpican unas gotas desde donde pegó la bala.
// - Muerte: un estallido grande y una mancha en el suelo.
// Las gotas son cubitos rojos con física que caen y desaparecen solos.
// Optimización: las gotas y los charcos se REUTILIZAN (no se crean ni se destruyen cada vez),
// así no se acumula basura en memoria y el juego no se traba cuando mueren muchos enemigos.
// Es "static": se llama desde cualquier script con Sangre.Impacto(...) sin poner nada en la escena.
public static class Sangre
{
    static Material materialSangre;                       // un solo material compartido (más liviano)
    static List<GameObject> gotas = new List<GameObject>();
    static List<GameObject> charcos = new List<GameObject>();
    static int siguienteCharco;                           // el más viejo, que se reutiliza
    static Material[] materialesCharco;                   // manchas con forma de salpicadura (carpeta Resources/Sangre)
    const int MaximoCharcos = 15;

    // Máximo de gotas a la vez: menos en calidad Baja
    static int MaximoGotas { get { return Ajustes.Calidad == 0 ? 40 : 120; } }

    // Salpicadura pequeña al acertar un disparo
    public static void Impacto(Vector3 punto, Vector3 normal)
    {
        Salpicar(punto, normal, 5, 3f);
    }

    // Estallido grande al morir un enemigo, más una mancha en el suelo
    public static void Muerte(Vector3 posicion)
    {
        Salpicar(posicion + Vector3.up * 1f, Vector3.up, 18, 5f);
        Mancha(posicion);
    }

    static void Salpicar(Vector3 punto, Vector3 normal, int cantidad, float fuerza)
    {
        for (int i = 0; i < cantidad; i++)
        {
            GameObject gota = GotaLibre();
            if (gota == null) return; // ya hay demasiadas en el aire

            gota.transform.position = punto + normal * 0.05f;
            gota.transform.localScale = Vector3.one * Random.Range(0.03f, 0.08f);
            gota.SetActive(true);

            // Sale disparada hacia afuera de la herida, con algo de azar
            Rigidbody rb = gota.GetComponent<Rigidbody>();
            Vector3 direccion = (normal + Random.insideUnitSphere * 0.8f).normalized;
            rb.linearVelocity = direccion * Random.Range(fuerza * 0.4f, fuerza);
            rb.angularVelocity = Random.insideUnitSphere * 5f;
        }
    }

    // Busca una gota apagada para reutilizarla; si no hay y todavía cabe, crea una nueva
    static GameObject GotaLibre()
    {
        for (int i = gotas.Count - 1; i >= 0; i--)
        {
            if (gotas[i] == null) { gotas.RemoveAt(i); continue; } // se borró al cambiar de escena
            if (!gotas[i].activeSelf) return gotas[i];
        }
        if (gotas.Count >= MaximoGotas) return null;

        GameObject gota = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gota.name = "Gota";
        gota.GetComponent<Renderer>().sharedMaterial = ObtenerMaterial(gota);
        gota.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Rigidbody rb = gota.AddComponent<Rigidbody>();
        rb.mass = 0.05f;
        gota.layer = 2; // "Ignore Raycast": las balas y la visión de los enemigos no chocan con las gotas
        gota.AddComponent<GotaSangre>();
        gota.SetActive(false);
        gotas.Add(gota);
        return gota;
    }

    // Charco oscuro en el suelo (un Quad acostado). Si ya hay 15, se mueve el más viejo.
    static void Mancha(Vector3 posicion)
    {
        RaycastHit suelo;
        if (!Physics.Raycast(posicion + Vector3.up * 0.5f, Vector3.down, out suelo, 3f, ~4, QueryTriggerInteraction.Ignore))
            return;

        charcos.RemoveAll(c => c == null);
        GameObject charco;
        if (charcos.Count < MaximoCharcos)
        {
            charco = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(charco.GetComponent<Collider>());
            charco.name = "Charco";
            charco.GetComponent<Renderer>().sharedMaterial = ObtenerMaterial(charco);
            charco.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            charcos.Add(charco);
        }
        else
        {
            siguienteCharco = siguienteCharco % charcos.Count;
            charco = charcos[siguienteCharco];
            siguienteCharco++;
        }

        // Cada charco usa una de las manchas al azar (si existen); si no, el cuadrado rojo de antes
        if (materialesCharco == null) materialesCharco = Resources.LoadAll<Material>("Sangre");
        if (materialesCharco.Length > 0)
            charco.GetComponent<Renderer>().sharedMaterial = materialesCharco[Random.Range(0, materialesCharco.Length)];

        charco.transform.position = suelo.point + suelo.normal * 0.01f;
        charco.transform.rotation = Quaternion.LookRotation(-suelo.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        charco.transform.localScale = Vector3.one * Random.Range(1.6f, 2.4f); // la mancha tiene bordes transparentes: se hace más grande
    }

    // Crea el material rojo oscuro la primera vez, copiando el material normal de Unity
    static Material ObtenerMaterial(GameObject ejemplo)
    {
        if (materialSangre == null)
        {
            materialSangre = new Material(ejemplo.GetComponent<Renderer>().sharedMaterial);
            materialSangre.color = new Color(0.35f, 0f, 0f);
        }
        return materialSangre;
    }
}
