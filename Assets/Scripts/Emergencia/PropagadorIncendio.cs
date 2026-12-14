/*
 * ============================================================================
 * SCRIPT: PropagadorIncendio.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Controla la expansión progresiva del incendio y del humo a lo largo de los
 *   pisos del Módulo 236 en "oleadas" temporizadas mediante una corrutina.
 *   Cada oleada indica en qué segundo se activa, qué focos de fuego enciende,
 *   qué zonas de humo activa, qué mensaje muestra en el HUD y, opcionalmente,
 *   qué Puerta Corta-Humo puede frenarla: si el jugador cerró esa puerta antes
 *   de que llegue la oleada, el fuego y el humo no avanzan hacia esa zona.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Propagación temporal dinámica del fuego y el humo por fases/oleadas
 *     implementada mediante corrutinas de Unity (IEnumerator + WaitForSeconds).
 *   - Interacción estratégica del jugador con puertas corta-humo/cortafuego
 *     que tienen un efecto real sobre la simulación deteniendo la propagación.
 *
 * ¿CON QUÉ OTROS SCRIPTS Y EVENTOS SE CONECTA?
 *   - Activado por: GestorEmergencia (a través de alIniciarEmergencia ->
 *     IniciarPropagacion()).
 *   - Activa: FocoIncendio (método Encender()) y ZonaHumo (método ActivarHumo()).
 *   - Consulta estado de: PuertaInteractiva (propiedad EstaCerrada) para saber
 *     si una Puerta Corta-Humo bloqueó el avance de la oleada.
 *   - Envía avisos en pantalla mediante: InteractorJugador.Instancia.MostrarAviso().
 * ============================================================================
 */

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controla la propagación temporal del fuego y el humo por todo el Módulo 236 mediante corrutinas.
/// Si el jugador cierra la Puerta Corta-Humo del Piso 2, las oleadas protegidas por esa puerta se detienen.
/// </summary>
public class PropagadorIncendio : MonoBehaviour
{
    // Clase de datos marcada como [Serializable] para poder editar la lista de oleadas
    // directamente desde el Inspector de Unity (o desde InstaladorFase2).
    [Serializable]
    public class OleadaPropagacion
    {
        // Nombre identificador de la oleada (útil para avisos y mensajes de consola).
        public string nombreOleada;

        // Momento exacto (en segundos desde el inicio de la alarma) en que se dispara esta oleada.
        public float segundosDesdeInicio;

        // Focos de incendio (pequeños o grandes) que se encenderán cuando llegue esta oleada.
        public FocoIncendio[] focosAEncender;

        // Volúmenes de humo denso que se activarán y expandirán en esta oleada.
        public ZonaHumo[] zonasHumoAActivar;

        // Referencia opcional a una Puerta Corta-Humo: si está cerrada al llegar el turno, frena la oleada.
        public PuertaInteractiva puertaQueFrenaEstaOleada;

        // Texto de alerta que se mostrará en el HUD del jugador al activarse la oleada.
        [TextArea] public string avisoHUD;
    }

    // Lista ordenada de oleadas configuradas para propagar el siniestro por el edificio.
    [Header("Oleadas de Propagación (Corrutina)")]
    [SerializeField] List<OleadaPropagacion> oleadas = new List<OleadaPropagacion>();

    // Bandera que indica si la propagación ya comenzó (evita lanzarla dos veces).
    bool propagando;

    // Referencia a la corrutina en ejecución (permite identificarla o detenerla si hiciera falta).
    Coroutine corrutinaPropagacion;

    // Propiedad pública de solo lectura para consultar si el incendio está propagándose.
    public bool EstaPropagando => propagando;

    // ------------------------------------------------------------------------
    // IniciarPropagacion(): Método público invocado desde GestorEmergencia al
    // sonar la alarma. Arranca una única vez la corrutina EjecutarOleadas().
    // ------------------------------------------------------------------------
    /// <summary>
    /// Invocado desde GestorEmergencia al sonar la alarma de incendio.
    /// </summary>
    public void IniciarPropagacion()
    {
        // Si la propagación ya se encontraba en marcha, sale para no duplicar oleadas.
        if (propagando) return;

        // Marca el propagador como activo.
        propagando = true;

        // Inicia la corrutina que irá esperando y disparando cada oleada cronológicamente.
        corrutinaPropagacion = StartCoroutine(EjecutarOleadas());
    }

