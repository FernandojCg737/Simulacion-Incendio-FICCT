/*
 * ============================================================================
 * SCRIPT: IInteractuable.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Define una interfaz (contrato de programación orientada a objetos) que
 *   estandariza cómo el jugador interactúa con cualquier objeto del escenario
 *   mediante la tecla [E], aplicando polimorfismo para desacoplar al jugador
 *   de cada tipo concreto de objeto.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Arquitectura limpia y polimórfica de interacción en primera persona
 *     (tecla E para abrir/cerrar puertas, usar extintor, activar pulsador de
 *     alarma y rescatar/guiar personas).
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - InteractorJugador.cs: detecta cualquier componente que implemente esta
 *     interfaz mediante Raycast y llama a sus miembros.
 *   - Clases que implementan IInteractuable:
 *       * PuertaInteractiva.cs (puertas comunes y puerta corta-humo)
 *       * ExtintorRecogible.cs (recoger extintor)
 *       * PulsadorAlarmaInteractivo.cs (activar alarma manual)
 *       * PersonaRescatable.cs (rescatar víctima atrapada)
 *       * NPCModulo236.cs (guiar a persona desorientada hacia la salida)
 * ============================================================================
 */

using UnityEngine;

/// <summary>
/// Contrato común para cualquier objeto interactuable con la tecla E
/// (puertas, puerta corta-humo, extintor, pulsador de alarma, personas rescatables o desorientadas).
/// </summary>
public interface IInteractuable
{
    // Propiedad de solo lectura: devuelve el texto que se mostrará en el HUD junto a "[E]" al apuntar al objeto.
    string TextoInteraccion { get; }

    // Propiedad de solo lectura: indica si el objeto permite interactuar en este momento (si es false, el prompt no aparece).
    bool PuedeInteractuar { get; }

    // Método que ejecuta la acción propia de cada objeto cuando el jugador pulsa E; recibe el GameObject del jugador.
    void Interactuar(GameObject interactor);
}
