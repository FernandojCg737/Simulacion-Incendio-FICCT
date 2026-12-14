/*
 * ============================================================================
 * SCRIPT: BloqueoRutaDinamico.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Simula el derrumbe y bloqueo repentino de una ruta de evacuación principal
 *   (por defecto, la "Salida Principal Oeste") unos segundos después de que
 *   comienza la alarma de incendio. Al activarse:
 *     1) Muestra los escombros/visuales del derrumbe, activa su collider físico
 *        y dispara las partículas del colapso.
 *     2) Habilita un NavMeshObstacle con Carving = true para "tallar" (perforar)
 *        el NavMesh en tiempo real e impedir que los NPCs pasen por esa salida.
 *     3) Muestra una alerta en el HUD del jugador indicándole la salida alterna.
 *     4) Espera 2 fotogramas para que el NavMesh termine de actualizar sus
 *        polígonos y luego dispara el evento global AlActivarBloqueo.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Bloqueo dinámico de ruta de evacuación durante la emergencia.
 *   - Uso obligatorio de NavMeshObstacle con Carving habilitado en tiempo real
 *     para recalcular automáticamente las trayectorias de IA (NPCs) y cambiar
 *     la señalización dinámica hacia una salida alternativa.
 *
 * ¿CON QUÉ OTROS SCRIPTS Y EVENTOS SE CONECTA?
 *   - Activado por: GestorEmergencia (mediante alIniciarEmergencia ->
 *     ProgramarBloqueo()).
 *   - Comunica avisos en pantalla a través de: InteractorJugador.Instancia
 *     (MostrarAviso).
 *   - Emite el evento estático [AlActivarBloqueo], escuchado por:
 *       * NPCModulo236           -> Recalcula su destino hacia la salida libre.
 *       * SenalSalidaControlador -> Cambia los carteles Shader Graph para
 *                                   marcar la ruta bloqueada y redirigir.
 * ============================================================================
 */

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Bloquea dinámicamente una salida o pasillo (derrumbe + fuego/humo) durante la emergencia.
/// Activa un NavMeshObstacle con Carving = true para tallar el NavMesh en tiempo real
/// y notifica a todos los NPCs y señales Shader Graph para recalcular ruta hacia la salida alternativa.
/// </summary>
public class BloqueoRutaDinamico : MonoBehaviour
{
    // Nombre descriptivo de la salida bloqueada (se muestra en el HUD y consola).
    [Header("Configuración del Bloqueo")]
    [SerializeField] string nombreSalidaBloqueada = "Salida Principal Oeste";

    // Retardo en segundos desde que suena la alarma hasta que ocurre el derrumbe.
    [SerializeField] float segundosDespuesDeAlarma = 18f;

    // Objeto padre que agrupa las mallas visuales de escombros/fuego del bloqueo.
    [SerializeField] GameObject visualesBloqueo;

    // Componente de IA que recorta dinámicamente la zona transitable del NavMesh.
    [SerializeField] NavMeshObstacle obstaculoNavMesh;

    // Collider sólido que impide físicamente que el jugador atraviese los escombros.
    [SerializeField] Collider colisionFisica;

    // Sistema de partículas que reproduce polvo/escombros/fuego al instante del derrumbe.
    [SerializeField] ParticleSystem particulasDerrumbe;

    // Bandera para saber si la cuenta regresiva del bloqueo ya fue iniciada.
    bool programado;

    // Bandera que indica si la salida ya se encuentra bloqueada actualmente.
    bool bloqueado;

    // Propiedad pública de solo lectura para consultar si el bloqueo ya ocurrió.
    public bool EstaBloqueado => bloqueado;

    // Propiedad pública para leer el nombre de la salida afectada.
    public string NombreSalida => nombreSalidaBloqueada;

    // Evento estático global que envía una referencia a este bloqueo cuando se activa,
    // permitiendo que todos los NPCs y señales reaccionen de inmediato.
    public static event Action<BloqueoRutaDinamico> AlActivarBloqueo;

    // ------------------------------------------------------------------------
    // Awake(): Se ejecuta al cargar la escena antes de Start().
    // Prepara el NavMeshObstacle con Carving habilitado pero apagado, y oculta
    // tanto los visuales como la colisión física para que la salida esté libre
    // al inicio del simulacro.
    // ------------------------------------------------------------------------
    void Awake()
    {
        // Si no se asignó manualmente en el Inspector, busca el NavMeshObstacle en este mismo GameObject.
        if (obstaculoNavMesh == null)
            obstaculoNavMesh = GetComponent<NavMeshObstacle>();

        // Asegurar configuración de Carving obligatoria por el enunciado
        // Verifica que exista el componente NavMeshObstacle antes de configurarlo.
        if (obstaculoNavMesh != null)
        {
            // Activa Carving para que el obstáculo recorte un hueco real en la malla de navegación.
            obstaculoNavMesh.carving = true;

            // Desactiva carveOnlyStationary para garantizar el tallado inmediato sin esperar reposo.
            obstaculoNavMesh.carveOnlyStationary = false;

            // Lo deja deshabilitado inicialmente para que los NPCs puedan usar esta salida al principio.
            obstaculoNavMesh.enabled = false;
        }

        // Desactiva el collider físico mientras la salida siga despejada.
        if (colisionFisica != null) colisionFisica.enabled = false;

        // Oculta los escombros y efectos visuales del derrumbe hasta que ocurra el bloqueo.
        if (visualesBloqueo != null) visualesBloqueo.SetActive(false);
    }

