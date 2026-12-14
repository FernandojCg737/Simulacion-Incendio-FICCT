/* ============================================================================
 * GUÍA DE ESTUDIO Y DEFENSA ORAL — InstaladorFase2.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT DE EDITOR?
 *   Automatiza toda la instalación y cableado de la Fase 2 (mecánicas de fuego,
 *   humo, agacharse, puertas interactivas/corta-humo, extintor con Raycast y
 *   propagación del incendio por oleadas con corrutinas) sobre la escena activa
 *   `Modulo236_FICCT.unity` desde el menú superior de Unity:
 *   FICCT > 2. Instalar Sistemas Fase 2 (Fuego, Humo, Extintor y Agacharse).
 *
 * ¿QUÉ OBJETOS / COMPONENTES GENERA O CONECTA EN LA ESCENA?
 *   1. HUD (`HUD_Fase2` dentro del Canvas `HUD`):
 *      - Mirilla central (`+`), Prompt de interacción (`[E] Interactuar`),
 *        Aviso temporal superior, Alerta de humo denso, Indicador de postura
 *        (`DE PIE` / `AGACHADO`) e Indicador de estado del extintor.
 *   2. Jugador (`Jugador`):
 *      - Conecta textos de postura y humo a `SaludJugador`.
 *      - Enlaza la acción `Crouch` de `InputSystem_Actions.inputactions` en
 *        `ControladorPrimeraPersona`.
 *      - Añade/configura `InteractorJugador` (Raycast con tecla E).
 *      - Construye `Extintor_EnMano` bajo la cámara con su `ParticleSystem` de
 *        espuma CO2 (`Chorro_Espuma`) y configura `ControladorExtintor`.
 *   3. Puertas interactivas:
 *      - Recorre todas las bisagras (`Bisagra_Puerta` y `Bisagra_PuertaCortaHumo`),
 *        las coloca en la capa `Interactuable` y les agrega `PuertaInteractiva`.
 *   4. Contenedor `Sistema_Incendio_Fase2`:
 *      - 3 extintores 3D recogibles (`Extintores_Recogibles`: PB, Piso 2 y Piso 4)
 *        con `BoxCollider` y `ExtintorRecogible`.
 *      - 6 focos de incendio (`FocoIncendio` pequeños apagables y grandes
 *        inapagables, cada uno con `ParticleSystem` de llamas, humo, `Light`
 *        naranja y `AudioSource` 3D) + 5 zonas de humo (`ZonaHumo` con trigger
 *        y partículas).
 *      - Componente `PropagadorIncendio` con 4 oleadas cronometradas (0s, 12s,
 *        22s frenable por `PuertaCortaHumo_Piso2` y 32s en Salida Principal),
 *        conectado al evento `alIniciarEmergencia` de `GestorEmergencia`.
 *
 * NOTA CLAVE PARA LA DEFENSA (CARPETA `Editor/`):
 *   Este archivo pertenece a `Assets/Scripts/Editor/`. Unity EXCLUYE toda
 *   carpeta llamada `Editor` al compilar el juego final (`.exe`): este script
 *   solo corre dentro del Editor de Unity para generar y conectar los objetos
 *   en `Modulo236_FICCT.unity`; en el ejecutable final únicamente existen los
 *   objetos ya guardados en la escena y los scripts de runtime.
 * ============================================================================ */

// Colecciones genéricas estándar de .NET.
using System.Collections.Generic;
// TextMeshPro para todos los textos nítidos del HUD de Fase 2.
using TMPro;
// API del Editor de Unity (MenuItem, SerializedObject, AssetDatabase, EditorUtility).
using UnityEditor;
// Herramienta UnityEventTools para conectar listeners persistentes al UnityEvent de GestorEmergencia.
using UnityEditor.Events;
// EditorSceneManager para marcar la escena sucia y guardarla en disco.
using UnityEditor.SceneManagement;
// Clases base de Unity (GameObject, Transform, Light, ParticleSystem, AudioSource, Material, etc.).
using UnityEngine;
// Sistema de eventos UnityEvent.
using UnityEngine.Events;
// Nuevo Input System de Unity (InputActionReference para la acción Crouch / agacharse).
using UnityEngine.InputSystem;
// Manejo de escenas activas (Scene, SceneManager).
using UnityEngine.SceneManagement;
// Componentes de interfaz gráfica 2D (Canvas, RectTransform, etc.).
using UnityEngine.UI;

// Espacio de nombres común para las herramientas de automatización del proyecto FICCT.
namespace FICCT.EditorTools
{
    /// <summary>
    /// Instala y conecta todos los sistemas de la Fase 2 sobre la escena actual (Modulo236_FICCT):
    /// - Agacharse (C / Ctrl) + daño diferencial por humo en SaludJugador
    /// - Sistema de interacción por Raycast (tecla E) + Puerta Corta-Humo y puertas interactivas
    /// - Extintores 3D recogibles + Extintor en primera persona con Raycast y ParticleSystem
    /// - Focos pequeños (apagables), focos grandes (inapagables), zonas de humo y PropagadorIncendio con corrutinas
    /// - Indicadores de HUD (mirilla, prompt [E], postura, extintor, alertas de humo y avisos)
    /// Menú en Unity: FICCT > 2. Instalar Sistemas Fase 2 (Fuego, Humo, Extintor y Agacharse)
    /// </summary>
    // Clase estática de Editor: no se adjunta a ningún GameObject, se invoca desde el menú FICCT.
    public static class InstaladorFase2
    {
        // Altura de cada entrepiso del edificio Módulo 236 (3.6m) usada para posiciones de respaldo por nivel.
        const float AlturaPiso = 3.6f;

