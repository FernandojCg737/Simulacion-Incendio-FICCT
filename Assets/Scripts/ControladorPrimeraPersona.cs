/*
 * ============================================================================
 * SCRIPT: ControladorPrimeraPersona.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Controla el movimiento, la cámara y la postura (de pie, corriendo o agachado)
 *   del jugador en vista de primera persona dentro del Módulo 236 usando el
 *   componente CharacterController y el nuevo Input System de Unity.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Navegación en primera persona fluida dentro del escenario 3D.
 *   - Mecánica de agacharse (Ctrl izquierdo, tecla C o acción Crouch) con
 *     transición suave de altura y detección de techo (SphereCast) para pasar
 *     por debajo del humo sin atravesar obstáculos.
 *   - Gestión del bloqueo/desbloqueo del cursor (tecla Escape) para pausar o
 *     depurar en el editor.
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - LimiteEscenario.cs: llama a Teletransportar() si el jugador sale de los límites.
 *   - SaludJugador.cs: consulta la propiedad EstaAgachado para reducir el daño
 *     por inhalación de humo cuando el jugador camina agachado.
 *   - ZonaSeguraEncuentro.cs: detecta al jugador buscando este componente en el trigger.
 *   - GestorSimulacroFICCT.cs: mantiene referencia al controlador para gestionar
 *     el estado del jugador durante el simulacro y al finalizar.
 *   - InputSystem_Actions (Unity Input System): recibe las acciones Mover, Mirar,
 *     Correr y Agacharse.
 * ============================================================================
 */

using UnityEngine;
using UnityEngine.InputSystem;

