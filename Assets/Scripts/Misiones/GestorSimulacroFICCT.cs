/*
 * ============================================================================
 * SCRIPT: GestorSimulacroFICCT.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Es el director principal (cerebro de reglas de negocio) del simulacro del
 *   Módulo 236 - FICCT. Controla el cronómetro, el sistema de PUNTAJE PONDERADO
 *   con PRIORIDAD MÁXIMA para el Decano Ing. Miguel Peinado (+500 pts), además
 *   del Vicedecano (+250 pts), los Docentes en aulas incluido el Ing. Kenji
 *   Kawaida Villegas (+150 pts c/u) y el Auxiliar de Laboratorio en Piso 4
 *   (+150 pts), junto a las misiones de Pulsador de Alarma, Puerta Corta-Humo,
 *   desorientados y extintor. Genera el HUD en vivo y la Pantalla de Resultados.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Rescate prioritario del Decano Ing. Miguel Peinado en Decanatura (Piso 3)
 *     con el mayor peso de puntaje (500 pts).
 *   - Rescate del Vicedecano (Piso 3), Docentes en aulas (Pisos 1 y 2) y
 *     Auxiliar de Laboratorio (Piso 4), todos con puntaje individual.
 *   - Misiones obligatorias extra (Pulsador de Alarma + Puerta Corta-Humo).
 *   - Pantalla de Resultados completa con desglose de puntajes, tiempo,
 *     ÉXITO / FRACASO y botón de reinicio ([R]).
 * ============================================================================
 */

using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controlador principal del simulacro de incendio del Módulo 236 - FICCT con sistema
/// de puntaje ponderado y prioridad máxima de rescate para el Decano Ing. Miguel Peinado.
/// </summary>
public class GestorSimulacroFICCT : MonoBehaviour
{
    [Header("Parámetros del Simulacro")]
    [SerializeField] int personasARescatar = 5; // Decano + Vicedecano + 2 Docentes + Auxiliar Lab
    [SerializeField] float tiempoLimiteSegundos = 300f; // 5 minutos para recorrer todos los pisos

    [Header("HUD en Vivo")]
    [SerializeField] TextMeshProUGUI textoCronometro;
    [SerializeField] TextMeshProUGUI textoListaMisiones;
    [SerializeField] TextMeshProUGUI textoAvisoZonaSegura;

    [Header("Pantalla de Resultados")]
    [SerializeField] GameObject panelResultados;
    [SerializeField] TextMeshProUGUI textoTituloResultado;
    [SerializeField] TextMeshProUGUI textoDetalleResultados;
    [SerializeField] Button botonReiniciar;

    [Header("Referencias del Jugador")]
    [SerializeField] ControladorPrimeraPersona controladorJugador;
    [SerializeField] SaludJugador saludJugador;

    // Estado general del simulacro
    bool emergenciaActiva;
    bool simulacroFinalizado;
    bool jugadorEnZonaSegura;
    float tiempoEvacuacion;
    int ultimoSegundoMostrado = -1;
    bool ultimoEstadoCronometroEmergencia;

    // Seguimiento detallado por rol y puntaje ponderado
    int personasRescatadasASalvo;
    bool decanoSalvado;
    int puntajeDecano;
    bool vicedecanoSalvado;
    int puntajeVicedecano;
    int docentesSalvados;
    int puntajeDocentes;
    bool auxiliarLabSalvado;
    int puntajeAuxiliarLab;

    // Misiones secundarias / bonos
    int personasDesorientadasGuiadas;
    int fuegosPequenosApagados;
    bool misionPulsadorCumplida;
    bool misionPuertaCortaHumoCumplida;

    public static GestorSimulacroFICCT Instancia { get; private set; }

    public int PuntajeTotal =>
        puntajeDecano + puntajeVicedecano + puntajeDocentes + puntajeAuxiliarLab
        + (misionPulsadorCumplida ? 100 : 0)
        + (misionPuertaCortaHumoCumplida ? 100 : 0)
        + personasDesorientadasGuiadas * 50
        + fuegosPequenosApagados * 50;

    void Awake()
    {
        Instancia = this;
        if (controladorJugador == null) controladorJugador = Object.FindFirstObjectByType<ControladorPrimeraPersona>();
        if (saludJugador == null) saludJugador = Object.FindFirstObjectByType<SaludJugador>();
    }

