using UnityEngine;
using UnityEngine.InputSystem;

// Junta en un solo lugar los controles de teclado/mouse y del mando (PS5 DualSense u otro).
// Así cada script pregunta "¿quiere disparar?" sin importar con qué juega el jugador.
// Usa el Input System de Unity, que reconoce el DualSense por USB o Bluetooth.
//
//                Teclado / mouse        Mando PS5
//   Moverse      W A S D                stick izquierdo
//   Mirar        mouse                  stick derecho
//   Correr       Shift                  L3 (presionar el stick izquierdo)
//   Disparar     clic izquierdo         R2
//   Recargar     R                      Cuadrado (si no hay nada que recoger)
//   Recoger      E                      Cuadrado (si hay algo cerca)
//   Inventario   Tab                    Triángulo
//   Linterna     F                      flecha arriba
//   Cambiar arma rueda del mouse / 1-4    R1 (siguiente) / L1 (anterior)
//   Pausa        Escape                 Options
//   Volver       Escape                 Círculo
public static class Controles
{
    // Grados por segundo que gira la vista con el stick derecho a fondo (se multiplica por la sensibilidad)
    public const float VelocidadMiraMando = 190f;

    // Para el stick: lo que esté bajo este valor se ignora (los sticks nunca vuelven perfecto al centro)
    const float ZonaMuerta = 0.15f;

    static bool corriendoConMando;   // con L3 se activa y queda corriendo hasta soltar el stick
    static Vector2Int ultimaDireccion;     // para la navegación de menús
    static float proximaRepeticion;

    // true si lo último que tocó el jugador fue el mando (sirve para cambiar los textos del tutorial)
    public static bool UsandoMando { get; private set; }

    static Gamepad Mando { get { return Gamepad.current; } }
    static Keyboard Teclado { get { return Keyboard.current; } }
    static Mouse Raton { get { return Mouse.current; } }

    // Revisa qué usó el jugador por última vez. La llaman Movimiento() (en el juego) y SeleccionConMando (en los menús).
    public static void DetectarDispositivo()
    {
        if (Mando != null && (Mando.leftStick.ReadValue().magnitude > 0.3f || Mando.rightStick.ReadValue().magnitude > 0.3f
            || Mando.dpad.ReadValue().magnitude > 0.5f || Mando.buttonSouth.isPressed || Mando.buttonEast.isPressed
            || Mando.rightTrigger.isPressed || Mando.startButton.isPressed))
            UsandoMando = true;
        else if ((Teclado != null && Teclado.anyKey.isPressed) || (Raton != null && Raton.delta.ReadValue().sqrMagnitude > 4f))
            UsandoMando = false;
    }

    // ---------- Movimiento y vista ----------

    // Dirección de movimiento entre -1 y 1 en cada eje (x = lados, y = adelante)
    public static Vector2 Movimiento()
    {
        DetectarDispositivo();
        Vector2 entrada = Vector2.zero;

        if (Teclado != null)
        {
            if (Teclado.dKey.isPressed) entrada.x += 1f;
            if (Teclado.aKey.isPressed) entrada.x -= 1f;
            if (Teclado.wKey.isPressed) entrada.y += 1f;
            if (Teclado.sKey.isPressed) entrada.y -= 1f;
        }

        if (Mando != null)
        {
            Vector2 stick = Mando.leftStick.ReadValue();
            if (stick.magnitude > ZonaMuerta) entrada += stick;
        }

        // Para que ir en diagonal no sea más rápido que ir recto
        return Vector2.ClampMagnitude(entrada, 1f);
    }