        // Registra el comando en la barra superior de Unity bajo FICCT > 2. Instalar Sistemas Fase 2...
        [MenuItem("FICCT/2. Instalar Sistemas Fase 2 (Fuego, Humo, Extintor y Agacharse)")]
        // =========================================================================
        // MÉTODO: InstalarFase2()
        // PROPÓSITO:
        //   Orquesta paso a paso toda la instalación de Fase 2: valida la escena,
        //   prepara materiales y audio, crea el HUD de Fase 2, configura al Jugador
        //   (agacharse, interactor, extintor en mano), habilita puertas interactivas,
        //   instancia 3 extintores recogibles, 6 focos de fuego, 5 zonas de humo,
        //   arma las 4 oleadas del PropagadorIncendio, lo conecta a GestorEmergencia
        //   y guarda la escena y los assets.
        // =========================================================================
        public static void InstalarFase2()
        {
            // Obtenemos la escena actualmente abierta en el Editor.
            Scene escena = SceneManager.GetActiveScene();
            // Verificamos que haya una escena válida cargada antes de operar.
            if (!escena.IsValid())
            {
                // Mostramos un error en consola si no hay escena abierta.
                Debug.LogError("[FICCT] Abre primero la escena Modulo236_FICCT.unity.");
                // Salimos del método sin modificar nada.
                return;
            }

            // Obtenemos el índice numérico de la capa física "Interactuable" usada por el Raycast del jugador.
            int capaInteractuable = LayerMask.NameToLayer("Interactuable");
            // Si la capa no existiera todavía, usamos la capa 0 (Default) como respaldo seguro.
            if (capaInteractuable < 0) capaInteractuable = 0;

            // Cargamos los materiales de fuego y humo y el clip de audio 3D de llamas ya existentes en Assets.
            Material matFuego = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Fuego.mat");
            Material matHumo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Humo.mat");
            AudioClip clipFuego = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Fuego.wav");

            // Creamos o reutilizamos materiales PBR simples para el cilindro rojo y piezas negras del extintor.
            Material matRojoExtintor = ObtenerOCrearMaterialSimple("Assets/Materiales/FICCT/Mat_M236_ExtintorRojo.mat", new Color(0.82f, 0.10f, 0.10f), 0.55f, 0.25f);
            Material matNegroExtintor = ObtenerOCrearMaterialSimple("Assets/Materiales/FICCT/Mat_M236_ExtintorNegro.mat", new Color(0.12f, 0.12f, 0.14f), 0.40f, 0.60f);
            // Creamos o reutilizamos el material transparente de partículas para el chorro de espuma CO2 del extintor.
            Material matEspuma = ObtenerOCrearMaterialParticula("Assets/Materiales/FICCT/Mat_M236_EspumaExtintor.mat", new Color(0.95f, 0.97f, 1.0f, 0.85f));
            // Si no existiera Mat_Fuego.mat en Assets, creamos un material de partícula naranja de respaldo.
            if (matFuego == null)
                matFuego = ObtenerOCrearMaterialParticula("Assets/Materiales/FICCT/Mat_M236_LlamaParticula.mat", new Color(1.0f, 0.45f, 0.08f, 0.90f));
            // Si no existiera Mat_Humo.mat en Assets, creamos un material de partícula gris semitransparente de respaldo.
            if (matHumo == null)
                matHumo = ObtenerOCrearMaterialParticula("Assets/Materiales/FICCT/Mat_M236_HumoParticula.mat", new Color(0.22f, 0.22f, 0.24f, 0.55f));

            // 1. Crear/actualizar elementos de HUD de Fase 2 y capturar referencias a sus textos TMP.
            var hudRefs = InstalarHUDFase2();

            // 2. Configurar Jugador (Crouch, SaludJugador, InteractorJugador y ControladorExtintor en cámara).
            ConfigurarJugadorFase2(hudRefs, matRojoExtintor, matNegroExtintor, matEspuma);

            // 3. Configurar todas las puertas (incluida PuertaCortaHumo_Piso2) con PuertaInteractiva y conservar referencia a la corta-humo.
            PuertaInteractiva puertaCortaHumo = ConfigurarPuertasInteractivas(capaInteractuable);

            // 4. Crear contenedor raíz de Fase 2 (reemplazable limpiamente si se vuelve a ejecutar el instalador).
            GameObject existente = GameObject.Find("Sistema_Incendio_Fase2");
            // En scripts de Editor se usa DestroyImmediate para destruir inmediatamente el contenedor anterior.
            if (existente != null) Object.DestroyImmediate(existente);

            // Creamos el objeto raíz limpio que agrupará extintores, focos, humo y propagador.
            GameObject raizF2 = new GameObject("Sistema_Incendio_Fase2");

            // 5. Colocar Extintores 3D recogibles usando las anclas exactas del plano (PB, Piso 2 y Piso 4).
            GameObject contExt = new GameObject("Extintores_Recogibles");
            // Emparentamos el grupo de extintores bajo la raíz de Fase 2.
            contExt.transform.SetParent(raizF2.transform, false);
            // Instanciamos el extintor de Planta Baja usando su ancla (o respaldo si no existe).
            CrearExtintorRecogible("Extintor_PlantaBaja", contExt.transform, BuscarPos("Ancla_Extintor_PB", new Vector3(11.6f, 0.02f, 4.2f)), capaInteractuable, matRojoExtintor, matNegroExtintor);
            // Instanciamos el extintor del Piso 2.
            CrearExtintorRecogible("Extintor_Piso2", contExt.transform, BuscarPos("Ancla_Extintor_P2", new Vector3(-3.0f, 2 * AlturaPiso + 0.02f, 4.0f)), capaInteractuable, matRojoExtintor, matNegroExtintor);
            // Instanciamos el extintor del Piso 4.
            CrearExtintorRecogible("Extintor_Piso4", contExt.transform, BuscarPos("Ancla_Extintor_P4", new Vector3(-3.0f, 4 * AlturaPiso + 0.02f, 4.0f)), capaInteractuable, matRojoExtintor, matNegroExtintor);

            // 6. Crear Focos de Incendio (Pequeños apagables y Grandes inapagables) + Zonas de Humo usando las anclas exactas.
            GameObject contFocos = new GameObject("Focos_y_Humo_Dinamicos");
            // Emparentamos el contenedor de fuego y humo a la raíz de Fase 2.
            contFocos.transform.SetParent(raizF2.transform, false);

            // Buscamos las coordenadas reales de las 6 anclas colocadas por ConstructorModulo236 (con valores de respaldo).
            Vector3 pFocoPB = BuscarPos("Ancla_FocoPeq_PB", new Vector3(3.0f, 0.05f, 1.3f));
            Vector3 pFocoP2 = BuscarPos("Ancla_FocoPeq_P2", new Vector3(-9.0f, 2 * AlturaPiso + 0.05f, 0.5f));
            Vector3 pLab41 = BuscarPos("Ancla_FocoGrande_Lab41", new Vector3(-3.9f, 4 * AlturaPiso + 0.05f, 7.3f));
            Vector3 pLab42 = BuscarPos("Ancla_FocoGrande_Lab42", new Vector3(-2.4f, 4 * AlturaPiso + 0.05f, -6.8f));
            Vector3 pP2Este = BuscarPos("Ancla_FocoP2_Este", new Vector3(8.0f, 2 * AlturaPiso + 0.05f, 0.5f));
            Vector3 pSalPrin = BuscarPos("Ancla_FocoGrande_SalidaPrincipal", new Vector3(24.5f, 0.05f, -0.3f));

            // Oleada 1 (t=0s): Fuegos pequeños apagables con extintor + zonas de humo iniciales en PB y Piso 2.
            FocoIncendio focoPeqPB = CrearFocoIncendio("FocoPequeno_Hall_PB", contFocos.transform, pFocoPB, FocoIncendio.TipoFoco.Pequeno, matFuego, matHumo, clipFuego);
            FocoIncendio focoPeqP2 = CrearFocoIncendio("FocoPequeno_Pasillo_P2", contFocos.transform, pFocoP2, FocoIncendio.TipoFoco.Pequeno, matFuego, matHumo, clipFuego);
            // Zona de humo en Planta Baja (elevada 1.45m para cubrir la altura del pasillo).
            ZonaHumo humoPB = CrearZonaHumo("ZonaHumo_Hall_PB", contFocos.transform, pFocoPB + new Vector3(0f, 1.45f, 0f), new Vector3(8.5f, 3.0f, 4.5f), matHumo);
            // Zona de humo a lo largo del pasillo de aulas del Piso 2.
            ZonaHumo humoP2Oeste = CrearZonaHumo("ZonaHumo_Pasillo_P2_Aulas", contFocos.transform, pFocoP2 + new Vector3(0f, 1.45f, 0f), new Vector3(11.0f, 3.0f, 4.0f), matHumo);
            // Vinculamos la zona de humo de PB al foco pequeño de PB para que al apagar ese foco también se disipe su humo.
            AsignarZonaHumoAFoco(focoPeqPB, humoPB);

            // Oleada 2 (t=12s): Fuegos GRANDES inapagables en Laboratorios del Piso 4 (Lab 41 y Lab 42) + humo en pasillo P4.
            FocoIncendio focoGrandeLabP2 = CrearFocoIncendio("FocoGrande_Lab41_P4", contFocos.transform, pLab41, FocoIncendio.TipoFoco.Grande, matFuego, matHumo, clipFuego);
            FocoIncendio focoGrandeLab41 = CrearFocoIncendio("FocoGrande_Lab42_P4", contFocos.transform, pLab42, FocoIncendio.TipoFoco.Grande, matFuego, matHumo, clipFuego);
            ZonaHumo humoP4 = CrearZonaHumo("ZonaHumo_Pasillo_Labs_P4", contFocos.transform, new Vector3(-8.0f, 4 * AlturaPiso + 1.5f, 0.5f), new Vector3(14.0f, 3.0f, 4.2f), matHumo);

            // Oleada 3 (t=22s): Propagación hacia el Hall del Piso 2 (¡se frena si el jugador cierra PuertaCortaHumo_Piso2!).
            FocoIncendio focoP2Este = CrearFocoIncendio("FocoPequeno_Hall_P2", contFocos.transform, pP2Este, FocoIncendio.TipoFoco.Pequeno, matFuego, matHumo, clipFuego);
            ZonaHumo humoP2Este = CrearZonaHumo("ZonaHumo_Hall_P2", contFocos.transform, pP2Este + new Vector3(0f, 1.45f, 0f), new Vector3(10.0f, 3.0f, 4.2f), matHumo);

            // Oleada 4 (t=32s): Fuego GRANDE bloqueando la Entrada / Salida Principal en PB + humo denso.
            FocoIncendio focoGrandeSalidaOeste = CrearFocoIncendio("FocoGrande_SalidaPrincipal_PB", contFocos.transform, pSalPrin, FocoIncendio.TipoFoco.Grande, matFuego, matHumo, clipFuego);
            ZonaHumo humoSalidaOeste = CrearZonaHumo("ZonaHumo_SalidaPrincipal_PB", contFocos.transform, pSalPrin + new Vector3(0f, 1.45f, 0f), new Vector3(5.5f, 3.0f, 4.5f), matHumo);

            // 7. Configurar PropagadorIncendio en la raíz de Fase 2 con sus 4 oleadas controladas por corrutinas.
            PropagadorIncendio propagador = raizF2.AddComponent<PropagadorIncendio>();
            ConfigurarOleadasPropagador(propagador,
                focoPeqPB, focoPeqP2, humoPB, humoP2Oeste,
                focoGrandeLabP2, focoGrandeLab41, humoP4,
                focoP2Este, humoP2Este, puertaCortaHumo,
                focoGrandeSalidaOeste, humoSalidaOeste);

            // 8. Conectar PropagadorIncendio.IniciarPropagacion() al evento `alIniciarEmergencia` de GestorEmergencia.
            ConectarAGestorEmergencia(propagador);

            // Marcamos la escena como modificada para que Unity permita guardarla.
            EditorSceneManager.MarkSceneDirty(escena);
            // Guardamos todos los cambios en el archivo `Modulo236_FICCT.unity`.
            EditorSceneManager.SaveScene(escena);
            // Guardamos en disco todos los materiales `.mat` creados o actualizados.
            AssetDatabase.SaveAssets();

            // Imprimimos resumen de confirmación en la consola del Editor.
            Debug.Log("[FICCT] Fase 2 instalada: agacharse (C/Ctrl), daño diferencial en humo, interacción (E), puerta corta-humo, extintor con Raycast+partículas y propagación por corrutinas.");
        }

