/*
 * ============================================================================
 * SCRIPT: NPCModulo236.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Implementa la inteligencia artificial (IA) basada en máquina de estados y
 *   navegación NavMesh (NavMeshAgent) para los estudiantes y docentes del
 *   Módulo 236. Gestiona 5 estados:
 *     1. ActividadNormal: caminan por pasillos y aulas usando waypoints aleatorios.
 *     2. Evacuando: corren hacia el Punto de Encuentro y recalculan ruta si se
 *        bloquea una salida con NavMeshObstacle (Carve).
 *     3. Desorientado: algunos NPCs se quedan confundidos esperando ayuda.
 *     4. SiguiendoJugador: cuando el jugador pulsa [E], el NPC desorientado lo
 *        sigue hasta llegar a la zona segura.
 *     5. ASalvo: el NPC llegó al Punto de Encuentro y notifica al sistema.
 *   También incluye una animación procedural de rebote al caminar y etiquetas
 *   de estado sobre la cabeza.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Navegación autónoma de personajes mediante NavMesh / NavMeshAgent.
 *   - Recálculo dinámico de rutas ante obstáculos (NavMeshObstacle con Carve).
 *   - Interacción con NPCs desorientados (tecla E) como misión secundaria de
 *     guía y evacuación segura.
 *   - Vida ambiental previa a la alarma y reacción realista tras el incendio.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - IInteractuable.cs: implementa esta interfaz para que el jugador pueda
 *     interactuar con NPCs en estado Desorientado usando [E].
 *   - GestorMultitud.cs: llama a IniciarEvacuacion() en todos los NPCs cuando
 *     suena la alarma de GestorEmergencia.
 *   - BloqueoRutaDinamico.cs: se suscribe a AlActivarBloqueo para descartar
 *     salidas bloqueadas y recalcular ruta al Punto de Encuentro.
 *   - GestorSimulacroFICCT.cs: se suscribe a los eventos estáticos
 *     AlGuiarDesorientado (y opcionalmente AlLlegarASalvo) para registrar progreso.
 *   - InteractorJugador.cs: llama a MostrarAviso() al guiar o poner a salvo un NPC.
 *   - MirarCamara.cs: mantiene orientada hacia el jugador la etiquetaEstado del NPC.
 * ============================================================================
 */

using System;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Controla a las personas (estudiantes/docentes) con NavMesh en el Módulo 236:
/// - Antes de la alarma: ActividadNormal (caminan por pasillos, entran y salen de aulas de su piso).
/// - Al sonar la alarma: Evacuando (velocidad y ruta variada hacia el Punto de Encuentro; recalculan si se bloquea una salida).
/// - Variante Desorientado: se queda quieta/confundida hasta que el jugador interactúa con [E] para guiarla hasta la salida.
/// </summary>
// Garantiza que el GameObject tenga obligatoriamente un componente NavMeshAgent para navegar por el NavMesh.
[RequireComponent(typeof(NavMeshAgent))]
public class NPCModulo236 : MonoBehaviour, IInteractuable
{
    // Máquina de estados finitos (FSM) que define el comportamiento actual del NPC.
    public enum EstadoNPC
    {
        // Antes de la emergencia: deambula entre waypoints de pasillos y aulas.
        ActividadNormal,
        // Tras sonar la alarma: corre hacia la salida y luego al Punto de Encuentro.
        Evacuando,
        // Variante especial tras la alarma: queda paralizado/confundido esperando que el jugador lo guíe.
        Desorientado,
        // El jugador interactuó con él y ahora sigue su posición hasta la zona segura.
        SiguiendoJugador,
        // Alcanzó el Punto de Encuentro exterior y completó su evacuación.
        ASalvo
    }

    [Header("Identidad y Rol")]
    // Nombre descriptivo del personaje mostrado en el HUD (ej. "Estudiante FICCT").
    [SerializeField] string nombreNPC = "Estudiante FICCT";
    // Si es true, al sonar la alarma este NPC entra en estado Desorientado en lugar de evacuar solo.
    [SerializeField] bool esDesorientado = false;

