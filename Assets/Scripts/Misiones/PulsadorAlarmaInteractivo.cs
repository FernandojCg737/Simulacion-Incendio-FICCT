/*
 * ============================================================================
 * SCRIPT: PulsadorAlarmaInteractivo.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Representa un pulsador manual de alarma contra incendios instalado en las
 *   paredes del Módulo 236. Implementa IInteractuable para que, al pulsar [E],
 *   encienda su luz indicadora roja, dispare inmediatamente el protocolo de
 *   emergencia en GestorEmergencia (si todavía no había comenzado), muestre un
 *   aviso en el HUD y marque la misión como completada mediante un evento.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Misión obligatoria/extra de seguridad: activar el pulsador manual de
 *     alarma de incendio al detectar el siniestro.
 *   - Interacción con objetos del escenario mediante interfaz IInteractuable.
 *   - Desacoplamiento mediante eventos C# (Action<PulsadorAlarmaInteractivo>)
 *     para informar al gestor de misiones sin acoplar clases directamente.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - IInteractuable (interfaz): integra el pulsador con InteractorJugador.cs.
 *   - GestorEmergencia.cs: llama a gestor.IniciarEmergencia() para activar la
 *     sirena, los focos de fuego, el humo y la evacuación de NPCs.
 *   - GestorSimulacroFICCT.cs: se suscribe al evento estático AlActivarPulsador
 *     para marcar el check verde de la misión en el HUD y en los resultados.
 *   - InteractorJugador.cs: muestra la notificación "¡Misión cumplida!".
 * ============================================================================
 */

using System;
using UnityEngine;

/// <summary>
/// Pulsador manual de alarma contra incendios (Misión Extra).
/// Al pulsar E dispara la alarma en GestorEmergencia (si aún no sonó) y marca la misión como completada.
/// </summary>
public class PulsadorAlarmaInteractivo : MonoBehaviour, IInteractuable
{
    // Referencia al Renderer del botón físico (disponible para feedback visual del modelo).
    [SerializeField] Renderer renderizadorBoton;
    // Luz piloto del pulsador que se intensifica y cambia a rojo brillante al activarse.
    [SerializeField] Light luzIndicadora;
    // Color rojo de alerta que toma la luz indicadora tras accionar el pulsador.
    [SerializeField] Color colorActivado = new Color(1f, 0.15f, 0.10f);

    // Bandera interna que registra si el pulsador ya fue accionado (evita activarlo dos veces).
    bool activado;

    // Propiedad pública para consultar si este pulsador ya está activado.
    public bool EstaActivado => activado;
    // Evento estático que notifica a GestorSimulacroFICCT cuando se activa el pulsador.
    public static event Action<PulsadorAlarmaInteractivo> AlActivarPulsador;

    // Texto de interacción mostrado al jugador cuando apunta al pulsador.
    public string TextoInteraccion => activado ? "Alarma activada" : "Activar Pulsador de Alarma de Incendio";
    // Solo permite interactuar si aún no ha sido activado.
    public bool PuedeInteractuar => !activado;

    // ------------------------------------------------------------------------
    // Interactuar(): Implementación de IInteractuable llamada al presionar [E].
    // Activa el pulsador una sola vez, ilumina su luz roja, inicia la emergencia
    // global, muestra el aviso en pantalla y dispara el evento AlActivarPulsador.
    // ------------------------------------------------------------------------
    public void Interactuar(GameObject interactor)
    {
        // Si ya fue activado antes, ignora cualquier interacción repetida.
        if (activado) return;
        // Marca el pulsador como activado de forma permanente en esta partida.
        activado = true;

        // Si tiene luz indicadora asignada, la enciende en color rojo intenso para dar feedback visual.
        if (luzIndicadora != null)
        {
            // Aplica el color rojo de alarma configurado en el Inspector.
            luzIndicadora.color = colorActivado;
            // Aumenta la intensidad para que destaque claramente en el pasillo.
            luzIndicadora.intensity = 3.5f;
        }

        // Busca el GestorEmergencia de la escena para disparar la alarma y todos los eventos del incendio.
        GestorEmergencia gestor = FindFirstObjectByType<GestorEmergencia>();
        // Si existe el gestor, invoca IniciarEmergencia() (si ya había iniciado, el propio gestor lo ignora).
        if (gestor != null)
            gestor.IniciarEmergencia();

        // Muestra un mensaje de confirmación de misión cumplida en el HUD durante 4.5 segundos.
        InteractorJugador.Instancia?.MostrarAviso("¡Misión cumplida! Pulsador de alarma activado — evacuación en curso.", 4.5f);
        // Notifica a GestorSimulacroFICCT (y cualquier otro suscriptor) que el pulsador fue accionado.
        AlActivarPulsador?.Invoke(this);
    }
}
