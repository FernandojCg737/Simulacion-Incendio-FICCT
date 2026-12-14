/* ============================================================================
 * GUÍA DE ESTUDIO Y DEFENSA ORAL — InstaladorFase3.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT DE EDITOR?
 *   Automatiza el montaje completo de la Fase 3 (simulación de multitud e IA
 *   con NavMesh + bloqueo dinámico de ruta) sobre la escena activa
 *   `Modulo236_FICCT.unity` desde el menú:
 *   FICCT > 3. Instalar Sistemas Fase 3 (25 NPCs y Bloqueo NavMeshObstacle).
 *   Permite reconstruir toda la multitud de forma limpia y reproducible con
 *   un solo clic, sin colocar manualmente 25 agentes ni conectar eventos a mano.
 *
 * ¿QUÉ OBJETOS / COMPONENTES GENERA O CONECTA EN LA ESCENA?
 *   1. Crea la raíz `Sistema_Multitud_Fase3` con el componente `GestorMultitud`.
 *   2. Genera 25 NPCs (`Personas_NavMesh_25`), 5 en cada uno de los 5 niveles
 *      del Módulo 236 (PB y Pisos 1 a 4), cada uno con:
 *      - `NavMeshAgent` calibrado a proporciones humanas (radio 0.30m, alto 1.80m).
 *      - Modelo 3D estilizado (cápsula `Torso` + esfera `Cabeza`) con ropa variada.
 *      - Etiqueta 3D flotante (`TextMeshPro` + `MirarCamara`) para mostrar estado.
 *      - Componente `NPCModulo236` con sus waypoints de piso, velocidad normal,
 *        velocidad de evacuación, salida intermedia y `PuntoEncuentro_Centro`.
 *      - 2 de los 25 NPCs (Piso 1 y Piso 3) se marcan como desorientados con
 *        `CapsuleCollider` (trigger) en capa `Interactuable` para guiarlos con [E].
 *   3. Crea `Bloqueo_SalidaPrincipal_Oeste` en `ZonaBloqueo_SalidaPrincipal` con:
 *      - `NavMeshObstacle` con `carving = true` (talla el NavMesh en tiempo real
 *        para forzar a todos los NPCs a recalcular ruta hacia la Salida de Emergencia).
 *      - `BoxCollider` físico, escombros 3D, vigas caídas, letrero 3D de aviso,
 *        `ParticleSystem` de polvo y el script `BloqueoRutaDinamico`.
 *   4. Conecta `GestorMultitud.IniciarEvacuacionGeneral` y
 *      `BloqueoRutaDinamico.ProgramarBloqueo` como listeners persistentes del
 *      evento `alIniciarEmergencia` en `GestorEmergencia`.
 *
 * NOTA CLAVE PARA LA DEFENSA (CARPETA `Editor/`):
 *   Este script reside en `Assets/Scripts/Editor/`. Unity EXCLUYE por completo
 *   la carpeta `Editor` al compilar el ejecutable final (`.exe`): este código
 *   solo se ejecuta dentro del Unity Editor para fabricar y cablear la escena;
 *   en el `.exe` final únicamente viajan los objetos guardados en la escena y
 *   sus scripts de runtime (`NPCModulo236`, `GestorMultitud`, `BloqueoRutaDinamico`).
 * ============================================================================ */

// Colecciones genéricas (Dictionary y List) para agrupar waypoints por número de piso.
using System.Collections.Generic;
// TextMeshPro para crear las etiquetas 3D flotantes sobre los NPCs y el letrero del derrumbe.
using TMPro;
// API del Editor de Unity (MenuItem, SerializedObject, AssetDatabase, EditorUtility).
using UnityEditor;
// Herramienta UnityEventTools para registrar listeners persistentes en eventos de Unity desde el Editor.
using UnityEditor.Events;
// EditorSceneManager para marcar la escena como modificada y guardarla en disco.
using UnityEditor.SceneManagement;
// Núcleo del motor Unity (GameObject, Transform, Material, Color, etc.).
using UnityEngine;
// Inteligencia artificial y navegación (NavMeshAgent, NavMeshObstacle, ObstacleAvoidanceType).
using UnityEngine.AI;
// Sistema de eventos de Unity (UnityEvent) usado por GestorEmergencia.
using UnityEngine.Events;
// Gestión de escenas activas (Scene, SceneManager).
using UnityEngine.SceneManagement;

// Namespace compartido para todas las utilidades de Editor del proyecto FICCT.
namespace FICCT.EditorTools
{
    /// <summary>
    /// Instala todos los sistemas de la Fase 3 sobre la escena actual (Modulo236_FICCT):
    /// - 25 NPCs con NavMesh repartidos en los 5 niveles (PB, Pisos 1..4) con actividad previa y evacuación variada
    /// - 2 personas desorientadas (Piso 1 y Piso 3) que esperan a que el jugador las guíe con [E]
    /// - Bloqueo dinámico de la Salida Principal Oeste con escombros + NavMeshObstacle (Carve = true)
    /// Menú en Unity: FICCT > 3. Instalar Sistemas Fase 3 (25 NPCs y Bloqueo NavMeshObstacle)
    /// </summary>
    // Clase estática de herramienta de Editor (no es un componente de escena).
    public static class InstaladorFase3
    {
        // Altura estándar de entrepiso del Módulo 236 (3.6 metros por nivel) para cálculos de respaldo en Y.
        const float AlturaPiso = 3.6f;