    [Header("Velocidades (m/s)")]
    // Velocidad tranquila de caminata durante la actividad normal previa al incendio.
    [SerializeField] float velocidadNormal = 1.7f;
    // Velocidad apresurada al evacuar el edificio durante la emergencia.
    [SerializeField] float velocidadEvacuacion = 3.8f;

    [Header("Rutas y Waypoints")]
    // Lista de puntos de recorrido (pasillos/aulas) que el NPC visita aleatoriamente antes de la alarma.
    [SerializeField] Transform[] waypointsActividad;
    // Punto intermedio opcional (ej. puerta de salida principal o de emergencia) por el que pasa al evacuar.
    [SerializeField] Transform puntoIntermedioSalida; // Opcional (ej. Salida Principal o Emergencia)
    // Transform central del Punto de Encuentro seguro fuera del edificio.
    [SerializeField] Transform puntoEncuentro;
    // Radio alrededor del Punto de Encuentro para distribuir a los NPCs y que no se amontonen en el mismo punto exacto.
    [SerializeField] float radioDispersionEncuentro = 3.8f;

    [Header("Visuales")]
    // Transform del modelo visual del cuerpo (usado para el rebote procedural al caminar).
    [SerializeField] Transform cuerpoVisual;
    // Letrero 3D flotante sobre la cabeza del NPC que indica su estado (DESORIENTADO, Siguiéndote..., A salvo).
    [SerializeField] TextMeshPro etiquetaEstado;
    // Amplitud vertical (en metros) del pequeño rebote que simula pasos al desplazarse.
    [SerializeField] float alturaRebote = 0.09f;
    // Frecuencia del ciclo de pasos por segundo para la animación sinusoidal.
    [SerializeField] float pasosPorSegundo = 3.2f;

    // Referencia al agente de navegación NavMeshAgent del NPC.
    NavMeshAgent agente;
    // Estado actual dentro de la máquina de estados del NPC.
    EstadoNPC estado = EstadoNPC.ActividadNormal;
    // Posición local original del cuerpo visual, usada como base para sumarle el rebote de pasos.
    Vector3 posCuerpoBase;
    // Coordenada final única dentro del Punto de Encuentro asignada a este NPC sobre el NavMesh.
    Vector3 destinoFinalSeguro;
    // Referencia al Transform del jugador cuando el NPC está en estado SiguiendoJugador.
    Transform jugadorAGuiar;

    // Tiempo de espera restante antes de elegir el próximo waypoint durante ActividadNormal.
    float tiempoPausaNormal;
    // Temporizador para actualizar el destino hacia el jugador cada 0.25 s (evita recalcular NavMesh en cada frame).
    float temporizadorSeguir;
    // Bandera que indica si el NPC ya pasó por su puntoIntermedioSalida (o si no tenía uno).
    bool pasoPorIntermedio;

    // Propiedad pública de solo lectura: expone el estado actual del NPC.
    public EstadoNPC EstadoActual => estado;
    // Propiedad pública de solo lectura: indica si este NPC tiene rol de desorientado.
    public bool EsDesorientado => esDesorientado;
    // Propiedad pública de solo lectura: indica si el NPC ya está a salvo en el Punto de Encuentro.
    public bool EstaASalvo => estado == EstadoNPC.ASalvo;

    // Evento estático disparado cuando el jugador comienza a guiar a un NPC desorientado (escuchado por GestorSimulacroFICCT).
    public static event Action<NPCModulo236> AlGuiarDesorientado;
    // Evento estático disparado cuando cualquier NPC llega a salvo al Punto de Encuentro.
    public static event Action<NPCModulo236> AlLlegarASalvo;

