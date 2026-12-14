/*
 * ============================================================================
 * SCRIPT: LucesAlarma.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Simula el corte total de energía eléctrica del Módulo 236 en el instante
 *   en que comienza la emergencia de incendio:
 *     1) Mantiene las luces de emergencia apagadas mientras todo está normal.
 *     2) Al sonar la alarma, apaga todas las luces normales del edificio y
 *        reemplaza el material emisivo de los tubos LED del techo por un
 *        material apagado.
 *     3) Atenúa la luz solar y la luz ambiental global (RenderSettings +
 *        DynamicGI) para generar una atmósfera oscura de emergencia.
 *     4) Enciende las luces de alarma y anima su intensidad de forma rítmica
 *        (efecto "latido" o pulsación) en cada fotograma mediante PingPong.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Iluminación dinámica y ambientación de emergencia: transición visual
 *     clara entre estado normal y estado de incendio (corte eléctrico +
 *     balizas/luces de emergencia pulsantes en tiempo real).
 *
 * ¿CON QUÉ OTROS SCRIPTS Y EVENTOS SE CONECTA?
 *   - Activado por: GestorEmergencia, a través de su UnityEvent
 *     [alIniciarEmergencia], que invoca el método público Activar().
 *   - Referenciado/configurado en escena por los scripts de construcción
 *     ConstructorModulo236 e InstaladorFase4 (que rellenan los arreglos de
 *     luces normales, luces de emergencia, tubos LED y luz solar).
 * ============================================================================
 */

using UnityEngine;

/// <summary>
/// Controla el corte de iluminación normal y el encendido de las luces de emergencia al sonar la alarma.
/// Al empezar la emergencia se cortan todas las luces normales del edificio y quedan solo las de emergencia.
/// </summary>
public class LucesAlarma : MonoBehaviour
{
    // Arreglo con todas las luces rojas/de emergencia distribuidas en pasillos y salidas.
    [Header("Luces de Emergencia (se encienden al sonar la alarma)")]
    [SerializeField] Light[] luces;

    // Arreglo con las luces blancas de iluminación cotidiana del edificio que se apagarán.
    [Header("Luces Normales (se cortan al iniciar la emergencia)")]
    [SerializeField] Light[] lucesNormales;

    // Renderers de las luminarias/tubos LED del techo para quitarles el brillo visual.
    [SerializeField] Renderer[] tubosLEDNormales;

    // Material no emisivo (apagado) que se asigna a los tubos LED al producirse el apagón.
    [SerializeField] Material materialTuboApagado;

    // Referencia a la luz direccional principal (el Sol de la escena).
    [Header("Ambiente / Sol")]
    [SerializeField] Light sol;

    // Intensidad pico que alcanzan las luces de emergencia durante su latido.
    [SerializeField] float intensidadMaxima = 6.5f;

    // Velocidad de oscilación de la pulsación luminosa (ciclos por segundo).
    [SerializeField] float velocidad = 2.4f;

    // Intensidad reducida que adopta el Sol durante el incendio para oscurecer el edificio.
    [SerializeField] float intendidadSolEmergencia = 0.25f;

    // Intensidad reducida de la iluminación ambiental del cielo (skybox) durante la emergencia.
    [SerializeField] float intensidadCieloEmergencia = 0.18f;

    // Bandera que indica si el modo de luces de emergencia ya fue activado.
    bool activas;

    // ------------------------------------------------------------------------
    // Awake(): Se ejecuta automáticamente al cargar el objeto, antes de Start().
    // Garantiza que todas las luces de emergencia comiencen apagadas mientras
    // el edificio funciona en estado normal.
    // ------------------------------------------------------------------------
    void Awake()
    {
        // Verifica que el arreglo de luces de emergencia esté inicializado para evitar errores.
        if (luces != null)
        {
            // Recorre una por una todas las luces de emergencia registradas.
            foreach (Light luz in luces)
            {
                // Si la referencia no es nula, desactiva el componente Light.
                if (luz != null) luz.enabled = false;
            }
        }
    }

