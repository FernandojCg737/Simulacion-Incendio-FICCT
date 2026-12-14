/*
 * ============================================================================
 * SCRIPT: InteractorJugador.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Permite al jugador detectar objetos interactuables frente a su vista usando
 *   un rayo invisible (Physics.Raycast) desde el centro de la cámara, mostrar
 *   en el HUD el texto contextual "[E] ..." y ejecutar la interacción al pulsar E.
 *   Además, centraliza los mensajes temporales de retroalimentación en el HUD
 *   mediante un patrón Singleton (InteractorJugador.Instancia).
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Sistema unificado de interacción con el entorno mediante Raycast + tecla E.
 *   - Retroalimentación visual clara al usuario (HUD de prompt interactivo y
 *     notificaciones temporales de acciones y eventos de emergencia).
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - IInteractuable.cs: interfaz que busca en los colliders golpeados por el rayo.
 *   - PuertaInteractiva.cs, NPCModulo236.cs, PersonaRescatable.cs,
 *     ExtintorRecogible.cs, PulsadorAlarmaInteractivo.cs, ControladorExtintor.cs,
 *     FocoIncendio.cs, PropagadorIncendio.cs y BloqueoRutaDinamico.cs: todos
 *     invocan InteractorJugador.Instancia.MostrarAviso() para informar al jugador.
 *   - InstaladorFase2.cs (Editor): conecta las referencias de cámara y textos TMP.
 * ============================================================================
 */

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lanza un Raycast desde el centro de la cámara del jugador para detectar objetos IInteractuable
/// y ejecutarlos al pulsar la tecla E. También gestiona avisos temporales en el HUD.
/// </summary>
public class InteractorJugador : MonoBehaviour
{
    [Header("Detección")]
    // Transform de la cámara desde la cual sale el Raycast en dirección a donde mira el jugador.
    [SerializeField] Transform camara;
    // Distancia máxima (en metros) a la que el jugador puede alcanzar un objeto interactuable.
    [SerializeField] float alcance = 3.4f;
    // Capas físicas seleccionables desde el Inspector (~0 significa todas las capas activas).
    [SerializeField] LayerMask capasDeteccion = ~0;

    [Header("HUD")]
    // Texto de interfaz que muestra el mensaje contextual "[E] Acción..." cuando hay un objetivo en mira.
    [SerializeField] TextMeshProUGUI textoPrompt;
    // Texto de interfaz para mostrar avisos temporales (ej. "Puerta corta-humo cerrada").
    [SerializeField] TextMeshProUGUI textoAvisoTemporal;

    // Referencia al objeto interactuable al que el jugador está apuntando en el frame actual.
    IInteractuable objetivoActual;
    // Caché del último objetivo mostrado para evitar reescribir el texto del HUD en cada frame innecesariamente.
    IInteractuable ultimoObjetivoMostrado;
    // Contador regresivo en segundos de cuánto falta para ocultar el aviso temporal actual.
    float tiempoAvisoRestante;
    // Máscara final de capas usada en el Raycast tras excluir al propio jugador.
    int mascaraRaycast;

    // Propiedad estática (patrón Singleton ligero) para que cualquier script pueda llamar a MostrarAviso() fácilmente.
    public static InteractorJugador Instancia { get; private set; }

    // Awake se ejecuta al inicializarse el objeto, antes de Start.
    // Registra la instancia global, prepara la máscara de capas del Raycast y busca la cámara si no fue asignada.
    void Awake()
    {
        // Guarda esta instancia como la referencia estática accesible globalmente.
        Instancia = this;
        // Combina las capas configuradas excluyendo "Jugador" e "Ignore Raycast" para que el rayo no choque con el propio jugador.
        mascaraRaycast = capasDeteccion & ~LayerMask.GetMask("Jugador", "Ignore Raycast");
        // Si no se asignó manualmente la cámara en el Inspector, intenta encontrarla entre los hijos del jugador.
        if (camara == null)
        {
            // Busca un componente Camera en este objeto o sus hijos.
            Camera cam = GetComponentInChildren<Camera>();
            // Si encontró la cámara, guarda su Transform.
            if (cam != null) camara = cam.transform;
        }
    }

    // Start se ejecuta una vez al comenzar la escena.
    // Oculta ambos textos del HUD al inicio para arrancar con la pantalla limpia.
    void Start()
    {
        // Desactiva el texto del prompt "[E]" si está asignado.
        if (textoPrompt != null) textoPrompt.gameObject.SetActive(false);
        // Desactiva el texto de avisos temporales si está asignado.
        if (textoAvisoTemporal != null) textoAvisoTemporal.gameObject.SetActive(false);
    }