    // Implementación de IInteractuable: texto contextual que aparece en el HUD al mirar a un NPC desorientado.
    public string TextoInteraccion => $"Guiar a {nombreNPC} hacia la salida";
    // Implementación de IInteractuable: solo permite interactuar con [E] cuando el NPC está exactamente en estado Desorientado.
    public bool PuedeInteractuar => estado == EstadoNPC.Desorientado;

    // Awake se ejecuta al inicializarse el objeto antes de Start.
    // Obtiene el componente NavMeshAgent y guarda la posición local base del modelo visual.
    void Awake()
    {
        // Obtiene el NavMeshAgent adjunto a este GameObject.
        agente = GetComponent<NavMeshAgent>();
        // Si tiene modelo visual asignado, memoriza su posición local inicial para la animación de pasos.
        if (cuerpoVisual != null) posCuerpoBase = cuerpoVisual.localPosition;
    }

    // OnEnable se ejecuta al activarse el NPC.
    // Suscribe el NPC al evento global de bloqueo de ruta para que pueda recalcular su evacuación en tiempo real.
    void OnEnable()
    {
        // Conecta el método OnRutaBloqueada al evento estático de BloqueoRutaDinamico.
        BloqueoRutaDinamico.AlActivarBloqueo += OnRutaBloqueada;
    }

    // OnDisable se ejecuta al desactivarse o destruirse el NPC.
    // Cancela la suscripción al evento para evitar referencias colgadas o errores de memoria.
    void OnDisable()
    {
        // Desconecta el método OnRutaBloqueada del evento estático.
        BloqueoRutaDinamico.AlActivarBloqueo -= OnRutaBloqueada;
    }

    // Start se ejecuta una vez al comenzar la simulación.
    // Calcula un destino único sobre el NavMesh dentro del Punto de Encuentro, asegura que el NPC
    // arranque pisando el NavMesh e inicia su rutina normal de caminata por el edificio.
    void Start()
    {
        // Calcular punto final único dentro de la Zona Segura para evitar amontonamiento
        if (puntoEncuentro != null)
        {
            // Genera un desplazamiento 2D aleatorio dentro de un círculo del radio de dispersión.
            Vector2 off = UnityEngine.Random.insideUnitCircle * radioDispersionEncuentro;
            // Proyecta ese desplazamiento al plano horizontal (X, Z) alrededor del Punto de Encuentro.
            Vector3 candidato = puntoEncuentro.position + new Vector3(off.x, 0f, off.y);
            // Busca el punto navegable más cercano sobre el NavMesh en un radio de 3 metros.
            if (NavMesh.SamplePosition(candidato, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
                destinoFinalSeguro = hit.position;
            else
                // Si el candidato no cayó cerca del NavMesh, usa el centro del Punto de Encuentro como respaldo.
                destinoFinalSeguro = puntoEncuentro.position;
        }
        else
        {
            // Si no hay Punto de Encuentro asignado, usa su propia posición inicial para evitar errores.
            destinoFinalSeguro = transform.position;
        }

        // Asegurar que el agente arranque sobre NavMesh válido
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit inicioHit, 3.0f, NavMesh.AllAreas))
        {
            // Usa Warp (método oficial de NavMeshAgent) para posicionar limpiamente al agente sobre la malla navegable.
            agente.Warp(inicioHit.position);
        }

        // Configura la velocidad tranquila inicial.
        agente.speed = velocidadNormal;
        // Establece el estado inicial en ActividadNormal.
        estado = EstadoNPC.ActividadNormal;
        // Actualiza la visibilidad de la etiqueta flotante (en estado normal permanece oculta).
        ActualizarEtiqueta();
        // Elige inmediatamente el primer waypoint para que empiece a caminar por el Módulo 236.
        ElegirSiguienteWaypointNormal();
    }

