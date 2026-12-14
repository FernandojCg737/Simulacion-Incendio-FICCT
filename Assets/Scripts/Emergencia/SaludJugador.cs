/*
 * ============================================================================
 * SCRIPT: SaludJugador.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Administra por completo la salud, el daño ambiental y el estado de derrota
 *   del jugador durante el simulacro de incendio:
 *     1) Daño por fuego directo: cuando el jugador toca llamas, queda
 *        "ardiendo" temporalmente y pierde vida por segundo con partículas en
 *        cámara, audio de quemadura y pantalla roja pulsante.
 *     2) Daño diferencial por humo denso: registra en un HashSet en qué zonas
 *        de humo se encuentra el jugador y le aplica mucho más daño si camina
 *        de pie que si avanza agachado (tecla C o Ctrl izquierdo).
 *     3) Retroalimentación en HUD: actualiza la barra de vida, el indicador de
 *        postura, la alerta de humo y el tinte/viñeta de pantalla.
 *     4) Derrota y reinicio: cuando la vida llega a 0, bloquea el movimiento,
 *        notifica a través del evento AlDerrotar y permite reiniciar la escena
 *        pulsando la tecla R.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Sistema de vida/salud y condición de derrota del jugador.
 *   - Mecánica realista de supervivencia ante incendios: agacharse (C / Ctrl)
 *     reduce drásticamente el daño por inhalación de humo denso.
 *   - Retroalimentación visual, sonora y de interfaz (HUD) acorde al peligro.
 *
 * ¿CON QUÉ OTROS SCRIPTS Y EVENTOS SE CONECTA?
 *   - Lee y controla: ControladorPrimeraPersona (consulta EstaAgachado para el
 *     daño diferencial y lo desactiva al perder).
 *   - Recibe llamadas de daño desde:
 *       * FocoIncendio y Fuego -> llaman a Prender() al tocar llamas.
 *       * ZonaHumo             -> llama a EntrarZonaHumo() / SalirZonaHumo().
 *   - Emite el evento [AlDerrotar], escuchado por:
 *       * GestorSimulacroFICCT -> muestra la pantalla de resultados/calificación.
 * ============================================================================
 */

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// La vida del jugador.
// Fase 2: además de daño por fuego directo, soporta zonas de humo donde se pierde
// vida mucho más rápido de pie que agachado (C / Ctrl izquierdo).
public class SaludJugador : MonoBehaviour
{
    // Puntos de vida máximos con los que inicia el jugador.
    [Header("Vida y Daño por Fuego")]
    [SerializeField] float vidaMaxima = 100f;

    // Cantidad de vida que pierde por segundo mientras está ardiendo por fuego directo.
    [SerializeField] float danoPorSegundo = 20f;

    // Duración (en segundos) que el jugador permanece ardiendo tras tocar el fuego.
    [SerializeField] float segundosEnLlamas = 1.8f;

    // Daño por segundo recibido dentro del humo si el jugador permanece de pie (peligroso).
    [Header("Daño Diferencial por Humo")]
    [SerializeField] float danoHumoDePie = 12f;

    // Daño por segundo recibido dentro del humo si el jugador se agacha (mucho menor).
    [SerializeField] float danoHumoAgachado = 3.5f;

    // Referencia al controlador en primera persona para saber si está agachado y frenarlo al morir.
    [Header("Referencias")]
    [SerializeField] ControladorPrimeraPersona controlador;

    // Slider de la interfaz UI que representa visualmente la salud restante.
    [SerializeField] Slider barraVida;

    // Imagen a pantalla completa usada como viñeta roja (fuego) o grisácea (humo).
    [SerializeField] Image pantallaRoja;

    // Sistema de partículas de llamas acoplado frente a la cámara cuando el jugador se quema.
    [SerializeField] ParticleSystem llamasEnVista;

    // Fuente de audio para el efecto de sonido de quemadura.
    [SerializeField] AudioSource sonidoQuemadura;

    // Panel UI de derrota de respaldo (se usa solo si ningún gestor externo escucha AlDerrotar).
    [SerializeField] GameObject mensajeFinal;

    // Texto HUD que informa la postura actual del jugador (DE PIE o AGACHADO).
    [Header("HUD Fase 2 (Opcional)")]
    [SerializeField] TextMeshProUGUI textoPostura;

    // Texto HUD de advertencia que aparece cuando el jugador entra en humo denso.
    [SerializeField] TextMeshProUGUI textoAlertaHumo;

    // Salud actual del jugador en tiempo de ejecución.
    float vida;

    // Temporizador restante de quemadura activa (si > 0 el jugador sigue ardiendo).
    float tiempoEnLlamas;

    // Bandera que indica si la vida llegó a cero y el jugador perdió el simulacro.
    bool derrotado;

