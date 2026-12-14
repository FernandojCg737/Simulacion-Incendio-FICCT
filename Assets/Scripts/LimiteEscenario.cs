/*
 * ============================================================================
 * SCRIPT: LimiteEscenario.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Actúa como una red de seguridad espacial (caja delimitadora o Bounds).
 *   Si el jugador llegara a caer al vacío o atravesar alguna pared saliendo
 *   del área válida del Módulo 236, lo devuelve automáticamente a su punto
 *   de inicio.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Robustez y estabilidad de la simulación 3D: garantiza que el usuario
 *     nunca quede atrapado fuera del mapa ni caiga indefinidamente durante
 *     la demostración o evaluación.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - ControladorPrimeraPersona.cs: invoca su método público Teletransportar()
 *     para reubicar al jugador sin conflictos con el CharacterController.
 *   - ConstructorModulo236.cs (Editor): configura los límites exactos de la
 *     caja al construir el edificio en la escena.
 * ============================================================================
 */

using UnityEngine;

// Red de seguridad: si el jugador cae o sale del escenario, vuelve al punto de inicio.
public class LimiteEscenario : MonoBehaviour
{
    // Referencia al controlador del jugador para poder teletransportarlo de forma segura.
    [SerializeField] ControladorPrimeraPersona controlador;
    // Caja delimitadora 3D (centro y tamaño) que define el volumen permitido del escenario.
    [SerializeField] Bounds limites = new Bounds(new Vector3(9f, 5f, 3f), new Vector3(30f, 20f, 20f));

    // Almacena la posición inicial donde apareció el jugador al comenzar la escena.
    Vector3 puntoInicio;

    // Start se ejecuta una vez en el primer frame activo del objeto.
    // Registra la posición inicial del jugador como punto seguro de retorno.
    void Start()
    {
        // Guarda las coordenadas iniciales del jugador al arrancar el simulacro.
        puntoInicio = transform.position;
    }

    // Update se ejecuta en cada fotograma.
    // Comprueba continuamente si el jugador sigue dentro del volumen permitido; si salió, lo devuelve al inicio.
    void Update()
    {
        // Verifica si la posición actual del jugador está FUERA de la caja Bounds definida.
        if (!limites.Contains(transform.position))
        {
            // Usa el método Teletransportar del controlador para reubicar al jugador en su posición inicial.
            controlador.Teletransportar(puntoInicio);
            // Registra un aviso en la consola de Unity para depuración.
            Debug.Log("El jugador volvió al punto de inicio.");
        }
    }

    // OnDrawGizmosSelected solo se ejecuta en el editor de Unity cuando el objeto está seleccionado.
    // Dibuja un cubo de alambre naranja en la vista Scene para visualizar fácilmente los límites configurados.
    void OnDrawGizmosSelected()
    {
        // Define un color naranja semitransparente para el gizmo de depuración.
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        // Dibuja el contorno tridimensional del volumen Bounds usando su centro y tamaño.
        Gizmos.DrawWireCube(limites.center, limites.size);
    }
}