    /// <summary>
    /// Invocado cuando suena la alarma de emergencia.
    /// Transiciona al NPC hacia el estado Desorientado (si es su rol) o hacia Evacuando rumbo al Punto de Encuentro.
    /// </summary>
    public void IniciarEvacuacion()
    {
        // Si ya llegó a salvo o ya está siendo guiado por el jugador, no interrumpe su estado actual.
        if (estado == EstadoNPC.ASalvo || estado == EstadoNPC.SiguiendoJugador) return;

        // Si el NPC está configurado como desorientado, se detiene y muestra su etiqueta pidiendo ayuda.
        if (esDesorientado)
        {
            // Cambia el estado a Desorientado (lo habilita para ser interactuado con [E]).
            estado = EstadoNPC.Desorientado;
            // Borra cualquier ruta previa que estuviera siguiendo.
            agente.ResetPath();
            // Detiene el movimiento del agente en el sitio.
            agente.isStopped = true;
            // Muestra la etiqueta amarilla "DESORIENTADO / [E] Guiar a salida".
            ActualizarEtiqueta();
            // Termina aquí para que no comience a evacuar solo.
            return;
        }

        // Para los NPCs normales, activa el estado Evacuando.
        estado = EstadoNPC.Evacuando;
        // Permite nuevamente el desplazamiento del agente.
        agente.isStopped = false;
        // Sube la velocidad del agente a velocidad de evacuación.
        agente.speed = velocidadEvacuacion;
        // Si no tiene punto intermedio asignado, marca pasoPorIntermedio como true para ir directo al destino final.
        pasoPorIntermedio = (puntoIntermedioSalida == null);

        // Selecciona como primer objetivo el punto intermedio (si existe) o directamente el destino final seguro.
        Vector3 objetivo = pasoPorIntermedio ? destinoFinalSeguro : puntoIntermedioSalida.position;
        // Ordena al NavMeshAgent calcular y seguir la ruta hacia el objetivo elegido.
        agente.SetDestination(objetivo);
        // Actualiza la etiqueta visual del NPC.
        ActualizarEtiqueta();
    }

    /// <summary>
    /// Cuando la Salida Principal Oeste se bloquea con NavMeshObstacle (Carve),
    /// cualquier NPC evacuando descarta el paso intermedio bloqueado y recalcula ruta directa al Punto de Encuentro.
    /// </summary>
    void OnRutaBloqueada(BloqueoRutaDinamico bloqueo)
    {
        // Solo reaccionan los NPCs que actualmente están evacuando y posicionados válidamente sobre el NavMesh.
        if (estado != EstadoNPC.Evacuando || !agente.isOnNavMesh) return;

        // Descarta el punto intermedio (que podía ser la salida bloqueada) para enrutar directo al Punto de Encuentro.
        pasoPorIntermedio = true;
        // Se asegura de que el agente siga en movimiento.
        agente.isStopped = false;
        // Limpia el camino anterior bloqueado para forzar un recálculo limpio evitando el hueco tallado por Carve.
        agente.ResetPath();
        // Calcula la nueva ruta alternativa (ej. salida de emergencia) hacia el destino final seguro.
        agente.SetDestination(destinoFinalSeguro);
    }

    // Implementación de IInteractuable: se ejecuta cuando el jugador pulsa [E] frente a un NPC desorientado.
    // Hace que el NPC comience a seguir al jugador, muestra un aviso en el HUD y notifica al gestor de misiones.
    public void Interactuar(GameObject interactor)
    {
        // Solo acepta interacción si efectivamente está esperando ayuda en estado Desorientado.
        if (estado != EstadoNPC.Desorientado) return;

        // Guarda el Transform del jugador para perseguir su posición.
        jugadorAGuiar = interactor.transform;
        // Pasa al estado SiguiendoJugador.
        estado = EstadoNPC.SiguiendoJugador;
        // Reactiva el movimiento del NavMeshAgent.
        agente.isStopped = false;
        // Usa al menos 4.2 m/s para que el NPC pueda mantener el paso junto al jugador sin quedarse atrás.
        agente.speed = Mathf.Max(velocidadEvacuacion, 4.2f);
        // Fija una distancia de frenado de 2 metros para acompañar al jugador sin empujarlo.
        agente.stoppingDistance = 2.0f;
        // Cambia la etiqueta flotante a "Siguiéndote..." en color verde.
        ActualizarEtiqueta();

        // Muestra un mensaje temporal en el HUD indicando al jugador que debe llevarlo al Punto de Encuentro.
        InteractorJugador.Instancia?.MostrarAviso($"¡Estás guiando a {nombreNPC}! Llévalo hasta el Punto de Encuentro.", 4f);
        // Notifica mediante evento estático a GestorSimulacroFICCT que este desorientado ya está siendo guiado.
        AlGuiarDesorientado?.Invoke(this);
    }

