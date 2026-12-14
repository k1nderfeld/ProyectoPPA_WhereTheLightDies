using UnityEngine;

// Munición tirada en el nivel (una caja de cargadores o de cartuchos). Se recoge con E (RF-10).
// Usa Protagonista.RecogerMunicion, que guarda una unidad por vez en el inventario.
// Si no cabe todo, lo que sobra se queda en el suelo.
// Se agrega al objeto de la caja de munición.
public class Municion : MonoBehaviour, IRecogible
{
    public TipoMunicion tipo = TipoMunicion.Cargador;
    public int cantidad = 1;            // cuántos cargadores o cartuchos da

    public string Descripcion
    {
        get
        {
            string nombre = tipo == TipoMunicion.Cargador ? "cargadores" : "cartuchos";
            return "Recoger " + nombre + " (" + cantidad + ")";
        }
    }

    // Crea una caja de munición en el suelo (por ejemplo, al botarla del inventario)
    // desaparece = false: la caja se queda en el suelo (la munición que viene puesta en un nivel)
    public static void CrearCaja(TipoMunicion tipo, int cantidad, Vector3 posicion, bool desaparece = true)
    {
        // Si existe el prefab con el modelo real de la caja (carpeta Resources), se usa ese
        string nombrePrefab = tipo == TipoMunicion.Cargador ? "Municion/CajaCargadores" : "Municion/CajaCartuchos";
        GameObject prefab = Resources.Load<GameObject>(nombrePrefab);
        if (prefab != null)
        {
            GameObject real = Instantiate(prefab, posicion, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            real.GetComponent<Municion>().cantidad = cantidad;
            if (desaparece) real.AddComponent<DesaparecerConParpadeo>(); // si no se recoge, desaparece
            return;
        }

        // Si no, una caja simple de color (como antes)
        GameObject caja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        caja.name = tipo == TipoMunicion.Cargador ? "Cargadores" : "Cartuchos";
        caja.transform.position = posicion + Vector3.up * 0.06f;
        caja.transform.localScale = new Vector3(0.22f, 0.12f, 0.15f);
        caja.GetComponent<BoxCollider>().isTrigger = true; // no choca con el jugador

        // Verde para cargadores y rojo para cartuchos, igual que las cajas del nivel
        Color color = tipo == TipoMunicion.Cargador ? new Color(0.25f, 0.32f, 0.18f) : new Color(0.45f, 0.08f, 0.06f);
        caja.GetComponent<Renderer>().material.color = color;

        Municion municion = caja.AddComponent<Municion>();
        municion.tipo = tipo;
        municion.cantidad = cantidad;
        if (desaparece) caja.AddComponent<DesaparecerConParpadeo>(); // si no se recoge, desaparece
    }

    // ---------- Recoger automático al pasar por encima (sin apretar E) ----------
    // En la oscuridad cuesta ver las cajas: basta con caminar sobre ellas.
    // Si la caja aparece encima del jugador (por ejemplo, al botarla del inventario), no se recoge
    // hasta que el jugador se aleje y vuelva a pasar (si no, se recogería al instante).
    float nacimiento;
    bool bloqueada;

    void Start()
    {
        nacimiento = Time.time;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (otro.GetComponent<Protagonista>() == null) return;
        if (Time.time - nacimiento < 0.3f) bloqueada = true; // nació encima del jugador
        else RecogerSola(otro);
    }

    void OnTriggerStay(Collider otro)
    {
        if (!bloqueada) RecogerSola(otro); // por si se libera espacio en el inventario estando encima
    }

    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<Protagonista>() != null) bloqueada = false;
    }

    void RecogerSola(Collider otro)
    {
        Protagonista protagonista = otro.GetComponent<Protagonista>();
        if (protagonista == null || cantidad <= 0) return;
        int antes = cantidad;
        Recoger(protagonista);
        if (cantidad < antes)
        {
            int recogidos = antes - cantidad;
            string nombre;
            if (tipo == TipoMunicion.Cargador) nombre = recogidos > 1 ? " cargadores" : " cargador";
            else nombre = recogidos > 1 ? " cartuchos" : " cartucho";
            protagonista.MostrarMensaje("+" + recogidos + nombre);
            SonidosJugador sonidos = protagonista.GetComponent<SonidosJugador>();
            if (sonidos != null) sonidos.Recoger();
        }
    }

    public bool Recoger(Protagonista protagonista)
    {
        while (cantidad > 0 && protagonista.RecogerMunicion(tipo))
            cantidad--;

        if (cantidad == 0)
        {
            Destroy(gameObject); // se recogió todo
            return true;
        }
        return false; // quedó munición en el suelo porque no había espacio
    }
}
