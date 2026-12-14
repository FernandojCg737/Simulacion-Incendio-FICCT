/*
 * ============================================================================
 * SCRIPT: FocoIncendio.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Modela un foco de incendio completo dentro del edificio con dos categorías:
 *   Pequeño (apagable con el extintor) o Grande (inapagable; obliga a evacuar).
 *   Gestiona sus partículas de llamas y humo, una luz dinámica con parpadeo por
 *   ruido Perlin, sonido crepitante, su zona de humo asociada, su crecimiento
 *   progresivo mediante una Corrutina y el daño por quemadura al jugador si entra
 *   en su collider trigger.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Simulación realista de incendios con efectos visuales (ParticleSystem),
 *     iluminación dinámica (Light con PerlinNoise) y audio espacial (AudioSource).
 *   - Propagación / crecimiento dinámico del fuego en el tiempo usando Corrutinas
 *     (IEnumerator + StartCoroutine).
 *   - Diferenciación entre fuego pequeño (apagable con extintor como misión) y
 *     fuego grande (peligro mortal que obliga a evacuar).
 *   - Detección física de peligro mediante OnTriggerEnter / OnTriggerExit.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - GestorEmergencia.cs: llama a Encender() cuando se dispara la emergencia.
 *   - ControladorExtintor.cs: llama a AplicarExtintor(potencia) cuando el chorro
 *     impacta este foco.
 *   - GestorSimulacroFICCT.cs: se suscribe al evento estático AlApagarFoco para
 *     contabilizar los fuegos pequeños apagados en el HUD y el resumen final.
 *   - ZonaHumo.cs: se activa al encenderse el foco (ActivarHumo) y se disipa al
 *     apagarlo (DisiparHumo).
 *   - SaludJugador.cs: recibe Prender() mientras el jugador permanezca dentro
 *     del trigger del fuego.
 *   - InteractorJugador.cs: muestra el aviso de confirmación al apagar un foco.
 * ============================================================================
 */

using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Foco de incendio configurable como Pequeño (apagable con extintor) o Grande (no apagable; obliga a evacuar).
/// Crece dinámicamente con el tiempo mediante una corrutina.
/// </summary>
public class FocoIncendio : MonoBehaviour
{
    // Enumeración que clasifica el tamaño y comportamiento del foco de incendio.
    public enum TipoFoco
    {
        Pequeno,
        Grande
    }

    [Header("Tipo de Fuego")]
    // Define desde el Inspector si el fuego es Pequeño (apagable) o Grande (inapagable).
    [SerializeField] TipoFoco tipo = TipoFoco.Pequeno;
    // Si es true, el foco arranca encendido automáticamente al iniciar la escena.
    [SerializeField] bool encendidoAlInicio = false;

    [Header("Crecimiento Dinámico (Corrutina)")]
    // Factor de escala con el que nace el fuego al encenderse.
    [SerializeField] float escalaInicial = 0.45f;
    // Factor de escala máximo que alcanza el fuego tras propagarse.
    [SerializeField] float escalaMaxima = 1.45f;
    // Tiempo en segundos que tarda en crecer desde escalaInicial hasta escalaMaxima.
    [SerializeField] float segundosHastaMaximo = 18f;

    [Header("Partes del Fuego")]
    // Sistema de partículas que dibuja las llamas.
    [SerializeField] ParticleSystem llamas;
    // Sistema de partículas que emite humo ascendente sobre el foco.
    [SerializeField] ParticleSystem humo;
    // Luz puntual (Point Light) que ilumina el entorno con tono cálido parpadeante.
    [SerializeField] Light luz;
    // Fuente de audio 3D con el sonido del fuego ardiendo.
    [SerializeField] AudioSource sonido;
    // Zona de humo volumétrica vinculada a este foco (daña/nubla al jugador si se acerca).
    [SerializeField] ZonaHumo zonaHumoAsociada;

    [Header("Luz")]
    // Intensidad base de la luz antes de aplicar multiplicadores de tamaño, vida y parpadeo.
    [SerializeField] float intensidadLuzBase = 4.5f;
    // Frecuencia con la que oscila el ruido Perlin para simular el titileo de las llamas.
    [SerializeField] float velocidadParpadeo = 8f;