    // ------------------------------------------------------------------------
    // EjecutarOleadas(): Corrutina principal que ordena las oleadas por tiempo,
    // espera el intervalo correspondiente hasta cada una, verifica si una
    // Puerta Corta-Humo cerrada bloquea su avance y, si no está bloqueada,
    // enciende los focos de fuego, activa las zonas de humo y muestra el aviso.
    // ------------------------------------------------------------------------
    IEnumerator EjecutarOleadas()
    {
        // Acumulador del tiempo (en segundos) que ya pasó desde que inició la propagación.
        float tiempoTranscurrido = 0f;

        // Ordenar oleadas por tiempo de activación
        // Ordena la lista de menor a mayor según segundosDesdeInicio usando una función lambda,
        // garantizando el orden cronológico incluso si se cargaron desordenadas en el Inspector.
        oleadas.Sort((a, b) => a.segundosDesdeInicio.CompareTo(b.segundosDesdeInicio));

        // Recorre secuencialmente cada oleada de propagación ya ordenada.
        foreach (OleadaPropagacion oleada in oleadas)
        {
            // Calcula cuánto tiempo falta esperar desde el instante actual hasta esta oleada
            // (Mathf.Max evita valores negativos si dos oleadas comparten el mismo segundo).
            float espera = Mathf.Max(0f, oleada.segundosDesdeInicio - tiempoTranscurrido);

            // Si todavía queda tiempo por esperar antes de esta oleada...
            if (espera > 0f)
            {
                // Pausa la corrutina durante 'espera' segundos sin detener el resto del juego.
                yield return new WaitForSeconds(espera);

                // Actualiza el reloj interno acumulado tras completarse la espera.
                tiempoTranscurrido += espera;
            }

            // Verificar si una puerta corta-humo cerrada bloquea esta propagación
            // Comprueba si esta oleada depende de una puerta corta-humo y si el jugador ya la cerró.
            if (oleada.puertaQueFrenaEstaOleada != null && oleada.puertaQueFrenaEstaOleada.EstaCerrada)
            {
                // Felicita al jugador en el HUD confirmándole que su acción contuvo la propagación.
                InteractorJugador.Instancia?.MostrarAviso(
                    $"¡Bien hecho! La Puerta Corta-Humo detuvo la propagación ({oleada.nombreOleada}).", 4.5f);

                // Registra en consola que la oleada fue frenada por la puerta.
                Debug.Log($"[FICCT] Propagación frenada por Puerta Corta-Humo en oleada: {oleada.nombreOleada}");

                // Salta directamente a la siguiente oleada sin encender fuego ni humo de esta.
                continue;
            }

            // Si la oleada tiene focos de incendio configurados...
            if (oleada.focosAEncender != null)
            {
                // Recorre cada foco asignado a esta oleada.
                foreach (FocoIncendio foco in oleada.focosAEncender)
                {
                    // Si el foco existe, lo enciende (activa llamas, luz, sonido y daño).
                    if (foco != null) foco.Encender();
                }
            }

            // Si la oleada tiene zonas de humo configuradas...
            if (oleada.zonasHumoAActivar != null)
            {
                // Recorre cada volumen de humo asignado a esta oleada.
                foreach (ZonaHumo zh in oleada.zonasHumoAActivar)
                {
                    // Si la zona es válida, la activa para iniciar sus partículas y expansión.
                    if (zh != null) zh.ActivarHumo();
                }
            }

            // Si se redactó un aviso específico para el HUD en esta oleada...
            if (!string.IsNullOrEmpty(oleada.avisoHUD))
            {
                // Muestra el mensaje de advertencia al jugador durante 4.5 segundos.
                InteractorJugador.Instancia?.MostrarAviso(oleada.avisoHUD, 4.5f);
            }

            // Imprime en consola el nombre de la oleada activada y el segundo exacto (con 1 decimal).
            Debug.Log($"[FICCT] Oleada de incendio activada: {oleada.nombreOleada} (t={tiempoTranscurrido:F1}s)");
        }
    }
}
