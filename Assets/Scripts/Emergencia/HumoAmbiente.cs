/*
 * ============================================================================
 * SCRIPT: HumoAmbiente.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Controla la niebla global de la escena (RenderSettings.fog) para simular
 *   cómo el humo del incendio invade progresivamente el ambiente y reduce la
 *   visibilidad del jugador a lo largo de la emergencia.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Ambientación realista de incendio con reducción gradual de visibilidad
 *     usando iluminación y niebla dinámica de Unity (RenderSettings).
 *   - Escalado progresivo del peligro en tiempo real (la densidad crece desde 0
 *     hasta densidadMaxima durante segundosHastaMaximo).
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - GestorEmergencia.cs: invoca el método público Activar() cuando se dispara
 *     la alarma o inicia la emergencia del simulacro.
 *   - Unity RenderSettings: modifica las propiedades globales fog, fogMode,
 *     fogColor y fogDensity del motor de renderizado.
 * ============================================================================
 */

using UnityEngine;

public class HumoAmbiente : MonoBehaviour
{

    // Tono grisáceo del humo que cubrirá progresivamente el edificio.
    [SerializeField] Color colorHumo = new Color(0.35f, 0.35f, 0.35f);
    // Densidad tope de la niebla exponencial (a mayor valor, menor distancia de visión).
    [SerializeField] float densidadMaxima = 0.06f;
    // Tiempo en segundos que tardará el humo ambiental en alcanzar su densidad máxima.
    [SerializeField] float segundosHastaMaximo = 30;

    // Bandera que indica si la propagación del humo global ya fue activada.
    bool activo;

    // ------------------------------------------------------------------------
    // Activar(): Método público llamado por GestorEmergencia al iniciar el incendio.
    // Habilita la niebla global en modo ExponentialSquared, aplica el color del
    // humo y comienza con densidad 0 para que crezca de forma gradual.
    // ------------------------------------------------------------------------
    public void Activar()
    {
        // Permite que Update() empiece a incrementar la densidad cada fotograma.
        activo = true;
        // Activa la niebla global en la configuración de renderizado de la escena.
        RenderSettings.fog = true;
        // Usa el modo ExponentialSquared porque produce una pérdida de visibilidad densa y realista.
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        // Aplica el color grisáceo configurado para el humo.
        RenderSettings.fogColor = colorHumo;
        // Empieza en 0 para evitar un cambio brusco de pantalla al disparar la alarma.
        RenderSettings.fogDensity = 0f;
    }

    // ------------------------------------------------------------------------
    // Update(): Se ejecuta una vez por fotograma.
    // Incrementa suavemente la densidad de la niebla hasta alcanzar densidadMaxima.
    // ------------------------------------------------------------------------
    void Update()
    {
        // Si el humo ambiental aún no se activó, sale sin modificar RenderSettings.
        if (!activo)
        {
            return;
        }

        // Calcula cuánto debe aumentar la densidad en este fotograma (tasa constante independiente de los FPS).
        float paso = densidadMaxima / segundosHastaMaximo * Time.deltaTime;
        // Avanza la densidad actual hacia densidadMaxima sin sobrepasarla nunca.
        RenderSettings.fogDensity = Mathf.MoveTowards(RenderSettings.fogDensity, densidadMaxima, paso);
    }
}