    // Indica si el fuego está ardiendo en este momento.
    bool encendido;
    // Bandera que registra si este foco ya fue extinguido por el jugador (evita que vuelva a encenderse).
    bool apagadoPorExtintor;
    float vidaFuego = 1f;       // 1 = intensidad plena, 0 = apagado
    // Escala actual calculada por la corrutina de crecimiento progresivo.
    float factorCrecimiento = 1f;
    // Referencia a la salud del jugador mientras se encuentre dentro del collider trigger del fuego.
    SaludJugador jugadorDentro;
    // Referencia a la corrutina activa de crecimiento para poder detenerla al apagar el fuego.
    Coroutine corrutinaCrecimiento;

    // Propiedades públicas de consulta usadas por ControladorExtintor y otros gestores.
    public bool EstaEncendido => encendido;
    public bool EsPequeno => tipo == TipoFoco.Pequeno;
    public bool FueApagado => apagadoPorExtintor;

    // Evento estático que notifica a GestorSimulacroFICCT cada vez que un foco es apagado con éxito.
    public static event Action<FocoIncendio> AlApagarFoco;

    // ------------------------------------------------------------------------
    // Awake(): Se ejecuta al inicializar el objeto antes de Start().
    // Apaga la luz y limpia partículas y sonido si el foco no debe empezar encendido.
    // ------------------------------------------------------------------------
    void Awake()
    {
        // Garantiza que la luz del fuego arranque apagada antes de que comience la emergencia.
        if (luz != null) luz.enabled = false;
        // Si no está configurado para iniciar encendido, detiene y borra cualquier partícula o audio residual.
        if (!encendidoAlInicio)
        {
            // Detiene la emisión de llamas y elimina partículas ya existentes en pantalla.
            if (llamas != null) llamas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            // Detiene la emisión de humo y limpia las partículas previas.
            if (humo != null) humo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            // Silencia el sonido del fuego hasta que se encienda.
            if (sonido != null) sonido.Stop();
        }
    }

    // ------------------------------------------------------------------------
    // Start(): Se ejecuta al iniciar la escena.
    // Si el foco fue marcado como encendidoAlInicio, lo enciende inmediatamente.
    // ------------------------------------------------------------------------
    void Start()
    {
        // Comprueba la bandera configurada en el Inspector y enciende el fuego si corresponde.
        if (encendidoAlInicio)
            Encender();
    }

    // ------------------------------------------------------------------------
    // Encender(): Método público llamado por GestorEmergencia (o Start) para iniciar el fuego.
    // Activa partículas, luz, sonido, zona de humo y lanza la corrutina de crecimiento progresivo.
    // ------------------------------------------------------------------------
    public void Encender()
    {
        // Evita encender un foco que ya está ardiendo o que el jugador ya logró apagar con el extintor.
        if (encendido || apagadoPorExtintor) return;

        // Cambia el estado lógico a encendido y restaura la vida del fuego al 100% (1.0).
        encendido = true;
        vidaFuego = 1f;
        // Comienza con el tamaño inicial pequeño antes de crecer progresivamente.
        factorCrecimiento = escalaInicial;
        // Aplica de inmediato la escala visual y el volumen acorde a los valores iniciales.
        AplicarEscalaVisual();

        // Inicia la reproducción de las partículas de llamas.
        if (llamas != null) llamas.Play();
        // Inicia la reproducción de las partículas de humo.
        if (humo != null) humo.Play();
        // Enciende la luz dinámica del fuego.
        if (luz != null) luz.enabled = true;
        // Reproduce el audio de fuego solo si tiene un clip de sonido asignado.
        if (sonido != null && sonido.clip != null) sonido.Play();
        // Activa la zona de humo asociada a este foco para generar peligro ambiental.
        if (zonaHumoAsociada != null) zonaHumoAsociada.ActivarHumo();

        // Si por algún motivo hubiera una corrutina previa corriendo, la detiene antes de crear una nueva.
        if (corrutinaCrecimiento != null) StopCoroutine(corrutinaCrecimiento);
        // Lanza la corrutina que hará crecer el fuego gradualmente durante segundosHastaMaximo.
        corrutinaCrecimiento = StartCoroutine(CrecerConElTiempo());
    }