        // Estructura auxiliar interna para devolver agrupadas todas las referencias de textos TMP creados en el HUD de Fase 2.
        struct HUDFase2Refs
        {
            // Texto central debajo de la mirilla que muestra "[E] Abrir puerta", "[E] Recoger extintor", etc.
            public TextMeshProUGUI textoPrompt;
            // Banner superior temporal para mensajes informativos (oleadas, puerta corta-humo cerrada, etc.).
            public TextMeshProUGUI textoAviso;
            // Alerta roja superior cuando el jugador está inhalando humo de pie.
            public TextMeshProUGUI textoAlertaHumo;
            // Indicador inferior izquierdo de postura actual (DE PIE / AGACHADO).
            public TextMeshProUGUI textoPostura;
            // Indicador inferior izquierdo del estado y carga del extintor.
            public TextMeshProUGUI textoExtintor;
        }

        // =========================================================================
        // MÉTODO: InstalarHUDFase2()
        // PROPÓSITO:
        //   Localiza el Canvas HUD principal de la escena, limpia cualquier nodo
        //   `HUD_Fase2` anterior y construye los 6 elementos de texto de la Fase 2
        //   (mirilla, prompt [E], aviso, alerta humo, postura y extintor),
        //   devolviendo sus referencias empaquetadas en `HUDFase2Refs`.
        // =========================================================================
        static HUDFase2Refs InstalarHUDFase2()
        {
            // Inicializamos la estructura vacía donde guardaremos las referencias de texto creadas.
            HUDFase2Refs refs = new HUDFase2Refs();
            // Buscamos el Canvas principal llamado "HUD".
            GameObject hud = GameObject.Find("HUD");
            // Si no se encuentra por nombre exacto, buscamos cualquier componente Canvas en la escena como respaldo.
            if (hud == null)
            {
                Canvas c = Object.FindFirstObjectByType<Canvas>();
                if (c != null) hud = c.gameObject;
            }
            // Si no existe ningún Canvas en la escena, avisamos y retornamos las referencias vacías.
            if (hud == null)
            {
                Debug.LogWarning("[FICCT] No se encontró Canvas HUD en la escena.");
                return refs;
            }

            // Si ya existía un HUD_Fase2 de una ejecución previa, lo eliminamos para evitar textos duplicados.
            Transform viejo = hud.transform.Find("HUD_Fase2");
            if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

            // Creamos un contenedor UI a pantalla completa (stretch) llamado HUD_Fase2.
            GameObject cont = new GameObject("HUD_Fase2", typeof(RectTransform));
            // Lo emparentamos al Canvas HUD manteniendo escala UI limpia.
            cont.transform.SetParent(hud.transform, false);
            // Configuramos su RectTransform para estirarse desde la esquina inferior izquierda (0,0) hasta la superior derecha (1,1).
            RectTransform rtCont = cont.GetComponent<RectTransform>();
            rtCont.anchorMin = Vector2.zero;
            rtCont.anchorMax = Vector2.one;
            rtCont.offsetMin = Vector2.zero;
            rtCont.offsetMax = Vector2.zero;

            // Mirilla central (+) anclada exactamente al centro de la pantalla (0.5, 0.5) para apuntar Raycasts y extintor.
            CrearTextoUI("Mirilla", cont.transform, "+", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40), 26, Color.white, TextAlignmentOptions.Center);

            // Prompt de interacción [E] colocado 52 píxeles debajo de la mirilla en color amarillo cálido.
            refs.textoPrompt = CrearTextoUI("TextoPromptInteraccion", cont.transform, "[E] Interactuar",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -52f), new Vector2(520f, 44f), 22, new Color(1f, 0.95f, 0.55f), TextAlignmentOptions.Center);

            // Aviso temporal superior anclado al borde superior central (0.5, 1) para notificaciones de eventos.
            refs.textoAviso = CrearTextoUI("TextoAvisoTemporal", cont.transform, "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(820f, 54f), 22, new Color(0.95f, 0.98f, 1f), TextAlignmentOptions.Center);

            // Alerta de humo denso colocada justo debajo del aviso temporal en color rojo alerta.
            refs.textoAlertaHumo = CrearTextoUI("TextoAlertaHumo", cont.transform, "",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(820f, 46f), 21, new Color(1f, 0.35f, 0.28f), TextAlignmentOptions.Center);

            // Indicador de postura (abajo izquierda, anclado en 0,0) recordando las teclas C / Ctrl.
            refs.textoPostura = CrearTextoUI("TextoPostura", cont.transform, "Postura: DE PIE [C / Ctrl]",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(215f, 58f), new Vector2(400f, 34f), 17, Color.white, TextAlignmentOptions.Left);

            // Indicador de estado del extintor (abajo izquierda, debajo del indicador de postura).
            refs.textoExtintor = CrearTextoUI("TextoEstadoExtintor", cont.transform, "Extintor: No equipado",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(255f, 26f), new Vector2(480f, 34f), 17, new Color(0.90f, 0.95f, 1f), TextAlignmentOptions.Left);

            // Devolvemos todas las referencias para conectarlas al jugador en el siguiente paso.
            return refs;
        }