    // ------------------------------------------------------------------------
    // Activar(): Método público disparado por GestorEmergencia al sonar la
    // alarma. Ejecuta el apagón general en 3 pasos: apaga luces/tubos normales,
    // oscurece el ambiente/sol y enciende únicamente las luces de emergencia.
    // ------------------------------------------------------------------------
    public void Activar()
    {
        // Si ya estaban activas, sale para no repetir el proceso innecesariamente.
        if (activas) return;

        // Marca el estado como activo para habilitar el parpadeo en Update().
        activas = true;

        // 1. Cortar todas las luces normales del edificio
        // Verifica que existan luces normales asignadas en el arreglo.
        if (lucesNormales != null)
        {
            // Recorre cada luz normal del Módulo 236.
            foreach (Light luzNorm in lucesNormales)
            {
                // Apaga la luz normal si la referencia es válida.
                if (luzNorm != null) luzNorm.enabled = false;
            }
        }

        // Apagar emisión visual de los tubos LED del techo
        // Comprueba que existan tubos LED y un material de reemplazo configurado.
        if (tubosLEDNormales != null && materialTuboApagado != null)
        {
            // Recorre cada malla (Renderer) de tubo fluorescente/LED del techo.
            foreach (Renderer r in tubosLEDNormales)
            {
                // Cambia sharedMaterial (sin instanciar copias en memoria) para que el tubo se vea apagado.
                if (r != null) r.sharedMaterial = materialTuboApagado;
            }
        }

        // 2. Atenuar luz solar y ambiente para que destaquen las luces de emergencia
        // Reduce la intensidad del Sol si la luz direccional está asignada.
        if (sol != null) sol.intensity = intendidadSolEmergencia;

        // Baja la intensidad de la luz ambiental global de la escena.
        RenderSettings.ambientIntensity = intensidadCieloEmergencia;

        // Fuerza a Unity a recalcular los reflejos e iluminación global dinámica con el nuevo ambiente oscuro.
        DynamicGI.UpdateEnvironment();

        // 3. Encender solo las luces de emergencia
        // Verifica que el arreglo de luces de emergencia no sea nulo.
        if (luces != null)
        {
            // Recorre cada luz de emergencia del edificio.
            foreach (Light luz in luces)
            {
                // Habilita la luz de emergencia para que empiece a iluminar y pulsar.
                if (luz != null) luz.enabled = true;
            }
        }

        // Registra en la consola cuántas luces normales se apagaron y cuántas de emergencia quedaron encendidas.
        Debug.Log($"[FICCT] Corte de energía: {(lucesNormales != null ? lucesNormales.Length : 0)} luces normales apagadas, {(luces != null ? luces.Length : 0)} luces de emergencia activas.");
    }

    // ------------------------------------------------------------------------
    // Update(): Se ejecuta una vez por cada fotograma.
    // Mientras la emergencia esté activa, calcula una onda triangular suave
    // (efecto latido) y actualiza la intensidad de todas las luces de alarma.
    // ------------------------------------------------------------------------
    void Update()
    {
        // Si la emergencia aún no está activa o no hay luces asignadas, no hace nada este frame.
        if (!activas || luces == null) return;

        // Calcula un factor oscilante entre 0.35 (brillo mínimo) y 1.0 (brillo máximo):
        // Mathf.PingPong rebota continuamente entre 0 y 1 a la rapidez indicada por 'velocidad'.
        float latido = 0.35f + 0.65f * Mathf.PingPong(Time.time * velocidad, 1f);

        // Recorre todas las luces de emergencia para aplicarles la misma pulsación sincronizada.
        foreach (Light luz in luces)
        {
            // Si la luz es válida, ajusta su intensidad proporcionalmente al latido y la intensidad máxima.
            if (luz != null)
                luz.intensity = latido * intensidadMaxima;
        }
    }
}