        // Registra el botón en el menú superior de Unity: FICCT > 3. Instalar Sistemas Fase 3...
        [MenuItem("FICCT/3. Instalar Sistemas Fase 3 (25 NPCs y Bloqueo NavMeshObstacle)")]
        // =========================================================================
        // MÉTODO: InstalarFase3()
        // PROPÓSITO:
        //   Punto de entrada principal del instalador de Fase 3. Limpia instalaciones
        //   previas, crea el GestorMultitud, genera los 25 NPCs distribuidos en los
        //   5 pisos (incluyendo 2 desorientados), crea el bloqueo dinámico con
        //   NavMeshObstacle y conecta todo al evento de emergencia, guardando la escena.
        // =========================================================================
        public static void InstalarFase3()
        {
            // Obtenemos la escena actualmente abierta en el Editor de Unity.
            Scene escena = SceneManager.GetActiveScene();
            // Validamos que haya una escena válida abierta antes de modificar la jerarquía.
            if (!escena.IsValid())
            {
                // Informamos el error en consola si no hay escena cargada.
                Debug.LogError("[FICCT] Abre primero la escena Modulo236_FICCT.unity.");
                // Abortamos la instalación.
                return;
            }

            // Buscamos el índice numérico de la capa "Interactuable" (usada por el Raycast del jugador).
            int capaInteractuable = LayerMask.NameToLayer("Interactuable");
            // Si la capa no existiera en el proyecto, usamos la capa Default (0) como respaldo seguro.
            if (capaInteractuable < 0) capaInteractuable = 0;

            // Eliminar contenedor previo de Fase 3 si existe (permite re-ejecutar limpio sin duplicar NPCs).
            GameObject previo = GameObject.Find("Sistema_Multitud_Fase3");
            // DestroyImmediate es necesario en código de Editor (en vez de Destroy, que solo actúa al final del frame en Play).
            if (previo != null) Object.DestroyImmediate(previo);

            // Creamos el objeto raíz que agrupará todo lo perteneciente a la Fase 3.
            GameObject raizF3 = new GameObject("Sistema_Multitud_Fase3");
            // Adjuntamos GestorMultitud, encargado de coordinar la evacuación de los 25 NPCs.
            GestorMultitud gestorMultitud = raizF3.AddComponent<GestorMultitud>();

            // Buscar anclas de navegación creadas previamente en Fase 1 (por ConstructorModulo236).
            // Punto seguro final fuera del edificio (Plaza de Adoquines).
            Transform puntoEncuentro = BuscarTransform("PuntoEncuentro_Centro");
            // Ancla ubicada en la Salida Principal (se bloqueará dinámicamente durante el incendio).
            Transform salidaPrincipal = BuscarTransform("SalidaPrincipal_Ancla");
            // Ancla ubicada en la Salida de Emergencia alterna.
            Transform salidaEmergencia = BuscarTransform("SalidaEmergencia_Ancla");

            // Recolectar waypoints por piso (P0..P4) desde el contenedor "Puntos_Referencia".
            Dictionary<int, List<Transform>> waypointsPorPiso = RecolectarWaypointsPorPiso();

            // Paleta variada de materiales de ropa para diferenciar visualmente a los estudiantes + amarillo brillante para desorientados.
            Material[] matsRopa =
            {
                // Material azul marino para el torso de estudiantes.
                ObtenerOCrearMat("Mat_NPC_Azul", new Color(0.16f, 0.36f, 0.68f)),
                // Material verde institucional.
                ObtenerOCrearMat("Mat_NPC_Verde", new Color(0.16f, 0.54f, 0.34f)),
                // Material morado.
                ObtenerOCrearMat("Mat_NPC_Morado", new Color(0.45f, 0.24f, 0.60f)),
                // Material cian.
                ObtenerOCrearMat("Mat_NPC_Cian", new Color(0.12f, 0.55f, 0.62f)),
                // Material gris neutro.
                ObtenerOCrearMat("Mat_NPC_Gris", new Color(0.35f, 0.38f, 0.42f)),
                // Material color vino/guindo.
                ObtenerOCrearMat("Mat_NPC_Vino", new Color(0.56f, 0.18f, 0.24f))
            };
            // Material amarillo llamativo para distinguir rápidamente a los NPCs desorientados que necesitan guía.
            Material matDesorientado = ObtenerOCrearMat("Mat_NPC_Desorientado", new Color(0.95f, 0.68f, 0.10f));
            // Material tono piel para la esfera que representa la cabeza de cada NPC.
            Material matPiel = ObtenerOCrearMat("Mat_NPC_Piel", new Color(0.88f, 0.72f, 0.58f));
            // Material gris concreto para los bloques de escombros del derrumbe.
            Material matEscombro = ObtenerOCrearMat("Mat_Bloqueo_Escombro", new Color(0.36f, 0.35f, 0.33f));
            // Material oscuro metálico/carbonizado para las vigas caídas.
            Material matViga = ObtenerOCrearMat("Mat_Bloqueo_Viga", new Color(0.18f, 0.16f, 0.15f));
            // Material rojo alerta para la barra de peligro del bloqueo.
            Material matPeligro = ObtenerOCrearMat("Mat_Bloqueo_Peligro", new Color(0.88f, 0.18f, 0.10f));

            // 1. Crear 25 personas (5 por cada uno de los 5 niveles: PB, Piso 1, Piso 2, Piso 3, Piso 4)
            // usando los waypoints reales de cada nivel para que arranquen 100% dentro de pasillos y aulas del plano exacto!
            GameObject contNPCs = new GameObject("Personas_NavMesh_25");
            // Emparentamos el contenedor de NPCs bajo la raíz de Fase 3 manteniendo coordenadas locales en cero.
            contNPCs.transform.SetParent(raizF3.transform, false);

            // Contador secuencial global de estudiantes creados (irá de 1 a 25).
            int contador = 0;
            // Recorremos los 5 niveles del edificio: 0 = Planta Baja, 1..4 = Pisos 1 al 4.
            for (int piso = 0; piso < 5; piso++)
            {
                // Obtenemos la lista de waypoints correspondientes a este piso (o una lista vacía si no se hallaron).
                List<Transform> wpsPiso = waypointsPorPiso.ContainsKey(piso) ? waypointsPorPiso[piso] : new List<Transform>();
                // Calculamos la cota Y aproximada del suelo de este piso para usarla si faltaran waypoints.
                float y = piso * AlturaPiso + 0.05f;

                // Generamos exactamente 5 NPCs en el piso actual (5 pisos x 5 NPCs = 25 NPCs).
                for (int i = 0; i < 5; i++)
                {
                    // Incrementamos el índice global de NPC (1..25).
                    contador++;
                    // Designamos exactamente 2 personas como desorientadas: una en Piso 1 (i==1) y otra en Piso 3 (i==2).
                    bool esDesorientado = (piso == 1 && i == 1) || (piso == 3 && i == 2);

                    // Variable donde almacenaremos la posición inicial (spawn) del agente en el mundo.
                    Vector3 posSpawn;
                    // Si el piso tiene waypoints reales del plano, ubicamos al NPC junto a uno de ellos para asegurar NavMesh válido.
                    if (wpsPiso.Count > 0)
                    {
                        // Seleccionamos un waypoint repartido de forma determinística con paso 2 y módulo para no salir de rango.
                        Transform wp = wpsPiso[(i * 2) % wpsPiso.Count];
                        // Aplicamos un leve desplazamiento en X para evitar que dos NPCs nazcan exactamente superpuestos.
                        posSpawn = wp.position + new Vector3((i - 2) * 0.35f, 0f, 0f);
                    }
                    else
                    {
                        // Posición de respaldo a lo largo del pasillo central si no existieran waypoints.
                        posSpawn = new Vector3(-12f + i * 6f, y, 0.5f);
                    }

                    // Construimos un nombre descriptivo para la Jerarquía indicando si es desorientado y su piso.
                    string nombre = esDesorientado ? $"Persona_Desorientada_P{piso}" : $"Estudiante_{contador:00}_P{piso}";
                    // Asignamos amarillo si es desorientado, o rotamos por la paleta de colores de ropa usando módulo.
                    Material matCuerpo = esDesorientado ? matDesorientado : matsRopa[contador % matsRopa.Length];

                    // Velocidad de caminata cotidiana variada de forma determinística entre 1.45 y 2.14 m/s (evita movimientos robóticos idénticos).
                    float velNormal = 1.45f + ((contador * 37) % 70) / 100f;
                    // Velocidad de evacuación variada de forma determinística entre 3.00 y 4.69 m/s (unos corren más rápido que otros).
                    float velEvac = 3.0f + ((contador * 53) % 170) / 100f;
                    // Mitad de los NPCs intentarán ir inicialmente por Salida Principal (luego redirigidos por el bloqueo) y mitad por Salida de Emergencia.
                    Transform rutaIntermedia = (contador % 2 == 0) ? salidaPrincipal : salidaEmergencia;

                    // Instanciamos y configuramos completamente el GameObject de este NPC con todos sus componentes.
                    CrearNPC(
                        nombre, contNPCs.transform, posSpawn,
                        matCuerpo, matPiel, esDesorientado, capaInteractuable,
                        velNormal, velEvac, wpsPiso.ToArray(), rutaIntermedia, puntoEncuentro
                    );
                }
            }

            // 2. Crear Bloqueo Dinámico de Ruta en la Salida Principal Oeste (con NavMeshObstacle Carve = true!).
            BloqueoRutaDinamico bloqueo = CrearBloqueoSalidaPrincipal(raizF3.transform, matEscombro, matViga, matPeligro);

            // 3. Conectar GestorMultitud y BloqueoRutaDinamico al GestorEmergencia para que reaccionen cuando suene la alarma.
            ConectarAGestorEmergencia(gestorMultitud, bloqueo);

            // Marcamos la escena como modificada ("dirty") para que Unity sepa que hay cambios pendientes de guardar.
            EditorSceneManager.MarkSceneDirty(escena);
            // Guardamos la escena en disco (`Modulo236_FICCT.unity`).
            EditorSceneManager.SaveScene(escena);
            // Guardamos también todos los assets `.mat` nuevos o modificados en el proyecto.
            AssetDatabase.SaveAssets();

            // Confirmamos el éxito de la instalación en la consola de Unity.
            Debug.Log($"[FICCT] Fase 3 instalada: {contador} personas con NavMesh (incluyendo 2 desorientadas guiables con E) + BloqueoRutaDinamico con NavMeshObstacle (Carve = true).");
        }

