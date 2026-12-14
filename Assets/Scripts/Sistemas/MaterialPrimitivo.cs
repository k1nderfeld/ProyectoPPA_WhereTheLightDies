using UnityEngine;

// Los objetos creados por código con GameObject.CreatePrimitive (cubos, quads, esferas...)
// traen el material por defecto de Unity. En el editor se ve bien, pero en el juego exportado (.exe)
// ese material usa un shader que no existe en nuestro render (URP) y el objeto sale ROSADO.
// Uso: GameObject cubo = MaterialPrimitivo.Crear(PrimitiveType.Cube);
public static class MaterialPrimitivo
{
    static Material materialBase; // uno solo para todos (blanco, con el shader Lit de URP)

    public static GameObject Crear(PrimitiveType tipo)
    {
        GameObject objeto = GameObject.CreatePrimitive(tipo);
        if (materialBase == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null) materialBase = new Material(shader);
        }
        if (materialBase != null)
            objeto.GetComponent<Renderer>().sharedMaterial = materialBase;
        return objeto;
    }
}