        // =========================================================================
        // MÉTODO: CrearTextoUI(...)
        // PROPÓSITO:
        //   Fábrica auxiliar de etiquetas TextMeshProUGUI con anclaje, tamaño,
        //   estilo en negrita, borde negro (outline) para legibilidad sobre humo
        //   o llamas y `raycastTarget = false` para no bloquear clics de UI.
        // =========================================================================
        static TextMeshProUGUI CrearTextoUI(string nombre, Transform padre, string textoInicial, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, float fontSize, Color color, TextAlignmentOptions alineacion)
        {
            // Creamos un GameObject UI con RectTransform.
            GameObject go = new GameObject(nombre, typeof(RectTransform));
            // Lo emparentamos al contenedor padre sin alterar su escala local.
            go.transform.SetParent(padre, false);
            // Configuramos anclas, pivote centrado, posición relativa y dimensiones de la caja de texto.
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            // Añadimos TextMeshProUGUI para renderizado vectorial nítido (SDF) en pantalla.
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            // Asignamos el texto inicial por defecto.
            tmp.text = textoInicial;
            // Asignamos el tamaño de fuente en puntos.
            tmp.fontSize = fontSize;
            // Asignamos el color del texto.
            tmp.color = color;
            // Asignamos la alineación (centrada o a la izquierda).
            tmp.alignment = alineacion;
            // Ponemos negrita para destacar en el HUD.
            tmp.fontStyle = FontStyles.Bold;
            // Agregamos contorno oscuro alrededor de cada letra para leer bien incluso sobre fondos claros o fuego.
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(0, 0, 0, 210);
            // Desactivamos raycastTarget para optimizar el sistema de eventos UI y no interceptar botones.
            tmp.raycastTarget = false;
            // Devolvemos el componente creado.
            return tmp;
        }

