/*
 * ============================================================================
 * SCRIPT: ControladorExtintor.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Controla el funcionamiento del extintor equipado en la mano del jugador en
 *   primera persona: muestra el modelo 3D, activa el chorro de partículas de
 *   espuma, consume la carga porcentual, detecta focos de incendio al frente
 *   con SphereCastNonAlloc (sin generar basura en memoria / 0 GC Alloc) y
 *   actualiza el estado del extintor en el HUD.
 *
 * ¿QUÉ REQUISITO DEL EXAMEN CUMPLE?
 *   - Mecánica de interacción y uso de herramientas de emergencia (extintor).
 *   - Uso de física de rayos volumétricos (Physics.SphereCastNonAlloc) y
 *     sistema de partículas (ParticleSystem) para simular la espuma.
 *   - Regla de negocio del simulacro: los fuegos pequeños SÍ se pueden apagar
 *     con extintor, mientras que los fuegos grandes NO se apagan y obligan a
 *     evacuar el Módulo 236.
 *   - Optimización de rendimiento (buffer preasignado y actualización del HUD
 *     solo cuando cambia el valor).
 *
 * ¿CON QUÉ OTROS SCRIPTS / EVENTOS SE CONECTA?
 *   - ExtintorRecogible.cs: llama a EquiparYRecargar() cuando el jugador recoge
 *     un extintor de la pared o pasillo con la tecla [E].
 *   - FocoIncendio.cs: invoca focoEncontrado.AplicarExtintor(...) para reducir
 *     la vida de un foco pequeño o recibir false si es un foco grande.
 *   - InteractorJugador.cs: usa InteractorJugador.Instancia.MostrarAviso(...)
 *     para advertir al jugador si intenta apagar un fuego demasiado grande.
 *   - Unity Input System (Mouse y Keyboard): lee clic izquierdo o tecla [F].
 *   - TextMeshProUGUI: muestra el porcentaje de carga en el HUD.
 * ============================================================================
 */

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controla el extintor equipado en primera persona.
/// Usa Raycast/SphereCast + ParticleSystem para apagar fuegos pequeños; los fuegos grandes no se apagan y obligan a evacuar.
/// </summary>
public class ControladorExtintor : MonoBehaviour
{
    [Header("Referencias")]
    // Transform de la cámara del jugador: define el origen y la dirección del disparo del extintor.
    [SerializeField] Transform camara;
    // Modelo 3D del extintor que se muestra en la mano del jugador cuando lo recoge.
    [SerializeField] GameObject modeloEnMano;
    // Sistema de partículas que simula el chorro de espuma/CO2 saliendo de la boquilla.
    [SerializeField] ParticleSystem chorroEspuma;
    // Texto del HUD donde se muestra si el extintor está equipado y cuánta carga (%) le queda.
    [SerializeField] TextMeshProUGUI textoEstadoExtintor;

    [Header("Parámetros de Uso")]
    // Distancia máxima en metros a la que llega el chorro del extintor.
    [SerializeField] float alcance = 6.0f;
    // Radio de la esfera usada en el SphereCast para facilitar apuntar a las llamas.
    [SerializeField] float radioDeteccion = 0.45f;
    // Cantidad de vida del fuego que se reduce por cada segundo de chorro continuo.
    [SerializeField] float potenciaExtincionPorSegundo = 0.55f;
    // Porcentaje de carga del extintor que se gasta por cada segundo de uso.
    [SerializeField] float consumoCargaPorSegundo = 6.5f;

    // Indica si el jugador ya recogió y tiene equipado un extintor.
    bool equipado;
    // Nivel actual de carga del extintor (de 100% hasta 0%).
    float carga = 100f;
    // Temporizador para evitar repetir el aviso de "fuego grande" en cada fotograma.
    float cooldownAvisoGrande;
    // Máscara de capas físicas para ignorar al propio jugador y la capa Ignore Raycast.
    int mascaraExtintor;
    // Último porcentaje dibujado en el HUD (caché para evitar reconstruir strings cada frame).
    int ultimoPorcentajeHUD = -1;
    // Último estado de equipado reflejado en el HUD (complementa la caché anterior).
    bool ultimoEstadoEquipadoHUD;
    // Arreglo reutilizable de 16 impactos para Physics.SphereCastNonAlloc (evita basura en el Garbage Collector).
    readonly RaycastHit[] bufferImpactos = new RaycastHit[16];
    // Pose base del extintor en mano para retraerlo suavemente al acercarse a paredes/puertas (anti-clipping).
    Vector3 posBaseMano;
    Quaternion rotBaseMano;
    bool poseBaseGuardada;