    // Update se ejecuta en cada fotograma.
    // Ejecuta la lógica correspondiente al estado actual de la máquina de estados y anima el rebote de pasos.
    void Update()
    {
        // Seguridad: si el agente no está sobre un NavMesh válido, evita ejecutar operaciones de navegación.
        if (!agente.isOnNavMesh) return;

        // Despacha la lógica del comportamiento según el estado activo en la máquina de estados.
        switch (estado)
        {
            case EstadoNPC.ActividadNormal:
                // Gestiona las pausas y el cambio al siguiente waypoint de rutina.
                ActualizarActividadNormal();
                break;

            case EstadoNPC.Evacuando:
                // Supervisa el avance por salida intermedia, posibles bloqueos y llegada al destino final.
                ActualizarEvacuacion();
                break;

            case EstadoNPC.Desorientado:
                // Rota suavemente de un lado a otro usando una función seno para simular nerviosismo y desorientación.
                transform.Rotate(0f, Mathf.Sin(Time.time * 2.4f) * 35f * Time.deltaTime, 0f);
                break;

            case EstadoNPC.SiguiendoJugador:
                // Actualiza periódicamente el destino hacia el jugador y comprueba si ya llegaron a la zona segura.
                ActualizarSeguirJugador();
                break;
        }

        // Aplica la animación procedural de pasos proporcional a la velocidad real del agente.
        AnimarPasos();
    }

    // Controla la rutina previa al incendio: cuando el NPC llega a su waypoint actual, espera unos segundos
    // y luego escoge un nuevo waypoint aleatorio.
    void ActualizarActividadNormal()
    {
        // Si no hay waypoints configurados para este NPC, no tiene ruta normal que recorrer.
        if (waypointsActividad == null || waypointsActividad.Length == 0) return;

        // Cuando terminó de calcular la ruta y está a menos de 0.6 m del waypoint destino, inicia la pausa.
        if (!agente.pathPending && agente.remainingDistance <= 0.6f)
        {
            // Descuenta el tiempo de pausa en este waypoint.
            tiempoPausaNormal -= Time.deltaTime;
            // Cuando termina la pausa, selecciona el próximo waypoint para continuar caminando.
            if (tiempoPausaNormal <= 0f)
            {
                // Envía al NPC hacia otro punto aleatorio del edificio.
                ElegirSiguienteWaypointNormal();
            }
        }
    }

