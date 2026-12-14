/*
 * ============================================================================
 * SCRIPT: PuertaInteractiva.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Controla la apertura y cierre suave de cualquier puerta abatible del
 *   Módulo 236 cuando el jugador interactúa con la tecla [E], rotando su
 *   bisagra mediante interpolación esférica (Quaternion.Slerp).
 *   Además, soporta el rol especial de "Puerta Corta-Humo", que al cerrarse
 *   notifica a los sistemas de propagación y misiones para frenar el humo.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Interacción física y realista con elementos arquitectónicos del edificio.
 *   - Mecánica de seguridad contra incendios (misión extra): cerrar la puerta
 *     corta-humo del pasillo para contener la expansión del humo y ganar puntaje.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - IInteractuable.cs: implementa esta interfaz para responder a InteractorJugador.
 *   - GestorSimulacroFICCT.cs: se suscribe al evento estático
 *     EnCierrePuertaCortaHumo para marcar cumplida la misión extra.
 *   - PropagadorIncendio.cs: consulta la propiedad EstaCerrada de la puerta
 *     corta-humo para frenar la oleada de propagación del humo.
 *   - InteractorJugador.cs: llama a MostrarAviso() al cerrar la puerta corta-humo.
 *   - InstaladorFase2.cs (Editor): agrega y configura este script en las puertas.
 * ============================================================================
 */

using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Puerta abatible interactuable con tecla E.
/// Cuando es Puerta Corta-Humo, cerrarla notifica al PropagadorIncendio y al sistema de misiones
/// para frenar el avance del humo en el pasillo.
/// </summary>
public class PuertaInteractiva : MonoBehaviour, IInteractuable
{
    [Header("Configuración de Bisagra")]
    // Transform pivote desde el cual gira la hoja de la puerta (eje de la bisagra).
    [SerializeField] Transform bisagra;
    // Ángulo en grados sobre el eje Y cuando la puerta está completamente abierta.
    [SerializeField] float anguloAbierta = 82f;
    // Ángulo en grados sobre el eje Y cuando la puerta está completamente cerrada.
    [SerializeField] float anguloCerrada = 0f;
    // Velocidad de interpolación del giro de la puerta al abrir o cerrar.
    [SerializeField] float velocidadGiro = 5f;
    // Define si la puerta comienza abierta o cerrada al iniciar la escena.
    [SerializeField] bool abiertaAlInicio = true;

    [Header("Puerta Corta-Humo (Misión Extra)")]
    // Marca si esta puerta específica cumple la función especial de puerta corta-humo.
    [SerializeField] bool esPuertaCortaHumo = false;
    // Evento configurable desde el Inspector de Unity que se dispara al cerrar la puerta corta-humo por primera vez.
    [SerializeField] UnityEvent alCerrarCortaHumo;

    // Estado lógico actual de la puerta (true = abierta, false = cerrada).
    bool abierta;
    // Bandera para asegurar que la misión de cerrar la puerta corta-humo se notifique solo una vez.
    bool misionCortaHumoNotificada;
    // Rotación deseada hacia la cual la bisagra gira suavemente en cada frame.
    Quaternion rotacionObjetivo;

    // Propiedad pública: indica si la puerta está abierta actualmente.
    public bool EstaAbierta => abierta;
    // Propiedad pública: indica si esta puerta es de tipo corta-humo.
    public bool EsPuertaCortaHumo => esPuertaCortaHumo;
    // Propiedad pública: indica si la puerta está cerrada (usada por PropagadorIncendio para frenar el humo).
    public bool EstaCerrada => !abierta;

    // Evento estático C# (patrón Observer) que avisa a suscriptores como GestorSimulacroFICCT cuando se cierra una puerta corta-humo.
    public static event Action<PuertaInteractiva> EnCierrePuertaCortaHumo;

    // Implementación de IInteractuable: devuelve el texto dinámico para el HUD según sea puerta normal o corta-humo y su estado.
    public string TextoInteraccion
    {
        get
        {
            // Si es la puerta corta-humo, muestra un mensaje más descriptivo explicando su utilidad contra el humo.
            if (esPuertaCortaHumo)
                return abierta ? "Cerrar Puerta Corta-Humo (frenar humo)" : "Abrir Puerta Corta-Humo";
            // Para cualquier puerta común, muestra simplemente "Cerrar puerta" o "Abrir puerta".
            return abierta ? "Cerrar puerta" : "Abrir puerta";
        }
    }

    // Implementación de IInteractuable: una puerta siempre puede abrirse o cerrarse en cualquier momento.
    public bool PuedeInteractuar => true;

    // Awake se ejecuta al inicializar la puerta antes del primer frame.
    // Asegura la referencia a la bisagra y coloca la puerta inmediatamente en su ángulo inicial sin animación.
    void Awake()
    {
        // Si no se asignó una bisagra específica, usa el propio Transform de este objeto como pivote.
        if (bisagra == null) bisagra = transform;
        // Establece el estado inicial según lo configurado en el Inspector.
        abierta = abiertaAlInicio;
        // Calcula la rotación inicial en el eje Y correspondiente al estado abierto o cerrado.
        rotacionObjetivo = Quaternion.Euler(0f, abierta ? anguloAbierta : anguloCerrada, 0f);
        // Aplica esa rotación directamente para que la puerta empiece ya en posición.
        bisagra.localRotation = rotacionObjetivo;
    }

    // Update se ejecuta en cada fotograma.
    // Rota suavemente la bisagra hacia la rotación objetivo usando interpolación esférica (Slerp).
    void Update()
    {
        // Verifica que la bisagra exista antes de rotarla.
        if (bisagra != null)
        {
            // Interpola suavemente la rotación actual hacia rotacionObjetivo produciendo un giro natural de puerta.
            bisagra.localRotation = Quaternion.Slerp(bisagra.localRotation, rotacionObjetivo, Time.deltaTime * velocidadGiro);
        }
    }

    // Implementación de IInteractuable: se ejecuta cuando el jugador pulsa [E] mirando la puerta.
    // Alterna entre abrir y cerrar la puerta y, si se cerró una puerta corta-humo, dispara los eventos y avisos correspondientes.
    public void Interactuar(GameObject interactor)
    {
        // Invierte el estado lógico de la puerta (si estaba abierta pasa a cerrada, y viceversa).
        abierta = !abierta;
        // Recalcula la rotación objetivo en el eje Y para el nuevo estado.
        rotacionObjetivo = Quaternion.Euler(0f, abierta ? anguloAbierta : anguloCerrada, 0f);

        // Si se trata de una puerta corta-humo y acaba de quedar cerrada, procesa la contención del humo.
        if (esPuertaCortaHumo && !abierta)
        {
            // Solo dispara los eventos de misión la primera vez que el jugador la cierra.
            if (!misionCortaHumoNotificada)
            {
                // Marca la notificación como enviada para no duplicar puntos ni eventos si la abre y cierra otra vez.
                misionCortaHumoNotificada = true;
                // Invoca el UnityEvent del Inspector si tiene acciones enlazadas.
                alCerrarCortaHumo?.Invoke();
                // Dispara el evento estático para notificar a GestorSimulacroFICCT pasando esta puerta como referencia.
                EnCierrePuertaCortaHumo?.Invoke(this);
            }
            // Muestra un mensaje de confirmación en el HUD durante 4 segundos.
            InteractorJugador.Instancia?.MostrarAviso("¡Puerta corta-humo cerrada! El avance del humo se ha frenado.", 4f);
        }
    }
}