    void OnEnable()
    {
        GestorEmergencia.AlIniciarEmergenciaGlobal += OnEmergenciaIniciada;
        PersonaRescatable.AlLlegarASalvo += OnPersonaRescatadaASalvo;
        NPCModulo236.AlGuiarDesorientado += OnDesorientadoGuiado;
        PulsadorAlarmaInteractivo.AlActivarPulsador += OnPulsadorActivado;
        PuertaInteractiva.EnCierrePuertaCortaHumo += OnPuertaCortaHumoCerrada;
        FocoIncendio.AlApagarFoco += OnFocoApagado;
        if (saludJugador != null) saludJugador.AlDerrotar += OnJugadorDerrotado;
    }

    void OnDisable()
    {
        GestorEmergencia.AlIniciarEmergenciaGlobal -= OnEmergenciaIniciada;
        PersonaRescatable.AlLlegarASalvo -= OnPersonaRescatadaASalvo;
        NPCModulo236.AlGuiarDesorientado -= OnDesorientadoGuiado;
        PulsadorAlarmaInteractivo.AlActivarPulsador -= OnPulsadorActivado;
        PuertaInteractiva.EnCierrePuertaCortaHumo -= OnPuertaCortaHumoCerrada;
        FocoIncendio.AlApagarFoco -= OnFocoApagado;
        if (saludJugador != null) saludJugador.AlDerrotar -= OnJugadorDerrotado;
    }

    void Start()
    {
        if (panelResultados != null) panelResultados.SetActive(false);
        if (textoAvisoZonaSegura != null) textoAvisoZonaSegura.gameObject.SetActive(false);
        if (botonReiniciar != null) botonReiniciar.onClick.AddListener(ReiniciarSimulacro);
        ActualizarHUD();
    }

    void OnEmergenciaIniciada()
    {
        emergenciaActiva = true;
        InteractorJugador.Instancia?.MostrarAviso(
            "¡INCENDIO EN MÓDULO 236! PRIORIDAD MÁXIMA: Sube al Piso 3 (Decanato) y salva al Decano Ing. Miguel Peinado (+500 pts).", 6.0f);
        ActualizarHUD();
    }

    void OnPersonaRescatadaASalvo(PersonaRescatable persona)
    {
        personasRescatadasASalvo++;

        if (persona != null)
        {
            switch (persona.Rol)
            {
                case PersonaRescatable.RolRescatable.Decano:
                    decanoSalvado = true;
                    puntajeDecano += persona.PuntajeRescate;
                    break;
                case PersonaRescatable.RolRescatable.Vicedecano:
                    vicedecanoSalvado = true;
                    puntajeVicedecano += persona.PuntajeRescate;
                    break;
                case PersonaRescatable.RolRescatable.Docente:
                    docentesSalvados++;
                    puntajeDocentes += persona.PuntajeRescate;
                    break;
                case PersonaRescatable.RolRescatable.AuxiliarLaboratorio:
                    auxiliarLabSalvado = true;
                    puntajeAuxiliarLab += persona.PuntajeRescate;
                    break;
                default:
                    puntajeDocentes += persona.PuntajeRescate;
                    break;
            }
        }

        ActualizarHUD();

        // Victoria inmediata si el jugador está en el Punto de Encuentro y ya salvó a las 5 personas (incluyendo al Decano).
        if (jugadorEnZonaSegura && decanoSalvado && personasRescatadasASalvo >= personasARescatar && emergenciaActiva)
        {
            FinalizarSimulacro(true, "¡Rescate PERFECTO! Salvaste al Decano Miguel Peinado y a todo el personal de la FICCT.");
        }
    }

    void OnDesorientadoGuiado(NPCModulo236 npc)
    {
        personasDesorientadasGuiadas++;
        ActualizarHUD();
    }

    void OnPulsadorActivado(PulsadorAlarmaInteractivo pulsador)
    {
        misionPulsadorCumplida = true;
        ActualizarHUD();
    }

    void OnPuertaCortaHumoCerrada(PuertaInteractiva puerta)
    {
        misionPuertaCortaHumoCumplida = true;
        ActualizarHUD();
    }

    void OnFocoApagado(FocoIncendio foco)
    {
        fuegosPequenosApagados++;
        ActualizarHUD();
    }

    void OnJugadorDerrotado()
    {
        FinalizarSimulacro(false, "Perdiste toda tu salud por el fuego o el humo denso.");
    }

