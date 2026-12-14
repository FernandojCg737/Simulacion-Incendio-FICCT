/*
 * ============================================================================
 * SCRIPT: ZonaHumo.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Representa un volumen físico de humo denso (basado en un BoxCollider en
 *   modo Trigger y un ParticleSystem). Cuando se activa durante el incendio:
 *     1) Habilita el collider trigger y reproduce las partículas de humo.
 *     2) Inicia una corrutina (ExpandirHumo) que hace crecer progresivamente
 *        el área horizontal (ejes X y Z) del collider mediante interpolación
 *        lineal (Mathf.Lerp), simulando cómo el humo se extiende por el pasillo.
 *     3) Detecta la entrada y salida del jugador para que SaludJugador aplique
 *        daño diferencial según si camina de pie o agachado.
 *     4) Permite disipar el humo cuando el foco asociado es extinguido.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Zonas volumétricas de humo con expansión temporal controlada mediante
 *     corrutinas (IEnumerator).
 *   - Detección por volúmenes Trigger (OnTriggerEnter / OnTriggerExit) para
 *     alimentar la mecánica de daño diferencial por postura en humo.
 *
 * ¿CON QUÉ OTROS SCRIPTS Y EVENTOS SE CONECTA?
 *   - Activada por: PropagadorIncendio (llama a ActivarHumo() en sus oleadas)
 *     o automáticamente en Start() si activaAlInicio está marcado.
 *   - Disipada por: FocoIncendio (llama a DisiparHumo() cuando el jugador
 *     apaga el foco pequeño correspondiente con el extintor).
 *   - Notifica a: SaludJugador mediante EntrarZonaHumo(this) y
 *     SalirZonaHumo(this).
 * ============================================================================
 */

using System.Collections;
using UnityEngine;

/// <summary>
/// Zona volumétrica de humo denso. Se activa y expande mediante corrutinas durante la propagación.
/// Notifica a SaludJugador para aplicar daño diferencial (más rápido de pie que agachado).
/// </summary>
// Garantiza automáticamente en Unity que cualquier GameObject con este script tenga un BoxCollider.
[RequireComponent(typeof(BoxCollider))]
public class ZonaHumo : MonoBehaviour
{
    // Sistema de partículas que dibuja visualmente la nube densa de humo.
    [Header("Referencias")]
    [SerializeField] ParticleSystem particulasHumo;

    // Si es true, esta zona de humo comienza activa desde que inicia la escena.
    [Header("Crecimiento por Corrutina")]
    [SerializeField] bool activaAlInicio = false;

    // Fracción inicial del tamaño horizontal del collider al momento de activarse (35%).
    [SerializeField] float escalaInicial = 0.35f;

    // Fracción final del tamaño horizontal del collider al terminar de expandirse (100%).
    [SerializeField] float escalaFinal = 1.0f;

    // Duración en segundos que tarda el humo en expandirse desde escalaInicial hasta escalaFinal.
    [SerializeField] float segundosCrecimiento = 14f;

    // Bandera que indica si esta zona de humo está actualmente activa y causando daño.
    bool humoActivo;

    // Guarda las dimensiones originales (X, Y, Z) del BoxCollider antes de escalarlo.
    Vector3 tamanoBaseCollider;

    // Referencia cacheada al componente BoxCollider de este objeto.
    BoxCollider col;

    // Propiedad pública de solo lectura consultada por SaludJugador para verificar si el humo sigue activo.
    public bool HumoActivo => humoActivo;