        // =========================================================================
        // MÉTODO: CrearNPC(...)
        // PROPÓSITO:
        //   Construye un personaje NPC individual con NavMeshAgent, geometría 3D
        //   (torso y cabeza), collider opcional si es desorientado, etiqueta 3D
        //   flotante que siempre mira a la cámara y el componente NPCModulo236
        //   con sus referencias serializadas listas para ejecutarse.
        // =========================================================================
        static void CrearNPC(
            string nombre, Transform padre, Vector3 posicion,
            Material matRopa, Material matPiel, bool esDesorientado, int capaInteractuable,
            float velNormal, float velEvac, Transform[] waypoints, Transform salidaIntermedia, Transform puntoEncuentro)
        {
            // Creamos el GameObject raíz del NPC con su nombre identificador.
            GameObject go = new GameObject(nombre);
            // Lo colocamos dentro del contenedor Personas_NavMesh_25.
            go.transform.SetParent(padre, false);
            // Lo ubicamos en su posición inicial en coordenadas del mundo.
            go.transform.position = posicion;
            // Si es desorientado, lo ponemos en la capa Interactuable para que el Raycast [E] del jugador lo detecte.
            if (esDesorientado) go.layer = capaInteractuable;

            // NavMeshAgent calibrado al tamaño humano del proyecto (radio 0.30m, altura 1.80m) para subir escaleras y cruzar puertas.
            NavMeshAgent agente = go.AddComponent<NavMeshAgent>();
            // Radio corporal del agente (permite que dos personas pasen por pasillos y puertas sin atascarse).
            agente.radius = 0.30f;
            // Altura física del agente sobre la malla de navegación.
            agente.height = 1.80f;
            // Velocidad inicial en estado normal antes de la alarma.
            agente.speed = velNormal;
            // Aceleración ágil para arrancar y frenar con naturalidad.
            agente.acceleration = 10f;
            // Velocidad de giro (360°/s) para tomar esquinas y descansos de escalera rápidamente.
            agente.angularSpeed = 360f;
            // Calidad media de evasión local (RVO) para evitar choques entre los 25 agentes sin sobrecargar CPU.
            agente.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            // Prioridad de evasión aleatoria (30..74) para que cuando dos NPCs se crucen, uno ceda el paso al otro y no se traben.
            agente.avoidancePriority = Random.Range(30, 75);

            // Visual estilizado humano (cuerpo + cabeza) agrupado bajo un nodo "Cuerpo" para animarlo (cabeceo/vaivén al caminar).
            GameObject cuerpoCont = new GameObject("Cuerpo");
            // Emparentamos el contenedor visual al NPC.
            cuerpoCont.transform.SetParent(go.transform, false);

            // Creamos una cápsula primitiva que representa el torso y piernas del estudiante.
            GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            // Renombramos el hijo para claridad en la Jerarquía.
            torso.name = "Torso";
            // Lo emparentamos al contenedor visual "Cuerpo".
            torso.transform.SetParent(cuerpoCont.transform, false);
            // Lo elevamos 0.72m para que la base de la cápsula descanse justo sobre el suelo (Y=0).
            torso.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            // Escalamos a proporciones humanas estilizadas.
            torso.transform.localScale = new Vector3(0.46f, 0.68f, 0.46f);
            // Aplicamos el material de ropa (sharedMaterial evita crear instancias duplicadas en memoria).
            torso.GetComponent<Renderer>().sharedMaterial = matRopa;
            // Eliminamos el collider de la primitiva porque el movimiento lo gobierna NavMeshAgent y evitaría choques físicos indeseados.
            Object.DestroyImmediate(torso.GetComponent<Collider>());

            // Creamos una esfera primitiva para la cabeza.
            GameObject cabeza = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            // Renombramos el objeto hijo.
            cabeza.name = "Cabeza";
            // Lo emparentamos al contenedor visual "Cuerpo".
            cabeza.transform.SetParent(cuerpoCont.transform, false);
            // Colocamos la cabeza encima del torso (a 1.56m de altura).
            cabeza.transform.localPosition = new Vector3(0f, 1.56f, 0f);
            // Escalamos a un diámetro realista de 32 cm.
            cabeza.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);
            // Aplicamos el material color piel.
            cabeza.GetComponent<Renderer>().sharedMaterial = matPiel;
            // Removemos el SphereCollider por defecto de la primitiva.
            Object.DestroyImmediate(cabeza.GetComponent<Collider>());

