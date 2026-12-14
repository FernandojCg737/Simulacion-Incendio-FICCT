/*
 * ============================================================================
 * SCRIPT: MirarCamara.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Implementa el efecto gráfico "Billboard" (cartel que siempre mira a cámara)
 *   para etiquetas 3D flotantes en el escenario, como los letreros sobre la
 *   cabeza de los NPCs desorientados o personas rescatables, asegurando que
 *   el texto sea siempre legible desde cualquier ángulo del jugador.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Claridad visual y legibilidad de indicadores 3D en espacio de mundo
 *     (World Space) durante la navegación en primera persona.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - Camera.main (Cámara del jugador): toma su vector de orientación forward.
 *   - NPCModulo236.cs y PersonaRescatable.cs: se adjunta a sus etiquetas
 *     TextMeshPro flotantes.
 *   - InstaladorFase3.cs e InstaladorFase4.cs (Editor): añaden este componente
 *     automáticamente al construir las etiquetas flotantes en la escena.
 * ============================================================================
 */

using UnityEngine;

/// <summary>
/// Mantiene un cartel 3D flotante orientado hacia la cámara del jugador.
/// </summary>
public class MirarCamara : MonoBehaviour
{
    // Referencia cacheada a la cámara principal para evitar llamar a Camera.main en cada frame innecesariamente.
    Camera cam;

    // LateUpdate se ejecuta después de todos los Update() del frame (incluido el giro de cámara del jugador).
    // Esto garantiza que la orientación del cartel se sincronice sin vibración ni retraso de un frame.
    void LateUpdate()
    {
        // Si aún no tiene referencia a la cámara, busca la cámara etiquetada como "MainCamera".
        if (cam == null) cam = Camera.main;
        // Si todavía no existe cámara principal en la escena, sale sin hacer nada para evitar errores.
        if (cam == null) return;
        // Iguala el vector frontal (eje Z) del cartel con el de la cámara para mantenerlo paralelo al plano de visión y siempre legible.
        transform.forward = cam.transform.forward;
    }
}