        // =========================================================================
        // MÉTODO: ConfigurarJugadorFase2(...)
        // PROPÓSITO:
        //   Cablea todos los componentes de Fase 2 en el GameObject `Jugador`:
        //   conecta los textos del HUD en `SaludJugador`, asigna la acción `Crouch`
        //   en `ControladorPrimeraPersona`, configura `InteractorJugador`, crea el
        //   modelo 3D `Extintor_EnMano` hijo de la cámara con su chorro de espuma
        //   CO2 y configura `ControladorExtintor`.
        // =========================================================================
        static void ConfigurarJugadorFase2(HUDFase2Refs hudRefs, Material matRojo, Material matNegro, Material matEspuma)
        {
            // Buscamos el GameObject del jugador en primera persona.
            GameObject jugador = GameObject.Find("Jugador");
            // Si no existe en la escena, reportamos error y salimos.
            if (jugador == null)
            {
                Debug.LogError("[FICCT] No se encontró el GameObject 'Jugador'.");
                return;
            }

            // Buscamos la cámara hija del jugador (ojos en primera persona) para emitir Raycasts y sujetar el extintor.
            Camera cam = jugador.GetComponentInChildren<Camera>();
            // Si hubiera cámara usamos su Transform; si no, usamos el Transform del jugador como respaldo.
            Transform camTransform = cam != null ? cam.transform : jugador.transform;

            // Conectar HUD de postura y alerta de humo al componente SaludJugador.
            SaludJugador salud = jugador.GetComponent<SaludJugador>();
            if (salud != null)
            {
                // Usamos SerializedObject para escribir en los campos privados [SerializeField] de SaludJugador.
                SerializedObject soSalud = new SerializedObject(salud);
                AsignarPropiedad(soSalud, "textoPostura", hudRefs.textoPostura);
                AsignarPropiedad(soSalud, "textoAlertaHumo", hudRefs.textoAlertaHumo);
                // Persistimos los cambios serializados en la escena.
                soSalud.ApplyModifiedPropertiesWithoutUndo();
            }

            // Conectar InputActionReference "Crouch" en ControladorPrimeraPersona si existe en InputSystem_Actions.
            ControladorPrimeraPersona ctrl = jugador.GetComponent<ControladorPrimeraPersona>();
            if (ctrl != null)
            {
                // Cargamos todos los sub-assets contenidos dentro del archivo `.inputactions` del nuevo Input System.
                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/InputSystem_Actions.inputactions");
                // Variable para almacenar la referencia a la acción "Crouch" si la encontramos.
                InputActionReference crouchRef = null;
                // Recorremos cada sub-asset buscando el InputActionReference cuyo nombre contenga "Crouch".
                foreach (Object obj in subAssets)
                {
                    if (obj is InputActionReference iar && iar.name.Contains("Crouch"))
                    {
                        crouchRef = iar;
                        break;
                    }
                }
                // Si la encontramos, la asignamos al campo `accionAgacharse` de ControladorPrimeraPersona.
                if (crouchRef != null)
                {
                    SerializedObject soCtrl = new SerializedObject(ctrl);
                    AsignarPropiedad(soCtrl, "accionAgacharse", crouchRef);
                    soCtrl.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Añadir (si no lo tiene) y configurar InteractorJugador (Raycast con tecla E hacia puertas, extintores, NPCs, etc.).
            InteractorJugador interactor = jugador.GetComponent<InteractorJugador>();
            if (interactor == null) interactor = jugador.AddComponent<InteractorJugador>();
            SerializedObject soInt = new SerializedObject(interactor);
            // Conectamos la cámara desde donde sale el Raycast de interacción.
            AsignarPropiedad(soInt, "camara", camTransform);
            // Conectamos el texto del prompt "[E] ..." y el texto de avisos temporales.
            AsignarPropiedad(soInt, "textoPrompt", hudRefs.textoPrompt);
            AsignarPropiedad(soInt, "textoAvisoTemporal", hudRefs.textoAviso);
            soInt.ApplyModifiedPropertiesWithoutUndo();

            // Ajustar plano cercano (nearClipPlane) para que el extintor en primera persona nunca se recorte al retraerse cerca de muros.
            if (cam != null) cam.nearClipPlane = 0.04f;

            // Crear/reemplazar el modelo 3D del Extintor en mano (emparentado a la cámara para seguir la vista en 1ra persona).
            Transform viejoExt = camTransform.Find("Extintor_EnMano");
            if (viejoExt != null) Object.DestroyImmediate(viejoExt.gameObject);

            // Creamos el nodo raíz del extintor equipado en mano (compacto dentro del radio del jugador para evitar clipping).
            GameObject extMano = new GameObject("Extintor_EnMano");
            // Lo hacemos hijo de la cámara para que se mueva al girar la cabeza (view-model).
            extMano.transform.SetParent(camTransform, false);
            // Posición compacta en la esquina inferior derecha del campo de visión (dentro del radio del CharacterController).
            extMano.transform.localPosition = new Vector3(0.24f, -0.22f, 0.34f);
            // Ligera inclinación apuntando hacia la mirilla central.
            extMano.transform.localRotation = Quaternion.Euler(8f, -12f, 0f);

            // Generamos la geometría 3D del extintor a escala compacta 0.48 para que encaje limpio sin atravesar muros.
            CrearGeometriaExtintor(extMano.transform, matRojo, matNegro, false, 0.48f);

            // Creamos el punto emisor del chorro de partículas de espuma CO2 en la punta de la boquilla.
            GameObject boquilla = new GameObject("Chorro_Espuma");
            boquilla.transform.SetParent(extMano.transform, false);
            // Ubicado delante de la boquilla del extintor en mano.
            boquilla.transform.localPosition = new Vector3(-0.04f, 0.11f, 0.14f);
            // Orientado hacia el centro de la pantalla (converge con la mirilla).
            boquilla.transform.localRotation = Quaternion.Euler(-4f, 6f, 0f);
            // Configuramos el ParticleSystem que dibuja el chorro presurizado de espuma blanca.
            ParticleSystem psEspuma = CrearParticulasEspuma(boquilla, matEspuma);

            // Añadir (o reutilizar) ControladorExtintor en el jugador y conectar sus referencias.
            ControladorExtintor ctrlExt = jugador.GetComponent<ControladorExtintor>();
            if (ctrlExt == null) ctrlExt = jugador.AddComponent<ControladorExtintor>();
            SerializedObject soExt = new SerializedObject(ctrlExt);
            // Cámara para disparar el Raycast de apagado hacia FocoIncendio.
            AsignarPropiedad(soExt, "camara", camTransform);
            // Modelo 3D que se muestra al recoger un extintor y se oculta si no está equipado.
            AsignarPropiedad(soExt, "modeloEnMano", extMano);
            // Sistema de partículas que se enciende al mantener presionado clic izquierdo.
            AsignarPropiedad(soExt, "chorroEspuma", psEspuma);
            // Texto del HUD que indica si está equipado y su porcentaje de carga restante.
            AsignarPropiedad(soExt, "textoEstadoExtintor", hudRefs.textoExtintor);
            soExt.ApplyModifiedPropertiesWithoutUndo();
        }

        // =========================================================================
        // MÉTODO: ConfigurarPuertasInteractivas(int capaInteractuable)
        // PROPÓSITO:
        //   Encuentra todas las bisagras de puertas normales (`Bisagra_Puerta`) y
        //   la puerta corta-humo (`Bisagra_PuertaCortaHumo`) en la escena, las pone
        //   en la capa `Interactuable`, agrega y configura `PuertaInteractiva`, y
        //   devuelve la referencia de la Puerta Corta-Humo para enlazarla a la Oleada 3.
        // =========================================================================
        static PuertaInteractiva ConfigurarPuertasInteractivas(int capaInteractuable)
        {
            // Guardará la referencia específica de la puerta corta-humo del Piso 2 cuando la encontremos.
            PuertaInteractiva puertaCortaHumoEncontrada = null;
            // Obtenemos todos los Transforms existentes en la escena activa.
            Transform[] todos = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);

            // Recorremos toda la jerarquía buscando los pivotes/bisagras creados en Fase 1.
            foreach (Transform t in todos)
            {
                // Verificamos si es la puerta corta-humo especial o una puerta de aula/oficina estándar.
                bool esCortaHumo = t.name == "Bisagra_PuertaCortaHumo";
                bool esPuertaNormal = t.name == "Bisagra_Puerta";
                // Si no es ninguno de los dos tipos de bisagra, saltamos al siguiente objeto.
                if (!esCortaHumo && !esPuertaNormal) continue;

                // Colocamos la bisagra en la capa Interactuable para que el Raycast de la tecla [E] la detecte.
                t.gameObject.layer = capaInteractuable;
                // Reutilizamos el componente PuertaInteractiva si ya existía, o lo añadimos si es nuevo.
                PuertaInteractiva puerta = t.GetComponent<PuertaInteractiva>();
                if (puerta == null) puerta = t.gameObject.AddComponent<PuertaInteractiva>();

                // Configuramos sus campos serializados mediante SerializedObject.
                SerializedObject so = new SerializedObject(puerta);
                // El propio transform `t` actúa como eje de rotación (bisagra) de la hoja de puerta.
                AsignarPropiedad(so, "bisagra", t);
                // Marcamos si es la puerta corta-humo (su cierre frena el avance del humo de la Oleada 3).
                so.FindProperty("esPuertaCortaHumo").boolValue = esCortaHumo;
                // Todas inician abiertas para permitir el paso inicial y retar al jugador a cerrar la corta-humo.
                so.FindProperty("abiertaAlInicio").boolValue = true;
                // Ángulo de apertura: 85° para la corta-humo y 78° para puertas de aulas.
                so.FindProperty("anguloAbierta").floatValue = esCortaHumo ? 85f : 78f;
                // Ángulo de cierre completo: 0° (alineada con el marco).
                so.FindProperty("anguloCerrada").floatValue = 0f;
                // Guardamos la configuración serializada.
                so.ApplyModifiedPropertiesWithoutUndo();

                // Si esta iteración correspondió a la puerta corta-humo, guardamos su referencia para retornarla.
                if (esCortaHumo)
                    puertaCortaHumoEncontrada = puerta;
            }

            // Devolvemos la Puerta Corta-Humo encontrada (o null si no estaba en la escena).
            return puertaCortaHumoEncontrada;
        }

        // =========================================================================
        // MÉTODO: CrearExtintorRecogible(...)
        // PROPÓSITO:
        //   Crea un extintor 3D estacionado en un piso del edificio (PB, P2 o P4)
        //   que el jugador puede recoger con la tecla [E]. Le añade geometría 3D,
        //   un BoxCollider en capa `Interactuable` y el script `ExtintorRecogible`.
        // =========================================================================
        static void CrearExtintorRecogible(string nombre, Transform padre, Vector3 pos, int capaInteractuable, Material matRojo, Material matNegro)
        {
            // Creamos el GameObject del extintor recogible.
            GameObject go = new GameObject(nombre);
            // Lo emparentamos al contenedor Extintores_Recogibles.
            go.transform.SetParent(padre, false);
            // Lo colocamos en la posición del ancla correspondiente del plano.
            go.transform.position = pos;
            // Lo ubicamos en la capa Interactuable para que el Raycast [E] lo detecte.
            go.layer = capaInteractuable;

            // Construimos su geometría 3D a escala real (1.0).
            CrearGeometriaExtintor(go.transform, matRojo, matNegro, true, 1.0f);

            // Agregamos un BoxCollider envolvente amplio para facilitar apuntar al extintor con la mirilla.
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.36f, 0f);
            col.size = new Vector3(0.45f, 0.80f, 0.45f);

            // Adjuntamos el componente de runtime ExtintorRecogible (implementa IInteractuable).
            go.AddComponent<ExtintorRecogible>();
        }