            // Collider dedicado únicamente para la interacción por Raycast con la tecla [E] si el NPC es desorientado.
            if (esDesorientado)
            {
                // Añadimos un CapsuleCollider generoso para que al jugador le resulte fácil apuntar y guiar al estudiante.
                CapsuleCollider col = go.AddComponent<CapsuleCollider>();
                // Centramos la cápsula a mitad del cuerpo (0.9m).
                col.center = new Vector3(0f, 0.9f, 0f);
                // Radio ligeramente mayor al cuerpo para facilitar el Raycast.
                col.radius = 0.45f;
                // Altura total equivalente a la persona.
                col.height = 1.85f;
                // Lo marcamos como trigger para que no empuje físicamente al jugador ni a otros NPCs.
                col.isTrigger = true;
            }

            // Etiqueta flotante 3D para estados dinámicos (Desorientado / Siguiéndote / A salvo).
            GameObject etqObj = new GameObject("Etiqueta_Estado");
            // Emparentamos la etiqueta al NPC para que lo siga al moverse.
            etqObj.transform.SetParent(go.transform, false);
            // La situamos flotando a 2.15m sobre el suelo (encima de la cabeza).
            etqObj.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            // Añadimos MirarCamara (billboard) para que el texto siempre mire hacia la cámara del jugador.
            etqObj.AddComponent<MirarCamara>();
            // Añadimos componente TextMeshPro 3D (mundo) para renderizar texto nítido en 3D.
            TextMeshPro tmp = etqObj.AddComponent<TextMeshPro>();
            // Inicia sin texto; el script NPCModulo236 lo actualiza según su estado.
            tmp.text = "";
            // Tamaño de fuente adecuado para lectura a media distancia en el pasillo.
            tmp.fontSize = 2.4f;
            // Centramos el texto horizontal y verticalmente.
            tmp.alignment = TextAlignmentOptions.Center;
            // Estilo en negrita para legibilidad en medio del humo.
            tmp.fontStyle = FontStyles.Bold;
            // Obtenemos el RectTransform del texto 3D para definir su caja contenedora.
            RectTransform rt = tmp.GetComponent<RectTransform>();
            // Ancho 4.5m x alto 1.5m en espacio de mundo para evitar cortes de línea no deseados.
            rt.sizeDelta = new Vector2(4.5f, 1.5f);
            // Comienza desactivada para no saturar visualmente la escena antes de la emergencia.
            etqObj.SetActive(false);