    // ------------------------------------------------------------------------
    // CrecerConElTiempo(): Corrutina que interpola el tamaño del foco desde
    // escalaInicial hasta escalaMaxima a lo largo de segundosHastaMaximo.
    // Se detiene automáticamente si el fuego se apaga antes de terminar.
    // ------------------------------------------------------------------------
    IEnumerator CrecerConElTiempo()
    {
        // Acumulador de tiempo transcurrido desde que se encendió el foco.
        float t = 0f;
        // Continúa creciendo mientras no se alcance el tiempo máximo y el fuego siga encendido.
        while (t < segundosHastaMaximo && encendido)
        {
            // Suma el tiempo del fotograma actual.
            t += Time.deltaTime;
            // Normaliza el avance entre 0 y 1 (porcentaje de crecimiento completado).
            float progreso = Mathf.Clamp01(t / segundosHastaMaximo);
            // Interpola linealmente entre la escala inicial y la escala máxima.
            factorCrecimiento = Mathf.Lerp(escalaInicial, escalaMaxima, progreso);
            // Refleja el nuevo tamaño en el Transform del objeto.
            AplicarEscalaVisual();
            // Pausa la corrutina hasta el siguiente fotograma sin bloquear el hilo principal.
            yield return null;
        }
    }

    /// <summary>
    /// Llamado por el Raycast del ControladorExtintor.
    /// Devuelve true si se pudo reducir (fuego pequeño), false si es un fuego grande inapagable.
    /// </summary>
    // ------------------------------------------------------------------------
    // AplicarExtintor(): Reduce la vida de un foco pequeño cuando recibe espuma.
    // Retorna false para focos grandes (así ControladorExtintor avisa que debe evacuar).
    // ------------------------------------------------------------------------
    public bool AplicarExtintor(float potencia)
    {
        // Si el fuego ya estaba apagado, devuelve true para no mostrar error de fuego grande.
        if (!encendido) return true;
        // Regla del simulacro: un fuego Grande no puede ser sofocado con un extintor portátil.
        if (tipo == TipoFoco.Grande) return false;

        // Resta la potencia aplicada en este fotograma a la vida restante del fuego.
        vidaFuego -= potencia;
        // Encoge visualmente el fuego y baja el volumen conforme pierde intensidad.
        AplicarEscalaVisual();

        // Si la vida llegó a 0 o menos, apaga el foco por completo.
        if (vidaFuego <= 0f)
        {
            // Ejecuta la secuencia de extinción total y dispara el evento de misión.
            ApagarCompletamente();
        }
        // Confirma al ControladorExtintor que el chorro sí tuvo efecto sobre este fuego pequeño.
        return true;
    }

    // ------------------------------------------------------------------------
    // ApagarCompletamente(): Extingue el foco de forma definitiva, apaga todos
    // sus efectos visuales/sonoros, disipa el humo asociado y notifica al HUD y gestores.
    // ------------------------------------------------------------------------
    void ApagarCompletamente()
    {
        // Actualiza las banderas de estado: ya no arde y queda registrado como apagado por extintor.
        encendido = false;
        apagadoPorExtintor = true;
        // Fija la vida en cero exacto.
        vidaFuego = 0f;
        // Libera la referencia al jugador para que no pueda seguir quemándose.
        jugadorDentro = null;

        // Detiene la corrutina de crecimiento si todavía estaba en marcha.
        if (corrutinaCrecimiento != null) StopCoroutine(corrutinaCrecimiento);
        // Detiene la emisión de llamas (las partículas existentes se desvanecen de forma natural).
        if (llamas != null) llamas.Stop();
        // Detiene la emisión de humo del foco.
        if (humo != null) humo.Stop();
        // Apaga la luz dinámica del fuego.
        if (luz != null) luz.enabled = false;
        // Detiene el audio del fuego.
        if (sonido != null) sonido.Stop();
        // Ordena a la zona de humo vinculada que comience a disiparse.
        if (zonaHumoAsociada != null) zonaHumoAsociada.DisiparHumo();

        // Informa al jugador en pantalla que logró apagar el fuego pequeño.
        InteractorJugador.Instancia?.MostrarAviso("¡Fuego pequeño apagado con el extintor!", 3.2f);
        // Dispara el evento estático para que GestorSimulacroFICCT sume el logro en el contador.
        AlApagarFoco?.Invoke(this);
    }

