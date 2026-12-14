/*
 * ============================================================================
 * SCRIPT: PersonaRescatable.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Controla a cada una de las autoridades y personas clave a rescatar dentro
 *   del Módulo 236 (Decano Ing. Miguel Peinado con PRIORIDAD MÁXIMA, Vicedecano,
 *   Docentes en aulas y Auxiliar de Laboratorio en Piso 4) mediante una máquina
 *   de estados de 3 fases (Atrapada -> SiguiendoJugador -> ASalvo).
 *   Soporta personajes humanos articulados realistas (cabeza, torso, brazos y
 *   piernas): el Decano y Vicedecano comienzan SENTADOS trabajando en su
 *   escritorio, los Docentes ENSEÑANDO en su aula, y al interactuar con [E]
 *   se ponen de pie, activan su NavMeshAgent y caminan con animación de brazos
 *   y piernas siguiéndote hasta el Punto de Encuentro.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Misión prioritaria de salvar al Decano Ing. Miguel Peinado (mayor peso
 *     de puntaje: +500 pts) en Decanatura (Piso 3).
 *   - Rescate del Vicedecano (+250 pts), Docentes en aulas (+150 pts c/u) y
 *     Auxiliar de Laboratorio en 4to piso (+150 pts).
 *   - Personajes humanos articulados con animación procedural de postura
 *     sentada trabajando, enseñando y caminata al evacuar.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - IInteractuable (interfaz): detección por Raycast con tecla [E].
 *   - GestorEmergencia.cs: al sonar la alarma cambia el cartel a alerta urgente.
 *   - GestorSimulacroFICCT.cs: escucha AlLlegarASalvo para sumar el puntaje
 *     ponderado según el rol (prioridad máxima del Decano).
 *   - ZonaSeguraEncuentro.cs: llama a MarcarASalvo() al entrar a la plaza.
 * ============================================================================
 */