            // Adjuntamos el script de comportamiento inteligente NPCModulo236.
            NPCModulo236 npc = go.AddComponent<NPCModulo236>();
            // Creamos un SerializedObject para escribir en sus campos privados [SerializeField] y que se guarden en la escena.
            SerializedObject so = new SerializedObject(npc);
            // Asignamos el nombre visible del NPC.
            so.FindProperty("nombreNPC").stringValue = esDesorientado ? "Estudiante Desorientado" : nombre;
            // Marcamos si requiere que el jugador lo guíe con [E].
            so.FindProperty("esDesorientado").boolValue = esDesorientado;
            // Guardamos la velocidad de paseo previo a la emergencia.
            so.FindProperty("velocidadNormal").floatValue = velNormal;
            // Guardamos la velocidad de carrera durante la evacuación.
            so.FindProperty("velocidadEvacuacion").floatValue = velEvac;
            // Asignamos la salida hacia la que intentará dirigirse primero (Principal o Emergencia).
            so.FindProperty("puntoIntermedioSalida").objectReferenceValue = salidaIntermedia;
            // Asignamos el destino final seguro (Plaza de Adoquines).
            so.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
            // Conectamos el transform del cuerpo visual para su animación procedural.
            so.FindProperty("cuerpoVisual").objectReferenceValue = cuerpoCont.transform;
            // Conectamos la etiqueta 3D de estado.
            so.FindProperty("etiquetaEstado").objectReferenceValue = tmp;

            // Obtenemos la propiedad serializada del arreglo de waypoints de actividad cotidiana del piso.
            SerializedProperty wpProp = so.FindProperty("waypointsActividad");
            // Redimensionamos el arreglo al número de waypoints encontrados en ese piso.
            wpProp.arraySize = waypoints.Length;
            // Copiamos cada Transform de waypoint a su posición correspondiente en el arreglo serializado.
            for (int i = 0; i < waypoints.Length; i++)
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];

