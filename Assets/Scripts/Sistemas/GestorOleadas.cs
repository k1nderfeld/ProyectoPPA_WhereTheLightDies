using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Controla las oleadas de enemigos del nivel.
// Cada oleada crea más enemigos que la anterior en los puntos de aparición.
// Cuando se terminan todas las oleadas, la salida del nivel se abre.
// Se pone en un objeto vacío de la escena (por ejemplo "GestorOleadas").
public class GestorOleadas : MonoBehaviour
{
    [Header("Enemigos")]
    public GameObject[] prefabsEnemigos;      // tipos de enemigo que pueden aparecer (se elige uno al azar)
    public Transform[] puntosAparicion;       // objetos vacíos donde nacen los enemigos

    [Header("Oleadas")]
    public int cantidadOleadas = 3;
    public int enemigosPrimeraOleada = 3;
    public int enemigosExtraPorOleada = 2;    // cada oleada trae esta cantidad más
    public int maximoVivosALaVez = 8;         // para no llenar la pantalla (y cuidar el rendimiento)
    public float tiempoEntreEnemigos = 2f;    // segundos (aprox.) entre un enemigo y el siguiente
    public float descansoEntreOleadas = 5f;   // respiro para recoger munición
    public float distanciaMinimaJugador = 6f; // no aparecen pegados al jugador

    public Protagonista protagonista;
    public bool esperarActivacion = false;    // si es true, empieza cuando el jugador cruza una ZonaInicioOleadas
    public GameObject puertaAlTerminar;       // opcional: se quita (se abre el paso) al terminar las oleadas
    public string mensajeFinal = "El sótano está despejado. Busca la salida";

    [Header("Recompensa (por ejemplo, un arma nueva)")]
    public GameObject recompensa;             // objeto escondido que aparece al superar una oleada
    public int oleadaRecompensa = 3;          // al terminar esta oleada aparece
    public string mensajeRecompensa = "Algo cayó cerca...";

    bool activadas;
    bool detenidoPorMuerte;

    [Header("Aviso de oleada")]
    public AudioClip sonidoOleada;            // golpe grave al empezar cada oleada (opcional)

    public bool Terminado { get; private set; }
    public int OleadaActual { get; private set; }

    List<Enemigo> vivos = new List<Enemigo>();
    List<Enemigo> reserva = new List<Enemigo>();   // todos los creados, para reutilizar los muertos

    // En calidad Baja hay menos enemigos vivos a la vez (pero las oleadas traen los mismos en total)
    int LimiteVivos { get { return Ajustes.Calidad == 0 ? Mathf.Min(maximoVivosALaVez, 5) : maximoVivosALaVez; } }

    void Start()
    {
        if (protagonista == null) protagonista = FindAnyObjectByType<Protagonista>();
        if (!esperarActivacion)
            Activar();
    }

    void Update()
    {
        // Si el jugador murió, no aparecen más enemigos y la música vuelve a la calma
        if (activadas && !detenidoPorMuerte && protagonista != null && protagonista.EstaMuerto)
        {
            detenidoPorMuerte = true;
            StopAllCoroutines();
            MusicaFondo.EnCombate = false;
        }
    }

    // La usa el punto de guardado: al volver después de morir, esta sala ya estaba superada
    public void MarcarSuperada()
    {
        activadas = true;
        Terminado = true;
        if (recompensa != null) recompensa.SetActive(true);
        if (puertaAlTerminar != null) puertaAlTerminar.SetActive(false);
    }

    // Empieza las oleadas (lo llama ZonaInicioOleadas, o Start si no hay que esperar)
    public void Activar()
    {
        if (activadas) return;
        activadas = true;
        StartCoroutine(CicloDeOleadas());
    }

    public void Configurar(Transform[] puntos, int oleadas, int primeraOleada, int extraPorOleada, int maximoVivos)
    {
        StopAllCoroutines();
        puntosAparicion = puntos;
        cantidadOleadas = oleadas;
        enemigosPrimeraOleada = primeraOleada;
        enemigosExtraPorOleada = extraPorOleada;
        maximoVivosALaVez = maximoVivos;
        esperarActivacion = true;
        activadas = false;
        detenidoPorMuerte = false;
        puertaAlTerminar = null;
        recompensa = null;
        vivos.Clear();
        OleadaActual = 0;
        Terminado = cantidadOleadas <= 0;
        MusicaFondo.EnCombate = false;
    }

