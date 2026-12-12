using System.Collections;
using UnityEngine;

// Mueve la cámara de la intro de una viñeta a otra con un movimiento suave.
[RequireComponent(typeof(Camera))]
public class CamaraVinetas : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float duracionMovimiento = 0.9f;  // segundos para ir de una viñeta a otra

    [SerializeField] private AnimationCurve curva = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);  // parte lento, acelera y frena al llegar

    // Lo revisa SecuenciaVinetas: mientras la cámara se mueve, los clics no hacen nada
    public bool EnMovimiento { get; private set; }

    Camera camara;
    float profundidad;   // la Z de la cámara no cambia nunca (las viñetas están todas en Z = 0)

    void Awake()
    {
        camara = GetComponent<Camera>();
        camara.orthographic = true;
        profundidad = transform.position.z;
    }

    // Pone la cámara de golpe sobre la primera viñeta.
    public void Colocar(Vineta vineta)
    {
        transform.position = PosicionPara(vineta);
        transform.rotation = RotacionPara(vineta);
        camara.orthographicSize = vineta.ZoomCamara;
    }

    // Lleva la cámara suavemente hasta la viñeta.
    public IEnumerator IrA(Vineta vineta)
    {
        EnMovimiento = true;

        // De dónde parte...
        Vector3 posicionInicial = transform.position;
        Quaternion rotacionInicial = transform.rotation;
        float zoomInicial = camara.orthographicSize;

        // ...y a dónde llega
        Vector3 posicionFinal = PosicionPara(vineta);
        Quaternion rotacionFinal = RotacionPara(vineta);
        float zoomFinal = vineta.ZoomCamara;

        float tiempo = 0f;
        while (tiempo < duracionMovimiento)
        {
            tiempo += Time.deltaTime;
            // La curva convierte el avance (0 a 1) en un movimiento suave
            float t = curva.Evaluate(Mathf.Clamp01(tiempo / duracionMovimiento));

            // "Unclamped" deja que la curva se pase un poquito del final si se le da esa forma (efecto rebote)
            transform.position = Vector3.LerpUnclamped(posicionInicial, posicionFinal, t);
            transform.rotation = Quaternion.SlerpUnclamped(rotacionInicial, rotacionFinal, t);
            camara.orthographicSize = Mathf.LerpUnclamped(zoomInicial, zoomFinal, t);
            yield return null;
        }

        Colocar(vineta); // asegura que quede exacto al terminar
        EnMovimiento = false;
    }

    // Posición del punto de cámara de la viñeta, pero con la Z de la cámara
    Vector3 PosicionPara(Vineta vineta)
    {
        Vector3 punto = vineta.PuntoCamara.position;
        return new Vector3(punto.x, punto.y, profundidad);
    }

    // Solo se usa el giro en Z del punto (inclinar la cámara); nunca se gira en X o Y
    Quaternion RotacionPara(Vineta vineta)
    {
        return Quaternion.Euler(0f, 0f, vineta.PuntoCamara.eulerAngles.z);
    }
}