// Atributo de Unity que obliga a que el GameObject tenga un CharacterController; si no lo tiene, Unity lo añade automáticamente.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    // Transform de la cámara hija que representa los ojos del jugador.
    [SerializeField] Transform camara;
    // Acción del Input System para leer el movimiento horizontal (WASD / flechas / joystick).
    [SerializeField] InputActionReference accionMover;
    // Acción del Input System para leer el desplazamiento del ratón (delta X/Y).
    [SerializeField] InputActionReference accionMirar;
    // Acción del Input System para detectar si el jugador mantiene la tecla de correr (Shift).
    [SerializeField] InputActionReference accionCorrer;
    // Acción del Input System opcional para agacharse (Crouch).
    [SerializeField] InputActionReference accionAgacharse;

    [Header("Velocidades (m/s)")]
    // Velocidad estándar al caminar erguido (en metros por segundo).
    [SerializeField] float velocidadCaminar = 3.6f;
    // Velocidad aumentada cuando el jugador corre (en metros por segundo).
    [SerializeField] float velocidadCorrer = 5.8f;
    // Velocidad reducida cuando el jugador se desplaza agachado (en metros por segundo).
    [SerializeField] float velocidadAgachado = 2.0f;
    // Aceleración gravitacional negativa aplicada al eje Y para mantener al jugador pegado al suelo.
    [SerializeField] float gravedad = -20f;

    [Header("Agacharse")]
    // Altura total de la cápsula del CharacterController cuando el jugador está de pie.
    [SerializeField] float alturaDePie = 1.8f;
    // Altura reducida de la cápsula cuando el jugador se agacha para evitar el humo.
    [SerializeField] float alturaAgachado = 1.05f;
    // Altura local en Y de la cámara cuando el jugador está de pie.
    [SerializeField] float alturaCamaraDePie = 1.6f;
    // Altura local en Y de la cámara cuando el jugador está agachado.
    [SerializeField] float alturaCamaraAgachado = 0.92f;
    // Rapidez con la que se interpola suavemente el cambio de altura entre de pie y agachado.
    [SerializeField] float velocidadTransicionAgachado = 10f;

    [Header("Mirada")]
    // Factor multiplicador que regula qué tan rápido gira la cámara al mover el ratón.
    [SerializeField] float sensibilidad = 0.12f;
    // Ángulo máximo (en grados hacia arriba y abajo) para evitar que la cámara dé la vuelta completa.
    [SerializeField] float limiteVertical = 85f;

    // Referencia cacheada al componente CharacterController del mismo objeto.
    CharacterController controlador;
    // Acumulador de la velocidad vertical (Y) afectada por la gravedad.
    float velocidadVertical;
    // Ángulo actual acumulado de inclinación vertical de la cámara (pitch).
    float giroVertical;
    // Indica si el jugador se encuentra actualmente agachado.
    bool agachado;
    // Guarda el estado del modo alternar (toggle) cuando el usuario pulsa la tecla C.
    bool modoToggleAgacharse;
    // Máscara de capas físicas usada para comprobar si hay un techo encima al intentar levantarse.
    int mascaraTecho;

    // Propiedad pública de solo lectura: expone si el jugador está agachado (la lee SaludJugador para el daño por humo).
    public bool EstaAgachado => agachado;
    // Propiedad pública de solo lectura: expone el Transform de la cámara del jugador.
    public Transform Camara => camara;
    // Bandera opcional usada solo por el modo de grabación automática (-grabarDemo) para ceder control de cámara/movimiento.
    public bool ModoExternoDemo { get; set; }
    // Permite activar o desactivar agacharse desde el modo demostración sin alterar la lógica real de altura y humo.
    public void EstablecerAgachadoExterno(bool valor) { modoToggleAgacharse = valor; }

    // Awake se ejecuta una sola vez al crearse el objeto, antes de Start.
    // Inicializa referencias, configura la máscara de detección de techo y guarda las alturas base.
    void Awake()
    {
        // Obtiene el componente CharacterController adjunto a este GameObject.
        controlador = GetComponent<CharacterController>();
        // Construye una máscara que incluye TODAS las capas excepto "Jugador" e "Ignore Raycast" (operador ~ invierte bits).
        mascaraTecho = ~LayerMask.GetMask("Jugador", "Ignore Raycast");
        // Verifica que la referencia a la cámara esté asignada antes de leer su posición.
        if (camara != null)
        {
            // Toma la altura actual de la cámara en la escena como altura real de pie.
            alturaCamaraDePie = camara.localPosition.y;
            // Garantiza que la altura agachado no supere el 58% de la altura de pie para que el descenso se note claramente.
            alturaCamaraAgachado = Mathf.Min(alturaCamaraAgachado, alturaCamaraDePie * 0.58f);
        }
        // Sincroniza alturaDePie con la altura real configurada en el CharacterController.
        alturaDePie = controlador.height;
    }

    // OnEnable se ejecuta cada vez que este componente se activa.
    // Habilita las acciones del Input System y bloquea/oculta el cursor del ratón en el centro de la pantalla.
    void OnEnable()
    {
        // Activa la acción de movimiento si existe (el operador ?. evita errores si es nula).
        accionMover?.action?.Enable();
        // Activa la acción de mirar con el ratón si existe.
        accionMirar?.action?.Enable();
        // Activa la acción de correr si existe.
        accionCorrer?.action?.Enable();
        // Activa la acción de agacharse si existe.
        accionAgacharse?.action?.Enable();
        // Bloquea el cursor en el centro de la ventana para el control en primera persona.
        Cursor.lockState = CursorLockMode.Locked;
        // Oculta el puntero del ratón mientras el jugador controla la cámara.
        Cursor.visible = false;
    }

    // OnDisable se ejecuta cuando el script o el GameObject se desactiva (por ejemplo, al terminar el simulacro).
    // Libera y vuelve visible el cursor del ratón para que el usuario pueda usar botones de interfaz.
    void OnDisable()
    {
        // Desbloquea el cursor permitiendo moverlo libremente por la pantalla.
        Cursor.lockState = CursorLockMode.None;
        // Hace visible nuevamente la flecha del ratón.
        Cursor.visible = true;
    }

    // Update se ejecuta en cada fotograma.
    // Gestiona la tecla Escape para alternar el bloqueo del cursor y, si está bloqueado, procesa agachado, cámara y movimiento.
    void Update()
    {
        // Comprueba si hay teclado conectado y si se presionó la tecla Escape exactamente en este frame.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            // Si el cursor estaba bloqueado (jugando), lo libera y lo muestra.
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                // Libera el cursor.
                Cursor.lockState = CursorLockMode.None;
                // Muestra el cursor en pantalla.
                Cursor.visible = true;
            }
            // Si el cursor estaba libre, vuelve a bloquearlo y ocultarlo para retomar el control.
            else
            {
                // Bloquea el cursor en el centro.
                Cursor.lockState = CursorLockMode.Locked;
                // Oculta el cursor.
                Cursor.visible = false;
            }
        }

        // En modo de grabación automática (-grabarDemo), solo actualizamos la interpolación suave de agacharse.
        if (ModoExternoDemo)
        {
            ActualizarAgacharse();
            return;
        }

        // Si el cursor no está bloqueado, sale de Update para no mover al jugador ni girar la cámara.
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        // Actualiza la postura del jugador (agachado o de pie) y ajusta su altura suavemente.
        ActualizarAgacharse();
        // Procesa la rotación horizontal del cuerpo y vertical de la cámara con el ratón.
        Mirar();
        // Procesa el desplazamiento horizontal y la caída por gravedad.
        Mover();
    }

    // Evalúa las entradas para agacharse (Ctrl, C o acción Crouch), evita levantarse bajo un techo
    // e interpola suavemente tanto el CharacterController como la altura de la cámara.
    void ActualizarAgacharse()
    {
        // Detecta si el jugador mantiene presionada la tecla Ctrl izquierda.
        bool mantenerCtrl = Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
        // Si el jugador pulsa la tecla C en este frame, invierte el modo alternar (toggle) de agacharse.
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
        {
            // Alterna entre verdadero y falso para permitir agacharse sin mantener la tecla presionada.
            modoToggleAgacharse = !modoToggleAgacharse;
        }
        // Comprueba si la acción Crouch configurada en el Input System está siendo presionada.
        bool accionCrouch = accionAgacharse != null && accionAgacharse.action != null && accionAgacharse.action.IsPressed();

        // El jugador quiere agacharse si cualquiera de los tres métodos está activo.
        bool deseaAgacharse = mantenerCtrl || modoToggleAgacharse || accionCrouch;

        // Si el jugador estaba agachado y ahora intenta levantarse, verifica que tenga espacio libre arriba.
        if (!deseaAgacharse && agachado)
        {
            // Lanza una esfera hacia arriba; si hay obstáculo, lo obliga a permanecer agachado.
            if (HayObstaculoArriba())
                deseaAgacharse = true;
        }

        // Guarda el estado definitivo de agachado para este frame.
        agachado = deseaAgacharse;

        // Elige la altura objetivo de la cápsula según esté agachado o de pie.
        float alturaObjetivo = agachado ? alturaAgachado : alturaDePie;
        // Interpola linealmente (Lerp) la altura actual hacia la objetivo para una transición suave.
        controlador.height = Mathf.Lerp(controlador.height, alturaObjetivo, Time.deltaTime * velocidadTransicionAgachado);
        // Ajusta el centro del CharacterController a la mitad de su altura para que los pies sigan en Y = 0.
        controlador.center = new Vector3(0f, controlador.height * 0.5f, 0f);

        // Si existe la cámara, también interpola suavemente su altura vertical local.
        if (camara != null)
        {
            // Copia la posición local actual de la cámara para modificar solo el eje Y.
            Vector3 posCam = camara.localPosition;
            // Determina la altura objetivo de la cámara según el estado de agachado.
            float camObjetivo = agachado ? alturaCamaraAgachado : alturaCamaraDePie;
            // Suaviza el movimiento vertical de la cámara con Mathf.Lerp.
            posCam.y = Mathf.Lerp(posCam.y, camObjetivo, Time.deltaTime * velocidadTransicionAgachado);
            // Reasigna la nueva posición local a la cámara.
            camara.localPosition = posCam;
        }
    }

    // Comprueba mediante física (SphereCast) si existe un techo u objeto sólido sobre la cabeza del jugador
    // que le impida ponerse de pie sin atravesar geometría.
    bool HayObstaculoArriba()
    {
        // Usa un radio ligeramente menor (90%) que el del jugador para evitar rozar paredes laterales.
        float radio = controlador.radius * 0.9f;
        // Calcula el punto de origen de la esfera justo debajo de la parte superior cuando está agachado.
        Vector3 origen = transform.position + Vector3.up * (alturaAgachado - radio);
        // Calcula cuánta distancia vertical necesita despejar para alcanzar la altura de pie más un margen de 0.1 m.
        float distancia = (alturaDePie - alturaAgachado) + 0.1f;
        // Proyecta una esfera hacia arriba ignorando triggers y la propia capa del jugador; devuelve true si golpea algo.
        return Physics.SphereCast(origen, radio, Vector3.up, out _, distancia, mascaraTecho, QueryTriggerInteraction.Ignore);
    }

    // Aplica el movimiento del ratón para girar al jugador sobre el eje Y (izquierda/derecha)
    // y rotar únicamente la cámara en el eje X (arriba/abajo) dentro de los límites verticales.
    void Mirar()
    {
        // Lee el desplazamiento 2D del ratón multiplicado por la sensibilidad; si la acción es nula usa (0,0).
        Vector2 raton = (accionMirar != null && accionMirar.action != null)
            ? accionMirar.action.ReadValue<Vector2>() * sensibilidad
            : Vector2.zero;

        // Rota todo el cuerpo del jugador horizontalmente alrededor del eje Y según el movimiento X del ratón.
        transform.Rotate(0f, raton.x, 0f);
        // Resta el movimiento Y del ratón al ángulo vertical (invertido por convención de Unity) y lo restringe al rango permitido.
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        // Si la cámara está asignada, aplica la inclinación vertical como rotación local en el eje X.
        if (camara != null)
        {
            // Convierte el ángulo de Euler en un Quaternion y lo asigna a la rotación local de la cámara.
            camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
        }
    }

    // Calcula el vector de desplazamiento horizontal según WASD y la orientación del jugador,
    // selecciona la velocidad adecuada (agachado, corriendo o caminando) y aplica gravedad con CharacterController.Move.
    void Mover()
    {
        // Lee el vector de entrada 2D (X = izquierda/derecha, Y = adelante/atrás); si es nulo usa (0,0).
        Vector2 entrada = (accionMover != null && accionMover.action != null)
            ? accionMover.action.ReadValue<Vector2>()
            : Vector2.zero;

        // Determina si está corriendo: solo se permite correr si NO está agachado y la acción Correr está pulsada.
        bool corriendo = !agachado && accionCorrer != null && accionCorrer.action != null && accionCorrer.action.IsPressed();
        // Selecciona la velocidad final con operadores ternarios anidados: prioridad a agachado, luego correr, luego caminar.
        float velocidad = agachado ? velocidadAgachado : (corriendo ? velocidadCorrer : velocidadCaminar);

        // Convierte la entrada local 2D en dirección 3D del mundo usando los ejes right y forward del jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        // Normaliza el vector si su longitud supera 1 para evitar caminar más rápido en diagonal.
        if (direccion.sqrMagnitude > 1f) direccion.Normalize();
        // Escala la dirección unitaria por la velocidad seleccionada en metros por segundo.
        Vector3 movimiento = direccion * velocidad;

        // Si el jugador toca el suelo y viene cayendo, fija una pequeña fuerza negativa (-2) para mantenerlo pegado a rampas/escaleras.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            // Evita que la velocidad negativa crezca indefinidamente mientras está en el suelo.
            velocidadVertical = -2f;
        }
        // Aplica la aceleración de la gravedad multiplicada por el tiempo transcurrido del frame (deltaTime).
        velocidadVertical += gravedad * Time.deltaTime;
        // Inserta la componente vertical resultante dentro del vector total de movimiento.
        movimiento.y = velocidadVertical;

        // Desplaza físicamente al jugador respetando colisiones y escalones mediante CharacterController.
        controlador.Move(movimiento * Time.deltaTime);
    }

    // Teletransporta de forma segura al jugador a una posición específica del mundo.
    // Desactiva temporalmente el CharacterController para evitar que sobreescriba transform.position.
    public void Teletransportar(Vector3 posicion)
    {
        // Deshabilita el CharacterController antes de mover el Transform directamente (requisito interno de Unity).
        controlador.enabled = false;
        // Coloca al jugador exactamente en la posición destino recibida por parámetro.
        transform.position = posicion;
        // Reactiva el CharacterController para retomar la física y colisiones normales.
        controlador.enabled = true;
        // Reinicia la velocidad vertical a cero para evitar llegar con inercia de caída.
        velocidadVertical = 0f;
    }
}
