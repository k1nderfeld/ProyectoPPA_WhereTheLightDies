using System.Collections.Generic;
using UnityEngine;

// Guarda el progreso al pasar de sala o de nivel (punto de control).
// Si el jugador muere y aprieta "Reintentar", vuelve a la última sala guardada
// con las armas y la munición que tenía al entrar (y la salud llena).
// Los datos se guardan en variables "static": no se borran al recargar la escena,
// pero sí al empezar una partida nueva desde el menú.
public static class PuntoDeControl
{
    public static bool HayGuardado { get; private set; }
    public static string Zona { get; private set; }          // nombre de la ZonaGuardado donde aparece
    public static int Nivel { get; private set; }      // nivel donde se guardó al pasar de nivel (0 = ninguno)

    // Armas: nombre del objeto, balas cargadas y balas sueltas
    static List<string> armas = new List<string>();
    static List<int> balasCargadas = new List<int>();
    static List<int> balasSueltas = new List<int>();
    static string armaEnLaMano;
    static int cargadores;
    static int cartuchos;

    // Al apretar Play en Unity se borra lo guardado (si no, quedaría de la prueba anterior)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void AlIniciar()
    {
        Borrar();
    }

    public static void Borrar()
    {
        HayGuardado = false;
        Zona = null;
        Nivel = 0;
        armas.Clear();
        balasCargadas.Clear();
        balasSueltas.Clear();
        armaEnLaMano = null;
        cargadores = 0;
        cartuchos = 0;
    }

    // Copia lo que tiene el jugador en este momento
    public static void Guardar(Protagonista protagonista, string zona)
    {
        Borrar();
        HayGuardado = true;
        Zona = zona;

        Inventario inventario = protagonista.Inventario;
        for (int i = 0; i < inventario.CantidadSlots; i++)
        {
            Arma arma = inventario.ObtenerSlot(i).Arma;
            if (arma == null) continue;
            armas.Add(arma.name);
            balasCargadas.Add(arma.municionActual);
            balasSueltas.Add(arma.BalasSueltas);
        }
        if (protagonista.ArmaEquipada != null) armaEnLaMano = protagonista.ArmaEquipada.name;
        cargadores = inventario.ContarMunicion(TipoMunicion.Cargador);
        cartuchos = inventario.ContarMunicion(TipoMunicion.Cartucho);
    }

    public static void GuardarNivel(Protagonista protagonista, int nivel)
    {
        Guardar(protagonista, "Nivel_" + nivel);
        Nivel = nivel;
    }

    // Le devuelve al jugador lo guardado (se llama al cargar la escena)
    public static void Cargar(Protagonista protagonista)
    {
        Inventario inventario = protagonista.Inventario;
        Arma[] todas = Object.FindObjectsByType<Arma>(FindObjectsInactive.Include);

        for (int i = 0; i < armas.Count; i++)
        {
            foreach (Arma arma in todas)
            {
                if (arma.name != armas[i] || arma.EnLaMano) continue;
                arma.gameObject.SetActive(true);
                if (arma.Recoger(protagonista))
                {
                    arma.municionActual = balasCargadas[i];
                    arma.BalasSueltas = balasSueltas[i];
                }
                break;
            }
        }

        inventario.AgregarMunicion(TipoMunicion.Cargador, cargadores);
        inventario.AgregarMunicion(TipoMunicion.Cartucho, cartuchos);

        // Vuelve a tener en la mano el arma que tenía
        for (int i = 0; i < inventario.CantidadSlots; i++)
        {
            Arma arma = inventario.ObtenerSlot(i).Arma;
            if (arma != null && arma.name == armaEnLaMano) protagonista.EquiparArma(i);
        }
    }
}
