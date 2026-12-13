using UnityEngine;

// Cada gota de sangre se apaga sola después de un rato (la crea y la reutiliza Sangre.cs)
public class GotaSangre : MonoBehaviour
{
    void OnEnable()
    {
        Invoke(nameof(Apagar), Random.Range(1.5f, 3f));
    }

    void Apagar()
    {
        gameObject.SetActive(false); // queda guardada para la próxima salpicadura
    }
}