    // ------------------------------------------------------------------------
    // ProgramarBloqueo(): Método público invocado por GestorEmergencia al
    // sonar la alarma. Inicia la corrutina de cuenta regresiva para activar el
    // derrumbe tras los segundos configurados.
    // ------------------------------------------------------------------------
    /// <summary>
    /// Invocado desde GestorEmergencia al iniciar la alarma.
    /// </summary>
    public void ProgramarBloqueo()
    {
        // Evita programar dos veces la corrutina o volver a ejecutarla si ya está bloqueado.
        if (programado || bloqueado) return;

        // Marca el bloqueo como programado.
        programado = true;

        // Lanza la corrutina que esperará el tiempo configurado y luego ejecutará el bloqueo.
        StartCoroutine(ActivarTrasEspera());
    }

    // ------------------------------------------------------------------------
    // ActivarTrasEspera(): Corrutina que pausa su ejecución durante
    // 'segundosDespuesDeAlarma' sin congelar el juego y luego dispara el bloqueo.
    // ------------------------------------------------------------------------
    IEnumerator ActivarTrasEspera()
    {
        // Si el tiempo de espera es mayor a cero, cede el control a Unity durante esos segundos.
        if (segundosDespuesDeAlarma > 0f)
            yield return new WaitForSeconds(segundosDespuesDeAlarma);

        // Una vez concluida la espera, ejecuta el derrumbe y el tallado del NavMesh.
        ActivarBloqueoAhora();
    }

    // ------------------------------------------------------------------------
    // ActivarBloqueoAhora(): Ejecuta inmediatamente el bloqueo de la ruta:
    // enciende visuales, colisión física, partículas y NavMeshObstacle (Carve),
    // muestra un aviso en el HUD y programa la notificación global tras carving.
    // ------------------------------------------------------------------------
    public void ActivarBloqueoAhora()
    {
        // Cláusula de guarda: impide que el bloqueo se active más de una vez.
        if (bloqueado) return;

        // Registra oficialmente que esta ruta quedó bloqueada.
        bloqueado = true;

        // Muestra el modelo/efectos del derrumbe en la salida.
        if (visualesBloqueo != null) visualesBloqueo.SetActive(true);

        // Activa la barrera física para que el jugador tampoco pueda pasar por aquí.
        if (colisionFisica != null) colisionFisica.enabled = true;

        // Reproduce el sistema de partículas del colapso si está asignado.
        if (particulasDerrumbe != null) particulasDerrumbe.Play();

        // Verifica que exista el NavMeshObstacle para habilitar el recorte de navegación.
        if (obstaculoNavMesh != null)
        {
            // Reafirma que carving esté activo antes de encender el obstáculo.
            obstaculoNavMesh.carving = true;

            // Habilita el obstáculo para que Unity perfore el NavMesh en tiempo real.
            obstaculoNavMesh.enabled = true;
        }

        // Muestra un mensaje de alerta en el HUD durante 5.5 segundos guiando al jugador
        // hacia la salida alternativa (usa "?." por seguridad si no hay HUD).
        InteractorJugador.Instancia?.MostrarAviso(
            $"¡RUTA BLOQUEADA! Derrumbe en {nombreSalidaBloqueada}. Evacúa por la Salida de Emergencia Este.", 5.5f);

        // Deja constancia en la consola de Unity para depuración y demostración en defensa.
        Debug.Log($"[FICCT] Bloqueo dinámico activado con NavMeshObstacle (Carve) en {nombreSalidaBloqueada}.");

        // Esperar 2 cuadros para que NavMesh carving actualice los polígonos antes de recalcular rutas
        // Inicia la corrutina breve que notificará a los NPCs cuando el NavMesh ya esté recortado.
        StartCoroutine(NotificarTrasCarving());
    }

    // ------------------------------------------------------------------------
    // NotificarTrasCarving(): Corrutina de sincronización con el motor NavMesh.
    // Espera exactamente 2 fotogramas tras activar el NavMeshObstacle para
    // asegurar que los polígonos del NavMesh ya reflejen el bloqueo antes de
    // avisar a los NPCs y señales que recalculen rutas.
    // ------------------------------------------------------------------------
    IEnumerator NotificarTrasCarving()
    {
        // Pausa hasta el siguiente fotograma (cuadro 1 de actualización del NavMesh).
        yield return null;

        // Pausa un fotograma adicional (cuadro 2) para garantizar que el carving terminó.
        yield return null;

        // Emite el evento global enviando 'this' para que NPCModulo236 y SenalSalidaControlador reaccionen.
        AlActivarBloqueo?.Invoke(this);
    }
}