    IEnumerator CicloDeOleadas()
    {
        yield return new WaitForSeconds(3f); // un momento para ubicarse antes de la primera

        for (int oleada = 1; oleada <= cantidadOleadas; oleada++)
        {
            OleadaActual = oleada;
            MusicaFondo.EnCombate = true;
            AvisoOleada.Mostrar("OLEADA " + oleada, oleada == cantidadOleadas ? "la última" : oleada + " de " + cantidadOleadas, sonidoOleada);

            int total = enemigosPrimeraOleada + enemigosExtraPorOleada * (oleada - 1);
            int creados = 0;
            while (creados < total)
            {
                LimpiarMuertos();
                if (vivos.Count < LimiteVivos)
                {
                    CrearEnemigo();
                    creados++;
                }
                // Un poco de azar en la espera: así no llegan en fila, al mismo ritmo
                yield return new WaitForSeconds(tiempoEntreEnemigos * Random.Range(0.7f, 1.3f));
            }

            // Espera a que el jugador mate a todos los de esta oleada
            while (true)
            {
                LimpiarMuertos();
                if (vivos.Count == 0) break;
                yield return new WaitForSeconds(0.5f);
            }

            MusicaFondo.EnCombate = false;
            // Premio: aparece el arma nueva (y se avisa) en vez del mensaje normal
            bool hayPremio = recompensa != null && oleada == oleadaRecompensa;
            if (hayPremio)
            {
                recompensa.SetActive(true);
                protagonista.MostrarMensaje(mensajeRecompensa);
            }

            if (oleada < cantidadOleadas)
            {
                if (!hayPremio) protagonista.MostrarMensaje("Oleada superada");
                yield return new WaitForSeconds(descansoEntreOleadas);
            }
        }

        Terminado = true;
        protagonista.MostrarMensaje(mensajeFinal);
        if (puertaAlTerminar != null)
            puertaAlTerminar.SetActive(false); // se abre el paso a la siguiente sala
    }

    void CrearEnemigo()
    {
        Transform punto = ElegirPunto();
        GameObject prefab = prefabsEnemigos[Random.Range(0, prefabsEnemigos.Length)];

        // Primero intenta reutilizar uno de ese tipo que ya murió (está apagado)
        Enemigo enemigo = null;
        foreach (Enemigo guardado in reserva)
        {
            if (guardado != null && !guardado.gameObject.activeSelf && guardado.origen == prefab)
            {
                enemigo = guardado;
                enemigo.Reiniciar(punto.position, punto.rotation);
                break;
            }
        }

        // Si no hay ninguno libre, se crea uno nuevo (solo pasa las primeras veces)
        if (enemigo == null)
        {
            GameObject nuevo = Instantiate(prefab, punto.position, punto.rotation);
            enemigo = nuevo.GetComponent<Enemigo>();
            if (enemigo == null) return;
            enemigo.reciclable = true;
            enemigo.origen = prefab;
            reserva.Add(enemigo);
        }

        enemigo.Alertar(); // sale directo a buscar al jugador
        vivos.Add(enemigo);
    }

    // Elige un punto de aparición al azar que no esté demasiado cerca del jugador
    // Elige dónde nace el enemigo: lejos del jugador y, si se puede, fuera de su vista
    // (así no aparece "de la nada" frente a él)
    Transform ElegirPunto()
    {
        Transform camara = Camera.main != null ? Camera.main.transform : protagonista.transform;
        for (int intento = 0; intento < 15; intento++)
        {
            Transform punto = puntosAparicion[Random.Range(0, puntosAparicion.Length)];
            Vector3 haciaPunto = punto.position - protagonista.transform.position;
            bool lejos = haciaPunto.magnitude >= distanciaMinimaJugador;
            bool fueraDeVista = Vector3.Dot(camara.forward, haciaPunto.normalized) < 0.5f;
            if (lejos && (fueraDeVista || intento >= 10)) return punto; // los últimos intentos aceptan cualquiera lejano
        }
        return puntosAparicion[Random.Range(0, puntosAparicion.Length)];
    }

    // Saca de la lista a los enemigos que ya murieron
    void LimpiarMuertos()
    {
        for (int i = vivos.Count - 1; i >= 0; i--)
            if (vivos[i] == null || vivos[i].EstaMuerto)
                vivos.RemoveAt(i);
    }
}