            // Aplicamos todos los cambios serializados sobre el componente sin registrar historial de Undo del Editor.
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =========================================================================
        // MÉTODO: CrearBloqueoSalidaPrincipal(...)
        // PROPÓSITO:
        //   Crea el evento de derrumbe que bloquea la Salida Principal 18 segundos
        //   después de la alarma. Incluye un NavMeshObstacle con Carving = true
        //   (que recorta el NavMesh dinámicamente en runtime), un BoxCollider físico
        //   para detener al jugador, escombros 3D, letrero y partículas de polvo.
        // =========================================================================
        static BloqueoRutaDinamico CrearBloqueoSalidaPrincipal(Transform padre, Material matEscombro, Material matViga, Material matPeligro)
        {
            // Buscamos el punto ancla exacto de la Salida Principal definido en Fase 1.
            Transform ancla = BuscarTransform("ZonaBloqueo_SalidaPrincipal");
            // Si el ancla existe usamos su posición; en caso contrario usamos coordenadas de respaldo.
            Vector3 pos = ancla != null ? ancla.position : new Vector3(-25.4f, 0.05f, 8.0f);

            // Creamos el GameObject contenedor del bloqueo dinámico.
            GameObject go = new GameObject("Bloqueo_SalidaPrincipal_Oeste");
            // Lo emparentamos a la raíz de Fase 3.
            go.transform.SetParent(padre, false);
            // Lo posicionamos justo en la boca de la Salida Principal.
            go.transform.position = pos;

            // NavMeshObstacle con Carving = true para tallar un agujero en la Salida Principal (5.4m de ancho en X = +26).
            NavMeshObstacle obs = go.AddComponent<NavMeshObstacle>();
            // Forma de caja rectangular alineada al ancho de la puerta.
            obs.shape = NavMeshObstacleShape.Box;
            // Centro elevado 1.5m sobre el piso.
            obs.center = new Vector3(0f, 1.5f, 0f);
            // Dimensiones suficientes (2.8m x 3.0m x 6.0m) para sellar por completo el paso en el NavMesh.
            obs.size = new Vector3(2.8f, 3.0f, 6.0f);
            // ¡CLAVE DE FASE 3! carving = true hace que el obstáculo recorte el NavMesh en tiempo real obligando a los NPCs a recalcular ruta.
            obs.carving = true;
            // Permite tallar inmediatamente al activarse sin esperar a que el objeto "se quede quieto".
            obs.carveOnlyStationary = false;
            // Umbral mínimo de movimiento para re-tallar si cambiara de posición.
            obs.carvingMoveThreshold = 0.1f;
            // Tiempo mínimo (0.1s) para considerar estacionario y aplicar el recorte.
            obs.carvingTimeToStationary = 0.1f;
            // Comienza desactivado: la salida está libre hasta que ocurre el derrumbe durante el incendio.
            obs.enabled = false;

            // Collider físico sólido para que tampoco el jugador pueda atravesar los escombros cuando caigan.
            BoxCollider col = go.AddComponent<BoxCollider>();
            // Centrado a la misma altura de 1.5m.
            col.center = new Vector3(0f, 1.5f, 0f);
            // Tamaño físico de bloqueo del vano de la salida.
            col.size = new Vector3(2.4f, 3.0f, 5.6f);
            // Comienza desactivado hasta que el bloqueo se active en runtime.
            col.enabled = false;

            // Contenedor para los visuales del derrumbe (escombros, vigas caídas y letrero "SALIDA BLOQUEADA").
            GameObject visuales = new GameObject("Escombros_Visuales");
            // Emparentamos los visuales al bloqueo.
            visuales.transform.SetParent(go.transform, false);

            // Creamos tres bloques grandes de escombro rotados irregularmente para simular mampostería caída.
            CrearBloque(visuales.transform, "Escombro_1", new Vector3(0f, 0.65f, -0.9f), new Vector3(1.8f, 1.3f, 1.5f), new Vector3(6f, 18f, -10f), matEscombro);
            CrearBloque(visuales.transform, "Escombro_2", new Vector3(0.2f, 0.55f, 0.8f), new Vector3(1.6f, 1.1f, 1.6f), new Vector3(-8f, -22f, 12f), matEscombro);
            CrearBloque(visuales.transform, "Escombro_3", new Vector3(-0.2f, 1.35f, 0.0f), new Vector3(1.4f, 0.9f, 1.8f), new Vector3(14f, 12f, -15f), matEscombro);
            // Creamos dos vigas estructurales atravesadas en diagonal cerrando el paso.
            CrearBloque(visuales.transform, "Viga_Caida_1", new Vector3(0.1f, 1.45f, 0f), new Vector3(0.35f, 0.35f, 3.8f), new Vector3(22f, 8f, -5f), matViga);
            CrearBloque(visuales.transform, "Viga_Caida_2", new Vector3(-0.1f, 1.75f, 0f), new Vector3(0.32f, 0.32f, 3.7f), new Vector3(-18f, -6f, 8f), matViga);
            // Creamos una barra horizontal roja de advertencia para remarcar visualmente que la salida está clausurada.
            CrearBloque(visuales.transform, "Barra_Peligro", new Vector3(1.05f, 1.3f, 0f), new Vector3(0.08f, 0.28f, 3.4f), Vector3.zero, matPeligro);

            // Aviso 3D visible desde adentro del Hall PB mirando hacia la Entrada Principal (+X).
            GameObject txtObj = new GameObject("Texto_SalidaBloqueada");
            // Emparentamos el aviso al grupo de visuales (así aparece junto con los escombros).
            txtObj.transform.SetParent(visuales.transform, false);
            // Lo adelantamos ligeramente hacia el interior del Hall para que no quede tapado por los escombros.
            txtObj.transform.localPosition = new Vector3(-1.25f, 1.45f, 0f);
            // Rotamos 90° en Y para que el texto mire de frente hacia el jugador que viene desde el interior del edificio.
            txtObj.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            // Añadimos componente TextMeshPro 3D.
            TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
            // Mensaje orientador que indica usar la Salida de Emergencia alternativa.
            tmp.text = "SALIDA PRINCIPAL BLOQUEADA\nUSE SALIDA DE EMERGENCIA (← PASILLO BAÑOS)";
            // Tamaño de letra legible a varios metros de distancia.
            tmp.fontSize = 2.4f;
            // Texto centrado.
            tmp.alignment = TextAlignmentOptions.Center;
            // Color blanco de alto contraste sobre los escombros oscuros.
            tmp.color = Color.white;
            // Negrita para mayor visibilidad.
            tmp.fontStyle = FontStyles.Bold;
            // Caja de 4.2m x 1.4m para acomodar las dos líneas de texto.
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(4.2f, 1.4f);

            // Partículas de polvo/humo del derrumbe para dar realismo visual al colapso.
            Material matHumo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Humo.mat");
            // Creamos un hijo para el emisor de partículas de polvo.
            GameObject psObj = new GameObject("Polvo_Derrumbe");
            // Lo emparentamos al bloqueo.
            psObj.transform.SetParent(go.transform, false);
            // Elevado 1 metro desde el suelo en el centro del derrumbe.
            psObj.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            // Añadimos el sistema de partículas.
            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            // Accedemos al módulo principal (Main) del ParticleSystem.
            var main = ps.main;
            // No debe emitir al iniciar la escena; solo cuando ocurra el bloqueo.
            main.playOnAwake = false;
            // Emisión continua mientras el derrumbe esté activo.
            main.loop = true;
            // Duración de cada partícula de polvo entre 2.0 y 3.5 segundos.
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.0f, 3.5f);
            // Velocidad lenta de dispersión en el aire (0.3 a 0.9 m/s).
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
            // Tamaño grande de nube de polvo (1.2m a 2.4m).
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            // Tono gris-marrón semitransparente similar a polvo de escombros.
            main.startColor = new Color(0.35f, 0.32f, 0.30f, 0.50f);
            // Configuramos la tasa de emisión en 18 partículas por segundo.
            var em = ps.emission;
            em.rateOverTime = 18f;
            // Si existe el material de humo en Assets, se lo asignamos al ParticleSystemRenderer.
            if (matHumo != null) ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = matHumo;

