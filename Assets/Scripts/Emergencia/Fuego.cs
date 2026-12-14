/*
 * ============================================================================
 * SCRIPT: Fuego.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Implementa un foco de fuego base/sencillo que permanece apagado hasta que
 *   inicia la emergencia. Al encenderse activa partículas de llamas y humo,
 *   audio y una luz dinámica con parpadeo por ruido Perlin, y quema al jugador
 *   si entra en su Box Collider configurado como Trigger.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Efectos visuales y sonoros de emergencia (ParticleSystem de llamas/humo,
 *     Light con parpadeo dinámico y AudioSource).
 *   - Detección física de zonas de peligro mediante Trigger (OnTriggerEnter /
 *     OnTriggerExit) que afectan la salud del jugador.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - GestorEmergencia.cs: invoca el método público Encender() mediante el
 *     UnityEvent "Al Iniciar Emergencia" cuando comienza el simulacro.
 *   - SaludJugador.cs: recibe la llamada Prender() en cada fotograma mientras
 *     el jugador permanezca dentro del área del fuego.
 * ============================================================================
 */

using UnityEngine;
 
// Un foco de fuego. Está apagado hasta que empieza la emergencia.
// Encendido, quema al jugador que entra en su zona.
public class Fuego : MonoBehaviour
{
    [Header("Partes del fuego")]
    // Sistema de partículas que representa las llamas.
    [SerializeField] ParticleSystem llamas;
    // Sistema de partículas que genera humo encima del fuego.
    [SerializeField] ParticleSystem humo;
    // Luz puntual que proyecta el resplandor anaranjado del incendio.
    [SerializeField] Light luz;
    // Fuente de audio 3D con el sonido de fuego ardiendo.
    [SerializeField] AudioSource sonido;
 
    [Header("Luz")]
    // Intensidad máxima de referencia para la luz del fuego.
    [SerializeField] float intensidadLuz = 3f;
    // Rapidez con la que oscila el parpadeo de la luz.
    [SerializeField] float velocidadParpadeo = 8f;
 
    // Estado lógico que indica si el fuego ya fue activado.
    bool encendido;
    SaludJugador jugadorDentro;   // el jugador, mientras esté dentro de la zona del fuego
 
    // ------------------------------------------------------------------------
    // Awake(): Se ejecuta al cargar el objeto antes del primer fotograma.
    // Apaga la luz inicialmente para que el fuego no ilumine antes de la emergencia.
    // ------------------------------------------------------------------------
    void Awake()
    {
        // Deshabilita el componente Light hasta que se llame a Encender().
        luz.enabled = false;
    }
 
    // La llama el evento "Al Iniciar Emergencia" del GestorEmergencia.
    // ------------------------------------------------------------------------
    // Encender(): Activa el foco de fuego y todos sus componentes audiovisuales.
    // ------------------------------------------------------------------------
    public void Encender()
    {
        // Marca el foco como encendido para habilitar el parpadeo y el daño en Update().
        encendido = true;
        // Inicia la emisión de partículas de llamas.
        llamas.Play();
        // Inicia la emisión de partículas de humo.
        humo.Play();
        // Enciende la luz puntual del fuego.
        luz.enabled = true;
        // Comienza a reproducir el audio del fuego.
        sonido.Play();
    }
 
    // ------------------------------------------------------------------------
    // Update(): Se ejecuta cada fotograma.
    // Si el fuego está encendido, hace parpadear su luz con PerlinNoise y quema
    // al jugador si se encuentra dentro de su trigger.
    // ------------------------------------------------------------------------
    void Update()
    {
        // Si todavía no se ha encendido el fuego, no hace nada en este fotograma.
        if (!encendido)
        {
            return;
        }
 
        // PerlinNoise da números entre 0 y 1 que cambian suave: la luz titila como una llama.
        float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
        // Modula la intensidad entre el 60% y el 100% de intensidadLuz para simular movimiento natural del fuego.
        luz.intensity = intensidadLuz * (0.6f + 0.4f * ruido);
 
        // Mientras el jugador siga dentro, lo mantiene en llamas.
        if (jugadorDentro != null)
        {
            // Aplica daño y estado de quemadura en el script SaludJugador.
            jugadorDentro.Prender();
        }
    }
 
    // Unity llama a estas dos funciones cuando algo entra o sale del Box Collider con Is Trigger.
    // ------------------------------------------------------------------------
    // OnTriggerEnter(): Detecta cuando un objeto entra en el volumen del fuego.
    // Si tiene SaludJugador, guarda la referencia para quemarlo en Update().
    // ------------------------------------------------------------------------
    void OnTriggerEnter(Collider otro)
    {
        // Intenta obtener el componente SaludJugador del objeto que acaba de entrar.
        SaludJugador salud = otro.GetComponent<SaludJugador>();
        // Si no es nulo, significa que entró el jugador y se registra su referencia.
        if (salud != null)
        {
            jugadorDentro = salud;
        }
    }
 
    // ------------------------------------------------------------------------
    // OnTriggerExit(): Detecta cuando un objeto sale del volumen del fuego.
    // Si era el jugador, limpia la referencia para dejar de quemarlo.
    // ------------------------------------------------------------------------
    void OnTriggerExit(Collider otro)
    {
        // Comprueba si el objeto que salió tenía el componente SaludJugador.
        if (otro.GetComponent<SaludJugador>() != null)
        {
            // Borra la referencia para detener el daño por contacto directo.
            jugadorDentro = null;
        }
    }
}
