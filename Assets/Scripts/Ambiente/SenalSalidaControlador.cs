/*
 * ============================================================================
 * SCRIPT: SenalSalidaControlador.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Controla dinámicamente las señales luminosas de salida del Módulo 236
 *   mediante un shader personalizado hecho con Shader Graph
 *   (SG_SenalSalidaFICCT.shadergraph). Cambia el color, brillo, velocidad de
 *   parpadeo y texto del cartel según 3 estados: Normal, Emergencia y
 *   SalidaBloqueada, utilizando MaterialPropertyBlock para máxima eficiencia.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Integración de Shader Graph propio controlado desde código C# en tiempo
 *     real según el estado del simulacro.
 *   - Señalética inteligente de evacuación que advierte visualmente cuando una
 *     ruta se bloquea dinámicamente durante el incendio.
 *   - Optimización gráfica: usa Shader.PropertyToID y MaterialPropertyBlock
 *     para modificar propiedades por instancia sin duplicar materiales en GPU.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - GestorEmergencia.cs: se suscribe al evento estático
 *     AlIniciarEmergenciaGlobal para pasar la señal de Normal a Emergencia.
 *   - BloqueoRutaDinamico.cs: se suscribe al evento estático AlActivarBloqueo
 *     para cambiar la salida principal bloqueada a rojo parpadeante ("SALIDA BLOQUEADA").
 *   - SG_SenalSalidaFICCT.shadergraph: shader cuyas propiedades _Color_Base,
 *     _Pulso, _Intensidad y _Velocidad son modificadas por este script.
 *   - InstaladorFase4.cs (Editor): adjunta y configura este script en los letreros.
 * ============================================================================
 */

using TMPro;
using UnityEngine;

/// <summary>
/// Controla una señal de salida usando el material basado en Shader Graph (SG_SenalSalidaFICCT.shadergraph).
/// Cambia color y parpadeo según 3 estados: Normal, Emergencia y SalidaBloqueada.
/// </summary>
public class SenalSalidaControlador : MonoBehaviour
{
    // Enumeración que define los tres estados visuales posibles de una señal de salida.
    public enum EstadoSenal
    {
        // Estado previo a la alarma: verde estable sin parpadeo.
        Normal,
        // Estado durante el incendio: verde brillante con pulso moderado guiando la evacuación.
        Emergencia,
        // Estado cuando esa salida queda obstruida: rojo intenso con parpadeo rápido de alerta.
        SalidaBloqueada
    }

    [Header("Referencias")]
    // Componente Renderer de la placa luminosa que usa el material del Shader Graph.
    [SerializeField] Renderer renderizadorPlaca;
    // Componente TextMeshPro 3D que muestra el texto sobre la señal (ej. "SALIDA" o "SALIDA BLOQUEADA").
    [SerializeField] TextMeshPro textoSenal;
    // Indica si esta señal corresponde a la salida principal que se bloqueará dinámicamente durante la emergencia.
    [SerializeField] bool esSalidaPrincipalBloqueable = false;

    [Header("Colores Shader Graph")]
    // Color verde sobrio usado en el estado Normal.
    [SerializeField] Color colorNormal = new Color(0.10f, 0.72f, 0.28f, 1f);
    // Color verde luminoso usado en el estado de Emergencia.
    [SerializeField] Color colorEmergencia = new Color(0.18f, 1.0f, 0.38f, 1f);
    // Color rojo de peligro usado cuando la salida queda bloqueada.
    [SerializeField] Color colorBloqueada = new Color(1.0f, 0.08f, 0.06f, 1f);

    // Identificadores numéricos precalculados de las propiedades del Shader Graph (más rápido que pasar strings cada vez).
    // Propiedad de color base del shader.
    static readonly int PropColorBase = Shader.PropertyToID("_Color_Base");
    // Propiedad que activa (1) o desactiva (0) el efecto de parpadeo/pulso en el shader.
    static readonly int PropPulso = Shader.PropertyToID("_Pulso");
    // Propiedad que controla la intensidad emisiva (brillo HDR) de la señal.
    static readonly int PropIntensidad = Shader.PropertyToID("_Intensidad");
    // Propiedad que controla la frecuencia/velocidad del parpadeo en el shader.
    static readonly int PropVelocidad = Shader.PropertyToID("_Velocidad");

    // Bloque de propiedades por instancia: permite personalizar cada señal sin clonar el Material en memoria.
    MaterialPropertyBlock mpb;
    // Estado actual en el que se encuentra esta señal de salida.
    EstadoSenal estadoActual = EstadoSenal.Normal;
    // Guarda el texto original del letrero (ej. "SALIDA PRINCIPAL") para poder restaurarlo si vuelve a Normal/Emergencia.
    string textoOriginal;

    // Propiedad pública de solo lectura que expone el estado actual de la señal.
    public EstadoSenal EstadoActual => estadoActual;

    // Awake se ejecuta al crearse el objeto antes de Start.
    // Inicializa el MaterialPropertyBlock, autodetecta el Renderer y TextMeshPro si faltan, y respalda el texto original.
    void Awake()
    {
        // Instancia el MaterialPropertyBlock que se reutilizará cada vez que cambie el estado.
        mpb = new MaterialPropertyBlock();
        // Si el Renderer no fue asignado manualmente, lo busca en este objeto o en sus hijos.
        if (renderizadorPlaca == null)
            renderizadorPlaca = GetComponentInChildren<Renderer>();
        // Si el texto 3D no fue asignado manualmente, lo busca en este objeto o en sus hijos.
        if (textoSenal == null)
            textoSenal = GetComponentInChildren<TextMeshPro>();
        // Si existe el texto, guarda su cadena inicial para poder restaurarla después.
        if (textoSenal != null)
            textoOriginal = textoSenal.text;
    }