        // =========================================================================
        // MÉTODO: CrearGeometriaExtintor(...)
        // PROPÓSITO:
        //   Construye de forma procedural el modelo 3D de un extintor usando tres
        //   primitivas (cilindro rojo + cubo válvula negro + cilindro boquilla
        //   inclinado negro) escalables, reutilizado tanto en los extintores del
        //   escenario como en el extintor en primera persona del jugador.
        // =========================================================================
        static void CrearGeometriaExtintor(Transform padre, Material matRojo, Material matNegro, bool quitarCollidersHijos, float escala)
        {
            // 1. Cuerpo principal metálico rojo (cilindro vertical).
            GameObject cuerpo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cuerpo.name = "Cilindro";
            cuerpo.transform.SetParent(padre, false);
            cuerpo.transform.localPosition = new Vector3(0f, 0.28f * escala, 0f);
            cuerpo.transform.localScale = new Vector3(0.18f, 0.28f, 0.18f) * escala;
            cuerpo.GetComponent<Renderer>().sharedMaterial = matRojo;
            // Eliminamos el collider de la primitiva para no interferir con la cámara ni duplicar colisiones.
            Object.DestroyImmediate(cuerpo.GetComponent<Collider>());

            // 2. Cabezal / válvula superior negra (cubo pequeño).
            GameObject valvula = GameObject.CreatePrimitive(PrimitiveType.Cube);
            valvula.name = "Valvula";
            valvula.transform.SetParent(padre, false);
            valvula.transform.localPosition = new Vector3(0f, 0.60f * escala, 0f);
            valvula.transform.localScale = new Vector3(0.08f, 0.08f, 0.14f) * escala;
            valvula.GetComponent<Renderer>().sharedMaterial = matNegro;
            Object.DestroyImmediate(valvula.GetComponent<Collider>());

            // 3. Boquilla/manguera negra inclinada hacia adelante (cilindro rotado 78° en X).
            GameObject boquilla = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            boquilla.name = "Boquilla";
            boquilla.transform.SetParent(padre, false);
            boquilla.transform.localPosition = new Vector3(0f, 0.56f * escala, 0.14f * escala);
            boquilla.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            boquilla.transform.localScale = new Vector3(0.055f, 0.12f, 0.055f) * escala;
            boquilla.GetComponent<Renderer>().sharedMaterial = matNegro;
            Object.DestroyImmediate(boquilla.GetComponent<Collider>());
        }