using System;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Autoridad o persona clave rescatable con puntaje ponderado y cuerpo humano articulado realista.
/// Soporta pose inicial sentado trabajando en escritorio (Decano/Vicedecano), enseñando (Docentes)
/// o trabajando en laboratorio (Auxiliar), y al interactuar con [E] se levanta y sigue al jugador.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class PersonaRescatable : MonoBehaviour, IInteractuable
{
    // Máquina de estados finita del rescate.
    public enum EstadoRescate
    {
        Atrapada,
        SiguiendoJugador,
        ASalvo
    }

    // Rol institucional del personaje (define peso de puntaje y prioridad en GestorSimulacroFICCT).
    public enum RolRescatable
    {
        Decano,
        Vicedecano,
        Docente,
        AuxiliarLaboratorio,
        Estudiante
    }

    [Header("Identidad y Puntaje")]
    [SerializeField] string nombrePersona = "Decano Ing. Miguel Peinado";
    [SerializeField] string ubicacionPista = "Piso 3 - Decanato";
    [SerializeField] RolRescatable rol = RolRescatable.Estudiante;
    [SerializeField] int puntajeRescate = 150;
    [SerializeField] bool esPrioridadMaxima = false;

    [Header("Postura Inicial Realista")]
    [SerializeField] bool iniciaSentado = false;
    [SerializeField] bool iniciaEnsenando = false;
    // Punto libre sobre el NavMesh al lado del escritorio al cual se mueve al levantarse de la silla.
    [SerializeField] Transform puntoSalidaSentado;

    [Header("Referencias del Cuerpo Articulado")]
    [SerializeField] Transform cuerpoVisual;
    [SerializeField] Transform cabezaVisual;
    [SerializeField] Transform brazoIzquierdo;
    [SerializeField] Transform brazoDerecho;
    [SerializeField] Transform piernaIzquierda;
    [SerializeField] Transform piernaDerecha;
    [SerializeField] TextMeshPro etiquetaEstado;
    [SerializeField] Light luzAyuda;
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] float velocidadSeguir = 4.4f;

    NavMeshAgent agente;
    EstadoRescate estado = EstadoRescate.Atrapada;
    Transform jugador;
    Vector3 posCuerpoBase;
    Vector3 destinoFinalSeguro;
    float timerSeguir;
    bool emergenciaActiva;

    // Propiedades públicas consultadas por GestorSimulacroFICCT y otros sistemas.
    public EstadoRescate EstadoActual => estado;
    public bool EstaASalvo => estado == EstadoRescate.ASalvo;
    public string Nombre => nombrePersona;
    public string Ubicacion => ubicacionPista;
    public RolRescatable Rol => rol;
    public int PuntajeRescate => puntajeRescate;
    public bool EsPrioridadMaxima => esPrioridadMaxima;

    public static event Action<PersonaRescatable> AlIniciarRescate;
    public static event Action<PersonaRescatable> AlLlegarASalvo;

    // Prompt mostrado al apuntar al personaje con la mirilla.
    public string TextoInteraccion => esPrioridadMaxima
        ? $"[PRIORIDAD +{puntajeRescate} pts] Rescatar a {nombrePersona}"
        : $"Rescatar a {nombrePersona} (+{puntajeRescate} pts)";
    public bool PuedeInteractuar => estado == EstadoRescate.Atrapada;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        if (cuerpoVisual != null) posCuerpoBase = cuerpoVisual.localPosition;
    }

    void OnEnable()
    {
        GestorEmergencia.AlIniciarEmergenciaGlobal += OnEmergenciaIniciada;
    }

    void OnDisable()
    {
        GestorEmergencia.AlIniciarEmergenciaGlobal -= OnEmergenciaIniciada;
    }

    void Start()
    {
        // Precalcula una posición libre dentro de la plaza del Punto de Encuentro para no amontonarse.
        if (puntoEncuentro != null)
        {
            Vector2 off = UnityEngine.Random.insideUnitCircle * 3.4f;
            Vector3 cand = puntoEncuentro.position + new Vector3(off.x, 0f, off.y);
            destinoFinalSeguro = NavMesh.SamplePosition(cand, out NavMeshHit destHit, 3.0f, NavMesh.AllAreas)
                ? destHit.position : puntoEncuentro.position;
        }
        else
        {
            destinoFinalSeguro = transform.position;
        }

        if (iniciaSentado)
        {
            // Mientras está sentado trabajando en su silla ejecutiva, desactivamos temporalmente el NavMeshAgent
            // para mantenerlo exactamente en su silla detrás del escritorio sin que Unity lo desplace.
            agente.enabled = false;
            AplicarPosturaSentadaTrabajando(0f);
        }
        else
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
                agente.Warp(hit.position);
            agente.isStopped = true;
            AplicarPosturaDePieInicial(0f);
        }

        ActualizarEtiqueta();
    }

    void OnEmergenciaIniciada()
    {
        emergenciaActiva = true;
        ActualizarEtiqueta();
    }

    /// <summary>
    /// Invocado al pulsar [E]: si estaba sentado trabajando, se pone de pie sobre el punto libre del NavMesh,
    /// reactiva su NavMeshAgent y comienza a seguir al jugador hacia el Punto de Encuentro.
    /// </summary>
    public void Interactuar(GameObject interactor)
    {
        if (estado != EstadoRescate.Atrapada) return;

        jugador = interactor.transform;
        estado = EstadoRescate.SiguiendoJugador;

        // Si estaba sentado en su escritorio, se levanta y sale al espacio libre de navegación junto al escritorio.
        if (iniciaSentado)
        {
            Vector3 posPie = puntoSalidaSentado != null
                ? puntoSalidaSentado.position
                : (transform.position + transform.forward * 1.4f);

            if (NavMesh.SamplePosition(posPie, out NavMeshHit hit, 3.5f, NavMesh.AllAreas))
                transform.position = hit.position;
            else
                transform.position = posPie;

            agente.enabled = true;
            if (agente.isOnNavMesh)
                agente.Warp(transform.position);
        }

        RestaurarPosturaDePie();

        if (luzAyuda != null) luzAyuda.enabled = false;
        if (agente.enabled && agente.isOnNavMesh)
        {
            agente.isStopped = false;
            agente.speed = velocidadSeguir;
            agente.stoppingDistance = 2.0f;
            agente.SetDestination(jugador.position);
        }

        ActualizarEtiqueta();
        string aviso = esPrioridadMaxima
            ? $"[RESCATE PRIORITARIO] El {nombrePersona} te sigue. ¡Llévalo a salvo al Punto de Encuentro (+{puntajeRescate} pts)!"
            : $"¡Rescataste a {nombrePersona}! Guíalo al Punto de Encuentro (+{puntajeRescate} pts).";
        InteractorJugador.Instancia?.MostrarAviso(aviso, 4.5f);
        AlIniciarRescate?.Invoke(this);
    }

    void Update()
    {
        if (estado == EstadoRescate.Atrapada)
        {
            // Baliza luminosa más intensa si ya sonó la alarma o si es el Decano (prioridad máxima).
            if (luzAyuda != null)
            {
                float baseInt = emergenciaActiva ? (esPrioridadMaxima ? 3.2f : 1.8f) : 0.8f;
                float amp = emergenciaActiva ? (esPrioridadMaxima ? 4.5f : 3.2f) : 0.6f;
                luzAyuda.intensity = baseInt + Mathf.PingPong(Time.time * (esPrioridadMaxima ? 5.5f : 3.8f), amp);
            }

            // Animación sutil en vivo: tecleando/trabajando sentado o gesticulando mientras enseña.
            if (iniciaSentado)
                AplicarPosturaSentadaTrabajando(Time.time);
            else
                AplicarPosturaDePieInicial(Time.time);
            return;
        }

        if (estado == EstadoRescate.SiguiendoJugador && jugador != null && agente.enabled && agente.isOnNavMesh)
        {
            if (puntoEncuentro != null && Vector3.Distance(transform.position, puntoEncuentro.position) <= 6.8f)
            {
                MarcarASalvo();
                return;
            }

            timerSeguir -= Time.deltaTime;
            if (timerSeguir <= 0f)
            {
                timerSeguir = 0.25f;
                agente.SetDestination(jugador.position);
            }

            AnimarCaminata();
        }
        else if (estado == EstadoRescate.ASalvo && agente.enabled && agente.isOnNavMesh)
        {
            // Sigue animando brazos/piernas mientras termina de ubicarse en la plaza, luego se detiene natural.
            AnimarCaminata();
        }
    }

    public void MarcarASalvo()
    {
        if (estado == EstadoRescate.ASalvo) return;
        estado = EstadoRescate.ASalvo;
        RestaurarPosturaDePie();
        if (luzAyuda != null) luzAyuda.enabled = false;

        if (agente.enabled && agente.isOnNavMesh)
        {
            agente.isStopped = false;
            agente.stoppingDistance = 0.5f;
            agente.SetDestination(destinoFinalSeguro);
        }

        ActualizarEtiqueta();
        string msg = esPrioridadMaxima
            ? $"[PRIORIDAD CUMPLIDA] ¡{nombrePersona} ESTÁ A SALVO! (+{puntajeRescate} pts)"
            : $"¡{nombrePersona} está A SALVO en el Punto de Encuentro! (+{puntajeRescate} pts)";
        InteractorJugador.Instancia?.MostrarAviso(msg, 4.5f);
        AlLlegarASalvo?.Invoke(this);
    }

    /// <summary>
    /// Coloca al personaje sentado en su silla ejecutiva trabajando en su escritorio/computadora.
    /// </summary>
    void AplicarPosturaSentadaTrabajando(float t)
    {
        if (cuerpoVisual != null)
        {
            cuerpoVisual.localPosition = posCuerpoBase + new Vector3(0f, -0.36f, 0f);
            cuerpoVisual.localRotation = Quaternion.Euler(4f, 0f, 0f);
        }

        // Piernas flexionadas 85° hacia adelante apoyadas bajo el escritorio
        if (piernaIzquierda != null) piernaIzquierda.localRotation = Quaternion.Euler(-85f, 0f, 0f);
        if (piernaDerecha != null) piernaDerecha.localRotation = Quaternion.Euler(-85f, 0f, 0f);

        // Brazos hacia el teclado/documentos con suave movimiento de tecleo/revisión
        float tecleo = Mathf.Sin(t * 5.2f) * 4.5f;
        if (brazoIzquierdo != null) brazoIzquierdo.localRotation = Quaternion.Euler(-58f + tecleo, 10f, 0f);
        if (brazoDerecho != null) brazoDerecho.localRotation = Quaternion.Euler(-58f - tecleo, -10f, 0f);

        // Cabeza ligeramente inclinada mirando el monitor/escritorio
        if (cabezaVisual != null)
            cabezaVisual.localRotation = Quaternion.Euler(8f + Mathf.Sin(t * 1.4f) * 2.5f, Mathf.Sin(t * 0.9f) * 6f, 0f);
    }

    /// <summary>
    /// Pose inicial de pie (enseñando en aula o trabajando en laboratorio).
    /// </summary>
    void AplicarPosturaDePieInicial(float t)
    {
        if (cuerpoVisual != null)
        {
            cuerpoVisual.localPosition = posCuerpoBase;
            cuerpoVisual.localRotation = Quaternion.identity;
        }
        if (piernaIzquierda != null) piernaIzquierda.localRotation = Quaternion.identity;
        if (piernaDerecha != null) piernaDerecha.localRotation = Quaternion.identity;

        if (iniciaEnsenando)
        {
            // Docente gesticulando con el brazo derecho hacia la pizarra mientras dicta clase
            float gesto = Mathf.Sin(t * 2.6f) * 14f;
            if (brazoDerecho != null) brazoDerecho.localRotation = Quaternion.Euler(-52f + gesto, -12f, 10f);
            if (brazoIzquierdo != null) brazoIzquierdo.localRotation = Quaternion.Euler(-16f, 0f, -6f);
            if (cabezaVisual != null) cabezaVisual.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 1.2f) * 12f, 0f);
        }
        else
        {
            // Auxiliar de laboratorio revisando equipos/servidores
            float rev = Mathf.Sin(t * 3.0f) * 8f;
            if (brazoDerecho != null) brazoDerecho.localRotation = Quaternion.Euler(-38f + rev, 0f, 0f);
            if (brazoIzquierdo != null) brazoIzquierdo.localRotation = Quaternion.Euler(-28f - rev, 0f, 0f);
            if (cabezaVisual != null) cabezaVisual.localRotation = Quaternion.Euler(5f, Mathf.Sin(t * 1.1f) * 8f, 0f);
        }
    }

    /// <summary>
    /// Devuelve todas las articulaciones a su postura vertical natural de pie.
    /// </summary>
    void RestaurarPosturaDePie()
    {
        if (cuerpoVisual != null)
        {
            cuerpoVisual.localPosition = posCuerpoBase;
            cuerpoVisual.localRotation = Quaternion.identity;
        }
        if (piernaIzquierda != null) piernaIzquierda.localRotation = Quaternion.identity;
        if (piernaDerecha != null) piernaDerecha.localRotation = Quaternion.identity;
        if (brazoIzquierdo != null) brazoIzquierdo.localRotation = Quaternion.identity;
        if (brazoDerecho != null) brazoDerecho.localRotation = Quaternion.identity;
        if (cabezaVisual != null) cabezaVisual.localRotation = Quaternion.identity;
    }

    /// <summary>
    /// Anima el balanceo alternado de brazos y piernas y el rebote suave del cuerpo según la velocidad del NavMeshAgent.
    /// </summary>
    void AnimarCaminata()
    {
        float rap = agente.speed > 0.01f ? Mathf.Clamp01(agente.velocity.magnitude / agente.speed) : 0f;
        float fase = Time.time * 9.5f;
        float angulo = Mathf.Sin(fase) * 32f * rap;

        if (piernaIzquierda != null) piernaIzquierda.localRotation = Quaternion.Euler(angulo, 0f, 0f);
        if (piernaDerecha != null) piernaDerecha.localRotation = Quaternion.Euler(-angulo, 0f, 0f);
        if (brazoIzquierdo != null) brazoIzquierdo.localRotation = Quaternion.Euler(-angulo * 0.85f, 0f, 0f);
        if (brazoDerecho != null) brazoDerecho.localRotation = Quaternion.Euler(angulo * 0.85f, 0f, 0f);
        if (cabezaVisual != null) cabezaVisual.localRotation = Quaternion.identity;

        if (cuerpoVisual != null)
        {
            float rebote = Mathf.Abs(Mathf.Sin(fase * 0.5f)) * 0.07f * rap;
            cuerpoVisual.localPosition = posCuerpoBase + Vector3.up * rebote;
            cuerpoVisual.localRotation = Quaternion.identity;
        }
    }

    void ActualizarEtiqueta()
    {
        if (etiquetaEstado == null) return;
        switch (estado)
        {
            case EstadoRescate.Atrapada:
                if (esPrioridadMaxima)
                {
                    etiquetaEstado.text = emergenciaActiva
                        ? $"PRIORIDAD (+{puntajeRescate} pts)\n{nombrePersona}\n[E] SALVAR AL DECANO"
                        : $"{nombrePersona}\n({ubicacionPista} - Trabajando)\n[E] Rescatar (+{puntajeRescate} pts)";
                    etiquetaEstado.color = new Color(1f, 0.84f, 0.18f); // Dorado brillante
                }
                else
                {
                    string estadoTexto = iniciaSentado ? "Trabajando" : (iniciaEnsenando ? "Enseñando" : "En Laboratorio");
                    etiquetaEstado.text = emergenciaActiva
                        ? $"¡AYUDA! {nombrePersona}\n({ubicacionPista}) — +{puntajeRescate} pts\n[E] Rescatar"
                        : $"{nombrePersona} ({estadoTexto})\n[E] Rescatar (+{puntajeRescate} pts)";
                    etiquetaEstado.color = emergenciaActiva ? new Color(1f, 0.35f, 0.25f) : new Color(0.92f, 0.96f, 1f);
                }
                break;
            case EstadoRescate.SiguiendoJugador:
                etiquetaEstado.text = $"{nombrePersona}\nSiguiéndote a la salida...";
                etiquetaEstado.color = new Color(0.45f, 0.85f, 1f);
                break;
            case EstadoRescate.ASalvo:
                etiquetaEstado.text = $"¡{nombrePersona} A SALVO! (+{puntajeRescate} pts)";
                etiquetaEstado.color = new Color(0.35f, 1f, 0.55f);
                break;
        }
    }
}