    // Cuánto mover la vista en este cuadro, en grados (x = girar, y = mirar arriba/abajo)
    public static Vector2 Mirar(float gradosPorPixel)
    {
        Vector2 giro = Vector2.zero;
        if (Raton != null)
            giro += Raton.delta.ReadValue() * gradosPorPixel;

        if (Mando != null)
        {
            Vector2 stick = Mando.rightStick.ReadValue();
            if (stick.magnitude > ZonaMuerta)
            {
                // Curva: con el stick poco inclinado gira lento (para apuntar fino), a fondo gira rápido
                stick = stick.normalized * (stick.magnitude * stick.magnitude);
                giro += stick * VelocidadMiraMando * Time.deltaTime;
            }
        }
        return giro * Ajustes.Sensibilidad;
    }

    // Movimiento "bruto" de la vista (para la inercia del arma)
    public static Vector2 MovimientoVista()
    {
        Vector2 total = Raton != null ? Raton.delta.ReadValue() : Vector2.zero;
        if (Mando != null) total += Mando.rightStick.ReadValue() * 8f;
        return total;
    }

    // Shift mantenido, o L3 (queda corriendo hasta que el jugador suelte el stick)
    public static bool Correr()
    {
        if (Mando != null)
        {
            if (Mando.leftStickButton.wasPressedThisFrame) corriendoConMando = true;
            if (Mando.leftStick.ReadValue().magnitude < ZonaMuerta) corriendoConMando = false;
        }
        bool shift = Teclado != null && Teclado.leftShiftKey.isPressed;
        return shift || corriendoConMando;
    }

    // ---------- Acciones (true solo en el cuadro en que se aprieta) ----------

    public static bool Disparar()
    {
        return (Raton != null && Raton.leftButton.wasPressedThisFrame)
            || (Mando != null && Mando.rightTrigger.wasPressedThisFrame);
    }

    public static bool Recargar()
    {
        return (Teclado != null && Teclado.rKey.wasPressedThisFrame)
            || (Mando != null && Mando.buttonWest.wasPressedThisFrame);
    }

    public static bool Recoger()
    {
        return (Teclado != null && Teclado.eKey.wasPressedThisFrame)
            || (Mando != null && Mando.buttonWest.wasPressedThisFrame);
    }

    public static bool Inventario()
    {
        return (Teclado != null && Teclado.tabKey.wasPressedThisFrame)
            || (Mando != null && Mando.buttonNorth.wasPressedThisFrame);
    }

    public static bool Linterna()
    {
        return (Teclado != null && Teclado.fKey.wasPressedThisFrame)
            || (Mando != null && Mando.dpad.up.wasPressedThisFrame);
    }

    public static bool Pausa()
    {
        return (Teclado != null && Teclado.escapeKey.wasPressedThisFrame)
            || (Mando != null && Mando.startButton.wasPressedThisFrame);
    }

    // Volver atrás en un menú (Escape o Círculo)
    public static bool Volver()
    {
        return (Teclado != null && Teclado.escapeKey.wasPressedThisFrame)
            || (Mando != null && Mando.buttonEast.wasPressedThisFrame);
    }

    // ---------- Dentro del inventario ----------