    // OnEnable se ejecuta al activarse el componente.
    // Suscribe esta señal a los eventos globales de inicio de emergencia y de bloqueo de ruta.
    void OnEnable()
    {
        // Escucha el evento global cuando se activa la alarma de incendio.
        GestorEmergencia.AlIniciarEmergenciaGlobal += OnEmergenciaIniciada;
        // Escucha el evento global cuando se bloquea dinámicamente la salida principal.
        BloqueoRutaDinamico.AlActivarBloqueo += OnRutaBloqueada;
    }

    // OnDisable se ejecuta al desactivarse o destruirse el componente.
    // Cancela las suscripciones a los eventos estáticos para evitar fugas de memoria o llamadas a objetos destruidos.
    void OnDisable()
    {
        // Desuscribe el manejador de inicio de emergencia.
        GestorEmergencia.AlIniciarEmergenciaGlobal -= OnEmergenciaIniciada;
        // Desuscribe el manejador de bloqueo de ruta.
        BloqueoRutaDinamico.AlActivarBloqueo -= OnRutaBloqueada;
    }

    // Start se ejecuta una vez al arrancar la escena.
    // Inicializa visualmente la señal en estado Normal (verde estable).
    void Start()
    {
        // Aplica los parámetros del shader correspondientes al estado Normal.
        AplicarEstado(EstadoSenal.Normal);
    }

    // Manejador del evento GestorEmergencia.AlIniciarEmergenciaGlobal.
    // Cambia la señal a modo Emergencia siempre y cuando no se encuentre ya marcada como bloqueada.
    void OnEmergenciaIniciada()
    {
        // Evita sobrescribir el estado SalidaBloqueada si la salida ya había sido bloqueada antes.
        if (estadoActual != EstadoSenal.SalidaBloqueada)
            AplicarEstado(EstadoSenal.Emergencia);
    }

    // Manejador del evento BloqueoRutaDinamico.AlActivarBloqueo.
    // Si esta señal corresponde a la salida principal bloqueable, cambia inmediatamente a alerta roja de SalidaBloqueada.
    void OnRutaBloqueada(BloqueoRutaDinamico bloqueo)
    {
        // Solo afecta a las señales marcadas como salida principal bloqueable; las salidas alternas siguen en verde.
        if (esSalidaPrincipalBloqueable)
            AplicarEstado(EstadoSenal.SalidaBloqueada);
    }

    // Aplica visualmente un nuevo EstadoSenal actualizando las propiedades del Shader Graph
    // mediante MaterialPropertyBlock y modificando el texto del letrero si corresponde.
    public void AplicarEstado(EstadoSenal nuevoEstado)
    {
        // Actualiza la variable interna con el nuevo estado solicitado.
        estadoActual = nuevoEstado;
        // Si no hay Renderer asignado, no se pueden enviar propiedades al shader y sale del método.
        if (renderizadorPlaca == null) return;

        // Lee el bloque de propiedades actual del Renderer para no perder otros datos previos.
        renderizadorPlaca.GetPropertyBlock(mpb);

        // Evalúa el estado actual para configurar color, pulso, intensidad emisiva, velocidad y texto.
        switch (estadoActual)
        {
            case EstadoSenal.Normal:
                // Envía color verde normal al shader.
                mpb.SetColor(PropColorBase, colorNormal);
                // Desactiva el parpadeo (0 = luz fija).
                mpb.SetFloat(PropPulso, 0f);
                // Establece una intensidad moderada de iluminación.
                mpb.SetFloat(PropIntensidad, 0.85f);
                // Sin velocidad de parpadeo en estado normal.
                mpb.SetFloat(PropVelocidad, 0f);
                // Restaura el texto original de la señal si existe.
                if (textoSenal != null && !string.IsNullOrEmpty(textoOriginal))
                    textoSenal.text = textoOriginal;
                break;

            case EstadoSenal.Emergencia:
                // Envía color verde brillante de emergencia al shader.
                mpb.SetColor(PropColorBase, colorEmergencia);
                // Activa el efecto de pulso (1 = encendido).
                mpb.SetFloat(PropPulso, 1f);
                // Aumenta la intensidad emisiva para que destaque incluso con humo en el pasillo.
                mpb.SetFloat(PropIntensidad, 2.6f);
                // Configura una velocidad de parpadeo moderada (4.0) que indica ruta segura activa.
                mpb.SetFloat(PropVelocidad, 4.0f);
                // Mantiene o restaura el texto original de la salida.
                if (textoSenal != null && !string.IsNullOrEmpty(textoOriginal))
                    textoSenal.text = textoOriginal;
                break;

            case EstadoSenal.SalidaBloqueada:
                // Envía color rojo de peligro al shader.
                mpb.SetColor(PropColorBase, colorBloqueada);
                // Activa el parpadeo de alerta.
                mpb.SetFloat(PropPulso, 1f);
                // Intensidad máxima (3.6) para advertir claramente que no se puede pasar por ahí.
                mpb.SetFloat(PropIntensidad, 3.6f);
                // Parpadeo rápido y urgente (10.5) que diferencia visualmente el peligro de una salida normal.
                mpb.SetFloat(PropVelocidad, 10.5f);
                // Cambia el letrero 3D para informar explícitamente al jugador que la salida está bloqueada.
                if (textoSenal != null)
                    textoSenal.text = "SALIDA BLOQUEADA";
                break;
        }

        // Envía el MaterialPropertyBlock modificado de vuelta al Renderer para que la GPU renderice el cambio.
        renderizadorPlaca.SetPropertyBlock(mpb);
    }
}