    public void NotificarJugadorEnZonaSegura(bool dentro)
    {
        jugadorEnZonaSegura = dentro;
        if (simulacroFinalizado) return;

        if (dentro && emergenciaActiva)
        {
            // Éxito automático si salvó a los 5 (con el Decano) y cumplió al menos 1 misión extra
            if (decanoSalvado && personasRescatadasASalvo >= personasARescatar && (misionPulsadorCumplida || misionPuertaCortaHumoCumplida))
            {
                FinalizarSimulacro(true, "¡Evacuación sobresaliente! Salvaste al Decano Miguel Peinado y a todo el personal.");
                return;
            }

            if (textoAvisoZonaSegura != null)
            {
                if (!decanoSalvado)
                {
                    textoAvisoZonaSegura.text = $"¡ATENCIÓN! EL DECANO MIGUEL PEINADO SIGUE EN PISO 3 (+500 pts) — Vuelve a salvarlo o pulsa [ENTER] ({PuntajeTotal} pts)";
                    textoAvisoZonaSegura.color = new Color(1f, 0.82f, 0.20f);
                }
                else
                {
                    textoAvisoZonaSegura.text = $"PUNTO DE ENCUENTRO | Decano A SALVO ({personasRescatadasASalvo}/{personasARescatar} | {PuntajeTotal} pts) — Pulsa [ENTER] para terminar";
                    textoAvisoZonaSegura.color = new Color(0.45f, 1f, 0.65f);
                }
                textoAvisoZonaSegura.gameObject.SetActive(true);
            }
        }
        else if (textoAvisoZonaSegura != null)
        {
            textoAvisoZonaSegura.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (simulacroFinalizado)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                ReiniciarSimulacro();
            return;
        }

        if (emergenciaActiva)
        {
            tiempoEvacuacion += Time.deltaTime;
            if (tiempoEvacuacion >= tiempoLimiteSegundos)
            {
                FinalizarSimulacro(false, "Se agotó el tiempo máximo de evacuación.");
                return;
            }

            if (jugadorEnZonaSegura && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
            {
                // El Decano tiene prioridad máxima: si lo salvó es ÉXITO; si no lo salvó pero rescató otros, aprueba con advertencia o falla si no rescató a nadie.
                if (decanoSalvado)
                {
                    FinalizarSimulacro(true, $"¡Rescate prioritario cumplido! Salvaste al Decano Ing. Miguel Peinado ({personasRescatadasASalvo}/{personasARescatar} personas).");
                }
                else if (personasRescatadasASalvo > 0)
                {
                    FinalizarSimulacro(false, "Evacuaste sin salvar al Decano Ing. Miguel Peinado (Prioridad Máxima en Piso 3 - Decanato).");
                }
                else
                {
                    FinalizarSimulacro(false, "Evacuaste sin rescatar al Decano ni a las demás personas del Módulo 236.");
                }
                return;
            }
        }

        ActualizarCronometro();
    }

    void ActualizarCronometro()
    {
        if (textoCronometro == null) return;
        if (!emergenciaActiva)
        {
            if (ultimoSegundoMostrado == -2 && !ultimoEstadoCronometroEmergencia) return;
            ultimoSegundoMostrado = -2;
            ultimoEstadoCronometroEmergencia = false;
            textoCronometro.text = "ESTADO: NORMAL (Activa alarma [E] o espera — Prioridad: Decano Piso 3)";
            textoCronometro.color = new Color(0.65f, 0.95f, 0.72f);
            return;
        }

        int totalSeg = Mathf.FloorToInt(tiempoEvacuacion);
        if (totalSeg == ultimoSegundoMostrado && ultimoEstadoCronometroEmergencia) return;
        ultimoSegundoMostrado = totalSeg;
        ultimoEstadoCronometroEmergencia = true;

        int min = totalSeg / 60;
        int seg = totalSeg % 60;
        textoCronometro.text = $"EMERGENCIA  |  Tiempo: {min:00}:{seg:00}  |  Puntaje: {PuntajeTotal} pts";
        textoCronometro.color = new Color(1f, 0.45f, 0.35f);
    }

    void ActualizarHUD()
    {
        ActualizarCronometro();
        if (textoListaMisiones == null) return;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"<b>MISIONES FICCT  |  <color=#FDE047>{PuntajeTotal} pts</color></b>");
        sb.AppendLine(FormatearLineaPrioritaria(decanoSalvado, "[PRIORIDAD] DECANO Miguel Peinado (P3) [+500]"));
        sb.AppendLine(FormatearLinea(vicedecanoSalvado, "Vicedecano FICCT (P3) [+250]"));
        sb.AppendLine(FormatearLinea(docentesSalvados >= 2, $"Docentes en Aulas ({docentesSalvados}/2) [+150 c/u]"));
        sb.AppendLine(FormatearLinea(auxiliarLabSalvado, "Auxiliar de Lab (P4 - Lab 41) [+150]"));
        sb.AppendLine(FormatearLinea(misionPulsadorCumplida, "Pulsador de alarma [E] [+100]"));
        sb.AppendLine(FormatearLinea(misionPuertaCortaHumoCumplida, "Puerta Corta-Humo (P2) [+100]"));
        sb.AppendLine(FormatearLinea(personasDesorientadasGuiadas > 0, $"Desorientados ({personasDesorientadasGuiadas}/2) [+50 c/u]"));
        sb.AppendLine(FormatearLinea(fuegosPequenosApagados > 0, $"Fuegos apagados ({fuegosPequenosApagados}) [+50 c/u]"));
        sb.AppendLine(FormatearLinea(jugadorEnZonaSegura && emergenciaActiva, "Llegar al Punto de Encuentro"));

        textoListaMisiones.text = sb.ToString();
    }