    // ------------------------------------------------------------------------
    // AplicarEscalaVisual(): Calcula y aplica el tamaño actual del foco y el
    // volumen del sonido en función del tipo, su crecimiento y la vida restante.
    // ------------------------------------------------------------------------
    void AplicarEscalaVisual()
    {
        // Los focos grandes se muestran casi al doble de tamaño (1.75) que los pequeños (0.90).
        float multTipo = (tipo == TipoFoco.Grande) ? 1.75f : 0.90f;
        // Combina crecimiento, vida y multiplicador, manteniendo un mínimo de 0.15 para evitar escala 0 abrupta.
        float s = Mathf.Max(0.15f, factorCrecimiento * vidaFuego * multTipo);
        // Aplica la escala uniforme en los ejes X, Y y Z.
        transform.localScale = Vector3.one * s;
        // Ajusta el volumen del sonido proporcionalmente a la vida del fuego (tope máximo 0.85).
        if (sonido != null) sonido.volume = Mathf.Clamp01(vidaFuego * 0.85f);
    }

    // ------------------------------------------------------------------------
    // Update(): Se ejecuta cada fotograma mientras el foco esté encendido.
    // Anima el parpadeo realista de la luz con PerlinNoise y quema al jugador si está dentro.
    // ------------------------------------------------------------------------
    void Update()
    {
        // Si el foco está apagado, no realiza ningún cálculo en este fotograma.
        if (!encendido) return;

        // Si el foco tiene luz asignada, calcula una intensidad parpadeante suave.
        if (luz != null)
        {
            // Genera un ruido continuo entre 0 y 1 usando el tiempo y la posición X (para que distintos focos no titilen idénticos).
            float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, transform.position.x);
            // Los focos grandes emiten 1.8 veces más luz que los pequeños.
            float multTipo = (tipo == TipoFoco.Grande) ? 1.8f : 1.0f;
            // Combina intensidad base, tipo, vida restante y una variación entre 65% y 100% según el ruido Perlin.
            luz.intensity = intensidadLuzBase * multTipo * vidaFuego * (0.65f + 0.35f * ruido);
        }

        // Si el jugador está dentro del trigger del fuego, le aplica el estado de quemadura continuamente.
        if (jugadorDentro != null)
        {
            // Notifica a SaludJugador para que descuente salud y muestre el efecto de fuego.
            jugadorDentro.Prender();
        }
    }

    // ------------------------------------------------------------------------
    // OnTriggerEnter(): Callback de física de Unity al entrar un collider en la zona del foco.
    // Si es el jugador y el fuego está activo, guarda su componente SaludJugador.
    // ------------------------------------------------------------------------
    void OnTriggerEnter(Collider otro)
    {
        // Si el fuego está apagado, entrar en su área no hace daño.
        if (!encendido) return;
        // Busca el componente SaludJugador en el objeto que entró o en su padre.
        SaludJugador salud = otro.GetComponentInParent<SaludJugador>();
        // Si efectivamente era el jugador, guarda la referencia para quemarlo en Update().
        if (salud != null) jugadorDentro = salud;
    }

    // ------------------------------------------------------------------------
    // OnTriggerExit(): Callback de física de Unity cuando un collider sale de la zona del foco.
    // Limpia la referencia del jugador para dejar de quemarlo al alejarse.
    // ------------------------------------------------------------------------
    void OnTriggerExit(Collider otro)
    {
        // Si el objeto que salió pertenece al jugador, deja de aplicarle daño por fuego.
        if (otro.GetComponentInParent<SaludJugador>() != null)
            jugadorDentro = null;
    }
}
