using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// El botón "Saltar" de la intro: se salta todas las viñetas y pasa directo al nivel.
// También se puede saltar con Escape.
[RequireComponent(typeof(Button))]
public class SaltarVinetas : MonoBehaviour
{
    [SerializeField] private SecuenciaVinetas secuencia;
    [SerializeField] private bool saltarConEscape = true;

    void Start()
    {
        if (secuencia == null) secuencia = FindAnyObjectByType<SecuenciaVinetas>(); // por si no se asignó
        GetComponent<Button>().onClick.AddListener(Saltar);
    }

    void Update()
    {
        if (saltarConEscape && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Saltar();
        // Con mando se salta con Options (start) o Círculo
        if (Gamepad.current != null && (Gamepad.current.startButton.wasPressedThisFrame || Gamepad.current.buttonEast.wasPressedThisFrame))
            Saltar();
    }

    void Saltar()
    {
        if (secuencia != null) secuencia.Saltar();
    }
}
