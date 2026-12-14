/*
 * ============================================================================
 * SCRIPT: GestorMultitud.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Actúa como coordinador central de todos los NPCs (estudiantes y docentes)
 *   presentes en el Módulo 236. Busca todos los componentes NPCModulo236 en la
 *   escena y, al recibir la orden de evacuación, los hace evacuar de manera
 *   simultánea.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Simulación de evacuación colectiva / comportamiento de multitud en
 *     respuesta a la alarma de incendio dentro del edificio universitario.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - NPCModulo236.cs: recopila todas las instancias de la escena e invoca su
 *     método IniciarEvacuacion() cuando comienza la emergencia.
 *   - GestorEmergencia.cs: invoca IniciarEvacuacionGeneral() a través de su
 *     evento al activarse la alarma (conectado por InstaladorFase3.cs).
 *   - InstaladorFase3.cs (Editor): crea este componente y lo enlaza con
 *     GestorEmergencia.
 * ============================================================================
 */

using UnityEngine;

/// <summary>
/// Coordina a todos los NPCModulo236 presentes en el edificio para iniciar la evacuación
/// simultáneamente cuando suena la alarma de GestorEmergencia.
/// </summary>
public class GestorMultitud : MonoBehaviour
{
    // Arreglo que almacena las referencias a todos los NPCs (estudiantes/docentes) encontrados en la escena.
    NPCModulo236[] todosLosNPCs;

    // Start se ejecuta una vez al iniciar la escena.
    // Pre-carga en memoria todos los NPCs presentes en el Módulo 236 para tenerlos listos cuando suene la alarma.
    void Start()
    {
        // Busca en toda la escena todos los objetos con el script NPCModulo236 sin ordenar (FindObjectsSortMode.None es más rápido).
        todosLosNPCs = Object.FindObjectsByType<NPCModulo236>(FindObjectsSortMode.None);
    }

    // Método público invocado por GestorEmergencia cuando se dispara la alarma de incendio.
    // Recorre todos los NPCs registrados y les ordena pasar de actividad normal a estado de evacuación (o desorientado).
    public void IniciarEvacuacionGeneral()
    {
        // Comprobación de seguridad: si el arreglo está vacío o aún no se cargó, vuelve a buscar los NPCs en la escena.
        if (todosLosNPCs == null || todosLosNPCs.Length == 0)
            todosLosNPCs = Object.FindObjectsByType<NPCModulo236>(FindObjectsSortMode.None);

        // Recorre cada NPC de la lista uno por uno.
        foreach (NPCModulo236 npc in todosLosNPCs)
        {
            // Verifica que el NPC no haya sido destruido antes de llamarlo y dispara su lógica de evacuación individual.
            if (npc != null)
                npc.IniciarEvacuacion();
        }

        // Muestra en consola cuántos personajes comenzaron la evacuación para verificación y depuración.
        Debug.Log($"[FICCT] Evacuación iniciada para {todosLosNPCs.Length} personas en el Módulo 236.");
    }
}