        // =========================================================================
        // MÉTODO: CrearParticulasEspuma(GameObject go, Material matEspuma)
        // PROPÓSITO:
        //   Configura el ParticleSystem que simula el chorro de polvo químico /
        //   espuma CO2 al disparar el extintor en primera persona: cono estrecho,
        //   alta velocidad inicial, simulación en espacio de mundo y expansión de
        //   tamaño a lo largo de su tiempo de vida.
        // =========================================================================
        static ParticleSystem CrearParticulasEspuma(GameObject go, Material matEspuma)
        {
            // Añadimos el componente ParticleSystem al nodo de la boquilla.
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            // Configuramos el módulo Main (propiedades generales de cada partícula).
            var main = ps.main;
            // No debe disparar al iniciar la escena; solo cuando el jugador oprima el botón de disparo.
            main.playOnAwake = false;
            // Se repite en bucle mientras se mantenga presionado el gatillo.
            main.loop = true;
            // Vida corta (0.45 a 0.75s) suficiente para cubrir el alcance del extintor (~5-6 metros).
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            // Velocidad de salida presurizada (8.5 a 11.5 m/s).
            main.startSpeed = new ParticleSystem.MinMaxCurve(8.5f, 11.5f);
            // Tamaño inicial pequeño al salir de la boquilla (0.14 a 0.34m).
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            // Blanco azulado semitransparente típico de gas CO2 / espuma.
            main.startColor = new Color(0.95f, 0.97f, 1.0f, 0.80f);
            // Espacio de mundo (World) para que la estela de espuma quede flotando al mover la cámara.
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            // Módulo Emission: 90 partículas por segundo para un chorro denso y continuo.
            var emission = ps.emission;
            emission.rateOverTime = 90f;

            // Módulo Shape: cono angosto (9°) y radio de salida de 4 cm similar a una manguera real.
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 9f;
            shape.radius = 0.04f;

            // Módulo Size Over Lifetime: las partículas crecen linealmente de 0.4x a 2.2x al dispersarse en el aire.
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 2.2f));

            // Asignamos el material transparente de espuma al ParticleSystemRenderer.
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = matEspuma;

            // Detenemos el sistema por seguridad para que comience apagado.
            ps.Stop();
            // Retornamos la referencia del ParticleSystem para conectarlo a ControladorExtintor.
            return ps;
        }

        // =========================================================================
        // MÉTODO: CrearFocoIncendio(...)
        // PROPÓSITO:
        //   Crea un foco de incendio completo (`Pequeno` apagable o `Grande`
        //   inapagable) con: BoxCollider trigger (para recibir Raycast del extintor
        //   y dañar al jugador al contacto), ParticleSystem de llamas, ParticleSystem
        //   de humo ascendente, Point Light naranja parpadeante, AudioSource 3D
        //   (`Fuego.wav`) y el componente `FocoIncendio` completamente cableado.
        // =========================================================================
        static FocoIncendio CrearFocoIncendio(string nombre, Transform padre, Vector3 pos, FocoIncendio.TipoFoco tipo, Material matFuego, Material matHumo, AudioClip clipFuego)
        {
            // Creamos el GameObject raíz del foco de incendio y lo situamos en su ancla.
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = pos;

            // BoxCollider en modo Trigger: sirve tanto para detectar el Raycast del extintor como para quemar si el jugador entra al fuego.
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.9f, 0f);
            // Los focos Grandes ocupan mayor volumen (2.4 x 2.0 x 2.4m) que los Pequeños (1.5m cúbicos).
            col.size = tipo == FocoIncendio.TipoFoco.Grande ? new Vector3(2.4f, 2.0f, 2.4f) : new Vector3(1.5f, 1.5f, 1.5f);

            // --- Subsistema 1: Partículas de llamas ---
            GameObject goLlamas = new GameObject("Llamas");
            goLlamas.transform.SetParent(go.transform, false);
            ParticleSystem psLlamas = goLlamas.AddComponent<ParticleSystem>();
            var mainL = psLlamas.main;
            // Comienzan apagadas hasta que PropagadorIncendio encienda su oleada.
            mainL.playOnAwake = false;
            mainL.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
            mainL.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            // Tamaño de flamas diferenciado según si el foco es Grande o Pequeño.
            mainL.startSize = tipo == FocoIncendio.TipoFoco.Grande ? new ParticleSystem.MinMaxCurve(0.8f, 1.6f) : new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            // Color aleatorio entre amarillo dorado y rojo-naranja intenso.
            mainL.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.12f, 0.95f), new Color(1f, 0.22f, 0.04f, 0.95f));
            var emL = psLlamas.emission;
            // Mayor tasa de emisión en fuegos grandes (55/s) vs pequeños (32/s).
            emL.rateOverTime = tipo == FocoIncendio.TipoFoco.Grande ? 55f : 32f;
            var shapeL = psLlamas.shape;
            shapeL.shapeType = ParticleSystemShapeType.Cone;
            shapeL.angle = 18f;
            shapeL.radius = tipo == FocoIncendio.TipoFoco.Grande ? 0.85f : 0.42f;
            // Rotamos -90° en X para que el cono de emisión apunte verticalmente hacia arriba (+Y).
            goLlamas.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            psLlamas.GetComponent<ParticleSystemRenderer>().sharedMaterial = matFuego;

            // --- Subsistema 2: Partículas de humo ascendente propias del foco ---
            GameObject goHumo = new GameObject("Humo_Foco");
            goHumo.transform.SetParent(go.transform, false);
            // Nace a 0.9m de altura, justo encima de la base de las llamas.
            goHumo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            // Rotado -90° en X para ascender hacia el techo.
            goHumo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem psHumo = goHumo.AddComponent<ParticleSystem>();
            var mainH = psHumo.main;
            mainH.playOnAwake = false;
            mainH.startLifetime = new ParticleSystem.MinMaxCurve(2.0f, 3.2f);
            mainH.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            mainH.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.9f);
            // Humo oscuro grisáceo semitransparente.
            mainH.startColor = new Color(0.18f, 0.18f, 0.20f, 0.50f);
            var emH = psHumo.emission;
            emH.rateOverTime = tipo == FocoIncendio.TipoFoco.Grande ? 22f : 12f;
            var shapeH = psHumo.shape;
            shapeH.shapeType = ParticleSystemShapeType.Cone;
            shapeH.radius = 0.55f;
            psHumo.GetComponent<ParticleSystemRenderer>().sharedMaterial = matHumo;

            // --- Subsistema 3: Luz dinámica naranja parpadeante ---
            GameObject goLuz = new GameObject("Luz_Fuego");
            goLuz.transform.SetParent(go.transform, false);
            goLuz.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            Light luz = goLuz.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.46f, 0.12f);
            luz.intensity = 5f;
            // Mayor radio de iluminación en fuegos Grandes (13m) que en Pequeños (8m).
            luz.range = tipo == FocoIncendio.TipoFoco.Grande ? 13f : 8f;
            // Sin sombras dinámicas para mantener altos FPS incluso con varios incendios activos simultáneamente.
            luz.shadows = LightShadows.None;
            // Comienza apagada hasta que el foco se encienda.
            luz.enabled = false;

            // --- Subsistema 4: Audio 3D posicional de fuego (Fuego.wav) ---
            AudioSource audio = go.AddComponent<AudioSource>();
            audio.clip = clipFuego;
            audio.loop = true;
            audio.playOnAwake = false;
            // spatialBlend = 1f lo hace 100% 3D: suena más fuerte al acercarse al fuego y se atenúa con la distancia.
            audio.spatialBlend = 1f;
            audio.maxDistance = 18f;
            audio.volume = 0.8f;

            // --- Subsistema 5: Script de runtime FocoIncendio ---
            FocoIncendio foco = go.AddComponent<FocoIncendio>();
            SerializedObject so = new SerializedObject(foco);
            // Guardamos el enum (Pequeno o Grande) para determinar si el extintor puede apagarlo.
            so.FindProperty("tipo").enumValueIndex = (int)tipo;
            // Comienza apagado; lo encenderá PropagadorIncendio en su oleada correspondiente.
            so.FindProperty("encendidoAlInicio").boolValue = false;
            // Cableamos sus referencias internas a partículas, luz y audio.
            AsignarPropiedad(so, "llamas", psLlamas);
            AsignarPropiedad(so, "humo", psHumo);
            AsignarPropiedad(so, "luz", luz);
            AsignarPropiedad(so, "sonido", audio);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Retornamos el foco listo para ser registrado en una oleada del PropagadorIncendio.
            return foco;
        }

        // =========================================================================
        // MÉTODO: CrearZonaHumo(...)
        // PROPÓSITO:
        //   Crea un volumen de humo denso en un pasillo o hall con un BoxCollider
        //   trigger (que detecta si el jugador está dentro para aplicar daño
        //   diferencial de pie vs agachado), un ParticleSystem en forma de caja
        //   y el componente `ZonaHumo`.
        // =========================================================================
        static ZonaHumo CrearZonaHumo(string nombre, Transform padre, Vector3 pos, Vector3 tamano, Material matHumo)
        {
            // Creamos el GameObject del volumen de humo y lo colocamos en el centro del pasillo.
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = pos;

            // BoxCollider trigger del tamaño exacto del tramo de pasillo afectado por humo.
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = tamano;

            // Sistema de partículas volumétrico que llena la caja con nubes lentas de humo gris.
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            // Apagado hasta que PropagadorIncendio active esta zona.
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.0f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.0f);
            main.startColor = new Color(0.22f, 0.22f, 0.25f, 0.42f);

            // Emisión constante de 24 nubes por segundo.
            var em = ps.emission;
            em.rateOverTime = 24f;

            // Emisión distribuida en una caja proporcional al volumen del pasillo (ligeramente más baja en Y para concentrar el humo arriba).
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(tamano.x * 0.85f, tamano.y * 0.45f, tamano.z * 0.85f);

            // Asignamos el material de partículas de humo.
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = matHumo;

            // Adjuntamos ZonaHumo y conectamos su ParticleSystem, dejándola desactivada al inicio.
            ZonaHumo zh = go.AddComponent<ZonaHumo>();
            SerializedObject so = new SerializedObject(zh);
            AsignarPropiedad(so, "particulasHumo", ps);
            so.FindProperty("activaAlInicio").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Retornamos el componente ZonaHumo para registrarlo en el propagador.
            return zh;
        }

        // =========================================================================
        // MÉTODO: AsignarZonaHumoAFoco(FocoIncendio foco, ZonaHumo zona)
        // PROPÓSITO:
        //   Enlaza una `ZonaHumo` al campo `zonaHumoAsociada` de un `FocoIncendio`
        //   para que, cuando el jugador extinga ese foco pequeño, el humo asociado
        //   se despeje automáticamente como recompensa táctica.
        // =========================================================================
        static void AsignarZonaHumoAFoco(FocoIncendio foco, ZonaHumo zona)
        {
            // Abrimos el SerializedObject del foco para modificar su campo privado.
            SerializedObject so = new SerializedObject(foco);
            // Asignamos la referencia de la zona de humo asociada.
            AsignarPropiedad(so, "zonaHumoAsociada", zona);
            // Guardamos el cambio en el componente.
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =========================================================================
        // MÉTODO: ConfigurarOleadasPropagador(...)
        // PROPÓSITO:
        //   Rellena la lista serializada de 4 oleadas cronometradas en
        //   `PropagadorIncendio` (t=0s, t=12s, t=22s condicional a la Puerta
        //   Corta-Humo y t=32s en la Salida Principal), cada una con sus focos,
        //   zonas de humo y mensaje de alerta para el HUD.
        // =========================================================================
        static void ConfigurarOleadasPropagador(
            PropagadorIncendio prop,
            FocoIncendio f1a, FocoIncendio f1b, ZonaHumo h1a, ZonaHumo h1b,
            FocoIncendio f2a, FocoIncendio f2b, ZonaHumo h2,
            FocoIncendio f3, ZonaHumo h3, PuertaInteractiva puertaCortaHumo,
            FocoIncendio f4, ZonaHumo h4)
        {
            // Accedemos al arreglo/lista `oleadas` dentro de PropagadorIncendio.
            SerializedObject so = new SerializedObject(prop);
            SerializedProperty lista = so.FindProperty("oleadas");
            // Definimos exactamente 4 oleadas progresivas del incendio.
            lista.arraySize = 4;

            // Oleada 0 (t = 0s al iniciar la emergencia): dos fuegos pequeños apagables y humo inicial en PB y P2.
            ConfigurarOleada(lista.GetArrayElementAtIndex(0), "Inicio en Planta Baja y Piso 2", 0f,
                new[] { f1a, f1b }, new[] { h1a, h1b }, null,
                "¡INCENDIO DECLARADO! Usa el extintor en fuegos pequeños y agáchate [C/Ctrl] en el humo.");

            // Oleada 1 (t = 12s): dos fuegos grandes inapagables en los laboratorios del Piso 4 y humo en pasillo P4.
            ConfigurarOleada(lista.GetArrayElementAtIndex(1), "Incendio Mayor en Laboratorios (Piso 2 y Lab 41)", 12f,
                new[] { f2a, f2b }, new[] { h2 }, null,
                "¡El fuego creció en Lab. Redes y Lab. 41! Son fuegos GRANDES — evacúa hacia las salidas.");

            // Oleada 2 (t = 22s): avance hacia el Hall Este del Piso 2; ¡se cancela si puertaCortaHumo está cerrada!
            ConfigurarOleada(lista.GetArrayElementAtIndex(2), "Avance de Humo al Sector Este (Piso 2)", 22f,
                new[] { f3 }, new[] { h3 }, puertaCortaHumo,
                "¡El humo y el fuego se propagaron al pasillo Este del Piso 2!");

            // Oleada 3 (t = 32s): incendio intenso en la Salida Principal obligando a usar la Salida de Emergencia.
            ConfigurarOleada(lista.GetArrayElementAtIndex(3), "Fuego Denso en Salida Principal Oeste", 32f,
                new[] { f4 }, new[] { h4 }, null,
                "¡ALERTA! Fuego intenso bloquea la Salida Principal Oeste. Usa la Salida de Emergencia Este.");

            // Persistimos todas las oleadas en el componente PropagadorIncendio.
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =========================================================================
        // MÉTODO: ConfigurarOleada(...)
        // PROPÓSITO:
        //   Rellena los campos individuales de un elemento `OleadaIncendio` dentro
        //   del SerializedProperty del propagador: nombre, tiempo en segundos,
        //   aviso HUD, puerta corta-humo opcional, arreglo de focos y arreglo de humos.
        // =========================================================================
        static void ConfigurarOleada(SerializedProperty elem, string nombre, float seg, FocoIncendio[] focos, ZonaHumo[] humos, PuertaInteractiva puertaBloq, string aviso)
        {
            // Escribimos los metadatos escalares y la referencia opcional a la puerta que frena esta oleada.
            elem.FindPropertyRelative("nombreOleada").stringValue = nombre;
            elem.FindPropertyRelative("segundosDesdeInicio").floatValue = seg;
            elem.FindPropertyRelative("avisoHUD").stringValue = aviso;
            elem.FindPropertyRelative("puertaQueFrenaEstaOleada").objectReferenceValue = puertaBloq;

            // Copiamos el arreglo de focos a encender en esta oleada.
            SerializedProperty pFocos = elem.FindPropertyRelative("focosAEncender");
            pFocos.arraySize = focos.Length;
            for (int i = 0; i < focos.Length; i++)
                pFocos.GetArrayElementAtIndex(i).objectReferenceValue = focos[i];

            // Copiamos el arreglo de zonas de humo a activar en esta oleada.
            SerializedProperty pHumos = elem.FindPropertyRelative("zonasHumoAActivar");
            pHumos.arraySize = humos.Length;
            for (int i = 0; i < humos.Length; i++)
                pHumos.GetArrayElementAtIndex(i).objectReferenceValue = humos[i];
        }

        // =========================================================================
        // MÉTODO: ConectarAGestorEmergencia(PropagadorIncendio propagador)
        // PROPÓSITO:
        //   Registra de forma persistente `propagador.IniciarPropagacion` dentro del
        //   UnityEvent `alIniciarEmergencia` de `GestorEmergencia`, limpiando primero
        //   listeners viejos o nulos para que no haya llamadas duplicadas al re-instalar.
        // =========================================================================
        static void ConectarAGestorEmergencia(PropagadorIncendio propagador)
        {
            // Localizamos el GestorEmergencia presente en la escena.
            GestorEmergencia gestor = Object.FindFirstObjectByType<GestorEmergencia>();
            if (gestor == null) return;

            // Verificamos que la propiedad serializada `alIniciarEmergencia` exista en el componente.
            SerializedObject so = new SerializedObject(gestor);
            SerializedProperty evtProp = so.FindProperty("alIniciarEmergencia");
            if (evtProp == null) return;

            // Usar reflexión para obtener la instancia privada del UnityEvent y añadir un listener persistente limpio sin duplicados.
            var field = typeof(GestorEmergencia).GetField("alIniciarEmergencia", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null && field.GetValue(gestor) is UnityEvent ue)
            {
                // Quitar listeners previos que apunten a un PropagadorIncendio anterior o a objetos destruidos (null).
                for (int i = ue.GetPersistentEventCount() - 1; i >= 0; i--)
                {
                    if (ue.GetPersistentTarget(i) is PropagadorIncendio || ue.GetPersistentTarget(i) == null)
                        UnityEventTools.RemovePersistentListener(ue, i);
                }
                // Añadimos el listener persistente (se guarda en el archivo .unity y aparece en el Inspector).
                UnityEventTools.AddPersistentListener(ue, propagador.IniciarPropagacion);
                // Marcamos el GestorEmergencia como modificado para asegurar que Unity guarde el enlace.
                EditorUtility.SetDirty(gestor);
            }
        }

        // =========================================================================
        // MÉTODO: ObtenerOCrearMaterialSimple(...)
        // PROPÓSITO:
        //   Carga o crea un material URP Lit (con respaldo Standard) en la ruta
        //   indicada configurando su color base, suavidad (smoothness) y acabado
        //   metálico (metallic). Usado para el metal pintado del extintor.
        // =========================================================================
        static Material ObtenerOCrearMaterialSimple(string ruta, Color color, float smoothness, float metallic)
        {
            // Intentamos cargar el material si ya existe en Assets.
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            // Seleccionamos el shader URP Lit o, como respaldo, Standard.
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            // Si el archivo .mat no existe, lo creamos y registramos como asset en disco.
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            // Aplicamos el shader y las propiedades PBR solicitadas.
            mat.shader = sh;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            // Marcamos el asset como modificado para que se guarde.
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // =========================================================================
        // MÉTODO: ObtenerOCrearMaterialParticula(string ruta, Color color)
        // PROPÓSITO:
        //   Carga o crea un material transparente Unlit compatible con ParticleSystem
        //   en URP (`Universal Render Pipeline/Particles/Unlit`), configurando mezcla
        //   alfa (SrcAlpha / OneMinusSrcAlpha), sin escritura en ZBuffer y cola
        //   Transparent para espuma, humo o fuego de respaldo.
        // =========================================================================
        static Material ObtenerOCrearMaterialParticula(string ruta, Color color)
        {
            // Cargamos el material si ya existía en la ruta indicada.
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            // Buscamos el shader de partículas Unlit de URP (con respaldo Sprites/Default).
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            // Si aún no existe el archivo .mat, lo creamos en el proyecto.
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            // Configuramos el shader en modo superficie transparente (_Surface = 1).
            mat.shader = sh;
            mat.SetFloat("_Surface", 1f);
            mat.SetColor("_BaseColor", color);
            // Configuramos el blending alfa clásico para que las partículas se fundan suavemente sin bordes duros.
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            // Desactivamos escritura en profundidad (ZWrite = 0) para que las partículas traslapadas no se recorten entre sí.
            mat.SetInt("_ZWrite", 0);
            // Asignamos la cola de renderizado Transparent (3000) para dibujarse después de la geometría opaca.
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            // Marcamos el asset como modificado para persistirlo en disco.
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // =========================================================================
        // MÉTODO: BuscarPos(string nombreAncla, Vector3 respaldo)
        // PROPÓSITO:
        //   Busca un GameObject ancla creado en Fase 1 por nombre y devuelve su
        //   posición en el mundo; si no existe, devuelve el Vector3 de respaldo.
        // =========================================================================
        static Vector3 BuscarPos(string nombreAncla, Vector3 respaldo)
        {
            // Buscamos el objeto ancla en la escena.
            GameObject go = GameObject.Find(nombreAncla);
            // Devolvemos su posición exacta si existe, o el respaldo si no se encontró.
            return go != null ? go.transform.position : respaldo;
        }

        // =========================================================================
        // MÉTODO: AsignarPropiedad(SerializedObject so, string nombre, Object valor)
        // PROPÓSITO:
        //   Atajo seguro para asignar referencias de objetos de Unity a un campo
        //   serializado (`SerializedProperty`) solo si la propiedad existe, evitando
        //   NullReferenceException si algún nombre de campo cambiara.
        // =========================================================================
        static void AsignarPropiedad(SerializedObject so, string nombre, Object valor)
        {
            // Buscamos la propiedad serializada por nombre exacto del campo C#.
            SerializedProperty prop = so.FindProperty(nombre);
            // Si existe, asignamos la referencia del objeto.
            if (prop != null) prop.objectReferenceValue = valor;
        }
    }
}