            // Ocultamos los escombros al inicio del simulacro (aparecen recién tras 18s de alarma).
            visuales.SetActive(false);

            // Añadimos el script de runtime BloqueoRutaDinamico que coordina el temporizador y activa todo lo anterior.
            BloqueoRutaDinamico bloqueo = go.AddComponent<BloqueoRutaDinamico>();
            // SerializedObject para inyectar las referencias en sus campos privados [SerializeField].
            SerializedObject so = new SerializedObject(bloqueo);
            // Nombre de la salida para mostrar en los avisos del HUD cuando colapse.
            so.FindProperty("nombreSalidaBloqueada").stringValue = "Entrada / Salida Principal";
            // Tiempo de espera (18 segundos tras sonar la alarma) antes de producir el bloqueo.
            so.FindProperty("segundosDespuesDeAlarma").floatValue = 18f;
            // Referencia al grupo de escombros visuales.
            so.FindProperty("visualesBloqueo").objectReferenceValue = visuales;
            // Referencia al NavMeshObstacle (Carve = true).
            so.FindProperty("obstaculoNavMesh").objectReferenceValue = obs;
            // Referencia al BoxCollider físico.
            so.FindProperty("colisionFisica").objectReferenceValue = col;
            // Referencia al ParticleSystem de polvo.
            so.FindProperty("particulasDerrumbe").objectReferenceValue = ps;
            // Guardamos las propiedades asignadas en el componente.
            so.ApplyModifiedPropertiesWithoutUndo();

