using UnityEngine;

// La letra tenebrosa del juego: "Help Me" (de GGBotNet, licencia libre SIL OFL 1.1).
// Se le agregaron las tildes y la ñ, que no traía, para poder escribir en español.
// Los textos que se crean por código la piden aquí, así todo el juego usa la misma letra.
// (Los textos de las escenas ya la tienen puesta en el Inspector.)
public static class FuenteJuego
{
    static Font fuente;

    public static Font Tenebrosa
    {
        get
        {
            // Se carga una sola vez desde Recursos/Resources/Fuentes
            if (fuente == null) fuente = Resources.Load<Font>("Fuentes/HelpMe");
            // Por si alguien la borra: la letra normal de Unity, así el juego no se cae
            if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fuente;
        }
    }
}