    // Update se ejecuta en cada fotograma.
    // Actualiza el temporizador de avisos, busca objetos interactuables frente a la cámara y dispara la interacción con la tecla E.
    void Update()
    {
        // Descuenta el tiempo restante del aviso temporal activo y lo oculta cuando llega a cero.
        ActualizarAvisoTemporal();

        // Si el cursor está libre (menú/pausa) o falta la cámara, oculta el prompt y no permite interactuar.
        if (Cursor.lockState != CursorLockMode.Locked || camara == null)
        {
            // Apaga el aviso contextual "[E]" en pantalla.
            OcultarPrompt();
            // Sale anticipadamente de Update.
            return;
        }

        // Lanza el Raycast para actualizar objetivoActual y mostrar u ocultar el prompt en el HUD.
        BuscarObjetivo();

        // Si hay un objetivo válido en mira y el jugador pulsó la tecla E en este frame, ejecuta su acción.
        if (objetivoActual != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            // Llama polimórficamente a Interactuar() pasando el GameObject del jugador como interactor.
            objetivoActual.Interactuar(gameObject);
        }
    }

    // Lanza un Raycast desde el centro de la cámara hacia adelante para detectar un objeto IInteractuable
    // dentro del alcance permitido y actualiza el texto "[E] ..." en el HUD.
    void BuscarObjetivo()
    {
        // Limpia el objetivo del frame anterior antes de volver a evaluar.
        objetivoActual = null;
        // Crea un rayo cuyo origen es la posición de la cámara y cuya dirección es hacia donde mira (forward).
        Ray rayo = new Ray(camara.position, camara.forward);

        // Dispara el rayo físico hasta la distancia 'alcance', filtrando por máscara e incluyendo colliders tipo Trigger.
        if (Physics.Raycast(rayo, out RaycastHit impacto, alcance, mascaraRaycast, QueryTriggerInteraction.Collide))
        {
            // Busca un componente que implemente IInteractuable en el objeto impactado o en alguno de sus padres.
            IInteractuable interactuable = impacto.collider.GetComponentInParent<IInteractuable>();
            // Comprueba que exista dicho componente y que actualmente permita interacción.
            if (interactuable != null && interactuable.PuedeInteractuar)
            {
                // Registra el objeto como objetivo listo para interactuar.
                objetivoActual = interactuable;
            }
        }

        // Si se encontró un objeto interactuable válido, actualiza y muestra el prompt en el HUD.
        if (objetivoActual != null)
        {
            // Verifica que exista la referencia al TextMeshPro del prompt.
            if (textoPrompt != null)
            {
                // Solo reescribe el texto si cambió el objetivo o si el prompt estaba oculto (optimización de UI).
                if (objetivoActual != ultimoObjetivoMostrado || !textoPrompt.gameObject.activeSelf)
                {
                    // Formatea el mensaje mostrando la tecla [E] seguida del texto propio del objeto.
                    textoPrompt.text = $"[E] {objetivoActual.TextoInteraccion}";
                    // Hace visible el prompt en la pantalla.
                    textoPrompt.gameObject.SetActive(true);
                    // Memoriza cuál objetivo se mostró para comparar en el siguiente frame.
                    ultimoObjetivoMostrado = objetivoActual;
                }
            }
        }
        // Si no se apunta a ningún objeto interactuable, limpia la caché y oculta el prompt.
        else
        {
            // Reinicia el último objetivo mostrado.
            ultimoObjetivoMostrado = null;
            // Oculta el texto del prompt en el HUD.
            OcultarPrompt();
        }
    }

    // Oculta el texto del prompt "[E]" en el HUD si existe y se encuentra visible.
    void OcultarPrompt()
    {
        // Evita llamadas innecesarias a SetActive comprobando si realmente está activo.
        if (textoPrompt != null && textoPrompt.gameObject.activeSelf)
            textoPrompt.gameObject.SetActive(false);
    }

    // Muestra un mensaje temporal en el HUD durante una cantidad configurable de segundos.
    // Es el método centralizado que invocan los demás scripts del simulacro para dar retroalimentación al usuario.
    public void MostrarAviso(string mensaje, float duracion = 3.2f)
    {
        // Si no hay texto de HUD asignado, imprime el aviso en la consola como respaldo.
        if (textoAvisoTemporal == null)
        {
            // Escribe el mensaje en la consola de Unity.
            Debug.Log("[Aviso HUD] " + mensaje);
            // Termina el método para evitar NullReferenceException.
            return;
        }
        // Asigna el contenido del mensaje al componente de texto TMP.
        textoAvisoTemporal.text = mensaje;
        // Activa el GameObject del aviso para que sea visible en pantalla.
        textoAvisoTemporal.gameObject.SetActive(true);
        // Establece el temporizador con la duración solicitada en segundos.
        tiempoAvisoRestante = duracion;
    }

    // Reduce el temporizador del aviso temporal en cada frame y oculta el mensaje cuando expira el tiempo.
    void ActualizarAvisoTemporal()
    {
        // Si no hay aviso activo (tiempo <= 0), no hace nada y sale rápido.
        if (tiempoAvisoRestante <= 0f) return;
        // Resta el tiempo transcurrido en este frame al contador regresivo.
        tiempoAvisoRestante -= Time.deltaTime;
        // Cuando el temporizador se agota y el texto existe, oculta el aviso en el HUD.
        if (tiempoAvisoRestante <= 0f && textoAvisoTemporal != null)
        {
            // Desactiva el texto del aviso temporal.
            textoAvisoTemporal.gameObject.SetActive(false);
        }
    }
}
