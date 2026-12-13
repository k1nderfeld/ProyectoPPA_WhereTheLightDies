using System.Collections;
using UnityEngine;

// Zona invisible (trigger) a la entrada de una sala: al cruzarla se guarda el progreso.
// Si el jugador muere después, al reintentar aparece aquí, con lo que tenía al entrar.
// Necesita un Collider marcado como "Is Trigger". El jugador aparece en la posición
// y mirando hacia donde mira este objeto (su eje Z azul).
public class ZonaGuardado : MonoBehaviour
{
    public GestorOleadas[] salasAnteriores;   // salas que ya se superaron antes de llegar aquí
    bool guardado;

    void Start()
    {
        // ¿Se reintentó desde aquí? Entonces el jugador vuelve a esta zona
        if (PuntoDeControl.HayGuardado && PuntoDeControl.Zona == name)
            StartCoroutine(Volver());
    }

    void OnTriggerEnter(Collider otro)
    {
        Protagonista protagonista = otro.GetComponent<Protagonista>();
        if (protagonista == null || guardado || protagonista.EstaMuerto) return;

        guardado = true;
        PuntoDeControl.Guardar(protagonista, name);
        protagonista.MostrarMensaje("Progreso guardado");
    }

    IEnumerator Volver()
    {
        guardado = true;   // no se vuelve a guardar al aparecer encima
        yield return null; // espera un cuadro: que las armas y el jugador terminen de prepararse

        Protagonista protagonista = FindAnyObjectByType<Protagonista>();
        if (protagonista == null) yield break;

        // Las salas anteriores quedan superadas (puertas abiertas, sin oleadas)
        foreach (GestorOleadas sala in salasAnteriores)
        {
            if (sala == null) continue;
            sala.MarcarSuperada();
            foreach (ZonaInicioOleadas zona in FindObjectsByType<ZonaInicioOleadas>())
                if (zona.oleadas == sala) Destroy(zona.gameObject);
        }

        // Mueve al jugador aquí (el CharacterController se apaga un momento para poder moverlo)
        CharacterController controlador = protagonista.GetComponent<CharacterController>();
        if (controlador != null) controlador.enabled = false;
        protagonista.transform.SetPositionAndRotation(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        if (controlador != null) controlador.enabled = true;

        PuntoDeControl.Cargar(protagonista);
        protagonista.MostrarMensaje("Volviste al último punto guardado");
    }
}