    // ------------------------------------------------------------------------
    // Awake(): Se ejecuta al cargar el objeto antes de Start().
    // Configura el BoxCollider como trigger, guarda su tamaño base, busca las
    // partículas si no se asignaron y apaga el humo si no debe iniciar activo.
    // ------------------------------------------------------------------------
    void Awake()
    {
        // Obtiene la referencia al BoxCollider exigido por [RequireComponent].
        col = GetComponent<BoxCollider>();

        // Marca el collider como Trigger para detectar al jugador sin bloquearlo físicamente.
        col.isTrigger = true;

        // Almacena el tamaño original configurado en la escena para usarlo como base de la interpolación.
        tamanoBaseCollider = col.size;

        // Si no se arrastró el ParticleSystem en el Inspector, lo busca en los objetos hijos.
        if (particulasHumo == null)
            particulasHumo = GetComponentInChildren<ParticleSystem>();

        // Si esta zona debe esperar a ser activada por una oleada de PropagadorIncendio...
        if (!activaAlInicio)
        {
            // Deja la bandera en falso (sin humo todavía).
            humoActivo = false;

            // Deshabilita el collider para que no dispare eventos de trigger antes de tiempo.
            col.enabled = false;

            // Detiene y borra por completo cualquier partícula remanente (incluyendo hijos).
            if (particulasHumo != null) particulasHumo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // ------------------------------------------------------------------------
    // Start(): Se ejecuta al iniciar la escena.
    // Si activaAlInicio es verdadero, enciende la zona de humo de inmediato.
    // ------------------------------------------------------------------------
    void Start()
    {
        // Verifica la configuración inicial para decidir si activa el humo automáticamente.
        if (activaAlInicio)
            ActivarHumo();
    }

    // ------------------------------------------------------------------------
    // ActivarHumo(): Método público llamado por PropagadorIncendio (o Start).
    // Habilita el volumen de detección, enciende las partículas visuales y
    // lanza la corrutina de expansión gradual del humo.
    // ------------------------------------------------------------------------
    public void ActivarHumo()
    {
        // Evita volver a activar y relanzar la corrutina si el humo ya está activo.
        if (humoActivo) return;

        // Marca la zona como activa.
        humoActivo = true;

        // Activa el BoxCollider trigger para comenzar a detectar la presencia del jugador.
        col.enabled = true;

        // Reproduce el sistema de partículas de humo denso.
        if (particulasHumo != null) particulasHumo.Play();

        // Inicia la corrutina que expande el tamaño del collider a lo largo del tiempo.
        StartCoroutine(ExpandirHumo());
    }

    // ------------------------------------------------------------------------
    // DisiparHumo(): Método público llamado por FocoIncendio cuando el jugador
    // apaga el fuego asociado con el extintor. Detiene el crecimiento del humo,
    // desactiva el trigger y apaga la emisión de partículas.
    // ------------------------------------------------------------------------
    public void DisiparHumo()
    {
        // Marca la zona como inactiva (SaludJugador la limpiará automáticamente en su Update).
        humoActivo = false;

        // Detiene la corrutina ExpandirHumo() si todavía estaba creciendo.
        StopAllCoroutines();

        // Desactiva el collider para que el jugador deje de recibir daño al pasar por aquí.
        col.enabled = false;

        // Detiene la emisión de nuevas partículas de humo para que la nube se disipe visualmente.
        if (particulasHumo != null) particulasHumo.Stop();
    }

    // ------------------------------------------------------------------------
    // ExpandirHumo(): Corrutina que incrementa suavemente el área horizontal
    // (X y Z) del BoxCollider desde escalaInicial hasta escalaFinal durante
    // 'segundosCrecimiento', manteniendo fija la altura (Y) del pasillo.
    // ------------------------------------------------------------------------
    IEnumerator ExpandirHumo()
    {
        // Cronómetro local en segundos transcurridos desde que comenzó la expansión.
        float t = 0f;

        // Repite cada fotograma mientras no se haya completado el tiempo y el humo siga activo.
        while (t < segundosCrecimiento && humoActivo)
        {
            // Suma el tiempo transcurrido en el último fotograma.
            t += Time.deltaTime;

            // Interpola linealmente entre escalaInicial y escalaFinal según el progreso normalizado [0..1].
            float factor = Mathf.Lerp(escalaInicial, escalaFinal, Mathf.Clamp01(t / segundosCrecimiento));

            // Escala solo los ejes horizontales X y Z del collider, preservando la altura Y original.
            col.size = new Vector3(tamanoBaseCollider.x * factor, tamanoBaseCollider.y, tamanoBaseCollider.z * factor);

            // Espera hasta el próximo fotograma para continuar la animación suavemente.
            yield return null;
        }

        // Al terminar el ciclo, si el humo no fue disipado, fija el tamaño final exacto del collider.
        if (humoActivo)
            col.size = tamanoBaseCollider * escalaFinal;
    }

    // ------------------------------------------------------------------------
    // OnTriggerEnter(): Callback físico de Unity ejecutado cuando otro collider
    // entra en el volumen de esta zona de humo. Si pertenece al jugador, le
    // avisa a SaludJugador para que comience a aplicar daño por humo.
    // ------------------------------------------------------------------------
    void OnTriggerEnter(Collider otro)
    {
        // Si el humo está inactivo, ignora cualquier entrada al trigger.
        if (!humoActivo) return;

        // Busca el componente SaludJugador en el objeto entrante o en alguno de sus padres.
        SaludJugador salud = otro.GetComponentInParent<SaludJugador>();

        // Si quien entró es el jugador, registra esta ZonaHumo en su conjunto de zonas activas.
        if (salud != null) salud.EntrarZonaHumo(this);
    }

    // ------------------------------------------------------------------------
    // OnTriggerExit(): Callback físico de Unity ejecutado cuando un collider
    // sale del volumen de humo. Notifica a SaludJugador para dejar de contar
    // esta zona.
    // ------------------------------------------------------------------------
    void OnTriggerExit(Collider otro)
    {
        // Busca el componente SaludJugador en el objeto saliente o en sus padres.
        SaludJugador salud = otro.GetComponentInParent<SaludJugador>();

        // Si quien salió es el jugador, retira esta ZonaHumo de su conjunto activo.
        if (salud != null) salud.SalirZonaHumo(this);
    }
}
