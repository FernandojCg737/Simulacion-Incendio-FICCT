/*
 * ============================================================================
 * SCRIPT: ZonaSeguraEncuentro.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Delimita el volumen físico (BoxCollider en modo Trigger) del Punto de
 *   Encuentro seguro ubicado en la Plaza de Adoquines del Módulo 236. Detecta
 *   automáticamente cuando una persona rescatable entra para marcarla A SALVO,
 *   y notifica al GestorSimulacroFICCT cuando el jugador entra o sale de la
 *   zona segura.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Definición del Punto de Encuentro / zona de evacuación segura fuera del
 *     edificio en peligro.
 *   - Detección física mediante Trigger (OnTriggerEnter / OnTriggerExit) para
 *     validar tanto la llegada de NPCs rescatados como la evacuación del jugador.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - PersonaRescatable.cs: llama a rescatable.MarcarASalvo() al entrar un NPC
 *     que venía siguiendo al jugador.
 *   - ControladorPrimeraPersona.cs: se usa para identificar si el objeto que
 *     entró o salió del trigger corresponde al jugador.
 *   - GestorSimulacroFICCT.cs: llama a NotificarJugadorEnZonaSegura(true/false)
 *     para evaluar victoria automática o mostrar el aviso de [ENTER].
 * ============================================================================
 */

using UnityEngine;

/// <summary>
/// Zona segura del Punto de Encuentro en la Plaza de Adoquines del Módulo 236.
/// Detecta la llegada de personas rescatadas y del jugador durante la emergencia.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class ZonaSeguraEncuentro : MonoBehaviour
{
    // ------------------------------------------------------------------------
    // Awake(): Se ejecuta al cargar el objeto antes de Start().
    // Garantiza por código que el BoxCollider funcione como Trigger (atravesable)
    // y no como una pared sólida que impida entrar a la plaza.
    // ------------------------------------------------------------------------
    void Awake()
    {
        // Obtiene el componente BoxCollider exigido por [RequireComponent].
        BoxCollider bc = GetComponent<BoxCollider>();
        // Activa isTrigger para que dispare OnTriggerEnter/Exit sin bloquear el paso físico.
        if (bc != null) bc.isTrigger = true;
    }

    // ------------------------------------------------------------------------
    // OnTriggerEnter(): Callback de física de Unity al entrar un collider en la zona segura.
    // Primero verifica si es una PersonaRescatable para marcarla a salvo; si no,
    // verifica si es el jugador y notifica al GestorSimulacroFICCT.
    // ------------------------------------------------------------------------
    void OnTriggerEnter(Collider otro)
    {
        // Busca el componente PersonaRescatable en el collider entrante o en alguno de sus padres.
        PersonaRescatable rescatable = otro.GetComponentInParent<PersonaRescatable>();
        // Si es una persona rescatable que aún no había sido marcada a salvo:
        if (rescatable != null && !rescatable.EstaASalvo)
        {
            // Completa su rescate (actualiza su etiqueta, avisa en el HUD y dispara AlLlegarASalvo).
            rescatable.MarcarASalvo();
            // Sale porque este collider pertenecía a un NPC, no al jugador.
            return;
        }

        // Si el collider que entró pertenece al jugador (tiene ControladorPrimeraPersona en su jerarquía):
        if (otro.GetComponentInParent<ControladorPrimeraPersona>() != null)
        {
            // Avisa al gestor principal que el jugador ya está dentro del Punto de Encuentro.
            GestorSimulacroFICCT.Instancia?.NotificarJugadorEnZonaSegura(true);
        }
    }

    // ------------------------------------------------------------------------
    // OnTriggerExit(): Callback de física de Unity cuando un collider sale de la zona segura.
    // Si quien salió es el jugador (por ejemplo, vuelve al edificio a buscar más personas),
    // notifica al GestorSimulacroFICCT para ocultar el banner de [ENTER].
    // ------------------------------------------------------------------------
    void OnTriggerExit(Collider otro)
    {
        // Comprueba si el objeto que abandonó el trigger pertenece al jugador.
        if (otro.GetComponentInParent<ControladorPrimeraPersona>() != null)
        {
            // Informa al gestor que el jugador ya no se encuentra en la zona segura.
            GestorSimulacroFICCT.Instancia?.NotificarJugadorEnZonaSegura(false);
        }
    }
}
