/*
 * ============================================================================
 * SCRIPT: ExtintorRecogible.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Representa un extintor físico 3D ubicado en los pasillos o gabinetes del
 *   Módulo 236. Implementa la interfaz IInteractuable para que el jugador pueda
 *   apuntarle y pulsar [E], equipando o recargando al 100% su extintor en
 *   primera persona y ocultando el objeto recogido de la escena.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Interacción con objetos del entorno 3D mediante una interfaz polimórfica
 *     (IInteractuable) al presionar la tecla [E].
 *   - Recolección de equipamiento de emergencia (extintor de CO2) necesario
 *     para la misión de apagar focos de incendio pequeños.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - IInteractuable (interfaz): provee TextoInteraccion, PuedeInteractuar e
 *     Interactuar(GameObject) para el sistema genérico de interacción.
 *   - InteractorJugador.cs: detecta este objeto con Raycast, muestra el texto
 *     en pantalla, llama a Interactuar(...) al pulsar [E] y despliega el aviso
 *     confirmando que el extintor fue equipado.
 *   - ControladorExtintor.cs: recibe la llamada EquiparYRecargar() para activar
 *     el modelo en mano y poner la carga al 100%.
 * ============================================================================
 */

using UnityEngine;

/// <summary>
/// Extintor 3D colocado en pasillos/gabinetes del Módulo 236.
/// Al interactuar con la tecla E, equipa (o recarga) el extintor en primera persona del jugador.
/// </summary>
public class ExtintorRecogible : MonoBehaviour, IInteractuable
{
    // Nombre descriptivo mostrado en el mensaje de interacción del HUD.
    [SerializeField] string nombreExtintor = "Extintor CO2";
    // Define si el modelo 3D en la escena desaparece (SetActive(false)) después de ser recogido.
    [SerializeField] bool destruirAlRecoger = true;

    // Bandera interna para impedir recoger dos veces el mismo extintor.
    bool recogido;

    // Texto dinámico que lee InteractorJugador para indicar al usuario qué acción hará la tecla [E].
    public string TextoInteraccion => $"Recoger {nombreExtintor}";
    // Indica al sistema de interacción que solo se puede interactuar mientras no haya sido recogido.
    public bool PuedeInteractuar => !recogido;

    // ------------------------------------------------------------------------
    // Interactuar(): Implementación de IInteractuable llamada por InteractorJugador
    // cuando el jugador mira este extintor y presiona [E].
    // Busca el ControladorExtintor del jugador, lo equipa/recarga, avisa en el HUD
    // y desactiva este objeto 3D si corresponde.
    // ------------------------------------------------------------------------
    public void Interactuar(GameObject interactor)
    {
        // Protección: si ya fue recogido previamente, ignora cualquier nueva llamada.
        if (recogido) return;

        // Busca el componente ControladorExtintor dentro de la jerarquía hija del jugador que interactuó.
        ControladorExtintor ctrl = interactor.GetComponentInChildren<ControladorExtintor>();
        // Si no se encontró dentro del jugador, realiza una búsqueda de respaldo en toda la escena activa.
        if (ctrl == null)
            ctrl = Object.FindFirstObjectByType<ControladorExtintor>();

        // Si sigue sin existir ningún ControladorExtintor en la escena, avisa en consola y cancela.
        if (ctrl == null)
        {
            // Registra una advertencia en la consola de Unity para facilitar la depuración.
            Debug.LogWarning("[FICCT] No se encontró ControladorExtintor en el jugador.");
            return;
        }

        // Equipa el extintor en primera persona y restablece su carga al 100%.
        ctrl.EquiparYRecargar();
        // Marca este objeto recogible como ya utilizado.
        recogido = true;

        // Muestra un aviso temporal (4.5 s) en el HUD explicando cómo usar el extintor.
        InteractorJugador.Instancia?.MostrarAviso("Extintor equipado. Mantén [Clic Izquierdo] para apagar fuegos pequeños.", 4.5f);

        // Si está configurado para desaparecer al recogerlo, desactiva su GameObject en la escena.
        if (destruirAlRecoger)
            gameObject.SetActive(false);
    }
}