    // Caché del último estado de postura mostrado en el HUD (evita actualizar texto cada frame).
    bool ultimoAgachadoHUD;

    // Caché del último estado de humo mostrado en el HUD.
    bool ultimoEnHumoHUD;

    // Bandera para forzar el dibujado inicial del texto de postura en el primer frame.
    bool posturaInicializada;

    // Conjunto sin duplicados con todas las zonas de humo dentro de las cuales está el jugador.
    // Usar HashSet evita errores si dos zonas de humo se solapan físicamente.
    readonly HashSet<ZonaHumo> zonasHumoActivas = new HashSet<ZonaHumo>();

    // Propiedades públicas de solo lectura para exponer el estado de salud a otros scripts.
    public float VidaActual => vida;
    public float VidaMaxima => vidaMaxima;
    public bool EstaDerrotado => derrotado;
    public bool EnHumo => zonasHumoActivas.Count > 0;

    // Evento de instancia al que se suscribe GestorSimulacroFICCT para reaccionar a la derrota.
    public event Action AlDerrotar;

    // ------------------------------------------------------------------------
    // Start(): Se ejecuta al iniciar la escena.
    // Inicializa la vida al máximo, configura la barra de vida y oculta los
    // mensajes de derrota y alerta de humo.
    // ------------------------------------------------------------------------
    void Start()
    {
        // Restaura la vida actual al valor máximo configurado.
        vida = vidaMaxima;

        // Si existe una barra de vida en el HUD, sincroniza su tope y su valor inicial.
        if (barraVida != null)
        {
            // Define el límite superior del Slider igual a vidaMaxima.
            barraVida.maxValue = vidaMaxima;

            // Llena la barra al 100% inicial.
            barraVida.value = vida;
        }

        // Oculta el cartel de derrota al comienzo del simulacro.
        if (mensajeFinal != null)
            mensajeFinal.SetActive(false);

        // Oculta la alerta de humo denso hasta que el jugador entre en una ZonaHumo.
        if (textoAlertaHumo != null)
            textoAlertaHumo.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------------
    // Prender(): Llamado por Fuego o FocoIncendio cuando el jugador toca llamas.
    // Reinicia el temporizador de quemadura para aplicar daño por fuego.
    // ------------------------------------------------------------------------
    public void Prender()
    {
        // Si el jugador ya perdió, ignora nuevas quemaduras.
        if (derrotado) return;

        // Recarga el tiempo durante el cual el jugador continuará ardiendo.
        tiempoEnLlamas = segundosEnLlamas;
    }

    // ------------------------------------------------------------------------
    // EntrarZonaHumo(): Llamado por ZonaHumo.OnTriggerEnter cuando el jugador
    // entra en una nube de humo. Registra esa zona en el HashSet activo.
    // ------------------------------------------------------------------------
    public void EntrarZonaHumo(ZonaHumo zona)
    {
        // Añade la zona al conjunto (HashSet garantiza automáticamente que no haya repetidos).
        if (zona != null) zonasHumoActivas.Add(zona);
    }

    // ------------------------------------------------------------------------
    // SalirZonaHumo(): Llamado por ZonaHumo.OnTriggerExit cuando el jugador
    // abandona una zona de humo. Retira esa zona del HashSet activo.
    // ------------------------------------------------------------------------
    public void SalirZonaHumo(ZonaHumo zona)
    {
        // Elimina la zona del conjunto; si aún quedan otras zonas solapadas, seguirá en humo.
        if (zona != null) zonasHumoActivas.Remove(zona);
    }

    // ------------------------------------------------------------------------
    // Update(): Se ejecuta cada fotograma.
    // Si el jugador perdió, escucha la tecla R para reiniciar la escena.
    // Si sigue vivo, limpia zonas inválidas, lee su postura, aplica el daño
    // por llamas y el daño diferencial por humo, y actualiza el HUD y efectos.
    // ------------------------------------------------------------------------
    void Update()
    {
        // Si el jugador ya fue derrotado, solo permite reiniciar el nivel con la tecla R.
        if (derrotado)
        {
            // Usando el nuevo Input System, detecta si se presionó la tecla R en este fotograma.
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                // Recarga completamente la escena activa usando su índice en Build Settings.
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            // Termina Update aquí para no seguir aplicando daño ni efectos tras perder.
            return;
        }

        // Limpiar zonas destruidas o desactivadas
        // Elimina del HashSet cualquier zona que haya sido destruida, desactivada o disipada con extintor.
        zonasHumoActivas.RemoveWhere(z => z == null || !z.gameObject.activeInHierarchy || !z.HumoActivo);

        // Consulta al controlador en primera persona si el jugador está agachado en este instante.
        bool agachado = controlador != null && controlador.EstaAgachado;

        // Refresca el texto del HUD que indica si está DE PIE o AGACHADO.
        ActualizarIndicadorPostura(agachado);

        // 1. Daño por llamas directas
        // Determina si el temporizador de quemadura sigue activo.
        bool ardiendo = tiempoEnLlamas > 0f;
        if (ardiendo)
        {
            // Descuenta el tiempo transcurrido en este fotograma del temporizador de quemadura.
            tiempoEnLlamas -= Time.deltaTime;

            // Aplica daño proporcional a Time.deltaTime para que sea independiente de los FPS.
            AplicarDano(danoPorSegundo * Time.deltaTime, "El jugador se quemó.");

            // Si ese daño provocó la derrota, corta el resto de Update en este fotograma.
            if (derrotado) return;
        }

        // 2. Daño diferencial por humo (de pie pierde vida mucho más rápido que agachado)
        // Comprueba si el jugador se encuentra dentro de al menos una zona de humo activa.
        bool enHumo = zonasHumoActivas.Count > 0;
        if (enHumo)
        {
            // Selecciona la tasa de daño según la postura: agachado sufre mucho menos daño que de pie.
            float tasaHumo = agachado ? danoHumoAgachado : danoHumoDePie;

            // Descuenta vida por inhalación de humo escalada por Time.deltaTime.
            AplicarDano(tasaHumo * Time.deltaTime, "El jugador se intoxicó por el humo.");

            // Si la intoxicación llevó la vida a cero, detiene la ejecución de este frame.
            if (derrotado) return;
        }

        // Actualiza la alerta visual en el HUD según si está en humo y si está agachado.
        ActualizarAlertaHumo(enHumo, agachado);

        // Actualiza la viñeta de pantalla, las partículas de fuego en cámara y el audio de quemadura.
        MostrarQuemadura(ardiendo, enHumo);
    }

    // ------------------------------------------------------------------------
    // AplicarDano(): Resta una cantidad de vida al jugador sin bajar de 0,
    // actualiza el Slider de vida y dispara Perder() si la vida llega a 0.
    // ------------------------------------------------------------------------
    void AplicarDano(float cantidad, string motivo)
    {
        // Resta el daño asegurando con Mathf.Max que la vida nunca sea negativa.
        vida = Mathf.Max(0f, vida - cantidad);

        // Actualiza visualmente la barra de vida si está asignada.
        if (barraVida != null)
            barraVida.value = vida;

        // Si la salud se agotó por completo, ejecuta el estado de derrota con el motivo exacto.
        if (vida <= 0f)
        {
            Perder(motivo);
        }
    }

    // ------------------------------------------------------------------------
    // ActualizarIndicadorPostura(): Actualiza el texto de postura en el HUD
    // solo cuando el estado cambia (optimización para evitar reescribir strings
    // en TextMeshPro innecesariamente cada fotograma).
    // ------------------------------------------------------------------------
    void ActualizarIndicadorPostura(bool agachado)
    {
        // Si no hay texto de postura conectado en el Inspector, no hace nada.
        if (textoPostura == null) return;

        // Si ya se inicializó y la postura no cambió respecto al último frame, sale sin gastar CPU/GC.
        if (posturaInicializada && agachado == ultimoAgachadoHUD) return;

        // Marca que el indicador ya fue dibujado al menos una vez.
        posturaInicializada = true;

        // Guarda el nuevo estado de postura en caché para futuras comparaciones.
        ultimoAgachadoHUD = agachado;

        // Asigna el texto correspondiente (usando etiqueta Rich Text de color verde cuando está agachado).
        textoPostura.text = agachado
            ? "Postura: <color=#6EE7B7>AGACHADO</color> [C / Ctrl]"
            : "Postura: DE PIE [C / Ctrl para agacharse]";
    }

    // ------------------------------------------------------------------------
    // ActualizarAlertaHumo(): Muestra u oculta el mensaje de advertencia por
    // humo denso y cambia su texto y color dependiendo de si el jugador está
    // protegido (agachado) o expuesto (de pie).
    // ------------------------------------------------------------------------
    void ActualizarAlertaHumo(bool enHumo, bool agachado)
    {
        // Si el HUD no tiene asignado textoAlertaHumo, sale sin hacer nada.
        if (textoAlertaHumo == null) return;

        // Evita actualizaciones redundantes si ni el humo, ni la postura, ni la visibilidad cambiaron.
        if (enHumo == ultimoEnHumoHUD && agachado == ultimoAgachadoHUD && textoAlertaHumo.gameObject.activeSelf == enHumo)
            return;

        // Actualiza el caché del estado de humo.
        ultimoEnHumoHUD = enHumo;

        // Muestra el objeto de alerta solo cuando el jugador está dentro del humo.
        textoAlertaHumo.gameObject.SetActive(enHumo);

        // Si ya no está en humo, no hace falta recalcular texto ni color.
        if (!enHumo) return;

        // Redacta el mensaje educativo/táctico acorde a si ya se agachó o debe agacharse.
        textoAlertaHumo.text = agachado
            ? "HUMO DENSO (Agachado: daño reducido)"
            : "¡HUMO DENSO! Agáchate con [C] o [Ctrl] para perder menos vida";

        // Colorea el aviso en amarillo cálido si está agachado, o en rojo intenso si corre mayor peligro.
        textoAlertaHumo.color = agachado ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 0.32f, 0.25f);
    }