    // Propiedades públicas de solo lectura para consultar el estado del extintor desde otros scripts.
    public bool EstaEquipado => equipado;
    public float CargaPorcentaje => carga;
    // Permite accionar el chorro real de espuma durante la grabación automática (-grabarDemo).
    public bool DisparoExternoDemo { get; set; }

    // ------------------------------------------------------------------------
    // Awake(): Se ejecuta una vez al cargar el objeto, antes de Start().
    // Prepara la máscara de colisiones y busca automáticamente la cámara si no se asignó en el Inspector.
    // ------------------------------------------------------------------------
    void Awake()
    {
        // Invierte (~) la máscara de las capas "Jugador" e "Ignore Raycast" para que el rayo choque contra todo excepto esas dos capas.
        mascaraExtintor = ~LayerMask.GetMask("Jugador", "Ignore Raycast");
        // Comprueba si olvidamos arrastrar la cámara en el Inspector.
        if (camara == null)
        {
            // Intenta encontrar un componente Camera en este objeto o en sus padres.
            Camera cam = GetComponentInParent<Camera>();
            // Si no está en la jerarquía padre, usa la cámara principal de la escena (tag MainCamera).
            if (cam == null) cam = Camera.main;
            // Si encontró una cámara válida, guarda su Transform para usarlo al apuntar.
            if (cam != null) camara = cam.transform;
        }
    }

    // ------------------------------------------------------------------------
    // Start(): Se ejecuta en el primer fotograma antes de Update().
    // Deja oculto el modelo en mano, detiene las partículas y pinta el estado inicial en el HUD.
    // ------------------------------------------------------------------------
    void Start()
    {
        // Si existe el modelo 3D en mano, guarda su pose base para el sistema anti-clipping y lo oculta al inicio.
        if (modeloEnMano != null)
        {
            posBaseMano = modeloEnMano.transform.localPosition;
            rotBaseMano = modeloEnMano.transform.localRotation;
            poseBaseGuardada = true;
            modeloEnMano.SetActive(false);
        }
        // Si existe el sistema de partículas de espuma, asegura que comience detenido.
        if (chorroEspuma != null) chorroEspuma.Stop();
        // Actualiza el texto del HUD para mostrar "No equipado".
        ActualizarHUD();
    }

    // ------------------------------------------------------------------------
    // EquiparYRecargar(): Método público invocado por ExtintorRecogible.cs al pulsar [E].
    // Equipa el extintor en la mano del jugador, restaura su carga al 100% y actualiza el HUD.
    // ------------------------------------------------------------------------
    public void EquiparYRecargar()
    {
        // Marca que el jugador ya tiene el extintor equipado.
        equipado = true;
        // Restablece la carga al máximo (100%).
        carga = 100f;
        // Hace visible el modelo 3D del extintor en la mano del jugador.
        if (modeloEnMano != null) modeloEnMano.SetActive(true);
        // Refresca el texto del HUD para mostrar el 100% disponible.
        ActualizarHUD();
    }

    // ------------------------------------------------------------------------
    // Update(): Se ejecuta una vez por fotograma.
    // Controla el temporizador de avisos, verifica si el jugador puede disparar,
    // lee el input (Clic Izquierdo o tecla F) y activa o detiene el chorro.
    // ------------------------------------------------------------------------
    void Update()
    {
        // Si hay un tiempo de espera activo para el aviso de fuego grande, lo descuenta según el tiempo transcurrido del frame.
        if (cooldownAvisoGrande > 0f)
            cooldownAvisoGrande -= Time.deltaTime;

        // Si el jugador NO tiene extintor o el cursor está libre (salvo en modo grabación demo), no permite disparar.
        if (!equipado || (!DisparoExternoDemo && Cursor.lockState != CursorLockMode.Locked))
        {
            // Se asegura de apagar las partículas si estaban encendidas.
            DetenerChorro();
            // Sale del método para no procesar entradas ni gastar carga.
            return;
        }

        // Comprueba si el usuario mantiene presionado el botón izquierdo del ratón, tecla F o disparo demo.
        bool disparando = DisparoExternoDemo
            || (Mouse.current != null && Mouse.current.leftButton.isPressed)
            || (Keyboard.current != null && Keyboard.current.fKey.isPressed);

        // Si está disparando y todavía queda espuma (> 0), ejecuta la lógica de disparo.
        if (disparando && carga > 0f)
        {
            // Emite partículas, consume carga y busca focos de incendio con SphereCast.
            DispararExtintor();
        }
        else
        {
            // Si soltó el botón o se quedó sin carga, detiene el chorro visual.
            DetenerChorro();
        }

        // Refresca el HUD (internamente solo actualiza el texto si cambió el porcentaje entero o el estado).
        ActualizarHUD();
    }