            // Retornamos el componente creado para poder conectarlo al GestorEmergencia.
            return bloqueo;
        }

        // =========================================================================
        // MÉTODO: CrearBloque(...)
        // PROPÓSITO:
        //   Función auxiliar reutilizable que crea un cubo 3D sin collider para
        //   construir las piezas visuales de escombros y vigas del derrumbe.
        // =========================================================================
        static void CrearBloque(Transform padre, string nombre, Vector3 pos, Vector3 escala, Vector3 rotEuler, Material mat)
        {
            // Crea una primitiva de tipo Cubo.
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            // Le asigna el nombre descriptivo recibido por parámetro.
            go.name = nombre;
            // Lo emparenta al contenedor de escombros.
            go.transform.SetParent(padre, false);
            // Define su posición local dentro del derrumbe.
            go.transform.localPosition = pos;
            // Define su tamaño en X, Y, Z.
            go.transform.localScale = escala;
            // Aplica la rotación en ángulos de Euler para darle aspecto caótico de derrumbe.
            go.transform.localRotation = Quaternion.Euler(rotEuler);
            // Asigna el material compartido (concreto, viga o peligro).
            go.GetComponent<Renderer>().sharedMaterial = mat;
            // Elimina el BoxCollider individual porque la colisión física unificada ya está en el objeto padre.
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        // =========================================================================
        // MÉTODO: ConectarAGestorEmergencia(...)
        // PROPÓSITO:
        //   Busca el GestorEmergencia de la escena y registra como listeners
        //   persistentes en su UnityEvent `alIniciarEmergencia` tanto el inicio
        //   de la evacuación de la multitud como la programación del bloqueo
        //   de la Salida Principal, evitando duplicados si el instalador se corre varias veces.
        // =========================================================================
        static void ConectarAGestorEmergencia(GestorMultitud multitud, BloqueoRutaDinamico bloqueo)
        {
            // Localizamos el GestorEmergencia activo en la escena.
            GestorEmergencia gestor = Object.FindFirstObjectByType<GestorEmergencia>();
            // Si no existiera, salimos sin lanzar excepción.
            if (gestor == null) return;

            // Usamos reflexión (System.Reflection) para acceder al campo privado [SerializeField] `alIniciarEmergencia`.
            var field = typeof(GestorEmergencia).GetField("alIniciarEmergencia", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            // Comprobamos que el campo exista y que su valor sea efectivamente un UnityEvent.
            if (field != null && field.GetValue(gestor) is UnityEvent ue)
            {
                // Recorremos los listeners persistentes de atrás hacia adelante para poder borrar sin alterar índices.
                for (int i = ue.GetPersistentEventCount() - 1; i >= 0; i--)
                {
                    // Obtenemos el objeto destino al que apunta este listener.
                    Object target = ue.GetPersistentTarget(i);
                    // Si apunta a versiones viejas de GestorMultitud, BloqueoRutaDinamico o a un objeto destruido (null), lo eliminamos.
                    if (target is GestorMultitud || target is BloqueoRutaDinamico || target == null)
                        UnityEventTools.RemovePersistentListener(ue, i);
                }
                // Registramos de forma persistente (visible en el Inspector) la llamada a multitud.IniciarEvacuacionGeneral.
                UnityEventTools.AddPersistentListener(ue, multitud.IniciarEvacuacionGeneral);
                // Registramos de forma persistente la llamada a bloqueo.ProgramarBloqueo.
                UnityEventTools.AddPersistentListener(ue, bloqueo.ProgramarBloqueo);
                // Indicamos al Editor que GestorEmergencia fue modificado para que guarde los nuevos listeners en la escena.
                EditorUtility.SetDirty(gestor);
            }
        }

        // =========================================================================
        // MÉTODO: RecolectarWaypointsPorPiso()
        // PROPÓSITO:
        //   Recorre el objeto `Puntos_Referencia` creado en Fase 1 y clasifica
        //   todos los waypoints cuyo nombre empieza por `WP_P0_` .. `WP_P4_` en
        //   un diccionario indexado por piso (0 a 4) para asignárselos a los NPCs.
        // =========================================================================
        static Dictionary<int, List<Transform>> RecolectarWaypointsPorPiso()
        {
            // Creamos el diccionario que mapeará número de piso (int) -> lista de waypoints (List<Transform>).
            var mapa = new Dictionary<int, List<Transform>>();
            // Inicializamos una lista vacía para cada uno de los 5 niveles (0 = PB hasta 4 = Piso 4).
            for (int p = 0; p < 5; p++) mapa[p] = new List<Transform>();

            // Buscamos el contenedor de puntos de referencia generado por el constructor del edificio.
            GameObject cont = GameObject.Find("Puntos_Referencia");
            // Si no existe todavía, devolvemos el diccionario con listas vacías.
            if (cont == null) return mapa;

            // Inspeccionamos cada objeto hijo dentro de Puntos_Referencia.
            foreach (Transform hijo in cont.transform)
            {
                // Comprobamos a cuál de los 5 pisos pertenece según el prefijo de su nombre (WP_P0_, WP_P1_, etc.).
                for (int p = 0; p < 5; p++)
                {
                    if (hijo.name.StartsWith($"WP_P{p}_"))
                    {
                        // Lo agregamos a la lista correspondiente a ese piso.
                        mapa[p].Add(hijo);
                        // Ya encontramos su piso, así que dejamos de probar los demás números.
                        break;
                    }
                }
            }
            // Devolvemos el diccionario clasificado por piso.
            return mapa;
        }

        // =========================================================================
        // MÉTODO: BuscarTransform(string nombre)
        // PROPÓSITO:
        //   Busca un GameObject por nombre en la escena y retorna su Transform
        //   (o null si no existe), simplificando la búsqueda de anclas de Fase 1.
        // =========================================================================
        static Transform BuscarTransform(string nombre)
        {
            // Busca el GameObject activo en la escena por su nombre exacto.
            GameObject go = GameObject.Find(nombre);
            // Si existe devuelve su Transform; si no, devuelve null de forma segura.
            return go != null ? go.transform : null;
        }

        // =========================================================================
        // MÉTODO: ObtenerOCrearMat(string nombre, Color color)
        // PROPÓSITO:
        //   Carga un material `.mat` existente en `Assets/Materiales/FICCT/` o lo
        //   crea en disco usando URP Lit (con respaldo Standard), aplicando el color
        //   deseado y suavidad mate (0.25) para los NPCs y escombros.
        // =========================================================================
        static Material ObtenerOCrearMat(string nombre, Color color)
        {
            // Construimos la ruta del asset dentro de la carpeta de materiales del proyecto.
            string ruta = $"Assets/Materiales/FICCT/{nombre}.mat";
            // Intentamos cargar el material si ya fue creado en ejecuciones anteriores.
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            // Buscamos el shader URP Lit; si el proyecto no usara URP, recurrimos al shader Standard.
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            // Si el archivo .mat aún no existe, lo creamos y lo guardamos como asset en el proyecto.
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            // Aseguramos que el material utilice el shader correcto.
            mat.shader = sh;
            // Aplicamos el color base en la propiedad estándar de URP (`_BaseColor`).
            mat.SetColor("_BaseColor", color);
            // Ajustamos el brillo/suavidad a 0.25 para dar un acabado semimate (tela/concreto).
            mat.SetFloat("_Smoothness", 0.25f);
            // Marcamos el asset como modificado para que `AssetDatabase.SaveAssets()` lo persista en disco.
            EditorUtility.SetDirty(mat);
            // Retornamos el material listo para asignar a los Renderers.
            return mat;
        }
    }
}