    // ------------------------------------------------------------------------
    // MostrarQuemadura(): Controla toda la retroalimentación sensorial de daño:
    // transparencia y color de la pantalla (roja por fuego, gris por humo),
    // partículas de fuego frente a la vista y sonido de quemadura.
    // ------------------------------------------------------------------------
    void MostrarQuemadura(bool ardiendo, bool enHumo)
    {
        // Si existe la imagen de superposición en pantalla (viñeta de daño)...
        if (pantallaRoja != null)
        {
            // Calcula una opacidad (alfa) base proporcional a la vida perdida (hasta 0.45 al 0% de vida).
            float alfa = (1f - vida / vidaMaxima) * 0.45f;

            // Si está ardiendo, suma un pulso intenso y rápido para transmitir urgencia por fuego.
            if (ardiendo)
                alfa += 0.15f + Mathf.PingPong(Time.time * 2f, 0.15f);
            // Si no arde pero está en humo, suma una pulsación más suave para simular asfixia/humo.
            else if (enHumo)
                alfa += 0.08f + Mathf.PingPong(Time.time * 1.4f, 0.06f);

            // Elige tinte rojo fuego si arde, o gris oscuro humo si no está en llamas.
            Color color = ardiendo ? new Color(0.85f, 0.08f, 0.05f, alfa) : new Color(0.28f, 0.28f, 0.30f, alfa);

            // Aplica el color y transparencia calculados a la imagen del Canvas.
            pantallaRoja.color = color;
        }

        // Controla el sistema de partículas de llamas en primera persona.
        if (llamasEnVista != null)
        {
            // Si está ardiendo y las partículas estaban detenidas, las inicia.
            if (ardiendo && !llamasEnVista.isPlaying)
                llamasEnVista.Play();
            // Si dejó de arder y las partículas seguían activas, las detiene.
            else if (!ardiendo && llamasEnVista.isPlaying)
                llamasEnVista.Stop();
        }

        // Controla el sonido continuo de quemadura.
        if (sonidoQuemadura != null)
        {
            // Si arde y el audio no está sonando, lo reproduce.
            if (ardiendo && !sonidoQuemadura.isPlaying)
                sonidoQuemadura.Play();
            // Si ya no arde y seguía sonando, lo detiene.
            else if (!ardiendo && sonidoQuemadura.isPlaying)
                sonidoQuemadura.Stop();
        }
    }

