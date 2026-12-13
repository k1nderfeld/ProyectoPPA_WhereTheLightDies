using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Navegación de los menús con mando (y flechas del teclado). Reemplaza la navegación automática
// de Unity, que se quedaba "pegada" en botones ocultos al cambiar de panel.
// - Si no hay nada elegido (o lo elegido se ocultó), elige el botón visible de más arriba.
// - Arriba/abajo: pasa al botón o slider de arriba/abajo.
// - Izquierda/derecha: en un slider cambia su valor; en un botón pasa al del lado.
// - X (o Enter) presiona el botón elegido (eso lo sigue haciendo el EventSystem de Unity).
// - Con el inventario abierto no hace nada: el inventario tiene su propia selección.
// Se agrega al objeto "EventSystem" de cada escena.
public class SeleccionConMando : MonoBehaviour
{
    void Start()
    {
        // Se apaga el "mover" automático de Unity para que no se mueva dos veces
        InputSystemUIInputModule modulo = GetComponent<InputSystemUIInputModule>();
        if (modulo != null) modulo.move = null;

        // Los botones tenían el mismo color "elegido" que "normal": con el mando no se veía
        // qué botón estaba elegido. Ahora el elegido se pinta igual que cuando pasa el mouse encima.
        foreach (Selectable opcion in FindObjectsByType<Selectable>(FindObjectsInactive.Include))
        {
            ColorBlock colores = opcion.colors;
            bool resaltaDistinto = Mathf.Abs(colores.highlightedColor.r - colores.normalColor.r) > 0.1f
                || Mathf.Abs(colores.highlightedColor.g - colores.normalColor.g) > 0.1f;
            colores.selectedColor = resaltaDistinto ? colores.highlightedColor : new Color(1f, 0.4f, 0.35f);
            opcion.colors = colores;
        }
    }

    void Update()
    {
        EventSystem sistema = EventSystem.current;
        if (sistema == null) return;

        // El inventario maneja su propia selección: aquí no se elige nada (así X no aprieta un slot)
        if (MenuInventario.EstaAbierto)
        {
            if (sistema.currentSelectedGameObject != null) sistema.SetSelectedGameObject(null);
            return;
        }

        Controles.DetectarDispositivo();   // en los menús también hay que saber si se usa el mando
        Vector2Int direccion = Controles.NavegarMenu(false);

        GameObject elegido = sistema.currentSelectedGameObject;
        if (elegido == null || !elegido.activeInHierarchy)
        {
            // Solo se elige algo solo si se está usando el mando o las flechas (con mouse no hace falta)
            if (Controles.UsandoMando || direccion != Vector2Int.zero)
                ElegirElDeMasArriba(sistema);
            return;
        }

        if (direccion == Vector2Int.zero) return;
        Selectable actual = elegido.GetComponent<Selectable>();
        if (actual == null) return;

        Selectable siguiente = null;
        if (direccion.y > 0) siguiente = actual.FindSelectableOnUp();
        else if (direccion.y < 0) siguiente = actual.FindSelectableOnDown();
        else
        {
            Dropdown lista = actual as Dropdown;
            if (lista != null)
            {
                // En una lista (por ejemplo la calidad) cambia a la opción de al lado
                lista.value = Mathf.Clamp(lista.value + direccion.x, 0, lista.options.Count - 1);
                return;
            }

            Slider slider = actual as Slider;
            if (slider != null)
            {
                // Un paso del 5% (o de 1 si el slider usa números enteros)
                float paso = slider.wholeNumbers ? 1f : (slider.maxValue - slider.minValue) * 0.05f;
                slider.value += paso * direccion.x;
                return;
            }
            siguiente = direccion.x > 0 ? actual.FindSelectableOnRight() : actual.FindSelectableOnLeft();
        }

        if (siguiente != null && siguiente.gameObject.activeInHierarchy && siguiente.IsInteractable())
            sistema.SetSelectedGameObject(siguiente.gameObject);
    }

    void ElegirElDeMasArriba(EventSystem sistema)
    {
        Selectable masArriba = null;
        foreach (Selectable opcion in Selectable.allSelectablesArray)
        {
            if (!opcion.IsInteractable() || !opcion.gameObject.activeInHierarchy) continue;
            if (masArriba == null || opcion.transform.position.y > masArriba.transform.position.y)
                masArriba = opcion;
        }
        if (masArriba != null)
            sistema.SetSelectedGameObject(masArriba.gameObject);
    }
}