    // ------------------------------------------------------------------------
    // LateUpdate(): Sistema anti-clipping dinámico para el extintor en mano.
    // Lanza un SphereCast corto desde la cámara hacia el frente y hacia la
    // posición del extintor; si detecta una pared, puerta o mueble cerca,
    // retrae e inclina suavemente el extintor hacia el pecho para que NUNCA
    // atraviese estructuras 3D.
    // ------------------------------------------------------------------------
    void LateUpdate()
    {
        if (!equipado || modeloEnMano == null || camara == null || !poseBaseGuardada) return;

        const float distSegura = 0.72f;
        float distMin = distSegura;

        // 1) Comprueba obstáculos sólidos justo delante de la cámara
        if (Physics.SphereCast(camara.position, 0.14f, camara.forward, out RaycastHit hitFrente, distSegura, mascaraExtintor, QueryTriggerInteraction.Ignore))
            distMin = Mathf.Min(distMin, hitFrente.distance);

        // 2) Comprueba obstáculos en la diagonal derecha donde descansa el extintor
        Vector3 dirExt = (camara.TransformPoint(posBaseMano) - camara.position).normalized;
        if (Physics.SphereCast(camara.position, 0.14f, dirExt, out RaycastHit hitDiag, distSegura, mascaraExtintor, QueryTriggerInteraction.Ignore))
            distMin = Mathf.Min(distMin, hitDiag.distance);

        // Factor de retracción (0 = espacio libre, 1 = pegado a pared/marco)
        float tRetraccion = Mathf.Clamp01((distSegura - distMin) / 0.42f);
        Vector3 posObjetivo = Vector3.Lerp(posBaseMano, posBaseMano + new Vector3(-0.08f, -0.10f, -0.19f), tRetraccion);
        Quaternion rotObjetivo = Quaternion.Slerp(rotBaseMano, rotBaseMano * Quaternion.Euler(28f, -14f, 0f), tRetraccion);

        modeloEnMano.transform.localPosition = Vector3.Lerp(modeloEnMano.transform.localPosition, posObjetivo, Time.deltaTime * 16f);
        modeloEnMano.transform.localRotation = Quaternion.Slerp(modeloEnMano.transform.localRotation, rotObjetivo, Time.deltaTime * 16f);
    }