    // ------------------------------------------------------------------------
    // Perder(): Ejecuta la secuencia de derrota cuando la vida llega a 0.
    // Congela al jugador, apaga efectos activos y delega la pantalla final al
    // evento AlDerrotar (GestorSimulacroFICCT) o al panel mensajeFinal base.
    // ------------------------------------------------------------------------
    void Perder(string motivo)
    {
        // Marca el estado de derrota para bloquear el juego y habilitar el reinicio con R.
        derrotado = true;

        // Asegura que la vida quede exactamente en cero.
        vida = 0f;

        // Refleja el valor 0 en la barra de vida del HUD.
        if (barraVida != null) barraVida.value = 0f;

        // Deshabilita el movimiento y la cámara del jugador para que no siga caminando muerto.
        if (controlador != null) controlador.enabled = false;

        // Detiene las partículas de llamas en pantalla.
        if (llamasEnVista != null) llamasEnVista.Stop();

        // Detiene el audio de quemadura.
        if (sonidoQuemadura != null) sonidoQuemadura.Stop();

        // Oculta la alerta de humo para limpiar la pantalla final.
        if (textoAlertaHumo != null) textoAlertaHumo.gameObject.SetActive(false);

        // Si hay un gestor de resultados externo suscrito, le cedemos el control; si no, mostramos mensajeFinal base
        // Comprueba si algún script (como GestorSimulacroFICCT) está escuchando AlDerrotar.
        if (AlDerrotar != null)
        {
            // Dispara el evento para que el gestor muestre la pantalla de resultados completa.
            AlDerrotar.Invoke();
        }
        // En caso contrario, recurre al cartel de derrota simple integrado en este script.
        else if (mensajeFinal != null)
        {
            // Activa el objeto UI del mensaje final de derrota.
            mensajeFinal.SetActive(true);
        }

        // Escribe en la consola la causa exacta de la derrota (quemadura o intoxicación por humo).
        Debug.Log("[FICCT] Derrota: " + motivo);
    }
}