    // Selecciona un waypoint aleatorio de la lista de actividad normal, lo proyecta sobre el NavMesh
    // y define un tiempo de pausa aleatorio para cuando llegue allí.
    void ElegirSiguienteWaypointNormal()
    {
        // Comprueba que existan waypoints y que el agente esté sobre el NavMesh antes de calcular destino.
        if (waypointsActividad == null || waypointsActividad.Length == 0 || !agente.isOnNavMesh) return;

        // Escoge al azar uno de los Transforms del arreglo de waypoints.
        Transform wp = waypointsActividad[UnityEngine.Random.Range(0, waypointsActividad.Length)];
        // Si el waypoint es válido, busca un punto navegable cercano en el NavMesh y fija el destino del agente.
        if (wp != null && NavMesh.SamplePosition(wp.position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
        {
            // Ordena al NavMeshAgent desplazarse hacia el punto válido encontrado.
            agente.SetDestination(hit.position);
        }
        // Asigna una pausa aleatoria entre 1.5 y 4.5 segundos al llegar, dando variedad natural a la multitud.
        tiempoPausaNormal = UnityEngine.Random.Range(1.5f, 4.5f);
    }

    // Supervisa la evacuación en dos etapas: primero pasar por la salida intermedia (si existe),
    // recalcular si el camino queda bloqueado por NavMeshObstacle, y finalmente marcarlo a salvo al llegar.
    void ActualizarEvacuacion()
    {
        // Si el agente aún está calculando el camino en segundo plano, espera al siguiente frame.
        if (agente.pathPending) return;

        // Si tenía salida intermedia y llegó cerca (<= 2.2 m), cambia el destino al Punto de Encuentro exterior.
        if (!pasoPorIntermedio && agente.remainingDistance <= 2.2f)
        {
            // Marca que ya superó la etapa de salida intermedia.
            pasoPorIntermedio = true;
            // Dirige al NPC hacia su posición segura dentro del Punto de Encuentro.
            agente.SetDestination(destinoFinalSeguro);
            // Sale para evaluar el nuevo camino en el siguiente frame.
            return;
        }

        // Si su ruta actual quedó inválida/parcial (por NavMeshObstacle Carve), forzar recálculo hacia destino seguro
        if (agente.pathStatus != NavMeshPathStatus.PathComplete && !agente.hasPath)
        {
            // Descarta cualquier paso intermedio obstruido.
            pasoPorIntermedio = true;
            // Fuerza el recálculo hacia el Punto de Encuentro por una ruta despejada.
            agente.SetDestination(destinoFinalSeguro);
            // Sale hasta que el nuevo camino esté calculado.
            return;
        }

        // Si ya pasó el intermedio y su distancia real al destino final seguro es menor o igual a 2.2 m, llegó a salvo.
        if (pasoPorIntermedio && Vector3.Distance(transform.position, destinoFinalSeguro) <= 2.2f)
        {
            // Realiza la transición final al estado ASalvo.
            MarcarASalvo();
        }
    }

    // Controla al NPC desorientado mientras acompaña al jugador: actualiza su destino cada 0.25 s
    // y lo declara a salvo automáticamente cuando ambos entran al radio del Punto de Encuentro.
    void ActualizarSeguirJugador()
    {
        // Si por alguna razón se perdió la referencia al jugador, no hace nada.
        if (jugadorAGuiar == null) return;

        // Si ya llegó a la plaza / Punto de Encuentro (a 6.5 m o menos del centro), se pone a salvo automáticamente.
        if (puntoEncuentro != null && Vector3.Distance(transform.position, puntoEncuentro.position) <= 6.5f)
        {
            // Reduce la distancia de frenado para que se acomode con precisión en su lugar de dispersión.
            agente.stoppingDistance = 0.5f;
            // Lo envía a su punto final propio dentro del Punto de Encuentro para no estorbar al jugador.
            agente.SetDestination(destinoFinalSeguro);
            // Cambia su estado a ASalvo y dispara el evento correspondiente.
            MarcarASalvo();
            // Informa al jugador en el HUD que la persona guiada ya está segura.
            InteractorJugador.Instancia?.MostrarAviso($"¡{nombreNPC} llegó a salvo al Punto de Encuentro!", 3.5f);
            // Finaliza el seguimiento.
            return;
        }

        // Descuenta el temporizador de actualización de persecución.
        temporizadorSeguir -= Time.deltaTime;
        // Cada 0.25 segundos recalcula la ruta hacia la posición actual del jugador (optimiza CPU frente a hacerlo cada frame).
        if (temporizadorSeguir <= 0f)
        {
            // Reinicia el intervalo a un cuarto de segundo.
            temporizadorSeguir = 0.25f;
            // Actualiza el destino del NavMeshAgent con la ubicación actual del jugador.
            agente.SetDestination(jugadorAGuiar.position);
        }
    }

    // Cambia definitivamente al NPC al estado ASalvo, actualiza su etiqueta y dispara el evento global AlLlegarASalvo.
    void MarcarASalvo()
    {
        // Evita ejecutar dos veces el marcado a salvo si ya se encontraba en ese estado.
        if (estado == EstadoNPC.ASalvo) return;
        // Asigna el estado terminal ASalvo.
        estado = EstadoNPC.ASalvo;
        // Ajusta la distancia de detención final del agente.
        agente.stoppingDistance = 0.4f;
        // Actualiza la etiqueta sobre la cabeza (solo queda visible "A salvo" para los que fueron desorientados).
        ActualizarEtiqueta();
        // Notifica a cualquier sistema suscrito que este NPC completó su evacuación.
        AlLlegarASalvo?.Invoke(this);
    }

    // Genera una animación procedural simple de caminata/carrera haciendo rebotar verticalmente el cuerpoVisual
    // usando el valor absoluto de una onda seno escalada por la velocidad real del NavMeshAgent.
    void AnimarPasos()
    {
        // Si no hay objeto visual asignado, no aplica animación.
        if (cuerpoVisual == null) return;
        // Normaliza la rapidez actual entre 0 (quieto) y 1 (velocidad máxima) protegiendo contra división por cero.
        float rapidez = agente.speed > 0.01f ? Mathf.Clamp01(agente.velocity.magnitude / agente.speed) : 0f;
        // Calcula un rebote siempre positivo (Mathf.Abs de seno) multiplicado por la altura deseada y la rapidez actual.
        float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidez;
        // Desplaza el modelo visual hacia arriba respecto a su posición base para simular el movimiento de los pasos.
        cuerpoVisual.localPosition = posCuerpoBase + Vector3.up * rebote;
    }

    // Actualiza la visibilidad, el texto y el color del letrero flotante (etiquetaEstado)
    // según el estado actual del NPC en la máquina de estados.
    void ActualizarEtiqueta()
    {
        // Si el NPC no tiene etiqueta flotante asignada, sale sin error.
        if (etiquetaEstado == null) return;

        // Configura la apariencia de la etiqueta dependiendo del estado actual.
        switch (estado)
        {
            case EstadoNPC.Desorientado:
                // Activa la etiqueta para que el jugador identifique fácilmente que necesita ayuda.
                etiquetaEstado.gameObject.SetActive(true);
                // Muestra el estado y la instrucción de la tecla [E] en dos líneas.
                etiquetaEstado.text = "DESORIENTADO\n[E] Guiar a salida";
                // Color amarillo llamativo de advertencia/misión.
                etiquetaEstado.color = new Color(1f, 0.85f, 0.20f);
                break;

            case EstadoNPC.SiguiendoJugador:
                // Mantiene visible la etiqueta mientras acompaña al jugador.
                etiquetaEstado.gameObject.SetActive(true);
                // Confirma visualmente que el NPC está siguiendo al usuario.
                etiquetaEstado.text = "Siguiéndote...";
                // Color verde menta claro de confirmación positiva.
                etiquetaEstado.color = new Color(0.45f, 0.95f, 0.65f);
                break;

            case EstadoNPC.ASalvo:
                // Muestra "A salvo" solo si era un NPC desorientado (para dar cierre a la misión); los demás la ocultan.
                etiquetaEstado.gameObject.SetActive(esDesorientado);
                // Texto final de evacuación completada.
                etiquetaEstado.text = "A salvo";
                // Color verde brillante de éxito.
                etiquetaEstado.color = new Color(0.40f, 1f, 0.55f);
                break;

            default:
                // En ActividadNormal o Evacuando oculta la etiqueta para no saturar visualmente el escenario.
                etiquetaEstado.gameObject.SetActive(false);
                break;
        }
    }
}
