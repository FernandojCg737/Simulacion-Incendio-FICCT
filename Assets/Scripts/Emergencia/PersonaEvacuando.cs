/*
 * ============================================================================
 * SCRIPT: PersonaEvacuando.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Controla a un NPC (estudiante/docente) que evacúa automáticamente hacia el
 *   Punto de Encuentro utilizando inteligencia artificial de navegación
 *   (NavMeshAgent) y aplica una animación procedural de rebote vertical al
 *   caminar para darle vida al desplazamiento.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Comportamiento autónomo de NPCs evacuando el edificio usando la malla de
 *     navegación de Unity (NavMesh / NavMeshAgent).
 *   - Animación visual de desplazamiento sincronizada con la velocidad real del
 *     agente (movimiento sinusoidal proporcional a la rapidez).
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - GestorEmergencia.cs: invoca el método público Evacuar() mediante el
 *     evento de inicio de emergencia para que el NPC empiece a correr a la salida.
 *   - UnityEngine.AI.NavMeshAgent: componente encargado de calcular la ruta
 *     más corta por pasillos y escaleras hasta puntoEncuentro.
 * ============================================================================
 */

using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

public class PersonaEvacuando : MonoBehaviour
{
    // Transform de destino (Punto de Encuentro en la plaza) al que correrá esta persona.
    [SerializeField] Transform puntoEncuentro;
    // Subobjeto visual del personaje sobre el cual se aplicará el rebote vertical al caminar.
    [SerializeField] Transform cuerpo;
    // Altura máxima (en metros) que sube el cuerpo en cada paso.
    [SerializeField] float alturaRebote = 0.12f;
    // Cadencia de pasos por segundo para la oscilación del caminado.
    [SerializeField] float pasosPorSegundo = 3f;

    // Referencia al agente de navegación que mueve al personaje por el NavMesh.
    NavMeshAgent agente;
    // Posición local original del cuerpo para sumar el rebote sin desplazarlo permanentemente.
    Vector3 positionCuerpo;

    // ------------------------------------------------------------------------
    // Awake(): Se ejecuta al cargar el objeto antes de Start().
    // Obtiene el componente NavMeshAgent y guarda la posición inicial del cuerpo visual.
    // ------------------------------------------------------------------------
    void Awake()
    {
        // Obtiene el componente NavMeshAgent adjunto a este mismo GameObject.
        agente = GetComponent<NavMeshAgent>();
        // Memoriza la posición local de reposo del cuerpo para calcular el rebote relativo a ella.
        positionCuerpo = cuerpo.localPosition;
    }

    // ------------------------------------------------------------------------
    // Evacuar(): Método público llamado por GestorEmergencia cuando suena la alarma.
    // Ordena al NavMeshAgent calcular la ruta y caminar hacia el Punto de Encuentro.
    // ------------------------------------------------------------------------
    public void Evacuar()
    {
        // Asigna como destino de navegación la posición mundial del punto de encuentro.
        agente.SetDestination(puntoEncuentro.position);
    }

    // ------------------------------------------------------------------------
    // Update(): Se ejecuta cada fotograma.
    // Calcula un rebote sinusoidal proporcional a la velocidad actual del agente
    // para simular el movimiento de pasos al caminar o correr.
    // ------------------------------------------------------------------------
    void Update()
    {
        // Normaliza la velocidad real del agente respecto a su velocidad máxima (0 = quieto, 1 = velocidad plena).
        float rapidez = agente.velocity.magnitude / agente.speed;
        // Usa |sin(...)| para generar arcos positivos de salto/paso, escalados por alturaRebote y rapidez (si está quieto da 0).
        float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidez;      
        // Desplaza el cuerpo hacia arriba desde su posición base según el rebote calculado en este fotograma.
        cuerpo.localPosition = positionCuerpo + Vector3.up * rebote;
    }
}
