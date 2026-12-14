/*
 * ============================================================================
 * SCRIPT: GestorEmergencia.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Actúa como el "detonador central" de toda la emergencia de incendio en el
 *   Módulo 236. Permite iniciar la emergencia de dos formas:
 *     1) Automáticamente tras esperar unos segundos iniciales
 *        (segundosAntesDeEmpezar), para que primero se aprecie la actividad
 *        normal de los 25 NPCs antes de la alarma.
 *     2) Manualmente en cualquier momento si el jugador activa el pulsador de
 *        alarma con la tecla E.
 *   Al activarse, reproduce la sirena de alarma y notifica simultáneamente a
 *   todos los sistemas de emergencia del proyecto.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Sistema central de activación de emergencia (disparo manual por pulsador
 *     interactivo y disparo automático temporizado).
 *   - Arquitectura desacoplada basada en eventos (patrón Observer) usando
 *     tanto UnityEvent (configurable en el Inspector) como un evento estático
 *     de C# (Action) para coordinar toda la simulación sin acoplamiento fuerte.
 *
 * ¿CON QUÉ OTROS SCRIPTS Y EVENTOS SE CONECTA?
 *   - Lo invoca: PulsadorAlarmaInteractivo (al presionar E sobre el pulsador)
 *     o su propio temporizador interno en Start().
 *   - Dispara el UnityEvent [alIniciarEmergencia] (enlazado desde el Inspector
 *     y los instaladores) hacia:
 *       * LucesAlarma.Activar()               -> Corte de luz y luces rojas.
 *       * PropagadorIncendio.IniciarPropagacion() -> Oleadas de fuego y humo.
 *       * BloqueoRutaDinamico.ProgramarBloqueo()  -> Derrumbe con NavMesh Carve.
 *       * GestorMultitud                      -> Evacuación de los 25 NPCs.
 *       * Fuego                               -> Activación de fuego base.
 *   - Dispara el evento estático [AlIniciarEmergenciaGlobal], escuchado por:
 *       * GestorSimulacroFICCT                -> Cronómetro, misiones y puntaje.
 *       * SenalSalidaControlador              -> Cambio visual de señales Shader Graph.
 * ============================================================================
 */

using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Dispara el inicio de la emergencia (manualmente al usar el Pulsador de Alarma con E,
/// o automáticamente tras segundosAntesDeEmpezar para mostrar actividad previa de los 25 NPCs).
/// </summary>
public class GestorEmergencia : MonoBehaviour
{
    // Tiempo en segundos que espera el simulacro antes de disparar la alarma automáticamente.
    // Si es 0 o negativo, la alarma solo sonará cuando el jugador la active manualmente.
    [SerializeField] float segundosAntesDeEmpezar = 18f;

    // Evento serializable de Unity: permite conectar métodos públicos desde el Inspector
    // (como LucesAlarma, PropagadorIncendio, BloqueoRutaDinamico y GestorMultitud).
    [SerializeField] UnityEvent alIniciarEmergencia;

    // Componente AudioSource que contiene el clip de audio de la sirena de incendio.
    [SerializeField] AudioSource sonidoAlarma;

    // Bandera interna que evita que la emergencia se dispare más de una vez.
    bool emergenciaIniciada;

    // Propiedad de solo lectura para que otros scripts consulten si la alarma ya está activa.
    public bool EmergenciaActiva => emergenciaIniciada;

    // Evento estático global en C# (patrón Observer): cualquier script puede suscribirse
    // con "+=" sin necesitar una referencia directa a este objeto en el Inspector.
    public static event Action AlIniciarEmergenciaGlobal;

    // ------------------------------------------------------------------------
    // Start(): Se ejecuta una sola vez al iniciar la escena.
    // Su función es programar el disparo automático de la emergencia si se
    // configuró un tiempo de espera positivo.
    // ------------------------------------------------------------------------
    void Start()
    {
        // Comprueba si se configuró una cuenta regresiva automática mayor a 0 segundos.
        if (segundosAntesDeEmpezar > 0f)
            // Programa la llamada diferida a IniciarEmergencia() tras esperar esos segundos.
            // Usar nameof() evita errores de escritura si algún día se renombra el método.
            Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);
    }

    // ------------------------------------------------------------------------
    // IniciarEmergencia(): Método público que activa oficialmente el estado
    // de emergencia. Puede ser llamado por el temporizador de Start() o por el
    // jugador mediante PulsadorAlarmaInteractivo. Garantiza ejecutarse una
    // única vez, enciende la sirena y notifica a todos los sistemas suscritos.
    // ------------------------------------------------------------------------
    public void IniciarEmergencia()
    {
        // Cláusula de guarda: si la emergencia ya había comenzado, sale inmediatamente
        // para evitar duplicar sonidos, oleadas o notificaciones.
        if (emergenciaIniciada) return;

        // Marca la emergencia como iniciada para bloquear futuras llamadas repetidas.
        emergenciaIniciada = true;

        // Cancela el Invoke pendiente de Start() (útil si el jugador pulsó la alarma
        // manualmente antes de que se cumplieran los 18 segundos).
        CancelInvoke(nameof(IniciarEmergencia));

        // Imprime un mensaje de diagnóstico en la consola de Unity para verificar el evento.
        Debug.Log("[FICCT] ¡Empezó la emergencia de incendio!");

        // Verifica que exista un AudioSource asignado y que no esté sonando ya,
        // para reproducir la sirena sin reiniciarla abruptamente.
        if (sonidoAlarma != null && !sonidoAlarma.isPlaying)
            sonidoAlarma.Play();

        // Invoca todos los métodos conectados en el Inspector mediante UnityEvent
        // (el operador "?." evita NullReferenceException si no hay listeners).
        alIniciarEmergencia?.Invoke();

        // Notifica por código a todos los scripts suscritos al evento estático global
        // (como GestorSimulacroFICCT y SenalSalidaControlador).
        AlIniciarEmergenciaGlobal?.Invoke();
    }
}