    // ------------------------------------------------------------------------
    // DispararExtintor(): Ejecuta un paso de disparo del extintor.
    // Enciende las partículas, reduce la carga, lanza un SphereCastNonAlloc hacia
    // adelante, elige el foco encendido más cercano y le aplica potencia de extinción.
    // ------------------------------------------------------------------------
    void DispararExtintor()
    {
        // Si el sistema de partículas existe y no está reproduciéndose, lo inicia.
        if (chorroEspuma != null && !chorroEspuma.isPlaying)
            chorroEspuma.Play();

        // Descuenta la carga proporcionalmente al tiempo del fotograma, sin bajar nunca de 0.
        carga = Mathf.Max(0f, carga - consumoCargaPorSegundo * Time.deltaTime);

        // Si no hay referencia de cámara, no se puede calcular el rayo de detección.
        if (camara == null) return;

        // SphereCastNonAlloc sin basura de memoria (0 GC Alloc en Profiler)
        // Crea un rayo que nace en la posición de la cámara y apunta hacia donde mira el jugador.
        Ray rayo = new Ray(camara.position, camara.forward);
        // Proyecta una esfera a lo largo del rayo guardando hasta 16 impactos en bufferImpactos (incluyendo triggers como los focos).
        int cantidad = Physics.SphereCastNonAlloc(rayo, radioDeteccion, bufferImpactos, alcance, mascaraExtintor, QueryTriggerInteraction.Collide);
        // Variables para quedarse únicamente con el foco encendido más cercano al jugador.
        FocoIncendio focoEncontrado = null;
        float distanciaMinima = float.MaxValue;

        // Recorre todos los colliders alcanzados por el barrido esférico.
        for (int i = 0; i < cantidad; i++)
        {
            // Obtiene los datos de impacto del elemento actual.
            RaycastHit hit = bufferImpactos[i];
            // Busca si el collider impactado (o alguno de sus padres) tiene el componente FocoIncendio.
            FocoIncendio foco = hit.collider.GetComponentInParent<FocoIncendio>();
            // Verifica que sea un foco válido, que siga encendido y que esté más cerca que cualquier otro encontrado antes.
            if (foco != null && foco.EstaEncendido && hit.distance < distanciaMinima)
            {
                // Actualiza el candidato ganador y su distancia mínima.
                focoEncontrado = foco;
                distanciaMinima = hit.distance;
            }
        }

        // Si efectivamente apuntamos a un foco de incendio encendido dentro del alcance:
        if (focoEncontrado != null)
        {
            // Aplica extinción proporcional a Time.deltaTime; devuelve true si es fuego pequeño y false si es fuego grande.
            bool logroAplicar = focoEncontrado.AplicarExtintor(potenciaExtincionPorSegundo * Time.deltaTime);
            // Si NO se pudo aplicar (fuego grande inapagable) y ya pasó el cooldown del mensaje:
            if (!logroAplicar && cooldownAvisoGrande <= 0f)
            {
                // Muestra un aviso en pantalla indicando al jugador que debe evacuar.
                InteractorJugador.Instancia?.MostrarAviso("¡Fuego demasiado GRANDE! El extintor no puede apagarlo — ¡EVACÚA!", 3.5f);
                // Reinicia el enfriamiento a 3 segundos para no saturar los avisos.
                cooldownAvisoGrande = 3.0f;
            }
        }
    }

    // ------------------------------------------------------------------------
    // DetenerChorro(): Detiene el sistema de partículas de espuma si está activo.
    // ------------------------------------------------------------------------
    void DetenerChorro()
    {
        // Solo llama a Stop() si la referencia existe y las partículas están actualmente reproduciéndose.
        if (chorroEspuma != null && chorroEspuma.isPlaying)
            chorroEspuma.Stop();
    }

    // ------------------------------------------------------------------------
    // ActualizarHUD(): Actualiza el texto de estado del extintor en la interfaz.
    // Usa caché (ultimoPorcentajeHUD y ultimoEstadoEquipadoHUD) para evitar
    // asignar nuevas cadenas de texto en memoria cuando nada ha cambiado.
    // ------------------------------------------------------------------------
    void ActualizarHUD()
    {
        // Si no hay componente de texto asignado en el HUD, sale sin hacer nada.
        if (textoEstadoExtintor == null) return;
        // Redondea hacia arriba la carga decimal para mostrar un porcentaje entero (ej. 0.2 -> 1%, 0 -> 0%).
        int pct = Mathf.CeilToInt(carga);
        // Si ni el porcentaje ni el estado de equipado cambiaron desde el último frame, evita reescribir el texto.
        if (pct == ultimoPorcentajeHUD && equipado == ultimoEstadoEquipadoHUD) return;
        // Guarda los nuevos valores en la caché para futuras comparaciones.
        ultimoPorcentajeHUD = pct;
        ultimoEstadoEquipadoHUD = equipado;

        // Caso 1: El jugador aún no ha recogido ningún extintor.
        if (!equipado)
        {
            // Muestra la pista para buscar un extintor rojo y recogerlo con [E].
            textoEstadoExtintor.text = "Extintor: No equipado (busca uno rojo y pulsa [E])";
        }
        // Caso 2: Tiene el extintor equipado pero se agotó la carga.
        else if (pct <= 0)
        {
            // Muestra el aviso en color rojo (etiqueta RichText de TextMeshPro).
            textoEstadoExtintor.text = "Extintor: <color=#F87171>VACÍO (0%)</color>";
        }
        // Caso 3: Tiene el extintor equipado y con carga disponible.
        else
        {
            // Muestra el porcentaje restante en verde y recuerda la tecla de disparo.
            textoEstadoExtintor.text = $"Extintor: <color=#6EE7B7>{pct}%</color> [Clic Izq. para usar]";
        }
    }
}