    // Dirección para moverse en menús e inventario: cruceta, stick izquierdo o flechas (y W A S D si se pide).
    // Devuelve la dirección UNA vez al apretar; si se mantiene, se repite cada 0,12 s después de 0,4 s.
    // Usa tiempo real porque en los menús el juego está detenido (Time.timeScale = 0).
    public static Vector2Int NavegarMenu(bool conWASD)
    {
        Vector2 entrada = Vector2.zero;
        if (Mando != null)
        {
            entrada += Mando.dpad.ReadValue();
            Vector2 stick = Mando.leftStick.ReadValue();
            if (stick.magnitude > 0.5f) entrada += stick;
        }
        if (Teclado != null)
        {
            if (Teclado.rightArrowKey.isPressed || (conWASD && Teclado.dKey.isPressed)) entrada.x += 1f;
            if (Teclado.leftArrowKey.isPressed || (conWASD && Teclado.aKey.isPressed)) entrada.x -= 1f;
            if (Teclado.upArrowKey.isPressed || (conWASD && Teclado.wKey.isPressed)) entrada.y += 1f;
            if (Teclado.downArrowKey.isPressed || (conWASD && Teclado.sKey.isPressed)) entrada.y -= 1f;
        }

        // Solo una dirección a la vez: la más fuerte
        Vector2Int direccion = Vector2Int.zero;
        if (Mathf.Abs(entrada.x) > 0.5f && Mathf.Abs(entrada.x) >= Mathf.Abs(entrada.y)) direccion.x = entrada.x > 0 ? 1 : -1;
        else if (Mathf.Abs(entrada.y) > 0.5f) direccion.y = entrada.y > 0 ? 1 : -1;

        if (direccion == Vector2Int.zero)
        {
            ultimaDireccion = Vector2Int.zero;
            return Vector2Int.zero;
        }
        if (ultimaDireccion == new Vector2Int(9, 9)) return Vector2Int.zero; // recién abierto: esperando que suelte
        if (direccion != ultimaDireccion)
        {
            ultimaDireccion = direccion;
            proximaRepeticion = Time.unscaledTime + 0.4f;
            return direccion;
        }
        if (Time.unscaledTime >= proximaRepeticion)
        {
            proximaRepeticion = Time.unscaledTime + 0.12f;
            return direccion;
        }
        return Vector2Int.zero;
    }

    // Cambio rápido de arma sin abrir el inventario: +1 siguiente, -1 anterior, 0 nada
    public static int CambiarArma()
    {
        if (Mouse.current != null)
        {
            float rueda = Mouse.current.scroll.ReadValue().y;
            if (rueda > 0.1f) return -1;
            if (rueda < -0.1f) return 1;
        }
        if (Mando != null && Mando.rightShoulder.wasPressedThisFrame) return 1;
        if (Mando != null && Mando.leftShoulder.wasPressedThisFrame) return -1;
        return 0;
    }

    // Tecla 1, 2, 3 o 4: devuelve el número de slot (0 a 3), o -1 si no se apretó ninguna
    public static int TeclaSlot()
    {
        if (Teclado == null) return -1;
        if (Teclado.digit1Key.wasPressedThisFrame) return 0;
        if (Teclado.digit2Key.wasPressedThisFrame) return 1;
        if (Teclado.digit3Key.wasPressedThisFrame) return 2;
        if (Teclado.digit4Key.wasPressedThisFrame) return 3;
        return -1;
    }

    // Al abrir un menú: si el jugador ya tenía una dirección apretada (por ejemplo W al caminar),
    // no cuenta hasta que la suelte. Así la selección no salta sola.
    public static void ReiniciarNavegacion()
    {
        ultimaDireccion = new Vector2Int(9, 9);    // valor imposible: obliga a soltar primero
        proximaRepeticion = float.MaxValue;
    }

    public static bool InventarioEquipar()
    {
        // Enter, E o Espacio con teclado (la E es la tecla de "usar", la que muchos aprietan primero)
        return (Teclado != null && (Teclado.enterKey.wasPressedThisFrame || Teclado.eKey.wasPressedThisFrame || Teclado.spaceKey.wasPressedThisFrame))
            || (Mando != null && Mando.buttonSouth.wasPressedThisFrame);
    }

    public static bool InventarioBotar()
    {
        return (Teclado != null && Teclado.qKey.wasPressedThisFrame)
            || (Mando != null && Mando.buttonWest.wasPressedThisFrame);
    }

    // Cerrar el inventario: Tab / Triángulo (igual que abrir) o Círculo
    public static bool InventarioCerrar()
    {
        return Inventario() || (Mando != null && Mando.buttonEast.wasPressedThisFrame);
    }

    // Texto del botón para los avisos en pantalla (por ejemplo "E" o "CUADRADO")
    public static string BotonRecoger()
    {
        return UsandoMando ? "CUADRADO" : "E";
    }
}