    string FormatearLineaPrioritaria(bool completada, string texto)
    {
        return completada
            ? $"<color=#6EE7B7><b>[OK] {texto}</b></color>"
            : $"<color=#FDE047><b>[ ] {texto}</b></color>";
    }

    string FormatearLinea(bool completada, string texto)
    {
        return completada
            ? $"<color=#6EE7B7>[OK] {texto}</color>"
            : $"<color=#F3F4F6>[ ] {texto}</color>";
    }

    public void FinalizarSimulacro(bool exito, string motivo)
    {
        if (simulacroFinalizado) return;
        simulacroFinalizado = true;

        if (controladorJugador != null) controladorJugador.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (textoAvisoZonaSegura != null) textoAvisoZonaSegura.gameObject.SetActive(false);

        int min = Mathf.FloorToInt(tiempoEvacuacion / 60f);
        int seg = Mathf.FloorToInt(tiempoEvacuacion % 60f);

        if (panelResultados != null) panelResultados.SetActive(true);

        if (textoTituloResultado != null)
        {
            textoTituloResultado.text = exito ? "SIMULACRO: ÉXITO" : "SIMULACRO: FRACASO";
            textoTituloResultado.color = exito ? new Color(0.30f, 0.95f, 0.55f) : new Color(1f, 0.30f, 0.25f);
        }

        if (textoDetalleResultados != null)
        {
            int bonosExtra = (misionPulsadorCumplida ? 100 : 0) + (misionPuertaCortaHumoCumplida ? 100 : 0)
                + personasDesorientadasGuiadas * 50 + fuegosPequenosApagados * 50;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"<b>Resultado:</b> {(exito ? "ÉXITO" : "FRACASO")} — {motivo}");
            sb.AppendLine($"<b>Tiempo de evacuación:</b> {min:00}:{seg:00}   |   <b>Rescatados:</b> {personasRescatadasASalvo} / {personasARescatar}");
            sb.AppendLine();
            sb.AppendLine("<b>DESGLOSE DE PUNTAJE (PRIORIDAD AL DECANO):</b>");
            sb.AppendLine(FormatearLineaPrioritaria(decanoSalvado, $"[PRIORIDAD] Decano Ing. Miguel Peinado (P3): {(decanoSalvado ? $"+{puntajeDecano} pts" : "0 / 500 pts (NO SALVADO)")}"));
            sb.AppendLine(FormatearLinea(vicedecanoSalvado, $"Vicedecano FICCT (P3): {(vicedecanoSalvado ? $"+{puntajeVicedecano} pts" : "0 / 250 pts")}"));
            sb.AppendLine(FormatearLinea(docentesSalvados >= 2, $"Docentes (Ing. Kenji Kawaida + Aula 23): {docentesSalvados}/2 (+{puntajeDocentes} / 300 pts)"));
            sb.AppendLine(FormatearLinea(auxiliarLabSalvado, $"Auxiliar de Laboratorio (P4 - Lab 41): {(auxiliarLabSalvado ? $"+{puntajeAuxiliarLab} pts" : "0 / 150 pts")}"));
            sb.AppendLine(FormatearLinea(bonosExtra > 0, $"Misiones extra (Pulsador, Puerta Corta-Humo, Extintor, Guías): +{bonosExtra} pts"));
            sb.AppendLine();
            sb.AppendLine($"<size=24><color=#FDE047><b>PUNTAJE TOTAL: {PuntajeTotal} pts</b></color></size>");
            sb.AppendLine("<color=#CBD5E1>Haz clic en REINICIAR o pulsa la tecla [R] para volver a intentar.</color>");
            textoDetalleResultados.text = sb.ToString();
        }
    }

    public void ReiniciarSimulacro()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
