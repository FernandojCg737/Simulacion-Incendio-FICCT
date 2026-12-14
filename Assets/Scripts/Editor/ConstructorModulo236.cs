/*
 * =================================================================================================
 * GUÍA DIDÁCTICA PARA ESTUDIO Y DEFENSA ORAL — ConstructorModulo236.cs
 * =================================================================================================
 *
 * 1. ¿QUÉ HACE ESTE SCRIPT?
 *    Es una herramienta de generación procedimental exclusiva del Editor de Unity (carpeta Editor)
 *    que construye automáticamente, con un solo clic desde el menú superior:
 *        FICCT > 1. Construir Escenario Modulo 236
 *    una réplica arquitectónica 3D a escala 1:1 del Módulo 236 de la FICCT (UAGRM, Santa Cruz),
 *    partiendo de una escena base ("Escenario.unity") y guardando el resultado en
 *    "Modulo236_FICCT.unity". Genera toda la geometría usando primitivas de Unity (cubos,
 *    cilindros, esferas), materiales URP persistentes, iluminación normal/emergencia, letreros 3D,
 *    anclas para la simulación de incendio y el NavMesh navegable de múltiples pisos.
 *
 * 2. MAPEO DE PLANOS SVG 2D AL ESPACIO 3D DE UNITY (SvgX y SvgZ):
 *    Los planos arquitectónicos de referencia fueron trazados en un lienzo SVG 2D de 1120x560 px,
 *    donde el área útil del edificio ocupa X en [45..1075] (1030 px) e Y en [45..515] (470 px).
 *    En Unity, el bloque principal mide 52 metros de largo (eje X: de -26 m a +26 m) por 20 metros
 *    de ancho (eje Z: de -10 m a +10 m).
 *      - SvgX(sx) = -26 + (sx - 45) * (52 / 1030)
 *        Transforma linealmente la coordenada horizontal del plano SVG al eje X del mundo 3D:
 *        sx = 45 -> X = -26 m (extremo fondo: Baños y Salida de Emergencia).
 *        sx = 1075 -> X = +26 m (extremo frente: Entrada Principal y Auditorio).
 *      - SvgZ(sy) = +10 - (sy - 45) * (20 / 470)
 *        Transforma e INVIERTE el eje vertical del SVG (que en 2D crece hacia abajo) al eje Z 3D:
 *        sy = 45 -> Z = +10 m (lado DERECHO al entrar: Parqueo, Galería Abierta y 2 Ascensores).
 *        sy = 515 -> Z = -10 m (lado IZQUIERDO al entrar: Cancha y Torre de Escaleras).
 *    El eje Y de Unity representa la altura en metros: cada nivel suma AlturaPiso = 3.6 m
 *    (PB = 0.0 m, Piso 1 = 3.6 m, Piso 2 = 7.2 m, Piso 3 = 10.8 m, Piso 4 = 14.4 m; techo = 18.0 m).
 *
 * 3. CONSTRUCCIÓN DE LOS 5 NIVELES:
 *    - Planta Baja (Piso 0): losa completa de 52x20 m, fachada lado Parqueo completamente abierta
 *      con columnas (galería real), entrada principal abierta, salida de emergencia trasera,
 *      ambientes administrativos y estudiantiles (Oficina, Sala de Profesores, Guardia, Cajas,
 *      C.I. Sistemas, Biblioteca, C.I. Redes, C.I. Informática, Kiosco, Sala Descanso y Baños).
 *    - Pisos Superiores (1 a 4): losas divididas en 3 bloques para dejar abierto el hueco vertical
 *      de la escalera; aulas pares e impares (y Laboratorios 41-48 en Piso 4); Espacios Comunes en
 *      Pisos 1 y 2; Puerta Corta-Humo en el pasillo del Piso 2; Ala Derecha única por nivel
 *      (P1: CPD/Admin/Balcón; P2: Direcciones de Carrera + Escalera Caracol; P3: Decanato y
 *      Vicedecanato; P4: Gran Auditorio FICCT y Terraza/Balcón).
 *
 * 4. ESCALERAS CON RAMPA NAVMESH (SWITCHBACK):
 *    La gran escalera principal se aloja en una torre gris sobresaliente hacia la Cancha (-Z),
 *    conectando de forma idéntica todos los niveles desde Planta Baja hasta Piso 4. Cada nivel
 *    tiene un diseño "switchback" (ida y vuelta en U): Tramo 1 sube a un descanso intermedio y
 *    Tramo 2 regresa al nivel superior.
 *    CLAVE TÉCNICA PARA DEFENSA: En lugar de hacer que el jugador y los agentes IA tropiecen con
 *    colisionadores individuales de cada peldaño, cada tramo genera UNA RAMPA INVISIBLE con
 *    BoxCollider (se destruyen su MeshRenderer y MeshFilter) inclinada a ~21.4 grados, mientras que
 *    los 10 peldaños visibles se crean SIN colisionador. Así el CharacterController sube suave y
 *    Unity puede hornear un NavMesh continuo de piso a piso sin cortes.
 *
 * 5. ASCENSORES EMBEBIDOS:
 *    Los 2 ascensores están embebidos 100% dentro de la planta del edificio en el lado Parqueo (+Z),
 *    sin sobresalir hacia la fachada exterior (solo sobresale su caseta técnica sobre el techo).
 *    En los 5 niveles muestran muros gris carbón, doble juego de puertas metálicas crema, la placa
 *    azul oficial de número de piso y el aviso preventivo "NO USE EL ASCENSOR EN INCENDIO".
 *
 * 6. HORNEADO Y PERSISTENCIA DEL NAVMESH:
 *    Al finalizar la construcción, se añade un componente NavMeshSurface a la raíz del edificio,
 *    configurado con CollectObjects.Children y NavMeshCollectGeometry.PhysicsColliders sobre las
 *    capas "Default" y "Escenario" (las hojas de puerta llevan NavMeshModifier.ignoreFromBuild=true
 *    para que los agentes atraviesen los vanos). Tras llamar a BuildNavMesh(), el NavMeshData
 *    resultante se guarda como un archivo .asset en disco mediante AssetDatabase.CreateAsset para
 *    que permanezca horneado al abrir o compilar el proyecto.
 * =================================================================================================
 */

// Colecciones genéricas como List<T> para almacenar listas de luces y escenas
using System.Collections.Generic;
// Operaciones de sistema de archivos como File.Exists para comprobar la escena base
using System.IO;
// TextMeshPro para generar letreros 3D nítidos en aulas, salidas, pórtico y señalización
using TMPro;
// Componente NavMeshSurface y NavMeshModifier del paquete AI Navigation de Unity
using Unity.AI.Navigation;
// API del Editor de Unity (MenuItem, AssetDatabase, SerializedObject, EditorUtility)
using UnityEditor;
// Administración de escenas en tiempo de edición (abrir, guardar, marcar escena modificada)
using UnityEditor.SceneManagement;
// Motor base de Unity (GameObject, Transform, Vector3, Quaternion, Material, Light, Colliders)
using UnityEngine;
// Utilidades de navegación IA en tiempo de ejecución y triangulación del NavMesh
using UnityEngine.AI;
// Estructura Scene para referenciar la escena activa
using UnityEngine.SceneManagement;

namespace FICCT.EditorTools
{
    /// <summary>
    /// Réplica arquitectónica fiel 1:1 del Módulo 236 (FICCT - UAGRM, Santa Cruz) basada en:
    /// - Los 5 planos 2D exactos (Planta Baja, Piso 1, Piso 2, Piso 3 y Piso 4)
    /// - La maqueta física 3D y fotografías reales del campus (cancha de fútbol con malla,
    ///   torre de 2 ascensores sobresaliente, plaza/parqueo de adoquines terracota y pasillos techados).
    ///
    /// Sistema de coordenadas (mapeo directo desde los planos SVG 1120x560 rotados hacia Entrada Principal):
    ///   - X: -26m (extremo fondo / Baños y Salida de Emergencia) a +26m (extremo frente / Entrada Principal)
    ///   - Z: -10m (borde inferior SVG = lado IZQUIERDO al entrar: Cancha, torre sobresaliente de Escaleras, Oficina, Biblioteca, C.I. Sistemas/Info, Aulas pares)
    ///        a +10m (borde superior SVG = lado DERECHO al entrar: Parqueo, galería abierta con columnas, Bancas, 2 Ascensores embebidos, Pasillo Continuo, Cajas, C.I. Redes, Kiosco, Aulas impares)
    ///   - Y: 0.0 (Planta Baja), 3.6 (Piso 1), 7.2 (Piso 2), 10.8 (Piso 3), 14.4 (Piso 4)
    /// Menú en Unity: FICCT > 1. Construir Escenario Modulo 236
    /// </summary>
    public static class ConstructorModulo236
    {
        // Rutas de trabajo dentro del proyecto Unity para escenas y materiales generados
        const string RutaEscenaBase = "Assets/Scenes/Escenario.unity";
        const string RutaEscenaModulo = "Assets/Scenes/Modulo236_FICCT.unity";
        const string CarpetaMateriales = "Assets/Materiales/FICCT";

        // Parámetros arquitectónicos globales del edificio (en metros)
        const int CantidadPisos = 5;        // 0=PB, 1=Piso 1, 2=Piso 2, 3=Piso 3, 4=Piso 4
        const float AlturaPiso = 3.6f;      // Altura libre + losa de cada nivel (5 pisos * 3.6 m = 18.0 m)
        const float GrosorLosa = 0.22f;     // Espesor de las losas horizontales de piso y techo
        const float GrosorPared = 0.22f;    // Espesor estándar de los muros estructurales y divisorios
        const float AnchoPuerta = 1.65f;    // Ancho estándar del vano de puerta de aulas y oficinas
        const float AltoPuerta = 2.35f;     // Altura libre del vano de puerta (por debajo del dintel)

        // Límites del bloque principal (52m x 20m) mapeados desde SVG [45..1075] x [45..515]
        // Al mirar de frente a la Entrada Principal (+X -> -X):
        //   -Z = IZQUIERDA (Cancha de Fútbol + Torre sobresaliente de ESCALERAS + Oficina + Sala Prof. + Guardia + Biblioteca + Decanato + Aulas pares / Labs 42,44,46,48)
        //   +Z = DERECHA   (Parqueo Adoquines + Galería abierta sin muros + Bancas + 2 ASCENSORES embebidos + Pasillo Continuo + Cajas + C.I. Redes + Kiosco + Vicedecanato + Aulas impares / Labs 41,43,45,47)
        const float XMin = -26.0f;          // svgX = 45 (extremo fondo: Baños / Salida Emergencia)
        const float XMax = 26.0f;           // svgX = 1075 (extremo frente: Entrada Principal / Auditorio)
        const float ZCancha = -10.0f;       // svgY = 515 (lado IZQUIERDO: Cancha / Torre Escaleras)
        const float ZParqueo = 10.0f;       // svgY = 45  (lado DERECHO: Parqueo / Galería Abierta / 2 Ascensores embebidos)

        /// <summary>
        /// Convierte una coordenada horizontal X del plano SVG 2D (rango [45..1075], ancho 1030 px)
        /// a su coordenada equivalente en metros sobre el eje X de Unity (rango [-26..+26], largo 52 m).
        /// Utiliza una regla de tres / interpolación lineal directa.
        /// </summary>
        // SvgX -> UnityX: x = -26 + (svgX - 45) * (52 / 1030)
        static float SvgX(float sx) => -26.0f + (sx - 45.0f) * (52.0f / 1030.0f);

        /// <summary>
        /// Convierte una coordenada vertical Y del plano SVG 2D (rango [45..515], alto 470 px)
        /// a su coordenada equivalente en metros sobre el eje Z de Unity (rango [+10..-10], ancho 20 m).
        /// Lleva signo negativo porque en gráficos 2D/SVG el eje Y crece hacia abajo, mientras que en
        /// nuestra orientación 3D el borde superior del plano (sy=45) corresponde al Parqueo (+10 m).
        /// </summary>
        // SvgY -> UnityZ: z = +10 - (svgY - 45) * (20 / 470)  (svgY=45 -> +10 Parqueo/Derecha; svgY=515 -> -10 Cancha/Izquierda)
        static float SvgZ(float sy) => 10.0f - (sy - 45.0f) * (20.0f / 470.0f);

        // Índices numéricos de capas (Layers) de Unity para separar arquitectura fija de elementos interactuables
        static int capaEscenario;
        static int capaInteractuable;

        // Paleta de materiales URP fieles a las fotos reales y maqueta (se cargan o crean como assets .mat)
        static Material matConcretoBlanco;
        static Material matParedInterior;
        static Material matGrisOscuro;
        static Material matZocalo;
        static Material matAscensorPuerta;
        static Material matTechoRojo;
        static Material matTechoMetal;
        static Material matPisoInterior;
        static Material matAdoquin;
        static Material matAcera;
        static Material matAsfalto;
        static Material matAmarilloVial;
        static Material matEscalera;
        static Material matMetalOscuro;
        static Material matAluminio;
        static Material matPuertaMadera;
        static Material matPuertaEmergencia;
        static Material matPuertaCortaHumo;
        static Material matPizarra;
        static Material matPupitre;
        static Material matMonitor;
        static Material matCortinaRoja;
        static Material matVerdeLima;
        static Material matCelesteAcento;
        static Material matTuboLED;
        static Material matCesped;
        static Material matCanchaSintetico;
        static Material matArbusto;
        static Material matTronco;
        static Material matPuntoEncuentro;
        static Material matVidrio;
        static Material matMallaCancha;
        static Material matLetreroEmergencia;
        static Material matAzulFICCT;
        static Material matBanderaVerde;
        static Material matBanderaRojo;
        static Material matBanderaAmarillo;
        static Material matBlancoPuro;
        static Material matBanoHombres;
        static Material matBanoMujeres;

        /// <summary>
        /// Punto de entrada principal del generador, expuesto en la barra de menú de Unity.
        /// Orquesta las 10 fases de construcción del Módulo 236: prepara materiales, duplica la escena
        /// base, construye el campus, los 5 pisos, los 2 ascensores, las escaleras, las fachadas, el
        /// techo, las anclas de simulación, ajusta el jugador y las luces de emergencia, hornea el
        /// NavMesh multi-piso y finalmente guarda la escena y la registra en Build Settings.
        /// </summary>
        [MenuItem("FICCT/1. Construir Escenario Modulo 236")]
        public static void ConstruirEscenario()
        {
            // Resuelve los índices de las capas personalizadas; si no existen (< 0), usa Default (0)
            capaEscenario = LayerMask.NameToLayer("Escenario");
            if (capaEscenario < 0) capaEscenario = 0;
            capaInteractuable = LayerMask.NameToLayer("Interactuable");
            if (capaInteractuable < 0) capaInteractuable = 0;

            // Crea o actualiza todos los archivos .mat en Assets/Materiales/FICCT usando URP/Lit
            PrepararMateriales();

            // Verifica que exista la escena base (que contiene al Jugador, cámara, managers y sistemas)
            if (!File.Exists(RutaEscenaBase))
            {
                Debug.LogError($"No se encontró la escena base en {RutaEscenaBase}");
                return;
            }

            // Abre la escena base, la guarda como copia en Modulo236_FICCT.unity y vuelve a abrir esa copia
            // para no sobreescribir ni dañar la escena base original
            Scene escena = EditorSceneManager.OpenScene(RutaEscenaBase, OpenSceneMode.Single);
            EditorSceneManager.SaveScene(escena, RutaEscenaModulo);
            escena = EditorSceneManager.OpenScene(RutaEscenaModulo, OpenSceneMode.Single);

            // Limpia cualquier generación previa del edificio o navegación para reconstruir en limpio
            EliminarSiExiste("Edificio");
            EliminarSiExiste("Modulo236_FICCT");
            EliminarSiExiste("Navegacion");

            // Crea el GameObject raíz que agrupará toda la jerarquía 3D del campus y del Módulo 236
            GameObject raiz = new GameObject("Modulo236_FICCT");
            raiz.layer = capaEscenario;

            // Listas acumuladoras de luces para conectar luego el sistema de alarma y apagón
            var lucesNormales = new List<Light>();
            var lucesEmergencia = new List<Light>();
            // Contenedor jerárquico donde se guardarán todos los waypoints y anclas de la simulación
            var waypointsParent = CrearContenedor("Puntos_Referencia", raiz.transform);

            // 1. Entorno real del campus: Plaza/Parqueo de Adoquines (Sur), Pasillos Techados, Cancha de Fútbol con Malla (Norte), Calle y Perímetro
            ConstruirCampusYAlrededores(raiz.transform, waypointsParent.transform);

            // 2. Los 5 niveles exactos según los planos 2D (PB, Piso 1, Piso 2, Piso 3, Piso 4)
            ConstruirPlantaBaja(raiz.transform, lucesNormales, lucesEmergencia, waypointsParent.transform);
            // Bucle que genera los 4 niveles superiores (piso = 1, 2, 3 y 4) elevando su altura Y en múltiplos de 3.6 m
            for (int piso = 1; piso < CantidadPisos; piso++)
            {
                ConstruirPisoSuperior(piso, raiz.transform, lucesNormales, lucesEmergencia, waypointsParent.transform);
            }

            // 3. Torre de 2 Ascensores gris carbón embebida lado Parqueo + caseta técnica + letreros PISO #X
            ConstruirTorreDosAscensores(raiz.transform);

            // 4. Escaleras reales según planos: Gran Escalera Switchback en torre sobresaliente (PB -> P4) con rampas NavMesh
            ConstruirEscalerasReales(raiz.transform, lucesNormales, lucesEmergencia);

            // 5. Fachada exterior fiel a la maqueta y fotos reales (retícula blanca, marco gris "236", pórtico doble altura + celosías + banderas + aires split)
            ConstruirFachadasReales(raiz.transform);

            // 6. Techo real de calamina roja (dos aguas + losa interior + caseta tanque de agua)
            ConstruirTechoReal(raiz.transform);

            // 7. Anclas exactas para Fases 2, 3 y 4 (fuegos, extintores, puerta corta-humo, pulsadores, rescates y bloqueo)
            CrearAnclasSimulacion(waypointsParent.transform);

            // 8. Reubicar Jugador en la entrada principal mirando el pórtico y el Módulo 236, y ajustar límites del mapa
            ConfigurarJugadorYLimites();

            // 9. Conectar luces de emergencia base, fuego inicial y evacuados base
            ConfigurarEmergenciaBase(lucesEmergencia);

            // 10. Hornear y persistir NavMesh multi-piso en disco
            HornearNavMesh(raiz);

            // Agrega la escena generada como primera escena de Build Settings y persiste escena y assets
            RegistrarEnBuildSettings(RutaEscenaModulo);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena, RutaEscenaModulo);
            AssetDatabase.SaveAssets();

            // Confirma en la consola de Unity que todo el proceso terminó correctamente
            Debug.Log("[FICCT] Réplica exacta 1:1 del Módulo 236 (5 planos 2D + maqueta + cancha + 2 ascensores + Auditorio P4 + Labs 41-48 + NavMesh) guardada en " + RutaEscenaModulo);
        }

        // =========================================================================
        // MATERIALES URP
        // =========================================================================
        /// <summary>
        /// Crea las carpetas de destino en el proyecto si no existen y genera (o reutiliza) los 40
        /// materiales PBR de la paleta arquitectónica del Módulo 236 usando el shader URP/Lit.
        /// Esto incluye concretos, cerámica, metales, madera, emisivos (LED/monitores/letreros)
        /// y materiales transparentes (vidrio y malla de cancha).
        /// </summary>
        static void PrepararMateriales()
        {
            // Garantiza que existan las carpetas Assets/Materiales y Assets/Materiales/FICCT en el AssetDatabase
            if (!AssetDatabase.IsValidFolder("Assets/Materiales"))
                AssetDatabase.CreateFolder("Assets", "Materiales");
            if (!AssetDatabase.IsValidFolder(CarpetaMateriales))
                AssetDatabase.CreateFolder("Assets/Materiales", "FICCT");

            // Busca el shader estándar de URP; si el proyecto no usara URP, recurre a Standard como respaldo
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Concretos, revoques interiores, estructura gris oscuro, zócalos y acabados de ascensor/techo
            matConcretoBlanco = ObtenerOCrearMaterial("Mat_M236_ConcretoBlanco", urpLit, new Color(0.92f, 0.92f, 0.91f), 0.12f);
            matParedInterior = ObtenerOCrearMaterial("Mat_M236_ParedInterior", urpLit, new Color(0.97f, 0.97f, 0.96f), 0.10f);
            matGrisOscuro = ObtenerOCrearMaterial("Mat_M236_GrisOscuro", urpLit, new Color(0.36f, 0.39f, 0.42f), 0.18f);
            matZocalo = ObtenerOCrearMaterial("Mat_M236_ZocaloGris", urpLit, new Color(0.24f, 0.26f, 0.29f), 0.22f);
            matAscensorPuerta = ObtenerOCrearMaterial("Mat_M236_AscensorCrema", urpLit, new Color(0.86f, 0.87f, 0.84f), 0.50f, 0.35f);
            matTechoRojo = ObtenerOCrearMaterial("Mat_M236_TechoCalaminaRoja", urpLit, new Color(0.66f, 0.22f, 0.18f), 0.35f, 0.25f);
            matTechoMetal = ObtenerOCrearMaterial("Mat_M236_TechoPasillo", urpLit, new Color(0.78f, 0.82f, 0.86f), 0.50f, 0.55f);
            // Pisos y pavimentos: cerámica interior brillante, adoquín terracota, acera, asfalto y señal vial
            matPisoInterior = ObtenerOCrearMaterial("Mat_M236_CeramicaInterior", urpLit, new Color(0.84f, 0.84f, 0.82f), 0.48f);
            matAdoquin = ObtenerOCrearMaterial("Mat_M236_AdoquinTerracota", urpLit, new Color(0.67f, 0.44f, 0.36f), 0.12f);
            matAcera = ObtenerOCrearMaterial("Mat_M236_AceraConcreto", urpLit, new Color(0.75f, 0.75f, 0.74f), 0.12f);
            matAsfalto = ObtenerOCrearMaterial("Mat_M236_Asfalto", urpLit, new Color(0.24f, 0.25f, 0.27f), 0.10f);
            matAmarilloVial = ObtenerOCrearMaterial("Mat_M236_AmarilloVial", urpLit, new Color(0.92f, 0.76f, 0.12f), 0.20f);
            // Escaleras, herrería metálica, aluminio de ventanas y puertas (madera, emergencia y corta-humo)
            matEscalera = ObtenerOCrearMaterial("Mat_M236_Escalera", urpLit, new Color(0.68f, 0.69f, 0.70f), 0.20f);
            matMetalOscuro = ObtenerOCrearMaterial("Mat_M236_MetalOscuro", urpLit, new Color(0.20f, 0.21f, 0.23f), 0.55f, 0.70f);
            matAluminio = ObtenerOCrearMaterial("Mat_M236_Aluminio", urpLit, new Color(0.78f, 0.81f, 0.84f), 0.75f, 0.80f);
            matPuertaMadera = ObtenerOCrearMaterial("Mat_M236_PuertaMadera", urpLit, new Color(0.50f, 0.30f, 0.16f), 0.30f);
            matPuertaEmergencia = ObtenerOCrearMaterial("Mat_M236_PuertaEmergencia", urpLit, new Color(0.76f, 0.14f, 0.14f), 0.35f);
            matPuertaCortaHumo = ObtenerOCrearMaterial("Mat_M236_PuertaCortaHumo", urpLit, new Color(0.38f, 0.42f, 0.46f), 0.45f, 0.40f);
            // Mobiliario, equipos y acentos visuales (monitores y tubos LED llevan emisión para brillar en oscuridad)
            matPizarra = ObtenerOCrearMaterial("Mat_M236_Pizarra", urpLit, new Color(0.97f, 0.98f, 0.99f), 0.65f);
            matPupitre = ObtenerOCrearMaterial("Mat_M236_Pupitre", urpLit, new Color(0.68f, 0.50f, 0.32f), 0.25f);
            matMonitor = ObtenerOCrearMaterial("Mat_M236_Monitor", urpLit, new Color(0.08f, 0.16f, 0.26f), 0.70f, 0.20f, new Color(0.10f, 0.32f, 0.58f));
            matCortinaRoja = ObtenerOCrearMaterial("Mat_M236_CortinaAuditorio", urpLit, new Color(0.58f, 0.08f, 0.11f), 0.15f);
            matVerdeLima = ObtenerOCrearMaterial("Mat_M236_AcentoVerdeLima", urpLit, new Color(0.42f, 0.78f, 0.20f), 0.20f);
            matCelesteAcento = ObtenerOCrearMaterial("Mat_M236_AcentoCeleste", urpLit, new Color(0.32f, 0.64f, 0.86f), 0.20f);
            matTuboLED = ObtenerOCrearMaterial("Mat_M236_TuboLED", urpLit, Color.white, 0.5f, 0f, new Color(1.35f, 1.40f, 1.45f));
            // Vegetación, áreas deportivas y señalización de seguridad (Punto de Encuentro y Salidas con emisión verde)
            matCesped = ObtenerOCrearMaterial("Mat_M236_Cesped", urpLit, new Color(0.24f, 0.48f, 0.22f), 0.05f);
            matCanchaSintetico = ObtenerOCrearMaterial("Mat_M236_CanchaSintetico", urpLit, new Color(0.15f, 0.42f, 0.24f), 0.08f);
            matArbusto = ObtenerOCrearMaterial("Mat_M236_Arbusto", urpLit, new Color(0.15f, 0.38f, 0.16f), 0.08f);
            matTronco = ObtenerOCrearMaterial("Mat_M236_Tronco", urpLit, new Color(0.38f, 0.26f, 0.17f), 0.10f);
            matPuntoEncuentro = ObtenerOCrearMaterial("Mat_M236_PuntoEncuentro", urpLit, new Color(0.12f, 0.62f, 0.34f), 0.20f, 0f, new Color(0.04f, 0.20f, 0.09f));
            matLetreroEmergencia = ObtenerOCrearMaterial("Mat_M236_LetreroEmergencia", urpLit, new Color(0.10f, 0.75f, 0.30f), 0.30f, 0f, new Color(0.12f, 0.90f, 0.35f));
            // Identidad institucional, banderas (Santa Cruz y Bolivia) y colores distintivos de baños
            matAzulFICCT = ObtenerOCrearMaterial("Mat_M236_AzulFICCT", urpLit, new Color(0.08f, 0.20f, 0.44f), 0.35f);
            matBanderaVerde = ObtenerOCrearMaterial("Mat_M236_BanderaVerde", urpLit, new Color(0.06f, 0.52f, 0.24f), 0.10f);
            matBanderaRojo = ObtenerOCrearMaterial("Mat_M236_BanderaRojo", urpLit, new Color(0.78f, 0.12f, 0.14f), 0.10f);
            matBanderaAmarillo = ObtenerOCrearMaterial("Mat_M236_BanderaAmarillo", urpLit, new Color(0.95f, 0.80f, 0.10f), 0.10f);
            matBlancoPuro = ObtenerOCrearMaterial("Mat_M236_BlancoPuro", urpLit, new Color(0.98f, 0.98f, 0.98f), 0.20f);
            matBanoHombres = ObtenerOCrearMaterial("Mat_M236_BanoHombres", urpLit, new Color(0.68f, 0.82f, 0.95f), 0.30f);
            matBanoMujeres = ObtenerOCrearMaterial("Mat_M236_BanoMujeres", urpLit, new Color(0.94f, 0.74f, 0.82f), 0.30f);
            // Materiales semitransparentes (alpha blending) para ventanales y malla de la cancha
            matVidrio = ObtenerOCrearMaterialTransparente("Mat_M236_Vidrio", urpLit, new Color(0.55f, 0.76f, 0.88f, 0.34f));
            matMallaCancha = ObtenerOCrearMaterialTransparente("Mat_M236_MallaCancha", urpLit, new Color(0.82f, 0.86f, 0.88f, 0.26f));
        }

        /// <summary>
        /// Carga un material opaco existente desde disco o lo crea como nuevo asset .mat en CarpetaMateriales.
        /// Configura propiedades PBR de URP (_BaseColor, _Smoothness, _Metallic) y opcionalmente activa
        /// auto-iluminación (_EMISSION) para letreros, pantallas o tubos LED.
        /// </summary>
        static Material ObtenerOCrearMaterial(string nombre, Shader shader, Color color, float smoothness, float metallic = 0f, Color? emision = null)
        {
            // Construye la ruta completa del asset .mat e intenta cargarlo si ya existe
            string ruta = $"{CarpetaMateriales}/{nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null)
            {
                // Si no existe, instancia el Material y lo persiste inmediatamente como archivo .mat
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            // Asigna shader y parámetros PBR de superficie en URP
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (emision.HasValue)
            {
                // Activa la keyword de emisión en el shader para que el color emisivo sea renderizado
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emision.Value);
            }
            // Marca el asset como modificado para que AssetDatabase.SaveAssets() escriba los cambios en disco
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Variante de ObtenerOCrearMaterial configurada para renderizado transparente en URP/Lit
        /// (vidrios de ventanas y malla perimetral de la cancha). Activa Alpha Blending, deshabilita
        /// la escritura al Z-Buffer (_ZWrite = 0) y coloca el material en la cola RenderQueue.Transparent.
        /// </summary>
        static Material ObtenerOCrearMaterialTransparente(string nombre, Shader shader, Color color)
        {
            // Carga o crea el asset .mat en disco
            string ruta = $"{CarpetaMateriales}/{nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            // Configura el shader URP en modo Surface = Transparent (1) y mezcla Alpha estándar
            mat.shader = shader;
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            // Desactiva ZWrite para que se vean los objetos detrás del vidrio sin oclusión incorrecta
            mat.SetInt("_ZWrite", 0);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.75f);
            // Ubica el material en la cola Transparent (se dibuja después de los objetos opacos)
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // =========================================================================
        // 1. CAMPUS REAL: PLAZA ADOQUINES (+Z DERECHA), PASILLOS TECHADOS, CANCHA (-Z IZQUIERDA) Y ENTRADA (+X)
        // =========================================================================
        /// <summary>
        /// Construye todo el entorno exterior del campus universitario que rodea al Módulo 236:
        /// terreno de césped, plaza de adoquines terracota, parqueo con líneas diagonales y autos,
        /// barrera vehicular, calles asfaltadas, pasillos techados, Punto de Encuentro con collider
        /// trigger, jardineras de entrada, cancha sintética, bancas, árboles y cerco perimetral.
        /// </summary>
        static void ConstruirCampusYAlrededores(Transform raiz, Transform waypointsParent)
        {
            // Contenedor padre para agrupar todos los elementos exteriores del campus
            GameObject cont = CrearContenedor("Campus_y_Alrededores", raiz);

            // Terreno base de césped (110 m x 84 m) por debajo de todo el campus; lleva collider para caminar y NavMesh
            CrearCaja("Terreno_Cesped", cont.transform, new Vector3(0f, -0.22f, -2.0f), new Vector3(110f, 0.24f, 84f), matCesped, true);

            // Gran Explanada / Plaza de Adoquines Terracota rodeando el edificio (tope en y=-0.04 para NO generar Z-fighting con Losa_PB en y=0.00!)
            CrearCaja("Plaza_Adoquines_General", cont.transform, new Vector3(2.0f, -0.08f, 5.0f), new Vector3(74f, 0.08f, 44f), matAdoquin, true);

            // Acera / galería frontal junto a las columnas de Planta Baja (lado Parqueo +Z, Z [10.0..12.2] al ras con Losa_PB en y=0.00 sin solaparse)
            CrearCaja("Piso_Galeria_Parqueo_PB", cont.transform, new Vector3(0f, -0.04f, 11.1f), new Vector3(52.0f, 0.08f, 2.2f), matPisoInterior, true);

            // Líneas amarillas diagonales de parqueo (como en la maqueta) + autos estacionados en el lado Parqueo (+Z)
            // Recorre desde X=-22 m hasta X=+20 m cada 4.2 m creando las marcas viales sin collider
            for (float x = -22f; x <= 20f; x += 4.2f)
            {
                if (x > -2f && x < 12f) continue; // Dejar despejada la zona del Punto de Encuentro!
                GameObject lin = CrearCaja($"LineaParqueo_{x:F0}", cont.transform, new Vector3(x, -0.03f, 14.2f), new Vector3(0.12f, 0.02f, 3.2f), matAmarilloVial, false);
                // Rota cada línea -22 grados en Y para darle el ángulo diagonal característico del parqueo
                lin.transform.localRotation = Quaternion.Euler(0f, -22f, 0f);
            }
            // Coloca 3 autos decorativos con collider (obstáculos físicos) alineados con el ángulo del parqueo (-22°)
            CrearAutoSimple("Auto_Estacionado_1", cont.transform, new Vector3(-16.0f, -0.04f, 15.5f), matMetalOscuro, -22f);
            CrearAutoSimple("Auto_Estacionado_2", cont.transform, new Vector3(-8.0f, -0.04f, 15.5f), matBlancoPuro, -22f);
            CrearAutoSimple("Auto_Estacionado_3", cont.transform, new Vector3(16.0f, -0.04f, 15.5f), matGrisOscuro, -22f);

            // Barrera vehicular rojiblanca al borde del parqueo (+Z)
            ConstruirBarreraParqueo(cont.transform, new Vector3(14.0f, -0.04f, 21.5f));

            // Calle asfaltada perimetral lado Parqueo (+Z) y frente de Entrada (+X) (leve desfase en Y: -0.09 vs -0.095 para evitar Z-fighting en el cruce)
            CrearCaja("Calle_Asfalto_Parqueo", cont.transform, new Vector3(2.0f, -0.09f, 29.0f), new Vector3(84f, 0.08f, 7.5f), matAsfalto, false);
            CrearCaja("Calle_Asfalto_Este", cont.transform, new Vector3(40.5f, -0.095f, 4.0f), new Vector3(7.5f, 0.08f, 56f), matAsfalto, false);

            // PASILLOS TECHADOS DE CALAMINA METÁLICA paralelos al borde del parqueo (+Z)
            ConstruirPasilloTechado(cont.transform, "PasilloTechado_Parqueo_Oeste", new Vector3(-14.0f, -0.04f, 23.5f), 22f, true);
            ConstruirPasilloTechado(cont.transform, "PasilloTechado_Parqueo_Este", new Vector3(14.5f, -0.04f, 23.5f), 17f, true);

            // ZONA SEGURA / PUNTO DE ENCUENTRO en la Plaza de Adoquines (+Z, lado DERECHO del ingreso frente a la Biblioteca!)
            Vector3 posPE = new Vector3(4.0f, -0.025f, 16.5f);
            // Alfombra/marca verde brillante en el suelo de 12 m x 7 m
            CrearCaja("Zona_PuntoEncuentro_Piso", cont.transform, posPE, new Vector3(12f, 0.03f, 7.0f), matPuntoEncuentro, false);
            // Volumen invisible con BoxCollider en modo Trigger (isTrigger = true) para detectar cuándo el jugador o evacuados llegan a salvo
            GameObject triggerZona = new GameObject("Zona_PuntoEncuentro");
            triggerZona.transform.SetParent(cont.transform, false);
            triggerZona.transform.position = new Vector3(posPE.x, 1.5f, posPE.z);
            BoxCollider bcZona = triggerZona.AddComponent<BoxCollider>();
            bcZona.isTrigger = true;
            bcZona.size = new Vector3(12f, 3f, 7.0f);

            // Tótem señalizador del Punto de Encuentro (poste azul, tablero verde y texto 3D legible)
            CrearCaja("Poste_PuntoEncuentro", cont.transform, new Vector3(4.0f, 1.4f, 20.5f), new Vector3(0.18f, 2.8f, 0.18f), matAzulFICCT, true);
            CrearCaja("Tablero_PuntoEncuentro", cont.transform, new Vector3(4.0f, 2.65f, 20.5f), new Vector3(4.8f, 1.05f, 0.15f), matPuntoEncuentro, true);
            CrearLetrero3D("Texto_PuntoEncuentro", cont.transform, "PUNTO DE ENCUENTRO\nMÓDULO 236 - FICCT", new Vector3(4.0f, 2.65f, 20.40f), Quaternion.identity, 3.6f, Color.white);

            // Jardineras con borde amarillo y árboles frondosos frente a la Entrada Principal (+X, Maqueta Foto 5!)
            CrearJardineraEntrada("Jardinera_Entrada_Izq", cont.transform, new Vector3(33.5f, 0f, -6.5f));
            CrearJardineraEntrada("Jardinera_Entrada_Der", cont.transform, new Vector3(33.5f, 0f, 6.5f));

            // CANCHA DE FÚTBOL DE PASTO SINTÉTICO CON MALLA ALTA (Lado IZQUIERDO -Z, fiel a Maqueta Foto 5 y fotos reales!)
            ConstruirCanchaSintetica(cont.transform, new Vector3(0f, 0f, -26.0f));

            // Bancas y franja de césped junto al paseo de la cancha (lado -Z)
            CrearCaja("Cesped_PaseoCancha", cont.transform, new Vector3(-6.0f, 0.03f, -13.5f), new Vector3(24f, 0.08f, 2.2f), matCesped, false);
            CrearBancaCampus("Banca_Cancha_1", cont.transform, new Vector3(-12.0f, 0f, -14.2f), 180f);
            CrearBancaCampus("Banca_Cancha_2", cont.transform, new Vector3(-4.0f, 0f, -14.2f), 180f);
            CrearBancaCampus("Banca_Cancha_3", cont.transform, new Vector3(20.0f, 0f, -13.5f), 180f);

            // Árboles frondosos en esquinas y bordes (sin obstruir salidas ni rutas de evacuación)
            CrearArbolCampus("Arbol_Oeste_1", cont.transform, new Vector3(-31.5f, 0f, 12.5f), 1.35f);
            CrearArbolCampus("Arbol_Oeste_2", cont.transform, new Vector3(-31.5f, 0f, -12.0f), 1.30f);
            CrearArbolCampus("Arbol_Este_Izq", cont.transform, new Vector3(33.5f, 0f, -6.5f), 1.15f);
            CrearArbolCampus("Arbol_Este_Der", cont.transform, new Vector3(33.5f, 0f, 6.5f), 1.15f);
            CrearArbolCampus("Arbol_Cancha_1", cont.transform, new Vector3(-16.0f, 0f, -14.0f), 1.25f);

            // Cierre perimetral coherente alrededor del recinto jugable (4 cercos con murete + reja con collider)
            CrearCercoPerimetral("Cerco_Parqueo", cont.transform, new Vector3(2.0f, 0f, 26.5f), 74f, true);
            CrearCercoPerimetral("Cerco_Cancha", cont.transform, new Vector3(2.0f, 0f, -16.2f), 74f, true);
            CrearCercoPerimetral("Cerco_Oeste", cont.transform, new Vector3(-34.5f, 0f, 5.15f), 42.7f, false);
            CrearCercoPerimetral("Cerco_Este", cont.transform, new Vector3(37.5f, 0f, 5.15f), 42.7f, false);

            // Waypoints del Punto de Encuentro (3 puntos separados para distribuir a los evacuados sin amontonarlos)
            CrearAncla("PuntoEncuentro_Centro", waypointsParent, new Vector3(4.0f, 0.05f, 16.5f));
            CrearAncla("PuntoEncuentro_Oeste", waypointsParent, new Vector3(0.5f, 0.05f, 16.5f));
            CrearAncla("PuntoEncuentro_Este", waypointsParent, new Vector3(7.5f, 0.05f, 16.5f));
        }

        /// <summary>
        /// Construye la cancha de fútbol sintético del campus ubicada al lado izquierdo (-Z) del edificio:
        /// superficie verde de 38x18 m, marcaciones blancas, dos arcos y un cerramiento perimetral de
        /// malla transparente de 6.5 m de altura sostenido por postes metálicos.
        /// Todos los elementos se crean sin collider porque es entorno visual fuera del cerco jugable.
        /// </summary>
        static void ConstruirCanchaSintetica(Transform padre, Vector3 centro)
        {
            // Crea el contenedor de la cancha y lo posiciona en las coordenadas de mundo indicadas
            GameObject c = CrearContenedor("Cancha_Futbol_Sintetico", padre);
            c.transform.position = centro;

            // Pasto sintético verde (38m x 18m) ligeramente elevado en Y=0.02 sobre el césped base
            CrearCaja("Cancha_Pasto", c.transform, new Vector3(0f, 0.02f, 0f), new Vector3(38f, 0.08f, 18f), matCanchaSintetico, false);
            // Líneas blancas de demarcación (perímetro Norte, Sur, Oeste, Este y línea central en Y=0.07 para evitar Z-fighting)
            CrearCaja("Linea_PerimetroN", c.transform, new Vector3(0f, 0.07f, 8.2f), new Vector3(36f, 0.02f, 0.14f), matBlancoPuro, false);
            CrearCaja("Linea_PerimetroS", c.transform, new Vector3(0f, 0.07f, -8.2f), new Vector3(36f, 0.02f, 0.14f), matBlancoPuro, false);
            CrearCaja("Linea_PerimetroO", c.transform, new Vector3(-18f, 0.07f, 0f), new Vector3(0.14f, 0.02f, 16.5f), matBlancoPuro, false);
            CrearCaja("Linea_PerimetroE", c.transform, new Vector3(18f, 0.07f, 0f), new Vector3(0.14f, 0.02f, 16.5f), matBlancoPuro, false);
            CrearCaja("Linea_Media", c.transform, new Vector3(0f, 0.07f, 0f), new Vector3(0.14f, 0.02f, 16.4f), matBlancoPuro, false);

            // Arcos de fútbol en ambos extremos de la cancha
            CrearCaja("Arco_Oeste", c.transform, new Vector3(-17.8f, 1.1f, 0f), new Vector3(0.8f, 2.2f, 4.2f), matBlancoPuro, false);
            CrearCaja("Arco_Este", c.transform, new Vector3(17.8f, 1.1f, 0f), new Vector3(0.8f, 2.2f, 4.2f), matBlancoPuro, false);

            // Malla alta perimetral característica (6.5m de alto) con material transparente matMallaCancha
            float altoMalla = 6.5f;
            CrearCaja("Malla_Sur", c.transform, new Vector3(0f, altoMalla * 0.5f, -9.2f), new Vector3(39f, altoMalla, 0.06f), matMallaCancha, false);
            CrearCaja("Malla_Norte", c.transform, new Vector3(0f, altoMalla * 0.5f, 9.2f), new Vector3(39f, altoMalla, 0.06f), matMallaCancha, false);
            CrearCaja("Malla_Oeste", c.transform, new Vector3(-19.5f, altoMalla * 0.5f, 0f), new Vector3(0.06f, altoMalla, 18.4f), matMallaCancha, false);
            CrearCaja("Malla_Este", c.transform, new Vector3(19.5f, altoMalla * 0.5f, 0f), new Vector3(0.06f, altoMalla, 18.4f), matMallaCancha, false);

            // Postes metálicos verticales de aluminio distribuidos cada 6.5 m a lo largo de ambos laterales
            for (float x = -19.5f; x <= 19.6f; x += 6.5f)
            {
                CrearCaja($"PosteMalla_S_{x:F0}", c.transform, new Vector3(x, altoMalla * 0.5f, -9.2f), new Vector3(0.14f, altoMalla, 0.14f), matAluminio, false);
                CrearCaja($"PosteMalla_N_{x:F0}", c.transform, new Vector3(x, altoMalla * 0.5f, 9.2f), new Vector3(0.14f, altoMalla, 0.14f), matAluminio, false);
            }
        }

        /// <summary>
        /// Genera un pasillo peatonal techado del campus (típico de la UAGRM) con cubierta a dos aguas
        /// de calamina metálica inclinada a +-16°, pares de dados de concreto con postes metálicos
        /// espaciados uniformemente según el largo, y una estación de 4 basureros de reciclaje.
        /// </summary>
        static void ConstruirPasilloTechado(Transform padre, string nombre, Vector3 centro, float largo, bool aLoLargoDeX)
        {
            // Contenedor posicionado en el centro del pasillo techado
            GameObject cont = CrearContenedor(nombre, padre);
            cont.transform.position = centro;

            // Techo a dos aguas de calamina metálica brillante: dos planos inclinados +16° y -16° en X
            GameObject ala1 = CrearCaja("Techo_Agua1", cont.transform, new Vector3(0f, 3.05f, 0.9f), new Vector3(largo, 0.10f, 2.2f), matTechoMetal, false);
            ala1.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);
            GameObject ala2 = CrearCaja("Techo_Agua2", cont.transform, new Vector3(0f, 3.05f, -0.9f), new Vector3(largo, 0.10f, 2.2f), matTechoMetal, false);
            ala2.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            // Calcula cuántos tramos estructurales caben (un par de postes aproximadamente cada 4.5 m, mínimo 2 tramos)
            int tramos = Mathf.Max(2, Mathf.RoundToInt(largo / 4.5f));
            for (int i = 0; i <= tramos; i++)
            {
                // Interpola la posición X desde -largo/2 hasta +largo/2
                float px = -largo * 0.5f + (largo / tramos) * i;
                // Crea el par simétrico de bases (dados con collider) y postes metálicos a ambos lados (s = -1 y +1)
                for (int s = -1; s <= 1; s += 2)
                {
                    CrearCaja($"Dado_{i}_{s}", cont.transform, new Vector3(px, 0.2f, s * 1.45f), new Vector3(0.32f, 0.4f, 0.32f), matConcretoBlanco, true);
                    CrearCaja($"Poste_{i}_{s}", cont.transform, new Vector3(px, 1.55f, s * 1.45f), new Vector3(0.10f, 2.7f, 0.10f), matMetalOscuro, false);
                }
            }

            // 4 basureros de reciclaje (azul, amarillo, verde, rojo) con collider ubicados bajo el techo
            Material[] matsB = { matAzulFICCT, matBanderaAmarillo, matBanderaVerde, matBanderaRojo };
            for (int i = 0; i < 4; i++)
            {
                CrearCaja($"Basurero_{i}", cont.transform, new Vector3(-2f + i * 0.72f, 0.45f, -1.1f), new Vector3(0.48f, 0.9f, 0.48f), matsB[i], true);
            }
        }

        /// <summary>
        /// Construye una jardinera rectangular de bienvenida frente a la Entrada Principal,
        /// formada por un bordillo amarillo vial con collider y un paño de césped interior.
        /// </summary>
        static void CrearJardineraEntrada(string nombre, Transform padre, Vector3 pos)
        {
            // Contenedor ubicado en la posición de la jardinera
            GameObject j = CrearContenedor(nombre, padre);
            j.transform.position = pos;
            // Borde perimetral amarillo con collider para que el jugador no lo atraviese
            CrearCaja("BordeAmarillo", j.transform, new Vector3(0f, 0.18f, 0f), new Vector3(4.8f, 0.36f, 3.4f), matAmarilloVial, true);
            // Capa de césped decorativo encima del borde (sin collider)
            CrearCaja("Cesped", j.transform, new Vector3(0f, 0.36f, 0f), new Vector3(4.4f, 0.08f, 3.0f), matCesped, false);
        }

        // =========================================================================
        // 2A. PLANTA BAJA (100% FIEL AL PLANO SVG DE PLANTA BAJA)
        // =========================================================================
        /// <summary>
        /// Construye el nivel 0 (Planta Baja, Y = 0 m) traduciendo fielmente el plano SVG correspondiente.
        /// Incluye la losa completa de 52x20 m, fachada lado Cancha con vano libre para la torre de escaleras,
        /// galería lado Parqueo completamente abierta, Salida de Emergencia trasera (Oeste), Entrada
        /// Principal abierta con columnas (Este), bancas, paneles decorativos, todos los ambientes
        /// administrativos/estudiantiles, waypoints de circulación e iluminación del nivel.
        /// </summary>
        static void ConstruirPlantaBaja(Transform raiz, List<Light> lucesNormales, List<Light> lucesEmergencia, Transform waypointsParent)
        {
            // Elevación base del nivel 0 (Planta Baja en Y = 0.0 m)
            float y = 0f;
            // Contenedores jerárquicos para mantener ordenada la escena en el Inspector de Unity
            GameObject cont = CrearContenedor("Piso_0_PlantaBaja", raiz);
            GameObject contLuzN = CrearContenedor("LucesNormales_P0", cont.transform);
            GameObject contLuzE = CrearContenedor("LucesEmergencia_P0", cont.transform);

            // Losa completa de Planta Baja (52m x 20m): su centro está en -GrosorLosa/2 para que la cara caminable quede exactamente en Y=0.00
            CrearCaja("Losa_PB", cont.transform, new Vector3(0f, -GrosorLosa * 0.5f, 0f), new Vector3(52f, GrosorLosa, 20f), matPisoInterior, true);

            // Paredes exteriores lado Cancha (Z=-10, dejando libre el núcleo sobresaliente de Escaleras en svgX 580..830 en todos los pisos).
            // El lado Parqueo (Z=+10) NO lleva muro perimetral en Planta Baja: solo columnas y galería abierta (como la maqueta y fotos reales)!
            CrearParedVentanaContinua("Pared_Cancha_PB_Oeste", cont.transform, new Vector3((XMin + SvgX(580f)) * 0.5f, y, ZCancha), SvgX(580f) - XMin, true);
            CrearParedVentanaContinua("Pared_Cancha_PB_Este", cont.transform, new Vector3((SvgX(830f) + XMax) * 0.5f, y, ZCancha), XMax - SvgX(830f), true);

            // Paneles de color característicos vistos en la foto real de PB (retranqueados tras las columnas lado Parqueo +Z)
            CrearCaja("Panel_Celeste_PB", cont.transform, new Vector3(SvgX(665f), 1.8f, ZParqueo - 0.72f), new Vector3(2.2f, 3.3f, 0.06f), matCelesteAcento, false);
            CrearCaja("Panel_VerdeLima_PB", cont.transform, new Vector3(SvgX(577f), 1.8f, ZParqueo - 0.72f), new Vector3(2.2f, 3.3f, 0.06f), matVerdeLima, false);

            // Pared exterior FONDO (X=-26) dividida en 3 tramos para abrir la SALIDA DE EMERGENCIA entre Baño Mujeres (izq/-Z) y Baño Hombres (der/+Z)
            float zSalEmerCentro = SvgZ(347f); // ~ -2.85m
            float anchoSalEmer = 2.8f;
            // Tramo sur (lado Cancha) desde ZCancha hasta el borde izquierdo del vano de salida
            CrearCaja("Pared_Oeste_PB_Cancha", cont.transform, new Vector3(XMin, AlturaPiso * 0.5f, (ZCancha + (zSalEmerCentro - anchoSalEmer * 0.5f)) * 0.5f),
                new Vector3(GrosorPared, AlturaPiso, (zSalEmerCentro - anchoSalEmer * 0.5f) - ZCancha), matConcretoBlanco, true);
            // Vano central de la Salida de Emergencia con marcos rojos, sin hoja bloqueando para facilitar evacuación rápida
            CrearParedConPuerta("FachadaOeste_PB_SalidaEmergencia", cont.transform, new Vector3(XMin, y, zSalEmerCentro), anchoSalEmer, false, anchoSalEmer, 2.65f, matConcretoBlanco, false, false, true, false);
            // Tramo norte (lado Parqueo) desde el borde derecho del vano hasta ZParqueo
            CrearCaja("Pared_Oeste_PB_Parqueo", cont.transform, new Vector3(XMin, AlturaPiso * 0.5f, (ZParqueo + (zSalEmerCentro + anchoSalEmer * 0.5f)) * 0.5f),
                new Vector3(GrosorPared, AlturaPiso, ZParqueo - (zSalEmerCentro + anchoSalEmer * 0.5f)), matConcretoBlanco, true);

            // Doble letrero luminoso "SALIDA DE EMERGENCIA" visible tanto desde adentro (+0.24) como desde afuera (-0.24)
            CrearLetreroSalida(cont.transform, "SALIDA DE EMERGENCIA", new Vector3(XMin + 0.24f, y + 3.05f, zSalEmerCentro), Quaternion.Euler(0f, -90f, 0f));
            CrearLetreroSalida(cont.transform, "SALIDA DE EMERGENCIA", new Vector3(XMin - 0.24f, y + 3.05f, zSalEmerCentro), Quaternion.Euler(0f, 90f, 0f));

            // Frente ENTRADA PRINCIPAL en Planta Baja (X=+26): SIN muros ni ventanales, 100% abierto solo con 4 columnas estructurales (fiel a la Maqueta Foto 5!)
            float zEntCentro = SvgZ(287f); // ~ -0.30m
            float[] colsEntradaZ = { -7.0f, -3.0f, 3.0f, 7.0f };
            // Coloca cada una de las 4 columnas cuadradas de 0.45x0.45 m a lo largo de la fachada frontal
            for (int i = 0; i < colsEntradaZ.Length; i++)
            {
                CrearCaja($"Columna_EntradaPB_{i + 1}", cont.transform, new Vector3(XMax - 0.10f, AlturaPiso * 0.5f, colsEntradaZ[i]),
                    new Vector3(0.45f, AlturaPiso, 0.45f), matConcretoBlanco, true);
            }
            // Doble señalización verde "SALIDA PRINCIPAL" mirando hacia el interior y hacia el exterior
            CrearLetreroSalida(cont.transform, "SALIDA PRINCIPAL", new Vector3(XMax - 0.24f, y + 3.22f, zEntCentro), Quaternion.Euler(0f, 90f, 0f));
            CrearLetreroSalida(cont.transform, "SALIDA PRINCIPAL", new Vector3(XMax + 0.24f, y + 3.22f, zEntCentro), Quaternion.Euler(0f, -90f, 0f));

            // Zona BANCAS lado DERECHO / Parqueo (+Z) abierta bajo las columnas (exacto a Maqueta Foto 5!)
            CrearBancaCampus("Banca_PB_Entrada_1", cont.transform, new Vector3(SvgX(970f), y, SvgZ(95f)), 90f);
            CrearBancaCampus("Banca_PB_Entrada_2", cont.transform, new Vector3(SvgX(1025f), y, SvgZ(95f)), 90f);
            CrearBancaCampus("Banca_PB_Entrada_3", cont.transform, new Vector3(SvgX(995f), y, SvgZ(165f)), 0f);

            // OFICINA esquina IZQUIERDA-Entrada retranqueada detrás de las columnas frontales (svgX 915..1015, exacto a Maqueta Foto 5!)
            CrearSalaRectangular(cont.transform, "OFICINA PB", SvgX(915f), SvgX(1015f), ZCancha, SvgZ(365f), y, "Parqueo", matParedInterior, false, waypointsParent, "WP_P0_Oficina");

            // SALA DE PROFESORES (svgX 832..912, svgY 365..515 -> lado Cancha -Z, justo entre Oficina PB y la Gran Escalera!)
            CrearSalaRectangular(cont.transform, "SALA DE PROFESORES", SvgX(832f), SvgX(912f), ZCancha, SvgZ(365f), y, "Parqueo", matParedInterior, false, waypointsParent, "WP_P0_Profesores");

            // OFICINA DEL GUARDIA (svgX 538..578, svgY 420..515 -> lado Cancha -Z, pegada junto a Escalera Única sin solapar!)
            CrearSalaRectangular(cont.transform, "OFICINA DEL GUARDIA", SvgX(538f), SvgX(578f), ZCancha, SvgZ(420f), y, "Parqueo", matParedInterior, false, waypointsParent, "WP_P0_Guardia");

            // BLOQUES DE AMBIENTES DE PLANTA BAJA (svgY 195..515, dejando libre el PASILLO CONTINUO abierto hacia el Parqueo en +Z!)
            // Columna 4: Cajas de la Facultad (puerta hacia Parqueo) y C.I. de Sistemas (puerta hacia Este)
            CrearSalaRectangular(cont.transform, "CAJAS DE LA FACULTAD", SvgX(445f), SvgX(535f), SvgZ(345f), SvgZ(195f), y, "Parqueo", matParedInterior, false, waypointsParent, "WP_P0_Cajas");
            CrearSalaRectangular(cont.transform, "C.I. DE SISTEMAS", SvgX(445f), SvgX(535f), ZCancha, SvgZ(350f), y, "Este", matParedInterior, false, waypointsParent, "WP_P0_CISistemas");

            // Columna 3: BIBLIOTECA FICCT (svgX 325..440, svgY 195..515) con puerta hacia el Pasillo Continuo / Parqueo (+Z)
            CrearSalaRectangular(cont.transform, "BIBLIOTECA FICCT", SvgX(325f), SvgX(440f), ZCancha, SvgZ(195f), y, "Parqueo", matParedInterior, false, waypointsParent, "WP_P0_Biblioteca");

            // Columna 2: C.I. de Redes (lado Parqueo) y C.I. de Informática (lado Cancha)
            CrearSalaRectangular(cont.transform, "C.I. DE REDES", SvgX(232f), SvgX(320f), SvgZ(345f), SvgZ(195f), y, "Parqueo", matParedInterior, false, waypointsParent, "WP_P0_CIRedes");
            CrearSalaRectangular(cont.transform, "C.I. DE INFORMÁTICA", SvgX(232f), SvgX(320f), ZCancha, SvgZ(350f), y, "Oeste", matParedInterior, false, waypointsParent, "WP_P0_CIInfo");

            // Columna 1: Kiosco/Tienda (lado Parqueo) y Sala Descanso Info (lado Cancha)
            CrearSalaRectangular(cont.transform, "KIOSCO FICCT", SvgX(145f), SvgX(227f), SvgZ(260f), SvgZ(195f), y, "Parqueo", matParedInterior, false, waypointsParent, "WP_P0_Kiosco");
            CrearSalaRectangular(cont.transform, "SALA DESCANSO INFO", SvgX(145f), SvgX(227f), ZCancha, SvgZ(265f), y, "Oeste", matParedInterior, false, waypointsParent, "WP_P0_Descanso");

            // Columna extrema fondo: Baño Hombres (lado Parqueo) y Baño Mujeres (lado Cancha), dejando el PASILLO DE SALIDA DE EMERGENCIA libre en medio!
            CrearSalaRectangular(cont.transform, "BAÑO HOMBRES", SvgX(45f), SvgX(105f), SvgZ(292f), SvgZ(195f), y, "Este", matBanoHombres, false, waypointsParent, "WP_P0_BanoH");
            CrearSalaRectangular(cont.transform, "BAÑO MUJERES", SvgX(45f), SvgX(105f), ZCancha, SvgZ(402f), y, "Este", matBanoMujeres, false, waypointsParent, "WP_P0_BanoM");

            // Waypoints de circulación en Planta Baja (Pasillo Continuo lado Parqueo, Hall PB, Pasillo Lateral y Entrada Principal)
            CrearAncla("WP_P0_PasilloCont_1", waypointsParent, new Vector3(SvgX(125f), 0.05f, SvgZ(170f)));
            CrearAncla("WP_P0_PasilloCont_2", waypointsParent, new Vector3(SvgX(320f), 0.05f, SvgZ(170f)));
            CrearAncla("WP_P0_PasilloCont_3", waypointsParent, new Vector3(SvgX(560f), 0.05f, SvgZ(170f)));
            CrearAncla("WP_P0_HallPB", waypointsParent, new Vector3(SvgX(725f), 0.05f, SvgZ(275f)));
            CrearAncla("WP_P0_PasilloLateral", waypointsParent, new Vector3(SvgX(125f), 0.05f, zSalEmerCentro));
            CrearAncla("WP_P0_EntradaPrincipal", waypointsParent, new Vector3(SvgX(960f), 0.05f, zEntCentro));

            // Agrega tubos LED visuales, luces puntuales blancas normales y luces rojas de emergencia para PB
            AgregarIluminacionNivel(0, y, cont.transform, contLuzN.transform, contLuzE.transform, lucesNormales, lucesEmergencia);
        }

        // =========================================================================
        // 2B. PISOS SUPERIORES 1, 2, 3 Y 4 (100% FIELES A LOS 4 PLANOS SVG ROTADOS)
        // =========================================================================
        /// <summary>
        /// Construye de manera paramétrica cualquiera de los 4 pisos superiores (piso = 1, 2, 3 o 4).
        /// Divide la losa en 3 paños para respetar el hueco de la escalera, levanta las paredes
        /// perimetrales con ventanas (o baranda abierta en el balcón del Piso 1), coloca baños,
        /// aulas pares/impares (o laboratorios en Piso 4), Espacios Comunes en P1-P2, ambientes junto
        /// a los ascensores, el ala derecha específica de cada piso, la Puerta Corta-Humo del Piso 2,
        /// la terraza del Piso 4, waypoints e iluminación del nivel.
        /// </summary>
        static void ConstruirPisoSuperior(int piso, Transform raiz, List<Light> lucesNormales, List<Light> lucesEmergencia, Transform waypointsParent)
        {
            // Calcula la cota vertical Y del suelo de este piso (3.6 m, 7.2 m, 10.8 m o 14.4 m)
            float y = piso * AlturaPiso;
            // Contenedores jerárquicos para el nivel y sus dos circuitos de iluminación
            GameObject cont = CrearContenedor($"Piso_{piso}", raiz);
            GameObject contLuzN = CrearContenedor($"LucesNormales_P{piso}", cont.transform);
            GameObject contLuzE = CrearContenedor($"LucesEmergencia_P{piso}", cont.transform);

            // Coordenadas X y Z del hueco unificado de la Gran Escalera (lado IZQUIERDO / Cancha -Z) en TODOS los pisos 1..4:
            float xEsc1Min = SvgX(580f);
            float xEsc2Max = SvgX(830f);
            float zEscBorde = SvgZ(365f); // ~ -3.62m

            // LOSAS DE PISO divididas en 3 rectángulos para dejar ABIERTO el hueco vertical de las escaleras
            // (si fuera una sola caja de 52x20 m, taparía la escalera e impediría subir de nivel!)
            // 1) Losa Parqueo + Pasillo Central completo (Z [zEscBorde, ZParqueo], X [XMin, XMax])
            float profParqueoPasillo = ZParqueo - zEscBorde;
            CrearCaja($"Losa_ParqueoPasillo_P{piso}", cont.transform, new Vector3(0f, y - GrosorLosa * 0.5f, zEscBorde + profParqueoPasillo * 0.5f),
                new Vector3(52f, GrosorLosa, profParqueoPasillo), matPisoInterior, true);

            // 2) Losa Cancha-Oeste (debajo de Aulas pares / Labs pares: X [XMin, xEsc1Min], Z [ZCancha, zEscBorde])
            float anchoCO = xEsc1Min - XMin;
            float profCancha = zEscBorde - ZCancha;
            CrearCaja($"Losa_CanchaOeste_P{piso}", cont.transform, new Vector3(XMin + anchoCO * 0.5f, y - GrosorLosa * 0.5f, ZCancha + profCancha * 0.5f),
                new Vector3(anchoCO, GrosorLosa, profCancha), matPisoInterior, true);

            // 3) Losa Cancha-Este (a la derecha de las escaleras: X [xEsc2Max, XMax], Z [ZCancha, zEscBorde])
            float anchoCE = XMax - xEsc2Max;
            CrearCaja($"Losa_CanchaEste_P{piso}", cont.transform, new Vector3(xEsc2Max + anchoCE * 0.5f, y - GrosorLosa * 0.5f, ZCancha + profCancha * 0.5f),
                new Vector3(anchoCE, GrosorLosa, profCancha), matPisoInterior, true);

            // PAREDES EXTERIORES PERIMETRALES (Cancha -Z, Parqueo +Z, Oeste -X y Este +X)
            // Cancha (Z=-10): dos tramos dejando libre el bloque sobresaliente de ESCALERAS (svgX 580..830)
            CrearParedVentanaContinua($"Pared_CanchaOeste_P{piso}", cont.transform, new Vector3((XMin + SvgX(580f)) * 0.5f, y, ZCancha), SvgX(580f) - XMin, true);
            CrearParedVentanaContinua($"Pared_CanchaEste_P{piso}", cont.transform, new Vector3((SvgX(830f) + XMax) * 0.5f, y, ZCancha), XMax - SvgX(830f), true);
            // Parqueo (Z=+10): fachada larga CONTINUA y AL RAS (los 2 Ascensores están embebidos adentro del edificio!)
            CrearParedVentanaContinua($"Pared_Parqueo_P{piso}", cont.transform, new Vector3(0f, y, ZParqueo), 52.0f, true);
            // Oeste (X=-26): muros ciegos en los baños + gran ventanal de luz natural al final del pasillo central!
            CrearCaja($"Pared_OesteParqueo_P{piso}", cont.transform, new Vector3(XMin, y + AlturaPiso * 0.5f, (ZParqueo + SvgZ(220f)) * 0.5f),
                new Vector3(GrosorPared, AlturaPiso, ZParqueo - SvgZ(220f)), matConcretoBlanco, true);
            CrearParedVentanaContinua($"Ventanal_OestePasillo_P{piso}", cont.transform, new Vector3(XMin, y, (SvgZ(220f) + SvgZ(340f)) * 0.5f), SvgZ(220f) - SvgZ(340f), false);
            CrearCaja($"Pared_OesteCancha_P{piso}", cont.transform, new Vector3(XMin, y + AlturaPiso * 0.5f, (SvgZ(340f) + ZCancha) * 0.5f),
                new Vector3(GrosorPared, AlturaPiso, SvgZ(340f) - ZCancha), matConcretoBlanco, true);

            // Este (X=+26): en Piso 1 es BALCÓN/GALERÍA EXTERIOR abierta con baranda metálica; en Pisos 2, 3 y 4 es fachada vidriada continua
            if (piso == 1)
            {
                CrearBarandaTubular3Barras($"Baranda_BalconExterior_P1", cont.transform, new Vector3(XMax, y, 0f), 20.0f, false);
            }
            else
            {
                CrearParedVentanaContinua($"Pared_Este_P{piso}", cont.transform, new Vector3(XMax, y, 0f), 20.0f, false);
            }

            // BAÑOS EXTREMO FONDO (idénticos en Pisos 1, 2, 3 y 4 según todos los planos!)
            CrearSalaRectangular(cont.transform, $"BAÑO MUJERES P{piso}", SvgX(45f), SvgX(107f), SvgZ(220f), SvgZ(45f), y, "Cancha", matBanoMujeres, false, waypointsParent, $"WP_P{piso}_BanoM");
            CrearSalaRectangular(cont.transform, $"BAÑO HOMBRES P{piso}", SvgX(45f), SvgX(107f), SvgZ(515f), SvgZ(340f), y, "Parqueo", matBanoHombres, false, waypointsParent, $"WP_P{piso}_BanoH");

            // FILA LADO PARQUEO (+Z) DE AULAS / LABORATORIOS (Impares: 17,15,13,11 / 27,25,23,21 / 37,35,33,31 / Lab 47,45,43,41)
            // En Piso 4 los salones cambian de prefijo y mobiliario a laboratorios de cómputo (esLab = true)
            string prefijo = piso == 4 ? "LAB" : "AULA";
            bool esLab = piso == 4;
            // Cortes verticales del plano SVG que delimitan las 4 aulas consecutivas del ala Parqueo
            float[] xsSup = { 115f, 220f, 325f, 430f, 535f };
            int[] numsImpares = { 7, 5, 3, 1 };
            // Itera sobre las 4 salas impares creando paredes, puertas hacia el pasillo (lado Cancha), ventanas altas y mobiliario
            for (int i = 0; i < 4; i++)
            {
                string nom = $"{prefijo} {piso}{numsImpares[i]}";
                CrearSalaRectangular(cont.transform, nom, SvgX(xsSup[i]), SvgX(xsSup[i + 1]), SvgZ(170f), SvgZ(45f), y, "Cancha", matParedInterior, esLab, waypointsParent, $"WP_P{piso}_{prefijo}{piso}{numsImpares[i]}", true);
            }

            // FILA LADO CANCHA (-Z) DE AULAS / LABORATORIOS (Pares: 16,14,12 / 26,24,22 / 38..32 / Lab 48..42 + Espacio Común en Pisos 1 y 2!)
            float[] xsInf = { 115f, 222f, 332f, 445f, 575f };
            int[] numsPares = { 8, 6, 4, 2 };
            for (int i = 0; i < 4; i++)
            {
                // En Pisos 1 y 2, el primer módulo (donde iría el aula 18/28) es un ESPACIO COMÚN abierto hacia el pasillo
                if (i == 0 && (piso == 1 || piso == 2))
                {
                    // Calcula límites y centro del Espacio Común con mesas, bancas, muro divisorio derecho y letrero
                    float x0 = SvgX(xsInf[0]);
                    float x1 = SvgX(xsInf[1]);
                    float z0 = SvgZ(515f); // -10.0
                    float z1 = SvgZ(365f); // -3.62
                    float cx = (x0 + x1) * 0.5f;
                    float cz = (z0 + z1) * 0.5f;
                    // Solo se coloca la pared divisoria hacia el aula contigua (x1), dejando abierto el frente al pasillo
                    CrearCaja($"Div_EspacioComun_P{piso}", cont.transform, new Vector3(x1, y + AlturaPiso * 0.5f, cz), new Vector3(GrosorPared, AlturaPiso, z1 - z0), matParedInterior, true);
                    CrearBancaCampus($"Banca_EspComun_Izq_P{piso}", cont.transform, new Vector3(cx - 1.4f, y, cz), 90f);
                    CrearBancaCampus($"Banca_EspComun_Der_P{piso}", cont.transform, new Vector3(cx + 1.4f, y, cz), 90f);
                    CrearCaja($"Mesa_EspComun_P{piso}", cont.transform, new Vector3(cx, y + 0.38f, cz), new Vector3(1.1f, 0.76f, 3.2f), matPupitre, true);
                    CrearLetreroAula(cont.transform, "ESPACIO COMÚN", new Vector3(cx, y + 2.85f, z1 + 0.05f), Quaternion.Euler(0f, 180f, 0f));
                    CrearAncla($"WP_P{piso}_EspacioComun", waypointsParent, new Vector3(cx, y + 0.05f, cz));
                }
                else
                {
                    // Para el resto de posiciones (y todo Piso 3 y Piso 4), crea el aula o laboratorio par con puerta hacia el pasillo (+Z / Parqueo)
                    string nom = $"{prefijo} {piso}{numsPares[i]}";
                    CrearSalaRectangular(cont.transform, nom, SvgX(xsInf[i]), SvgX(xsInf[i + 1]), SvgZ(515f), SvgZ(365f), y, "Parqueo", matParedInterior, esLab, waypointsParent, $"WP_P{piso}_{prefijo}{piso}{numsPares[i]}", true);
                }
            }

            // AMBIENTES LATERALES A LOS 2 ASCENSORES EMBEBIDOS (svgX 545..650 y 800..905, svgY 45..145 -> lado Parqueo +Z)
            // En Piso 4 son oficinas técnicas de cómputo y auxiliares; en pisos 1-3 son ambientes auxiliares de piso
            string ambIzq = piso == 4 ? "SALA ENCARGADO CÓMPUTO" : $"AMBIENTE OESTE P{piso}";
            string ambDer = piso == 4 ? "SALA DE AUXILIARES" : $"AMBIENTE ESTE P{piso}";
            CrearSalaRectangular(cont.transform, ambIzq, SvgX(545f), SvgX(650f), SvgZ(145f), SvgZ(45f), y, "Cancha", matParedInterior, piso == 4, waypointsParent, $"WP_P{piso}_AmbIzq");
            CrearSalaRectangular(cont.transform, ambDer, SvgX(800f), SvgX(905f), SvgZ(145f), SvgZ(45f), y, "Cancha", matParedInterior, piso == 4, waypointsParent, $"WP_P{piso}_AmbDer");

            // ALA DERECHA ESPECÍFICA DE CADA PISO (svgX 915..1075, extremo frente hacia la Entrada Principal)
            ConstruirAlaDerechaPiso(piso, y, cont.transform, waypointsParent);

            // PUERTA CORTA-HUMO EN PISO 2 (elemento interactivo clave del simulacro: atraviesa el pasillo separando aulas 21-27 del Hall Central!)
            if (piso == 2)
            {
                float xPuertaCH = SvgX(540f); // ~ -1.0m (separa aulas 21-27 del Hall Central y Escaleras!)
                float zPasilloCentro = (SvgZ(170f) + SvgZ(365f)) * 0.5f;
                float anchoPasillo = Mathf.Abs(SvgZ(170f) - SvgZ(365f));
                // Crea el tabique transversal con hoja metálica corta-humo interactuable y letreros en ambas caras
                CrearParedConPuerta("PuertaCortaHumo_Piso2", cont.transform, new Vector3(xPuertaCH, y, zPasilloCentro), anchoPasillo, false, 2.0f, 2.4f, matParedInterior, true, true, false, false);
                CrearLetreroAula(cont.transform, "PUERTA CORTA-HUMO", new Vector3(xPuertaCH - 0.16f, y + 2.85f, zPasilloCentro), Quaternion.Euler(0f, 90f, 0f));
                CrearLetreroAula(cont.transform, "PUERTA CORTA-HUMO", new Vector3(xPuertaCH + 0.16f, y + 2.85f, zPasilloCentro), Quaternion.Euler(0f, -90f, 0f));
            }

            // En Piso 4: TERRAZA / BALCÓN (svgX 830..910, svgY 365..515 -> lado Cancha -Z) con baranda de protección mirando al Hall
            if (piso == 4)
            {
                float tx0 = SvgX(830f);
                float tx1 = SvgX(910f);
                float tzBorde = SvgZ(365f);
                CrearBarandaTubular3Barras("Baranda_Terraza_P4", cont.transform, new Vector3((tx0 + tx1) * 0.5f, y, tzBorde), tx1 - tx0, true);
                CrearLetreroAula(cont.transform, "TERRAZA / BALCÓN", new Vector3((tx0 + tx1) * 0.5f, y + 2.85f, tzBorde + 0.08f), Quaternion.Euler(0f, 180f, 0f));
            }

            // Waypoints secuenciales a lo largo del pasillo central y hall de este piso para guiar rutas de evacuación
            float zPasC = SvgZ(268f); // ~ +0.5m
            float[] wpXs = { SvgX(160f), SvgX(300f), SvgX(460f), SvgX(620f), SvgX(760f), SvgX(870f) };
            for (int i = 0; i < wpXs.Length; i++)
            {
                CrearAncla($"WP_P{piso}_Pasillo_{i + 1}", waypointsParent, new Vector3(wpXs[i], y + 0.05f, zPasC));
            }

            // Iluminación normal (tubos LED + luces blancas) y luces rojas de emergencia del nivel
            AgregarIluminacionNivel(piso, y, cont.transform, contLuzN.transform, contLuzE.transform, lucesNormales, lucesEmergencia);
        }

        /// <summary>
        /// Construye el ala derecha frontal (svgX 915..1075, sobre la Entrada Principal), cuya distribución
        /// cambia en cada piso según los planos oficiales de la FICCT:
        ///   - Piso 1: CPD Facultativo, Oficina Administrativa y acceso vidriado al Balcón Exterior.
        ///   - Piso 2: Sala de Reuniones, las 3 Direcciones de Carrera y Escalera Caracol hacia Decanato.
        ///   - Piso 3: Vicedecanato y Decanato FICCT con señalización de la Escalera Caracol.
        ///   - Piso 4: Gran Auditorio FICCT ocupando todo el frente completo con escenario y butacas.
        /// </summary>
        static void ConstruirAlaDerechaPiso(int piso, float y, Transform padre, Transform waypointsParent)
        {
            // Límites horizontales X del ala derecha: inicio (915), división media (995) y borde fachada Este (1075)
            float xIzq = SvgX(915f);
            float xMed = SvgX(995f);
            float xDer = SvgX(1075f);

            if (piso == 1)
            {
                // Piso 1: CPD Facultativo (lado Parqueo +Z), Pasillo Acceso Balcón (centro), Oficina Admin. (lado Cancha -Z) + Balcón Exterior (998..1075)
                CrearSalaRectangular(padre, "CPD FACULTATIVO", xIzq, xMed, SvgZ(230f), SvgZ(45f), y, "Oeste", matParedInterior, true, waypointsParent, "WP_P1_CPD");
                CrearSalaRectangular(padre, "OFICINA ADMIN.", xIzq, xMed, SvgZ(515f), SvgZ(330f), y, "Oeste", matParedInterior, false, waypointsParent, "WP_P1_Admin");
                // Mampara/puertas de vidrio dando paso desde el pasillo central hacia el Balcón Exterior
                CrearParedConPuerta("PuertaVidrio_BalconP1", padre, new Vector3(xMed, y, SvgZ(280f)), Mathf.Abs(SvgZ(230f) - SvgZ(330f)), false, 2.0f, 2.4f, matVidrio, true, false, false, false);
                CrearLetreroAula(padre, "BALCÓN EXTERIOR", new Vector3(xMed - 0.16f, y + 2.85f, SvgZ(280f)), Quaternion.Euler(0f, 90f, 0f));
                CrearAncla("WP_P1_Balcon", waypointsParent, new Vector3(SvgX(1036f), y + 0.05f, SvgZ(280f)));
            }
            else if (piso == 2)
            {
                // Piso 2: Sala Reuniones + Dir. Redes y Telecom. (lado Parqueo +Z); Dir. Sistemas + Dir. Informática (lado Cancha -Z); Escalera Caracol (centro)
                CrearSalaRectangular(padre, "SALA DE REUNIONES", xIzq, xMed, SvgZ(230f), SvgZ(45f), y, "Oeste", matParedInterior, false, waypointsParent, "WP_P2_Reuniones");
                CrearSalaRectangular(padre, "DIR. REDES Y TELECOM.", xMed, xDer, SvgZ(230f), SvgZ(45f), y, "Cancha", matParedInterior, false, waypointsParent, "WP_P2_DirRedes");
                CrearSalaRectangular(padre, "DIR. ING. SISTEMAS", xIzq, xMed, SvgZ(515f), SvgZ(330f), y, "Oeste", matParedInterior, false, waypointsParent, "WP_P2_DirSistemas");
                CrearSalaRectangular(padre, "DIR. ING. INFORMÁTICA", xMed, xDer, SvgZ(515f), SvgZ(330f), y, "Parqueo", matParedInterior, false, waypointsParent, "WP_P2_DirInfo");
                // Escalera caracol interna de servicio que comunica Piso 2 (Direcciones) con Piso 3 (Decanato)
                CrearEscaleraCaracolVisual(padre, new Vector3(SvgX(975f), y, SvgZ(280f)), "ESCALERA CARACOL\n(A DECANATO P3)");
            }
            else if (piso == 3)
            {
                // Piso 3: VICEDECANATO (lado Parqueo +Z) y DECANATO FICCT del Ing. Miguel Peinado (lado Cancha -Z)
                // Ambos se construyen como oficinas ejecutivas hiperrealistas con mampara de vidrio, escritorios,
                // sillas gerenciales, monitores encendidos, libreros con libros, sofás de visitas, banderas y placas.
                ConstruirOficinaEjecutivaPiso3(padre, "DECANATO FICCT", "DECANO - ING. MIGUEL PEINADO", xIzq, xDer, SvgZ(515f), SvgZ(330f), y, true, waypointsParent, "WP_P3_Decanato");
                ConstruirOficinaEjecutivaPiso3(padre, "VICEDECANATO FICCT", "VICEDECANATO FICCT", xIzq, xDer, SvgZ(230f), SvgZ(45f), y, false, waypointsParent, "WP_P3_Vicedecanato");
                CrearLetreroAula(padre, "ESCALERA CARACOL\n(A DIR. CARRERA P2)", new Vector3(xIzq - 0.16f, y + 2.85f, SvgZ(280f)), Quaternion.Euler(0f, 90f, 0f));
            }
            else if (piso == 4)
            {
                // Piso 4: GRAN AUDITORIO FICCT ocupando todo el extremo frente (svgX 915..1075, svgY 45..515)!
                float zCentro = (ZCancha + ZParqueo) * 0.5f;
                // Pared divisoria de 20 m de ancho con puerta doble de 2.8 m hacia el hall del Piso 4
                CrearParedConPuerta("Pared_Auditorio_P4", padre, new Vector3(xIzq, y, zCentro), 20.0f, false, 2.8f, 2.55f, matParedInterior, true, false, false, false);
                CrearLetreroAula(padre, "AUDITORIO FICCT", new Vector3(xIzq - 0.16f, y + 2.90f, zCentro), Quaternion.Euler(0f, 90f, 0f));
                // Coloca tarima, cortina roja, pantalla de proyección, atril y 6 filas dobles de butacas
                AmoblarAuditorioPiso4(padre, new Vector3((xIzq + xDer) * 0.5f, y, zCentro));
                CrearAncla("WP_P4_Auditorio", waypointsParent, new Vector3(SvgX(975f), y + 0.05f, zCentro));
            }
        }

        /// <summary>
        /// Construye la representación arquitectónica de la escalera caracol interna que conecta
        /// el Piso 2 (Direcciones de Carrera) con el Piso 3 (Decanato): un mástil cilíndrico central
        /// de metal oscuro rodeado por 14 peldaños distribuidos helicoidalmente (rotando 26° por peldaño).
        /// </summary>
        static void CrearEscaleraCaracolVisual(Transform padre, Vector3 basePos, string etiqueta)
        {
            // Contenedor ubicado en la base de la escalera caracol
            GameObject c = CrearContenedor("Escalera_Caracol_P2_P3", padre);
            c.transform.position = basePos;

            // Columna metálica central cilíndrica (en Unity un Cylinder mide 2 unidades de alto, por eso scale.y = AlturaPiso * 0.5f)
            GameObject eje = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            eje.name = "Columna_Central";
            eje.transform.SetParent(c.transform, false);
            eje.transform.localPosition = new Vector3(0f, AlturaPiso * 0.5f, 0f);
            eje.transform.localScale = new Vector3(0.28f, AlturaPiso * 0.5f, 0.28f);
            eje.GetComponent<Renderer>().sharedMaterial = matMetalOscuro;
            eje.layer = capaEscenario;

            // Genera los 14 peldaños en espiral ascendente (14 * 26° = 364°, una vuelta completa de piso a piso)
            for (int i = 0; i < 14; i++)
            {
                float ang = i * 26f;
                float py = 0.22f + i * (AlturaPiso / 14f);
                // Crea el peldaño en el centro, lo rota alrededor de Y y lo desplaza radialmente 0.55 m sobre su eje local right
                GameObject p = CrearCaja($"PeldanoCaracol_{i}", c.transform, new Vector3(0f, py, 0f), new Vector3(1.1f, 0.08f, 0.32f), matEscalera, false);
                p.transform.localRotation = Quaternion.Euler(0f, ang, 0f);
                p.transform.localPosition += p.transform.right * 0.55f;
            }
            // Coloca el letrero identificatorio al costado de la escalera caracol
            CrearLetreroAula(padre, etiqueta, basePos + new Vector3(-1.4f, 2.8f, 0f), Quaternion.Euler(0f, 90f, 0f));
        }

        /// <summary>
        /// Construye una oficina ejecutiva hiperrealista en el Piso 3 (DECANATO FICCT del Ing. Miguel Peinado
        /// o VICEDECANATO FICCT) con mampara frontal de vidrio, alfombra institucional, escritorio ejecutivo en L
        /// de madera pulida, silla gerencial ergonómica, monitor encendido con teclado y mouse, lámpara cálida,
        /// estantería repleta de libros de colores, sofá/sillones de visitas, banderas institucionales de pie,
        /// cuadro enmarcado en la pared trasera y planta ornamental, dejando el pasillo despejado para el NavMesh.
        /// </summary>
        static void ConstruirOficinaEjecutivaPiso3(
            Transform padre, string nombreSala, string placaEscritorio,
            float xMin, float xMax, float zMin, float zMax, float y,
            bool esDecanato, Transform waypointsParent, string wpName)
        {
            float xLo = Mathf.Min(xMin, xMax);
            float xHi = Mathf.Max(xMin, xMax);
            float zLo = Mathf.Min(zMin, zMax);
            float zHi = Mathf.Max(zMin, zMax);
            float ancho = xHi - xLo;
            float prof = zHi - zLo;
            float cx = (xLo + xHi) * 0.5f;
            float cz = (zLo + zHi) * 0.5f;
            // Signo simétrico: +1 en Decanato (-Z, pared interior al lado +Z), -1 en Vicedecanato (+Z, pared interior al lado -Z)
            float sInt = esDecanato ? 1f : -1f;

            // Materiales ejecutivos de acabado realista reutilizables
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material matCaoba = ObtenerOCrearMaterial(esDecanato ? "Mat_M236_MaderaCaoba" : "Mat_M236_MaderaNogal", urpLit, esDecanato ? new Color(0.28f, 0.13f, 0.06f) : new Color(0.36f, 0.21f, 0.11f), 0.72f, 0.08f);
            Material matCueroNegro = ObtenerOCrearMaterial("Mat_M236_CueroEjecutivo", urpLit, new Color(0.11f, 0.11f, 0.13f), 0.62f, 0.10f);
            Material matDorado = ObtenerOCrearMaterial("Mat_M236_BronceDorado", urpLit, new Color(0.84f, 0.68f, 0.24f), 0.85f, 0.80f);
            Material matAlfombra = ObtenerOCrearMaterial(esDecanato ? "Mat_M236_AlfombraDecano" : "Mat_M236_AlfombraVice", urpLit,
                esDecanato ? new Color(0.42f, 0.10f, 0.14f) : new Color(0.12f, 0.20f, 0.36f), 0.08f, 0.0f);
            Material matPantalla = ObtenerOCrearMaterial("Mat_M236_PantallaEncendida", urpLit, new Color(0.32f, 0.62f, 0.96f), 0.90f, 0.10f, new Color(0.22f, 0.48f, 0.85f) * 1.4f);
            Material matLampara = ObtenerOCrearMaterial("Mat_M236_PantallaLampara", urpLit, new Color(1.0f, 0.93f, 0.74f), 0.25f, 0.0f, new Color(1.0f, 0.88f, 0.62f) * 1.6f);
            Material matSofa = ObtenerOCrearMaterial(esDecanato ? "Mat_M236_SofaDecano" : "Mat_M236_SofaVice", urpLit,
                esDecanato ? new Color(0.24f, 0.16f, 0.12f) : new Color(0.20f, 0.24f, 0.30f), 0.42f, 0.05f);
            Material matMaceta = ObtenerOCrearMaterial("Mat_M236_MacetaCeramica", urpLit, new Color(0.76f, 0.72f, 0.66f), 0.45f, 0.05f);

            GameObject sala = CrearContenedor($"Oficina_{nombreSala.Replace(" ", "_")}", padre);

            // 1. PAREDES Y MAMPARA DE VIDRIO DE INGRESO (lado Oeste hacia Hall Piso 3, fiel a PISO 3.mp4!)
            // En Vicedecanato (+Z), desplazamos el vano de la puerta hacia el Hall despejado (zLo + 1.80m = +3.93m)
            // para evitar que Ambiente Este P3 (Z >= +5.74m) obstruya la entrada!
            float anchoVano = 2.2f;
            float zPuerta = esDecanato ? cz : (zLo + 1.80f);
            float zVanoMin = zPuerta - anchoVano * 0.5f;
            float zVanoMax = zPuerta + anchoVano * 0.5f;

            // Tramo de mampara de vidrio a cada lado del vano + dintel y puerta abatible exactamente en zPuerta
            CrearParedConPuerta("MamparaVidrio_Ingreso", sala.transform, new Vector3(xLo, y, zPuerta), anchoVano, false, anchoVano, 2.45f, matVidrio, true, false, false, false);
            if (zVanoMin > zLo + 0.05f)
            {
                float largoTramo1 = zVanoMin - zLo;
                CrearCaja("MamparaVidrio_LadoLo", sala.transform, new Vector3(xLo, y + AlturaPiso * 0.5f, zLo + largoTramo1 * 0.5f), new Vector3(GrosorPared, AlturaPiso, largoTramo1), matVidrio, true);
            }
            if (zHi > zVanoMax + 0.05f)
            {
                float largoTramo2 = zHi - zVanoMax;
                CrearCaja("MamparaVidrio_LadoHi", sala.transform, new Vector3(xLo, y + AlturaPiso * 0.5f, zVanoMax + largoTramo2 * 0.5f), new Vector3(GrosorPared, AlturaPiso, largoTramo2), matVidrio, true);
            }
            // Marcos verticales de aluminio flanqueando la puerta de vidrio
            CrearCaja("MarcoAlu_Ingreso_1", sala.transform, new Vector3(xLo, y + AlturaPiso * 0.5f, zVanoMin - 0.05f), new Vector3(0.10f, AlturaPiso, 0.10f), matAluminio, false);
            CrearCaja("MarcoAlu_Ingreso_2", sala.transform, new Vector3(xLo, y + AlturaPiso * 0.5f, zVanoMax + 0.05f), new Vector3(0.10f, AlturaPiso, 0.10f), matAluminio, false);
            CrearLetreroAula(sala.transform, esDecanato ? "DECANATO FICCT\nIng. Miguel Peinado" : "VICEDECANATO\nFICCT - UAGRM",
                new Vector3(xLo - 0.16f, y + 2.86f, zPuerta), Quaternion.Euler(0f, 90f, 0f));

            // Pared interior que separa la oficina del pasillo de la Escalera Caracol
            float zParedInt = esDecanato ? zHi : zLo;
            CrearCaja("Pared_Interior", sala.transform, new Vector3(cx, y + AlturaPiso * 0.5f, zParedInt), new Vector3(ancho, AlturaPiso, GrosorPared), matParedInterior, true);

            // Zócalo elegante de madera oscura en la pared interior
            CrearCaja("Zocalo_Madera", sala.transform, new Vector3(cx, y + 0.12f, zParedInt - sInt * 0.13f), new Vector3(ancho - 0.4f, 0.24f, 0.04f), matCaoba, false);

            // 2. ALFOMBRA EJECUTIVA CENTRAL CON BORDE DORADO (sin collider para no afectar NavMesh)
            CrearCaja("Alfombra_BordeDorado", sala.transform, new Vector3(cx + 0.5f, y + 0.008f, cz), new Vector3(5.6f, 0.014f, 4.8f), matDorado, false);
            CrearCaja("Alfombra_Ejecutiva", sala.transform, new Vector3(cx + 0.5f, y + 0.012f, cz), new Vector3(5.35f, 0.016f, 4.55f), matAlfombra, false);

            // 3. ESCRITORIO EJECUTIVO EN "L" (x = 23.40, orientado hacia la puerta -X donde entra el jugador!)
            float xDesk = 23.40f;
            GameObject desk = CrearContenedor("Escritorio_Ejecutivo", sala.transform);
            desk.transform.position = new Vector3(xDesk, y, cz);
            // Tablero principal de madera caoba + cubierta de cuero negro central
            CrearCaja("Tablero_Principal", desk.transform, new Vector3(0f, 0.76f, 0f), new Vector3(1.00f, 0.06f, 2.55f), matCaoba, true);
            CrearCaja("Pad_Cuero_Escritorio", desk.transform, new Vector3(-0.05f, 0.795f, 0f), new Vector3(0.55f, 0.01f, 0.95f), matCueroNegro, false);
            // Panel frontal faldón + cajoneras laterales con tiradores dorados
            CrearCaja("Panel_Frontal", desk.transform, new Vector3(-0.42f, 0.38f, 0f), new Vector3(0.08f, 0.72f, 2.40f), matCaoba, true);
            CrearCaja("Cajonera_Izq", desk.transform, new Vector3(0.05f, 0.38f, -1.00f), new Vector3(0.86f, 0.72f, 0.48f), matCaoba, true);
            CrearCaja("Cajonera_Der", desk.transform, new Vector3(0.05f, 0.38f, 1.00f), new Vector3(0.86f, 0.72f, 0.48f), matCaoba, true);
            // Ala lateral en "L" (solo hacia el lado exterior para dejar 100% libre el paso de salida del Decano/Vicedecano!)
            CrearCaja("Ala_Lateral_L", desk.transform, new Vector3(0.65f, 0.74f, -sInt * 1.48f), new Vector3(1.15f, 0.05f, 0.56f), matCaoba, true);
            CrearCaja("Soporte_Ala_L", desk.transform, new Vector3(1.12f, 0.37f, -sInt * 1.48f), new Vector3(0.10f, 0.74f, 0.52f), matCaoba, true);
            // Placa ejecutiva de bronce sobre el escritorio ("DECANO - ING. MIGUEL PEINADO")
            CrearCaja("Placa_Bronce_Base", desk.transform, new Vector3(-0.32f, 0.84f, 0f), new Vector3(0.10f, 0.11f, 0.72f), matDorado, false);
            CrearLetrero3D("Texto_Placa_Desk", desk.transform, placaEscritorio, new Vector3(-0.38f, 0.84f, 0f), Quaternion.Euler(0f, 90f, 0f), 0.78f, Color.black);

            // 4. EQUIPAMIENTO DE TRABAJO SOBRE EL ESCRITORIO (Monitor encendido, teclado, mouse, lámpara cálida, carpetas y taza)
            CrearCaja("Monitor_Base", desk.transform, new Vector3(-0.08f, 0.81f, 0.05f), new Vector3(0.18f, 0.03f, 0.24f), matMetalOscuro, false);
            CrearCaja("Monitor_Cuello", desk.transform, new Vector3(-0.12f, 0.94f, 0.05f), new Vector3(0.04f, 0.24f, 0.06f), matMetalOscuro, false);
            CrearCaja("Monitor_Marco", desk.transform, new Vector3(-0.10f, 1.12f, 0.05f), new Vector3(0.05f, 0.40f, 0.68f), matMetalOscuro, false);
            CrearCaja("Monitor_Pantalla", desk.transform, new Vector3(-0.07f, 1.12f, 0.05f), new Vector3(0.02f, 0.34f, 0.62f), matPantalla, false);
            CrearCaja("Teclado", desk.transform, new Vector3(0.18f, 0.805f, 0.02f), new Vector3(0.16f, 0.02f, 0.44f), matMetalOscuro, false);
            CrearCaja("Mouse", desk.transform, new Vector3(0.18f, 0.805f, -0.32f), new Vector3(0.10f, 0.025f, 0.06f), matMetalOscuro, false);
            // Lámpara ejecutiva de escritorio con luz puntual cálida suave
            CrearCaja("Lampara_Base", desk.transform, new Vector3(-0.18f, 0.81f, -0.88f), new Vector3(0.18f, 0.04f, 0.18f), matDorado, false);
            CrearCaja("Lampara_Poste", desk.transform, new Vector3(-0.18f, 1.02f, -0.88f), new Vector3(0.04f, 0.38f, 0.04f), matDorado, false);
            CrearCaja("Lampara_Pantalla", desk.transform, new Vector3(-0.12f, 1.24f, -0.88f), new Vector3(0.24f, 0.16f, 0.24f), matLampara, false);
            // Carpetas apiladas + taza de café
            CrearCaja("Carpeta_1", desk.transform, new Vector3(-0.05f, 0.805f, 0.78f), new Vector3(0.32f, 0.03f, 0.24f), matAzulFICCT, false);
            CrearCaja("Carpeta_2", desk.transform, new Vector3(-0.03f, 0.835f, 0.76f), new Vector3(0.30f, 0.025f, 0.22f), matBlancoPuro, false);
            CrearCaja("Carpeta_3", desk.transform, new Vector3(-0.06f, 0.86f, 0.79f), new Vector3(0.30f, 0.025f, 0.22f), matBanderaRojo, false);
            CrearCaja("Taza_Cafe", desk.transform, new Vector3(0.24f, 0.84f, 0.52f), new Vector3(0.08f, 0.10f, 0.08f), matBlancoPuro, false);

            // 5. SILLA GERENCIAL ERGONÓMICA DETRÁS DEL ESCRITORIO (donde se sienta el Decano / Vicedecano, sin collider bloqueante!)
            GameObject silla = CrearContenedor("Silla_Gerencial", sala.transform);
            silla.transform.position = new Vector3(24.48f, y, cz);
            CrearCaja("Base_Estrella_1", silla.transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.62f, 0.05f, 0.08f), matAluminio, false);
            CrearCaja("Base_Estrella_2", silla.transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.08f, 0.05f, 0.62f), matAluminio, false);
            CrearCaja("Piston", silla.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.08f, 0.36f, 0.08f), matMetalOscuro, false);
            CrearCaja("Asiento_Cuero", silla.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.56f, 0.10f, 0.56f), matCueroNegro, false);
            CrearCaja("Respaldo_Alto", silla.transform, new Vector3(0.26f, 0.96f, 0f), new Vector3(0.10f, 0.95f, 0.54f), matCueroNegro, false);
            CrearCaja("Apoyabrazos_Izq", silla.transform, new Vector3(0.02f, 0.66f, -0.30f), new Vector3(0.46f, 0.06f, 0.07f), matCueroNegro, false);
            CrearCaja("Apoyabrazos_Der", silla.transform, new Vector3(0.02f, 0.66f, 0.30f), new Vector3(0.46f, 0.06f, 0.07f), matCueroNegro, false);

            // 6. DOS SILLONES DE VISITAS FRENTE AL ESCRITORIO (dejando amplio pasillo desde la puerta)
            for (int v = -1; v <= 1; v += 2)
            {
                GameObject vis = CrearContenedor($"Silla_Visita_{(v < 0 ? 1 : 2)}", sala.transform);
                vis.transform.position = new Vector3(21.85f, y, cz + v * 0.78f);
                CrearCaja("Asiento", vis.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.50f, 0.08f, 0.50f), matSofa, true);
                CrearCaja("Respaldo", vis.transform, new Vector3(-0.22f, 0.78f, 0f), new Vector3(0.08f, 0.64f, 0.50f), matSofa, false);
                CrearCaja("Pata_1", vis.transform, new Vector3(-0.20f, 0.22f, -0.20f), new Vector3(0.05f, 0.44f, 0.05f), matMetalOscuro, false);
                CrearCaja("Pata_2", vis.transform, new Vector3(0.20f, 0.22f, 0.20f), new Vector3(0.05f, 0.44f, 0.05f), matMetalOscuro, false);
                CrearCaja("Pata_3", vis.transform, new Vector3(-0.20f, 0.22f, 0.20f), new Vector3(0.05f, 0.44f, 0.05f), matMetalOscuro, false);
                CrearCaja("Pata_4", vis.transform, new Vector3(0.20f, 0.22f, -0.20f), new Vector3(0.05f, 0.44f, 0.05f), matMetalOscuro, false);
            }

            // 7. LIBRERO / ESTANTERÍA EJECUTIVA CON LIBROS DE COLORES (pegada a la pared interior)
            float zLib = zParedInt - sInt * 0.36f;
            GameObject lib = CrearContenedor("Estanteria_Libros", sala.transform);
            lib.transform.position = new Vector3(21.4f, y, zLib);
            CrearCaja("Fondo_Librero", lib.transform, new Vector3(0f, 1.25f, sInt * 0.16f), new Vector3(3.2f, 2.5f, 0.06f), matCaoba, true);
            CrearCaja("Lateral_Izq", lib.transform, new Vector3(-1.58f, 1.25f, 0f), new Vector3(0.08f, 2.5f, 0.38f), matCaoba, true);
            CrearCaja("Lateral_Der", lib.transform, new Vector3(1.58f, 1.25f, 0f), new Vector3(0.08f, 2.5f, 0.38f), matCaoba, true);
            Material[] matsLibros = { matAzulFICCT, matBanderaRojo, matBanderaVerde, matBanderaAmarillo, matBlancoPuro, matDorado };
            for (int rep = 0; rep < 5; rep++)
            {
                float yr = 0.35f + rep * 0.48f;
                CrearCaja($"Repisa_{rep}", lib.transform, new Vector3(0f, yr, 0f), new Vector3(3.16f, 0.05f, 0.36f), matCaoba, false);
                if (rep < 4)
                {
                    for (int b = 0; b < 8; b++)
                    {
                        float bx = -1.25f + b * 0.34f;
                        float bh = 0.26f + ((rep + b) % 3) * 0.04f;
                        CrearCaja($"Libro_{rep}_{b}", lib.transform, new Vector3(bx, yr + 0.03f + bh * 0.5f, 0f),
                            new Vector3(0.24f, bh, 0.22f), matsLibros[(rep * 3 + b) % matsLibros.Length], false);
                    }
                }
            }

            // 8. SOFÁ DE VISITAS + MESITA DE CENTRO EN LA ZONA LATERAL EXTERIOR
            float zSofa = (esDecanato ? zLo : zHi) + sInt * 0.72f;
            GameObject sofa = CrearContenedor("Sofa_Ejecutivo", sala.transform);
            sofa.transform.position = new Vector3(20.4f, y, zSofa);
            CrearCaja("Asiento_Sofa", sofa.transform, new Vector3(0f, 0.36f, 0f), new Vector3(2.2f, 0.34f, 0.78f), matSofa, true);
            CrearCaja("Respaldo_Sofa", sofa.transform, new Vector3(0f, 0.72f, -sInt * 0.32f), new Vector3(2.2f, 0.62f, 0.16f), matSofa, true);
            CrearCaja("Brazo_Sofa_Izq", sofa.transform, new Vector3(-1.02f, 0.56f, 0f), new Vector3(0.18f, 0.44f, 0.78f), matSofa, false);
            CrearCaja("Brazo_Sofa_Der", sofa.transform, new Vector3(1.02f, 0.56f, 0f), new Vector3(0.18f, 0.44f, 0.78f), matSofa, false);
            // Mesita de centro con tapa de vidrio frente al sofá
            CrearCaja("Mesita_Centro_Vidrio", sala.transform, new Vector3(20.4f, y + 0.44f, zSofa + sInt * 0.95f), new Vector3(1.15f, 0.05f, 0.60f), matVidrio, false);
            CrearCaja("Mesita_Centro_Base", sala.transform, new Vector3(20.4f, y + 0.21f, zSofa + sInt * 0.95f), new Vector3(0.85f, 0.40f, 0.40f), matCaoba, true);

            // 9. CUADRO INSTITUCIONAL ENMARCADO EN DORADO DETRÁS DEL DESPACHO + BANDERAS DE PIE (EN DECANATO)
            CrearCaja("Cuadro_MarcoDorado", sala.transform, new Vector3(xHi - 0.16f, y + 2.05f, cz), new Vector3(0.06f, 1.05f, 1.55f), matDorado, false);
            CrearCaja("Cuadro_FondoAzul", sala.transform, new Vector3(xHi - 0.19f, y + 2.05f, cz), new Vector3(0.04f, 0.88f, 1.38f), matAzulFICCT, false);
            CrearLetrero3D("Cuadro_Texto", sala.transform, esDecanato ? "UAGRM\nDECANATO FICCT\nMÓDULO 236" : "UAGRM\nVICEDECANATO\nFICCT",
                new Vector3(xHi - 0.23f, y + 2.05f, cz), Quaternion.Euler(0f, 90f, 0f), 1.45f, Color.white);

            if (esDecanato)
            {
                // Banderas institucionales de Bolivia y Santa Cruz en astas doradas de despacho detrás del Decano
                CrearBanderaDespacho("Bandera_Despacho_Bolivia", sala.transform, new Vector3(xHi - 0.55f, y, zLo + 1.05f), matDorado, matBanderaRojo, matBanderaAmarillo, matBanderaVerde);
                CrearBanderaDespacho("Bandera_Despacho_SantaCruz", sala.transform, new Vector3(xHi - 0.55f, y, zHi - 1.05f), matDorado, matBanderaVerde, matBlancoPuro, matBanderaVerde);
            }

            // 10. PLANTA ORNAMENTAL EN MACETA EN LA ESQUINA DEL FONDO (100% libre del paso de la puerta!)
            GameObject planta = CrearContenedor("Planta_Ornamental", sala.transform);
            planta.transform.position = new Vector3(xHi - 0.85f, y, zParedInt - sInt * 0.72f);
            CrearCaja("Maceta", planta.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.42f, 0.48f, 0.42f), matMaceta, true);
            CrearCaja("Tallo_Planta", planta.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.08f, 0.45f, 0.08f), matTronco, false);
            GameObject follaje = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            follaje.name = "Follaje";
            follaje.transform.SetParent(planta.transform, false);
            follaje.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            follaje.transform.localScale = new Vector3(0.75f, 0.85f, 0.75f);
            follaje.GetComponent<Renderer>().sharedMaterial = matArbusto;
            Object.DestroyImmediate(follaje.GetComponent<Collider>());

            // Waypoint de navegación en el centro despejado de la oficina
            CrearAncla(wpName, waypointsParent, new Vector3(xLo + 1.8f, y + 0.05f, cz));
        }

        /// <summary>
        /// Crea una bandera de despacho interior sobre pedestal dorado de 2.3 m de altura.
        /// </summary>
        static void CrearBanderaDespacho(string nombre, Transform padre, Vector3 pos, Material matOro, Material f1, Material f2, Material f3)
        {
            GameObject b = CrearContenedor(nombre, padre);
            b.transform.position = pos;
            CrearCaja("Pedestal", b.transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.36f, 0.12f, 0.36f), matOro, false);
            CrearCaja("Asta_Dorada", b.transform, new Vector3(0f, 1.18f, 0f), new Vector3(0.05f, 2.25f, 0.05f), matOro, false);
            CrearCaja("Pano_1", b.transform, new Vector3(-0.22f, 2.02f, 0f), new Vector3(0.42f, 0.18f, 0.04f), f1, false);
            CrearCaja("Pano_2", b.transform, new Vector3(-0.22f, 1.84f, 0f), new Vector3(0.42f, 0.18f, 0.04f), f2, false);
            CrearCaja("Pano_3", b.transform, new Vector3(-0.22f, 1.66f, 0f), new Vector3(0.42f, 0.18f, 0.04f), f3, false);
        }

        // =========================================================================
        // 3. 2 ASCENSORES EMBEBIDOS DENTRO DEL EDIFICIO (LADO PARQUEO +Z, AL RAS) + LETREROS PISO #X
        // =========================================================================
        /// <summary>
        /// Construye el núcleo de 2 ascensores embebido completamente dentro del bloque principal en el
        /// lado Parqueo (+Z, sin sobresalir de la fachada). Genera la caja estructural de los 5 niveles,
        /// la caseta técnica de máquinas sobre el techo, las puertas corredizas crema de ambos ascensores,
        /// las placas azules de identificación de piso y el aviso de seguridad contra incendio en cada nivel.
        /// </summary>
        static void ConstruirTorreDosAscensores(Transform raiz)
        {
            // Contenedor principal del núcleo de ascensores
            GameObject cont = CrearContenedor("Torre_2_Ascensores", raiz);
            // Altura exacta del edificio (5 * 3.6 = 18.0 m) para quedar al ras del techo
            float altoEdificio = CantidadPisos * AlturaPiso; // 18.0m (al ras del edificio, NO sobresale de la fachada!)
            // Límites X según plano SVG [660..790] y cálculo del centro y ancho (~6.56 m)
            float x0 = SvgX(660f);
            float x1 = SvgX(790f);
            float xCentro = (x0 + x1) * 0.5f;
            float ancho = x1 - x0; // ~6.56m
            // Profundidad en Z: frente mirando al Hall (+5.74 m) y fondo retranqueado dentro de la fachada (+9.45 m)
            float zFrente = SvgZ(145f); // ~ +5.74m (deja paso cómodo de ~2.1m en el Pasillo Continuo hacia el Hall!)
            float zFondoInt = ZParqueo - 0.55f; // +9.45m: 100% DENTRO del edificio, sin sobresalir hacia el Parqueo!
            float prof = Mathf.Abs(zFondoInt - zFrente);
            float zCentroTorre = (zFrente + zFondoInt) * 0.5f;

            // Muros interiores gris carbón envolviendo el hueco de los 2 ascensores (fondo y ambos laterales con collider)
            CrearCaja("TorreAscensor_Fondo", cont.transform, new Vector3(xCentro, altoEdificio * 0.5f, zFondoInt), new Vector3(ancho, altoEdificio, 0.24f), matGrisOscuro, true);
            CrearCaja("TorreAscensor_Izq", cont.transform, new Vector3(x0, altoEdificio * 0.5f, zCentroTorre), new Vector3(0.24f, altoEdificio, prof), matGrisOscuro, true);
            CrearCaja("TorreAscensor_Der", cont.transform, new Vector3(x1, altoEdificio * 0.5f, zCentroTorre), new Vector3(0.24f, altoEdificio, prof), matGrisOscuro, true);

            // Pequeña caseta técnica de máquinas del ascensor SOLO sobre el techo (como en la Maqueta Foto 1 y Foto 5!)
            CrearCaja("Caseta_Maquinas_Ascensor_Techo", cont.transform, new Vector3(xCentro, altoEdificio + 1.45f, zCentroTorre), new Vector3(ancho * 0.72f, 2.9f, prof * 0.92f), matGrisOscuro, false);

            // Recorre los 5 pisos (0=PB hasta 4=Piso 4) armando el frente visible desde el Hall Central (-Z)
            for (int p = 0; p < CantidadPisos; p++)
            {
                float y = p * AlturaPiso;
                // Muro frontal sólido del foso en este nivel (con collider para impedir entrar al hueco del ascensor)
                CrearCaja($"Asc_Frente_P{p}", cont.transform, new Vector3(xCentro, y + AlturaPiso * 0.5f, zFrente), new Vector3(ancho, AlturaPiso, 0.24f), matGrisOscuro, true);

                // Dos juegos de puertas corredizas metálicas crema (a = -1 -> Ascensor 1 izquierda; a = +1 -> Ascensor 2 derecha)
                for (int a = -1; a <= 1; a += 2)
                {
                    float ax = xCentro + a * 1.45f;
                    // Hoja izquierda y hoja derecha ligeramente adelantadas (-0.14 en Z) sobre la cara del muro gris
                    CrearCaja($"Ascensor_{(a < 0 ? 1 : 2)}_HojaIzq_P{p}", cont.transform, new Vector3(ax - 0.36f, y + 1.15f, zFrente - 0.14f), new Vector3(0.68f, 2.30f, 0.06f), matAscensorPuerta, false);
                    CrearCaja($"Ascensor_{(a < 0 ? 1 : 2)}_HojaDer_P{p}", cont.transform, new Vector3(ax + 0.36f, y + 1.15f, zFrente - 0.14f), new Vector3(0.68f, 2.30f, 0.06f), matAscensorPuerta, false);
                }

                // Placa oficial AZUL MARINO "PLANTA BAJA" o "PISO #X ←───→" mirando al Hall (-Z) para orientar al usuario
                string etqPiso = p == 0 ? "PLANTA BAJA\n←─────→" : $"PISO #{p}\n←─────→";
                GameObject placa = CrearContenedor($"Placa_Piso_{p}", cont.transform);
                placa.transform.position = new Vector3(xCentro, y + 2.95f, zFrente - 0.16f);
                CrearCaja("FondoAzul", placa.transform, Vector3.zero, new Vector3(2.8f, 0.72f, 0.05f), matAzulFICCT, false);
                CrearLetrero3D("TextoPiso", placa.transform, etqPiso, new Vector3(0f, 0f, -0.035f), Quaternion.identity, 2.1f, Color.white);

                // Aviso preventivo en color amarillo brillante sobre las puertas recordando el protocolo de incendio
                CrearLetrero3D($"Aviso_Ascensor_P{p}", cont.transform, "NO USE EL ASCENSOR EN INCENDIO",
                    new Vector3(xCentro, y + 2.42f, zFrente - 0.16f), Quaternion.identity, 1.35f, new Color(1f, 0.85f, 0.2f));
            }
        }

        // =========================================================================
        // 4. GRAN ESCALERA UNIFICADA EN TORRE SOBRESALIENTE (LADO IZQUIERDO / CANCHA -Z, PB -> P1 -> P2 -> P3 -> P4)
        //    Fiel a los videos reales (PISO 1.mp4 / PISO 3.mp4) y planos:
        //    En TODOS los pisos, el tramo IZQUIERDO (+X) sube al descanso y el tramo DERECHO (-X) continúa al piso superior.
        // =========================================================================
        /// <summary>
        /// Construye la envolvente exterior de la torre sobresaliente de escaleras (lado Cancha -Z,
        /// único volumen que sobresale 2.4 m hacia afuera del edificio y 3.2 m por encima del techo)
        /// y delega la creación de los tramos, descansos y rampas navegables a ConstruirNucleoEscaleraSwitchback.
        /// </summary>
        static void ConstruirEscalerasReales(Transform raiz, List<Light> lucesNormales, List<Light> lucesEmergencia)
        {
            // Contenedor padre para toda la caja de escaleras del edificio
            GameObject cont = CrearContenedor("Escaleras_Modulo236", raiz);
            // Altura total de la torre sobresaliente (18.0 + 3.2 = 21.2 m)
            float altoTorreEsc = CantidadPisos * AlturaPiso + 3.2f; // Sobresale ~3.2m sobre el techo como en la maqueta!
            // Límites X exactos del hueco de escalera en el plano SVG [580..830]
            float xTorreMin = SvgX(580f);
            float xTorreMax = SvgX(830f);
            float xTorreCentro = (xTorreMin + xTorreMax) * 0.5f;
            float anchoTorre = xTorreMax - xTorreMin;

            // Coordenadas Z: entrada desde el Hall Central (-3.62 m) hasta el muro exterior saliente (-12.40 m)
            float zHall = SvgZ(365f);          // ~ -3.62m (entrada desde Hall Central)
            float zTorreExt = ZCancha - 2.40f; // -12.40m (ÚNICO bloque que sobresale 2.4m fuera de la fachada lado Cancha!)
            float zFondoEsc = zTorreExt + 0.30f; // -12.10m (profundidad interior = 8.48m -> escaleras amplias y suaves!)
            float profSaliente = ZCancha - zTorreExt;

            // Envolvente gris carbón oscuro de la TORRE SOBRESALIENTE DE ESCALERAS (muros de cierre, techo, frente superior y piso saliente de PB)
            CrearCaja("TorreEscaleras_MuroFondoExt", cont.transform, new Vector3(xTorreCentro, altoTorreEsc * 0.5f, zTorreExt), new Vector3(anchoTorre + 0.3f, altoTorreEsc, 0.28f), matGrisOscuro, true);
            CrearCaja("TorreEscaleras_MuroOesteExt", cont.transform, new Vector3(xTorreMin, altoTorreEsc * 0.5f, (zHall + zTorreExt) * 0.5f), new Vector3(0.28f, altoTorreEsc, Mathf.Abs(zHall - zTorreExt)), matGrisOscuro, true);
            CrearCaja("TorreEscaleras_MuroEsteExt", cont.transform, new Vector3(xTorreMax, altoTorreEsc * 0.5f, (zHall + zTorreExt) * 0.5f), new Vector3(0.28f, altoTorreEsc, Mathf.Abs(zHall - zTorreExt)), matGrisOscuro, true);
            CrearCaja("TorreEscaleras_Techo", cont.transform, new Vector3(xTorreCentro, altoTorreEsc, (zHall + zTorreExt) * 0.5f), new Vector3(anchoTorre + 0.4f, 0.32f, Mathf.Abs(zHall - zTorreExt) + 0.3f), matGrisOscuro, false);
            CrearCaja("TorreEscaleras_FrenteSobreTecho", cont.transform, new Vector3(xTorreCentro, CantidadPisos * AlturaPiso + 1.6f, zHall), new Vector3(anchoTorre + 0.3f, 3.2f, 0.24f), matGrisOscuro, false);
            CrearCaja("TorreEscaleras_PisoSalientePB", cont.transform, new Vector3(xTorreCentro, -GrosorLosa * 0.5f, ZCancha - profSaliente * 0.5f), new Vector3(anchoTorre, GrosorLosa, profSaliente), matPisoInterior, true);

            // UNA SOLA GRAN ESCALERA DOBLE ANCHA (svgX 584..826) conectando PB (0) -> P1 -> P2 -> P3 -> P4 (4) de forma idéntica en todos los pisos!
            ConstruirNucleoEscaleraSwitchback("Escalera_Principal_Modulo236", SvgX(584f), SvgX(826f), zHall, zFondoEsc, 0, CantidadPisos - 1, cont.transform, lucesNormales, lucesEmergencia);
        }

        /// <summary>
        /// Construye un núcleo vertical de escaleras tipo "switchback" (en U, ida y vuelta) desde
        /// pisoInicio hasta pisoFin. Por cada piso crea: Tramo 1 (sube al descanso intermedio a media altura),
        /// la losa de descanso con collider, Tramo 2 (sube del descanso al piso superior), el murete central
        /// divisorio y las luces normal/emergencia; además añade el cierre inferior y la baranda de tope en P4.
        /// </summary>
        static void ConstruirNucleoEscaleraSwitchback(string nombre, float xMin, float xMax, float zEntrada, float zFondo, int pisoInicio, int pisoFin, Transform padre, List<Light> lucesNormales, List<Light> lucesEmergencia)
        {
            // Contenedor de todo el núcleo de escalera switchback
            GameObject cont = CrearContenedor(nombre, padre);
            // Calcula el centro, ancho total de la caja y ancho de cada uno de los dos tramos paralelos (descontando 0.35 m de murete/holgura)
            float xCentro = (xMin + xMax) * 0.5f;
            float anchoCaja = xMax - xMin;
            float anchoTramo = (anchoCaja - 0.35f) * 0.5f;
            // Mirando de frente a la escalera (-Z): +X es IZQUIERDA (sube Tramo 1 al descanso), -X es DERECHA (continúa Tramo 2 al piso superior)
            float xTramo1 = xCentro + anchoTramo * 0.5f + 0.08f;
            float xTramo2 = xCentro - anchoTramo * 0.5f - 0.08f;

            // Define el borde donde terminan los peldaños y comienza el descanso intermedio (run horizontal = 4.6 m)
            // zEntrada ~ -3.62, zFondo ~ -12.10 -> run hacia -Z de 4.6m (zEntrada a zEntrada - 4.6 = -8.22), descanso amplio [-8.22..-12.10]!
            float zDescansoBorde = zEntrada - 4.6f;

            // Genera los tramos de conexión para cada salto de piso (p = 0->1, 1->2, 2->3, 3->4)
            for (int p = pisoInicio; p < pisoFin; p++)
            {
                // Elevaciones: base del piso p, media altura (descanso) y base del piso p+1
                float yBase = p * AlturaPiso;
                float yMedio = yBase + AlturaPiso * 0.5f;
                float ySup = (p + 1) * AlturaPiso;

                // Tramo 1: avanza en -Z desde zEntrada (yBase) hasta zDescansoBorde (yMedio) -> pendiente suave ~21.4° (atan(1.8/4.6))
                CrearTramoEscalera($"Tramo1_P{p}_a_P{p + 1}", cont.transform, xTramo1, anchoTramo, zEntrada, yBase, zDescansoBorde, yMedio);

                // Descanso intermedio sólido (con collider para caminar y conectar el NavMesh entre Tramo 1 y Tramo 2)
                float profDesc = Mathf.Abs(zDescansoBorde - zFondo);
                CrearCaja($"Descanso_P{p}", cont.transform, new Vector3(xCentro, yMedio - GrosorLosa * 0.5f, (zDescansoBorde + zFondo) * 0.5f),
                    new Vector3(anchoCaja, GrosorLosa, profDesc), matEscalera, true);

                // Tramo 2: regresa en +Z desde zDescansoBorde (yMedio) hasta zEntrada (ySup) desembocando en el Hall del piso superior
                CrearTramoEscalera($"Tramo2_P{p}_a_P{p + 1}", cont.transform, xTramo2, anchoTramo, zDescansoBorde, yMedio, zEntrada, ySup);

                // Murete central divisorio entre Tramo 1 y Tramo 2 para evitar caídas o cruces laterales
                CrearCaja($"Murete_Central_P{p}", cont.transform, new Vector3(xCentro, yMedio, (zEntrada + zDescansoBorde) * 0.5f),
                    new Vector3(0.16f, AlturaPiso, 4.6f), matParedInterior, true);

                // Iluminación del cubo de escalera: una luz blanca normal y una luz roja de emergencia sobre cada descanso
                lucesNormales.Add(CrearLuz($"LuzNormal_{nombre}_P{p}", cont.transform, new Vector3(xCentro, yMedio + 2.6f, zDescansoBorde - 1.2f), new Color(0.96f, 0.98f, 1f), 4.0f, 12f));
                lucesEmergencia.Add(CrearLuz($"LuzEmer_{nombre}_P{p}", cont.transform, new Vector3(xCentro, yMedio + 2.4f, zDescansoBorde - 1.8f), new Color(1f, 0.14f, 0.10f), 0f, 12f));
            }

            // Cierre debajo del Tramo 2 en el nivel de arranque (Planta Baja) para evitar que el jugador o la IA queden atrapados bajo la rampa
            CrearCaja("Cierre_BajoTramo2", cont.transform, new Vector3(xTramo2, pisoInicio * AlturaPiso + 1.0f, zEntrada - 0.12f),
                new Vector3(anchoTramo, 2.0f, 0.20f), matGrisOscuro, true);

            // Baranda de seguridad en el borde superior (Piso 4) del lado Tramo 1 donde ya no sigue subiendo la escalera
            CrearBarandaTubular3Barras("Baranda_TopeSuperior", cont.transform, new Vector3(xTramo1, pisoFin * AlturaPiso, zEntrada), anchoTramo, true);
        }

        /// <summary>
        /// Crea un tramo individual de escalera entre (zInicio, yInicio) y (zFin, yFin) aplicando la
        /// técnica estándar de videojuegos "rampa física invisible + peldaños visuales sin colisión":
        ///   1) Una caja inclinada (Rampa_Colision_NavMesh) orientada con Quaternion.LookRotation a la
        ///      que se le eliminan MeshRenderer y MeshFilter, dejando solo su BoxCollider inclinado.
        ///      Esto garantiza un desplazamiento fluido del CharacterController y un NavMesh continuo.
        ///   2) 10 peldaños visuales (conCollider = false) distribuidos linealmente para el realismo visual.
        /// </summary>
        static void CrearTramoEscalera(string nombre, Transform padre, float xCentro, float ancho, float zInicio, float yInicio, float zFin, float yFin)
        {
            // Contenedor del tramo de escalera
            GameObject tramo = CrearContenedor(nombre, padre);

            // Calcula los puntos extremos p0 (arranque) y p1 (llegada), el vector dirección delta y la longitud con 0.30 m extra de solape en extremos
            Vector3 p0 = new Vector3(xCentro, yInicio, zInicio);
            Vector3 p1 = new Vector3(xCentro, yFin, zFin);
            Vector3 delta = p1 - p0;
            float longitud = delta.magnitude + 0.30f;
            // Calcula la rotación 3D que alinea el eje local +Z de la rampa con la pendiente de la escalera
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            float grosorRampa = 0.22f;
            // Desplaza el centro medio grosor hacia abajo a lo largo de la normal inclinada (rot * Vector3.up) para que la cara superior pase justo por p0 y p1
            Vector3 centroRampa = (p0 + p1) * 0.5f - (rot * Vector3.up) * (grosorRampa * 0.5f);

            // Crea la rampa física invisible que usarán el jugador y el horneador del NavMeshSurface
            GameObject rampa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rampa.name = "Rampa_Colision_NavMesh";
            rampa.transform.SetParent(tramo.transform, false);
            rampa.transform.position = centroRampa;
            rampa.transform.rotation = rot;
            rampa.transform.localScale = new Vector3(ancho, grosorRampa, longitud);
            rampa.layer = capaEscenario;
            // Elimina los componentes visuales dejando únicamente el BoxCollider en la escena
            Object.DestroyImmediate(rampa.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(rampa.GetComponent<MeshFilter>());

            // Genera los 10 escalones puramente visuales (sin collider) interpolando Y y Z uniformemente
            int peldanos = 10;
            float dz = (zFin - zInicio) / peldanos;
            float dy = (yFin - yInicio) / peldanos;
            for (int i = 0; i < peldanos; i++)
            {
                // Posición central del peldaño i (i + 0.5f para centrar cada bloque en su paso)
                float py = yInicio + dy * (i + 0.5f);
                float pz = zInicio + dz * (i + 0.5f);
                CrearCaja($"Peldano_{i + 1}", tramo.transform, new Vector3(xCentro, py, pz), new Vector3(ancho, Mathf.Abs(dy) + 0.08f, Mathf.Abs(dz) + 0.04f), matEscalera, false);
            }
        }

        // =========================================================================
        // 5. FACHADAS EXTERIORES FIELES A LA MAQUETA Y FOTOS REALES
        // =========================================================================
        /// <summary>
        /// Agrega todos los detalles arquitectónicos exteriores que caracterizan visualmente al
        /// Módulo 236 real: retícula blanca de pilastras y aleros horizontales por piso, marco gris
        /// perimetral en la Entrada Principal, franjas plomo oscuro con el número gigante "236" en
        /// ambas caras, cornisas superiores, pórtico monumental de doble altura con las banderas de
        /// Santa Cruz y Bolivia, celosías metálicas frontales y unidades de aire acondicionado split.
        /// </summary>
        static void ConstruirFachadasReales(Transform raiz)
        {
            // Contenedor de toda la ornamentación y envolvente arquitectónica exterior
            GameObject cont = CrearContenedor("Fachadas_Reales_236", raiz);
            float altoTotal = CantidadPisos * AlturaPiso; // 18.0m

            // A) RETÍCULA BLANCA DE PILASTRAS Y ALEROS EN FACHADAS LARGAS PARQUEO (+Z) Y CANCHA (-Z)
            // Se detienen limpiamente en xFranjaMin para NO atravesar las franjas gris oscuro del número "236" en ambos lados!
            float xFranjaMin = XMax - 3.0f; // 23.0m
            // Recorre a lo largo del eje X colocando pilastras verticales cada 4.727 m (10 módulos exactos)
            for (float x = XMin; x <= xFranjaMin + 0.05f; x += 4.727f)
            {
                // Pilastra continua de 18 m de alto en fachada lado Parqueo (+Z)
                CrearCaja($"Pilastra_Parqueo_{x:F1}", cont.transform, new Vector3(x, altoTotal * 0.5f, ZParqueo + 0.28f), new Vector3(0.40f, altoTotal, 0.56f), matConcretoBlanco, true);
                // En fachada lado Cancha (-Z), omite las pilastras en la zona donde sobresale la torre de escaleras
                if (x < SvgX(575f) || x > SvgX(835f))
                {
                    CrearCaja($"Pilastra_Cancha_{x:F1}", cont.transform, new Vector3(x, altoTotal * 0.5f, ZCancha - 0.28f), new Vector3(0.40f, altoTotal, 0.56f), matConcretoBlanco, true);
                }
            }
            // Aleros horizontales blancos marcando cada losa entre pisos (P1 a P5)
            for (int p = 1; p <= CantidadPisos; p++)
            {
                float yLosa = p * AlturaPiso;
                // Alero blanco lado Parqueo: termina exactamente al borde de la franja gris "236" (sin líneas blancas encima del plomo!)
                float largoAleroParq = xFranjaMin - XMin + 0.2f;
                CrearCaja($"Alero_Parqueo_P{p}", cont.transform, new Vector3((XMin + xFranjaMin) * 0.5f, yLosa, ZParqueo + 0.34f), new Vector3(largoAleroParq, 0.28f, 0.66f), matConcretoBlanco, false);

                // Alero lado Cancha dividido en dos segmentos (Oeste y Este de la torre sobresaliente de escaleras)
                float xEscMin = SvgX(580f);
                float xEscMax = SvgX(830f);
                CrearCaja($"Alero_CanchaOeste_P{p}", cont.transform, new Vector3((XMin + xEscMin) * 0.5f, yLosa, ZCancha - 0.34f), new Vector3(xEscMin - XMin + 0.4f, 0.28f, 0.66f), matConcretoBlanco, false);
                CrearCaja($"Alero_CanchaEste_P{p}", cont.transform, new Vector3((xEscMax + xFranjaMin) * 0.5f, yLosa, ZCancha - 0.34f), new Vector3(xFranjaMin - xEscMax + 0.2f, 0.28f, 0.66f), matConcretoBlanco, false);
            }

            // B) MARCO GRIS OSCURO PERIMETRAL EN FACHADA DE ENTRADA (ESTE, X = +26) + FRANJAS PLOMO OSCURO CON "236" EN AMBOS LADOS (PARQUEO Y CANCHA)
            // Sin caras coplanares solapadas (cero z-fighting) y al ras en Z = ±10.74 sin líneas blancas encima (exacto a foto real!)
            float altoGris = altoTotal + 0.675f; // llega exacto a y = 18.675 (tope de cornisa y marco superior)
            CrearCaja("MarcoEntrada_Cancha", cont.transform, new Vector3(XMax + 0.45f, altoGris * 0.5f, ZCancha - 0.15f), new Vector3(1.1f, altoGris, 1.18f), matGrisOscuro, true);
            CrearCaja("MarcoEntrada_Parqueo_236", cont.transform, new Vector3(XMax + 0.45f, altoGris * 0.5f, ZParqueo + 0.15f), new Vector3(1.1f, altoGris, 1.18f), matGrisOscuro, true);
            CrearCaja("MarcoEntrada_Superior", cont.transform, new Vector3(XMax + 0.45f, altoTotal + 0.25f, 0f), new Vector3(1.1f, 0.85f, 20.30f), matGrisOscuro, false);

            // Franjas plomo oscuro lisas en ambas esquinas (Parqueo +Z y Cancha -Z) con el icónico número "236" blanco gigante
            float xMarcoOeste = XMax - 0.10f; // 25.90m (topa exacto con MarcoEntrada sin solaparse)
            float xFranjaCentro = (xFranjaMin + xMarcoOeste) * 0.5f;
            float anchoFranja = xMarcoOeste - xFranjaMin; // 2.90m + 1.10m del marco = 4.0m total de bloque plomo liso!
            CrearCaja("FranjaGris_Esquina_236_Parqueo", cont.transform, new Vector3(xFranjaCentro, altoGris * 0.5f, ZParqueo + 0.40f), new Vector3(anchoFranja, altoGris, 0.68f), matGrisOscuro, false);
            CrearLetrero3D("Numero_236_Parqueo", cont.transform, "236", new Vector3(xFranjaCentro + 0.35f, 7.2f, ZParqueo + 0.78f), Quaternion.Euler(0f, 180f, 0f), 14.0f, Color.white);

            CrearCaja("FranjaGris_Esquina_236_Cancha", cont.transform, new Vector3(xFranjaCentro, altoGris * 0.5f, ZCancha - 0.40f), new Vector3(anchoFranja, altoGris, 0.68f), matGrisOscuro, false);
            CrearLetrero3D("Numero_236_Cancha", cont.transform, "236", new Vector3(xFranjaCentro + 0.35f, 7.2f, ZCancha - 0.78f), Quaternion.identity, 14.0f, Color.white);

            // Cornisas plomo oscuro superiores coronando ambas fachadas largas desde XMin hasta xFranjaMin (al ras sin z-fighting)
            float xCornisaCentro = (XMin - 0.2f + xFranjaMin) * 0.5f;
            float largoCornisa = xFranjaMin - (XMin - 0.2f);
            CrearCaja("CornisaGris_Parqueo", cont.transform, new Vector3(xCornisaCentro, altoTotal + 0.25f, ZParqueo + 0.45f), new Vector3(largoCornisa, 0.85f, 0.58f), matGrisOscuro, false);
            CrearCaja("CornisaGris_Cancha", cont.transform, new Vector3(xCornisaCentro, altoTotal + 0.25f, ZCancha - 0.45f), new Vector3(largoCornisa, 0.85f, 0.58f), matGrisOscuro, false);

            // C) PÓRTICO MONUMENTAL DE DOBLE ALTURA EN LA ENTRADA PRINCIPAL (X = +26, Z = +0.3 — Maqueta Foto 5!)
            GameObject portico = CrearContenedor("Portico_Entrada_Monumental", cont.transform);
            float zEnt = SvgZ(287f);
            float altoPortico = AlturaPiso * 2.0f + 0.2f;
            // Dos columnas monumentales + viga superior + letrero institucional "MÓDULO 236 - FICCT"
            CrearCaja("Columna_Portico_Cancha", portico.transform, new Vector3(XMax + 1.8f, altoPortico * 0.5f, zEnt - 3.0f), new Vector3(1.1f, altoPortico, 0.90f), matGrisOscuro, true);
            CrearCaja("Columna_Portico_Parqueo", portico.transform, new Vector3(XMax + 1.8f, altoPortico * 0.5f, zEnt + 3.0f), new Vector3(1.1f, altoPortico, 0.90f), matGrisOscuro, true);
            CrearCaja("Viga_Portico_Sup", portico.transform, new Vector3(XMax + 1.8f, altoPortico - 0.45f, zEnt), new Vector3(1.15f, 0.95f, 6.95f), matGrisOscuro, true);
            CrearLetrero3D("Texto_Portico_236", portico.transform, "MÓDULO 236 - FICCT", new Vector3(XMax + 2.42f, altoPortico - 0.45f, zEnt), Quaternion.Euler(0f, -90f, 0f), 3.6f, Color.white);

            // Banderas de Santa Cruz (verde-blanco-verde, izquierda/Cancha) y Bolivia (rojo-amarillo-verde, derecha/Parqueo) flanqueando el ingreso
            CrearBandera("Bandera_SantaCruz", portico.transform, new Vector3(XMax + 2.8f, 0f, zEnt - 2.1f), matBanderaVerde, matBlancoPuro, matBanderaVerde, -90f);
            CrearBandera("Bandera_Bolivia", portico.transform, new Vector3(XMax + 2.8f, 0f, zEnt + 2.1f), matBanderaRojo, matBanderaAmarillo, matBanderaVerde, 90f);

            // D) 3 BLOQUES VERTICALES DE CELOSÍAS HORIZONTALES AL CENTRO DE LA FACHADA DE ENTRADA (Pisos 2, 3 y 4 — exacto a Maqueta Foto 5!)
            GameObject celosias = CrearContenedor("Celosias_FachadaEntrada", cont.transform);
            for (int p = 2; p < CantidadPisos; p++)
            {
                float yBase = p * AlturaPiso + 0.5f;
                // 6 lamas horizontales paralelas espaciadas 0.42 m en cada nivel
                for (int i = 0; i < 6; i++)
                {
                    CrearCaja($"Celosia_P{p}_{i}", celosias.transform, new Vector3(XMax + 0.40f, yBase + i * 0.42f, zEnt),
                        new Vector3(0.24f, 0.14f, 4.4f), matGrisOscuro, false);
                }
            }

            // E) Unidades exteriores de aire acondicionado split bajo las ventanas de pisos 1 a 4 en la fachada Parqueo (+Z)
            for (int p = 1; p < CantidadPisos; p++)
            {
                float yAC = p * AlturaPiso + 0.52f;
                for (float xac = -22f; xac <= 20f; xac += 4.727f)
                {
                    CrearCaja($"AireSplit_Parqueo_P{p}_{xac:F0}", cont.transform, new Vector3(xac + 1.4f, yAC, ZParqueo + 0.36f), new Vector3(0.75f, 0.50f, 0.26f), matBlancoPuro, false);
                }
            }
        }

        /// <summary>
        /// Construye un asta cilíndrica de aluminio de 5.4 m de alto con una bandera tricolor formada
        /// por 3 franjas horizontales configurables (permite reutilizar el mismo método tanto para la
        /// bandera de Santa Cruz como para la de Bolivia).
        /// </summary>
        static void CrearBandera(string nombre, Transform padre, Vector3 basePos, Material franjaSup, Material franjaMed, Material franjaInf, float rotY)
        {
            // Contenedor orientado según el ángulo rotY deseado
            GameObject b = CrearContenedor(nombre, padre);
            b.transform.position = basePos;
            b.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Asta metálica cilíndrica de 5.4 m de altura (scale.y = 2.7 porque Cylinder mide 2 unidades por defecto)
            GameObject asta = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            asta.name = "Asta";
            asta.transform.SetParent(b.transform, false);
            asta.transform.localPosition = new Vector3(0f, 2.7f, 0f);
            asta.transform.localScale = new Vector3(0.06f, 2.7f, 0.06f);
            asta.GetComponent<Renderer>().sharedMaterial = matAluminio;
            asta.layer = capaEscenario;

            // Tres paños rectangulares apilados verticalmente formando el pabellón tricolor
            CrearCaja("Franja_Sup", b.transform, new Vector3(0.68f, 5.15f, 0f), new Vector3(1.3f, 0.26f, 0.04f), franjaSup, false);
            CrearCaja("Franja_Med", b.transform, new Vector3(0.68f, 4.89f, 0f), new Vector3(1.3f, 0.26f, 0.04f), franjaMed, false);
            CrearCaja("Franja_Inf", b.transform, new Vector3(0.68f, 4.63f, 0f), new Vector3(1.3f, 0.26f, 0.04f), franjaInf, false);
        }

        // =========================================================================
        // 6. TECHO REAL: CALAMINA ROJA A DOS AGUAS + CASETA SUPERIOR
        // =========================================================================
        /// <summary>
        /// Construye el remate superior del edificio sobre Y = 18.0 m: la losa estructural de cierre
        /// del Piso 4 (con collider), la cubierta metálica de calamina roja a dos aguas inclinada a
        /// +-13° y la caseta técnica del tanque de agua en el extremo oeste.
        /// </summary>
        static void ConstruirTechoReal(Transform raiz)
        {
            // Cota base del techo (5 * 3.6 = 18.0 m)
            float yTecho = CantidadPisos * AlturaPiso; // 18.0m
            GameObject cont = CrearContenedor("Techo_CalaminaRoja", raiz);

            // Losa horizontal de concreto cerrando el cielorraso del Piso 4
            CrearCaja("Losa_Techo_Interior", cont.transform, new Vector3(0f, yTecho + GrosorLosa * 0.5f, 0f), new Vector3(52.4f, GrosorLosa, 20.4f), matConcretoBlanco, true);

            // Cubierta roja a dos aguas sobre todo el bloque (faldón sur inclinado -13° y faldón norte inclinado +13° en X)
            GameObject faldSur = CrearCaja("CalaminaRoja_Sur", cont.transform, new Vector3(0f, yTecho + 1.35f, -5.0f), new Vector3(52.0f, 0.14f, 10.6f), matTechoRojo, false);
            faldSur.transform.localRotation = Quaternion.Euler(-13f, 0f, 0f);
            GameObject faldNorte = CrearCaja("CalaminaRoja_Norte", cont.transform, new Vector3(0f, yTecho + 1.35f, 5.0f), new Vector3(52.0f, 0.14f, 10.6f), matTechoRojo, false);
            faldNorte.transform.localRotation = Quaternion.Euler(13f, 0f, 0f);

            // Tanque / caseta técnica elevada en el extremo izquierdo (visible en Maqueta Foto 1 y Foto real 21.33.44!)
            CrearCaja("Caseta_TanqueAgua_Techo", cont.transform, new Vector3(-15.5f, yTecho + 2.0f, -3.0f), new Vector3(4.2f, 3.8f, 4.2f), matGrisOscuro, false);
        }

        // =========================================================================
        // 7. ANCLAS EXACTAS PARA FASES 2, 3 Y 4, JUGADOR Y NAVMESH
        // =========================================================================
        /// <summary>
        /// Crea todos los GameObjects vacíos (anclas de posición) que los scripts de fases posteriores
        /// (simulación de incendio, extintores, pulsadores de alarma, puerta corta-humo, rescates y
        /// bloqueo de salida) consultan por nombre para instanciar o posicionar sus elementos con
        /// precisión milimétrica respecto a los planos SVG del edificio.
        /// </summary>
        static void CrearAnclasSimulacion(Transform padre)
        {
            // Coordenadas Z de referencia para las dos salidas y el eje central del pasillo de pisos superiores
            float zEnt = SvgZ(287f);
            float zSalEmer = SvgZ(347f);
            float zPasC = SvgZ(268f);

            // Anclas de evacuación exterior y zona donde puede aparecer el fuego bloqueante de la salida principal
            CrearAncla("SalidaPrincipal_Ancla", padre, new Vector3(XMax + 1.5f, 0.05f, zEnt));
            CrearAncla("SalidaEmergencia_Ancla", padre, new Vector3(XMin - 1.5f, 0.05f, zSalEmer));
            CrearAncla("ZonaBloqueo_SalidaPrincipal", padre, new Vector3(XMax - 0.8f, 0.05f, zEnt));

            // Puerta Corta-Humo Piso 2 (X = SvgX(540) ~ -1.0m, separando aulas 21-27 del Hall Central)
            CrearAncla("Ancla_PuertaCortaHumo_P2", padre, new Vector3(SvgX(540f), 2 * AlturaPiso + 0.05f, zPasC));

            // Pulsadores de Alarma a altura de hombro (1.45 m) en Hall PB junto a Entrada Principal y en Hall Piso 2 frente a Ascensores
            CrearAncla("Ancla_PulsadorAlarma_PB", padre, new Vector3(SvgX(860f), 1.45f, SvgZ(360f)));
            CrearAncla("Ancla_PulsadorAlarma_P2", padre, new Vector3(SvgX(640f), 2 * AlturaPiso + 1.45f, SvgZ(155f)));

            // Extintores distribuidos estratégicamente (Hall PB, Pasillo Piso 2 y Pasillo Laboratorios Piso 4)
            CrearAncla("Ancla_Extintor_PB", padre, new Vector3(SvgX(790f), 0.05f, SvgZ(180f)));
            CrearAncla("Ancla_Extintor_P2", padre, new Vector3(SvgX(500f), 2 * AlturaPiso + 0.05f, SvgZ(185f)));
            CrearAncla("Ancla_Extintor_P4", padre, new Vector3(SvgX(500f), 4 * AlturaPiso + 0.05f, SvgZ(185f)));

            // Focos de incendio (pequeños extinguibles en PB y P2; grandes en Lab 41, Lab 42, P2 Este y Entrada Principal PB)
            CrearAncla("Ancla_FocoPeq_PB", padre, new Vector3(SvgX(620f), 0.05f, SvgZ(250f)));
            CrearAncla("Ancla_FocoPeq_P2", padre, new Vector3(SvgX(380f), 2 * AlturaPiso + 0.05f, zPasC));
            CrearAncla("Ancla_FocoGrande_Lab41", padre, new Vector3(SvgX(482f), 4 * AlturaPiso + 0.05f, SvgZ(108f)));
            CrearAncla("Ancla_FocoGrande_Lab42", padre, new Vector3(SvgX(512f), 4 * AlturaPiso + 0.05f, SvgZ(440f)));
            CrearAncla("Ancla_FocoP2_Este", padre, new Vector3(SvgX(720f), 2 * AlturaPiso + 0.05f, zPasC));
            CrearAncla("Ancla_FocoGrande_SalidaPrincipal", padre, new Vector3(XMax - 1.5f, 0.05f, zEnt));

            // 5 Personas Rescatables reales con roles y prioridad máxima para el Decano Ing. Miguel Peinado:
            // 1) Decano Ing. Miguel Peinado (Piso 3 - Decanato, sentado trabajando detrás de su escritorio ejecutivo)
            float yP3 = 3 * AlturaPiso;
            float zDecCentro = (SvgZ(515f) + SvgZ(330f)) * 0.5f; // ~ -6.06m
            CrearAncla("Ancla_Decano_MiguelPeinado", padre, new Vector3(24.42f, yP3 + 0.02f, zDecCentro));
            CrearAncla("Ancla_Decano_SalidaNavMesh", padre, new Vector3(22.90f, yP3 + 0.05f, zDecCentro + 2.15f));

            // 2) Vicedecano FICCT (Piso 3 - Vicedecanato, sentado trabajando detrás de su escritorio ejecutivo)
            float zViceCentro = (SvgZ(230f) + SvgZ(45f)) * 0.5f; // ~ +6.06m
            CrearAncla("Ancla_Vicedecano_FICCT", padre, new Vector3(24.42f, yP3 + 0.02f, zViceCentro));
            CrearAncla("Ancla_Vicedecano_SalidaNavMesh", padre, new Vector3(22.90f, yP3 + 0.05f, zViceCentro - 2.15f));

            // 3) Docente enseñando en Aula 14 (Piso 1, junto a la pizarra)
            CrearAncla("Ancla_Docente_Aula14", padre, new Vector3(SvgX(365f), 1 * AlturaPiso + 0.05f, SvgZ(408f)));
            // 4) Docente enseñando en Aula 23 (Piso 2, junto a la pizarra)
            CrearAncla("Ancla_Docente_Aula23", padre, new Vector3(SvgX(355f), 2 * AlturaPiso + 0.05f, SvgZ(82f)));
            // 5) Auxiliar de Laboratorio en Lab 41 (Piso 4, junto a computadoras y rack)
            CrearAncla("Ancla_Auxiliar_Lab41", padre, new Vector3(SvgX(495f), 4 * AlturaPiso + 0.05f, SvgZ(132f)));

            // Anclas de respaldo compatibles con nombres previos
            CrearAncla("Rescate_1_Piso1", padre, new Vector3(SvgX(365f), 1 * AlturaPiso + 0.05f, SvgZ(408f)));
            CrearAncla("Rescate_2_Piso2", padre, new Vector3(SvgX(355f), 2 * AlturaPiso + 0.05f, SvgZ(82f)));
            CrearAncla("Rescate_3_Lab41_P4", padre, new Vector3(SvgX(495f), 4 * AlturaPiso + 0.05f, SvgZ(132f)));
        }

        /// <summary>
        /// Ubica al GameObject "Jugador" proveniente de la escena base frente a la Entrada Principal
        /// mirando hacia el pórtico y el edificio, ajusta su CharacterController para subir con suavidad
        /// las rampas de escalera (slopeLimit=45°, stepOffset=0.45 m) y amplía el volumen delimitador del
        /// componente LimiteEscenario mediante SerializedObject para cubrir todo el campus y los 5 pisos.
        /// </summary>
        static void ConfigurarJugadorYLimites()
        {
            // Busca el GameObject del jugador heredado de Escenario.unity
            GameObject jugador = GameObject.Find("Jugador");
            if (jugador != null)
            {
                // Posición inicial frente a la Entrada Principal (Este) mirando el pórtico con banderas, celosías y torre "236"
                // Cancha + Escaleras a la IZQUIERDA (-Z) y Parqueo + Biblioteca + C.I. + Tienda a la DERECHA (+Z)
                jugador.transform.position = new Vector3(32.5f, 1.0f, 1.0f);
                jugador.transform.rotation = Quaternion.Euler(0f, -94f, 0f);

                // Ajusta pendiente máxima y altura de escalón para que el jugador camine fluido por las rampas (~21.4°)
                CharacterController cc = jugador.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.slopeLimit = 45f;
                    cc.stepOffset = 0.45f;
                }

                // Modifica el campo privado/serializado "limites" del script LimiteEscenario usando la API de Editor SerializedObject
                // para que el nuevo Bounds (84x34x54 m) quede correctamente guardado en la escena
                LimiteEscenario limite = jugador.GetComponent<LimiteEscenario>();
                if (limite != null)
                {
                    SerializedObject so = new SerializedObject(limite);
                    SerializedProperty propLimites = so.FindProperty("limites");
                    if (propLimites != null)
                    {
                        propLimites.boundsValue = new Bounds(new Vector3(2f, 11f, 5f), new Vector3(84f, 34f, 54f));
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
        }

        /// <summary>
        /// Conecta los componentes de emergencia heredados de la escena base con la geometría recién
        /// generada del Módulo 236: reubica el fuego base en el Lab 41 (Piso 4), asigna toda la lista
        /// de luces rojas de emergencia al controlador LucesAlarma y coloca a los agentes
        /// PersonaEvacuando en el edificio apuntando hacia el Punto de Encuentro exterior.
        /// </summary>
        static void ConfigurarEmergenciaBase(List<Light> lucesEmergencia)
        {
            // Reubica cualquier componente Fuego ya existente en la escena base al foco principal del Lab 41 (Piso 4)
            Fuego[] fuegos = Object.FindObjectsByType<Fuego>(FindObjectsSortMode.None);
            for (int i = 0; i < fuegos.Length; i++)
            {
                fuegos[i].transform.position = new Vector3(SvgX(482f), 4 * AlturaPiso + 0.1f, SvgZ(108f));
            }

            // Conecta mediante SerializedObject todas las luces rojas de emergencia creadas en pasillos y escaleras al script LucesAlarma
            LucesAlarma lucesAlarma = Object.FindFirstObjectByType<LucesAlarma>();
            if (lucesAlarma != null && lucesEmergencia.Count > 0)
            {
                SerializedObject so = new SerializedObject(lucesAlarma);
                SerializedProperty propLuces = so.FindProperty("luces");
                if (propLuces != null)
                {
                    propLuces.arraySize = lucesEmergencia.Count;
                    for (int i = 0; i < lucesEmergencia.Count; i++)
                        propLuces.GetArrayElementAtIndex(i).objectReferenceValue = lucesEmergencia[i];
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Posiciona a cada PersonaEvacuando en el Piso 1 y enlaza su destino "puntoEncuentro" con el ancla PuntoEncuentro_Centro
            PersonaEvacuando[] personas = Object.FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None);
            GameObject puntoEnc = GameObject.Find("PuntoEncuentro_Centro");
            for (int i = 0; i < personas.Length; i++)
            {
                personas[i].transform.position = new Vector3(SvgX(620f), AlturaPiso + 0.05f, SvgZ(268f));
                if (puntoEnc != null)
                {
                    SerializedObject so = new SerializedObject(personas[i]);
                    SerializedProperty propDestino = so.FindProperty("puntoEncuentro");
                    if (propDestino != null)
                    {
                        propDestino.objectReferenceValue = puntoEnc.transform;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
        }

        /// <summary>
        /// Hornea (bake) el mapa de navegación (NavMesh) de los 5 niveles conectados por las rampas de
        /// escalera hasta la plaza exterior. Usa los PhysicsColliders de los hijos de la raíz sobre las
        /// capas Default y Escenario, y persiste el NavMeshData resultante como un archivo .asset en
        /// disco para que los NavMeshAgent funcionen inmediatamente al ejecutar el simulacro.
        /// </summary>
        static void HornearNavMesh(GameObject raiz)
        {
            // Obtiene o añade el componente NavMeshSurface sobre el objeto raíz Modulo236_FICCT
            NavMeshSurface surface = raiz.GetComponent<NavMeshSurface>();
            if (surface == null) surface = raiz.AddComponent<NavMeshSurface>();

            // Configura la recolección: solo hijos de la raíz, usando PhysicsColliders (así toma las rampas invisibles sin peldaños)
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = LayerMask.GetMask("Default", "Escenario");
            // Ejecuta el cálculo de triangulación navegable en todos los pisos y exteriores
            surface.BuildNavMesh();

            if (surface.navMeshData != null)
            {
                // Ruta donde se persistirá el archivo NavMeshData dentro del proyecto Unity
                const string carpetaNav = "Assets/Scenes/Modulo236_FICCT";
                const string rutaNav = carpetaNav + "/NavMesh-Modulo236_FICCT.asset";
                if (!AssetDatabase.IsValidFolder(carpetaNav))
                    AssetDatabase.CreateFolder("Assets/Scenes", "Modulo236_FICCT");

                // Si existía un NavMesh previo, lo elimina antes de guardar el nuevo asset limpio
                if (AssetDatabase.LoadAssetAtPath<NavMeshData>(rutaNav) != null)
                    AssetDatabase.DeleteAsset(rutaNav);

                // Guarda el NavMeshData en disco y marca el componente como modificado para conservar la referencia
                AssetDatabase.CreateAsset(surface.navMeshData, rutaNav);
                EditorUtility.SetDirty(surface);

                // Calcula e imprime estadísticas de vértices y triángulos en consola para verificar que el horneado no quedó vacío
                NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
                Debug.Log($"[FICCT] NavMesh exacto horneado y guardado en {rutaNav} | Vértices: {tri.vertices.Length}, Triángulos: {tri.indices.Length / 3}");
            }
        }

        /// <summary>
        /// Registra la escena generada en las Build Settings de Unity colocándola en el índice 0
        /// (escena inicial al compilar), evitando entradas duplicadas si ya estaba listada.
        /// </summary>
        static void RegistrarEnBuildSettings(string rutaEscena)
        {
            // Copia la lista actual de escenas en Build Settings, elimina duplicados y la inserta al inicio habilitada (true)
            var escenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            escenas.RemoveAll(s => s.path == rutaEscena);
            escenas.Insert(0, new EditorBuildSettingsScene(rutaEscena, true));
            EditorBuildSettings.scenes = escenas.ToArray();
        }

        // =========================================================================
        // UTILIDADES MODULARES DE SALAS, MOBILIARIO E ILUMINACIÓN
        // =========================================================================
        /// <summary>
        /// Fábrica modular para construir cualquier sala rectangular (aula, laboratorio, oficina o baño)
        /// a partir de sus límites X/Z y altura Y. Levanta las paredes interiores omitiendo las caras
        /// que ya coinciden con fachadas exteriores, abre la puerta con su letrero en el lado indicado
        /// ("Parqueo", "Cancha", "Oeste" o "Este"), amuebla el interior según si es aula o laboratorio
        /// (excepto baños o salas muy pequeñas) y registra su waypoint central.
        /// </summary>
        static void CrearSalaRectangular(Transform padre, string nombre, float xMin, float xMax, float zMin, float zMax, float y, string ladoPuerta, Material matPared, bool esLab, Transform waypointsParent, string wpName, bool conVentanasAltas = false)
        {
            // Normaliza los límites min/max (por si zMin/zMax llegan invertidos desde SvgZ) y calcula dimensiones y centro
            float xLo = Mathf.Min(xMin, xMax);
            float xHi = Mathf.Max(xMin, xMax);
            float zLo = Mathf.Min(zMin, zMax);
            float zHi = Mathf.Max(zMin, zMax);
            float ancho = xHi - xLo;
            float prof = zHi - zLo;
            float cx = (xLo + xHi) * 0.5f;
            float cz = (zLo + zHi) * 0.5f;

            // Crea el contenedor de la sala reemplazando espacios por guiones bajos para un nombre limpio en jerarquía
            GameObject sala = CrearContenedor($"Sala_{nombre.Replace(" ", "_")}", padre);

            // Construye las 4 caras de la sala: si la cara es ladoPuerta coloca muro con puerta + letrero;
            // de lo contrario coloca muro sólido SOLO si está adentro del edificio (evita duplicar fachadas exteriores)
            // 1) Cara lado Parqueo (+Z = zHi)
            if (ladoPuerta == "Parqueo")
            {
                CrearParedConPuerta("ParedPuerta_Parqueo", sala.transform, new Vector3(cx, y, zHi), ancho, true, Mathf.Min(AnchoPuerta, ancho - 0.6f), AltoPuerta, matPared, true, false, false, conVentanasAltas);
                CrearLetreroAula(sala.transform, nombre, new Vector3(cx, y + 2.82f, zHi + 0.16f), Quaternion.Euler(0f, 180f, 0f));
            }
            else if (zHi < ZParqueo - 0.2f)
            {
                CrearCaja("Pared_Parqueo", sala.transform, new Vector3(cx, y + AlturaPiso * 0.5f, zHi), new Vector3(ancho, AlturaPiso, GrosorPared), matPared, true);
            }

            // 2) Cara lado Cancha (-Z = zLo)
            if (ladoPuerta == "Cancha")
            {
                CrearParedConPuerta("ParedPuerta_Cancha", sala.transform, new Vector3(cx, y, zLo), ancho, true, Mathf.Min(AnchoPuerta, ancho - 0.6f), AltoPuerta, matPared, true, false, false, conVentanasAltas);
                CrearLetreroAula(sala.transform, nombre, new Vector3(cx, y + 2.82f, zLo - 0.16f), Quaternion.identity);
            }
            else if (zLo > ZCancha + 0.2f)
            {
                CrearCaja("Pared_Cancha", sala.transform, new Vector3(cx, y + AlturaPiso * 0.5f, zLo), new Vector3(ancho, AlturaPiso, GrosorPared), matPared, true);
            }

            // 3) Cara Oeste (-X = xLo)
            if (ladoPuerta == "Oeste")
            {
                CrearParedConPuerta("ParedPuerta_O", sala.transform, new Vector3(xLo, y, cz), prof, false, Mathf.Min(AnchoPuerta, prof - 0.6f), AltoPuerta, matPared, true, false, false, false);
                CrearLetreroAula(sala.transform, nombre, new Vector3(xLo - 0.16f, y + 2.82f, cz), Quaternion.Euler(0f, 90f, 0f));
            }
            else if (xLo > XMin + 0.2f)
            {
                CrearCaja("Pared_O", sala.transform, new Vector3(xLo, y + AlturaPiso * 0.5f, cz), new Vector3(GrosorPared, AlturaPiso, prof), matPared, true);
            }

            // 4) Cara Este (+X = xHi)
            if (ladoPuerta == "Este")
            {
                CrearParedConPuerta("ParedPuerta_E", sala.transform, new Vector3(xHi, y, cz), prof, false, Mathf.Min(AnchoPuerta, prof - 0.6f), AltoPuerta, matPared, true, false, false, false);
                CrearLetreroAula(sala.transform, nombre, new Vector3(xHi + 0.16f, y + 2.82f, cz), Quaternion.Euler(0f, -90f, 0f));
            }
            else if (xHi < XMax - 0.2f)
            {
                CrearCaja("Pared_E", sala.transform, new Vector3(xHi, y + AlturaPiso * 0.5f, cz), new Vector3(GrosorPared, AlturaPiso, prof), matPared, true);
            }

            // Mobiliario interior adaptado al tamaño de la sala (omite baños y ambientes angostos < 3.8 m)
            if (!nombre.Contains("BAÑO") && ancho >= 3.8f && prof >= 3.8f)
            {
                if (esLab)
                    AmoblarLabCompacto(sala.transform, new Vector3(cx, y, cz), ancho, prof, ladoPuerta);
                else
                    AmoblarAulaCompacta(sala.transform, new Vector3(cx, y, cz), ancho, prof, ladoPuerta);
            }

            // Crea el ancla/waypoint en el centro exacto de la sala para navegación o ubicación de eventos
            CrearAncla(wpName, waypointsParent, new Vector3(cx, y + 0.05f, cz));
        }

        /// <summary>
        /// Amuebla un laboratorio de cómputo (Piso 4, CPD o salas técnicas) de forma proporcional a sus
        /// dimensiones: pizarra acrílica frontal, rack metálico de servidor y dos filas de mesones con
        /// tres monitores encendidos (material emisivo) cada uno.
        /// </summary>
        static void AmoblarLabCompacto(Transform padre, Vector3 centro, float ancho, float prof, string ladoPuerta)
        {
            // Contenedor centrado en la sala para trabajar con coordenadas locales relativas
            GameObject lab = CrearContenedor("Mobiliario_Lab", padre);
            lab.transform.position = centro;
            // Pizarra montada pegada a la pared lateral sólida (NUNCA bloquea la puerta ni los ventanales!)
            float xPiz = ladoPuerta == "Oeste" ? (ancho * 0.46f) : (-ancho * 0.46f);
            CrearCaja("Pizarra", lab.transform, new Vector3(xPiz, 1.65f, 0f), new Vector3(0.06f, 1.15f, Mathf.Min(2.8f, prof * 0.50f)), matPizarra, false);
            // Rack de servidor siempre en la esquina alejada de la puerta
            float zRack = ladoPuerta == "Parqueo" ? (-prof * 0.34f) : (prof * 0.34f);
            CrearCaja("Rack_Servidor", lab.transform, new Vector3(xPiz * 0.80f, 1.0f, zRack), new Vector3(0.75f, 2.0f, 0.70f), matMetalOscuro, true);

            // Dos filas de mesas de cómputo con collider centradas, dejando amplio acceso desde la puerta
            for (int f = -1; f <= 0; f++)
            {
                float fz = f * 1.5f + 0.35f;
                CrearCaja($"MesaPC_{f}", lab.transform, new Vector3(0.35f, 0.38f, fz), new Vector3(Mathf.Min(3.2f, ancho * 0.56f), 0.76f, 0.68f), matPupitre, true);
                for (int m = -1; m <= 1; m++)
                {
                    CrearCaja($"Monitor_{f}_{m}", lab.transform, new Vector3(0.35f + m * 0.95f, 0.96f, fz + 0.14f), new Vector3(0.48f, 0.34f, 0.06f), matMonitor, false);
                }
            }
        }

        /// <summary>
        /// Amuebla un aula u oficina estándar con una pizarra montada en la pared lateral sólida
        /// (sin tapar nunca la entrada ni las ventanas) y pupitres de madera organizados.
        /// </summary>
        static void AmoblarAulaCompacta(Transform padre, Vector3 centro, float ancho, float prof, string ladoPuerta)
        {
            // Contenedor posicionado en el centro del aula
            GameObject aula = CrearContenedor("Mobiliario_Aula", padre);
            aula.transform.position = centro;
            // Pizarra blanca acrílica pegada a la pared lateral sólida (opuesta a la puerta si es Oeste; pared Oeste si la puerta es Parqueo/Cancha)
            float xPiz = ladoPuerta == "Oeste" ? (ancho * 0.46f) : (-ancho * 0.46f);
            CrearCaja("Pizarra", aula.transform, new Vector3(xPiz, 1.65f, 0f), new Vector3(0.06f, 1.15f, Mathf.Min(2.8f, prof * 0.50f)), matPizarra, false);

            // Si el aula mide 5.2 m o más de ancho caben 3 columnas de pupitres; si es más angosta, solo 2
            int cols = ancho >= 5.2f ? 3 : 2;
            for (int f = 0; f < 2; f++)
            {
                for (int c = 0; c < cols; c++)
                {
                    // Desplaza suavemente los pupitres hacia +X dejando libre el espacio del docente frente a la pizarra
                    float px = 0.45f + (c - (cols - 1) * 0.5f) * 1.45f;
                    float pz = 0.55f - f * 1.45f;
                    CrearCaja($"Pupitre_{f}_{c}", aula.transform, new Vector3(px, 0.36f, pz), new Vector3(0.85f, 0.72f, 0.55f), matPupitre, true);
                }
            }
        }

        /// <summary>
        /// Amuebla el Gran Auditorio FICCT del Piso 4 con su tarima de madera elevada, cortina roja de
        /// telón de fondo, pantalla blanca de proyección, atril de expositor y 6 filas dobles de butacas
        /// azules dejando un pasillo central libre para circulación y evacuación.
        /// </summary>
        static void AmoblarAuditorioPiso4(Transform padre, Vector3 centro)
        {
            // Contenedor centrado en el recinto del Auditorio del Piso 4
            GameObject aud = CrearContenedor("Mobiliario_Auditorio_P4", padre);
            aud.transform.position = centro;

            // Escenario con cortinas rojas al fondo lado Parqueo del Auditorio (Z +7.2)
            CrearCaja("Tarima_Escenario", aud.transform, new Vector3(0f, 0.25f, 7.2f), new Vector3(6.8f, 0.50f, 3.2f), matPuertaMadera, true);
            CrearCaja("Cortina_Fondo", aud.transform, new Vector3(0f, 2.0f, 9.4f), new Vector3(7.2f, 3.2f, 0.16f), matCortinaRoja, false);
            CrearCaja("Pantalla_Proyeccion", aud.transform, new Vector3(0f, 2.1f, 9.2f), new Vector3(4.6f, 2.0f, 0.08f), matPizarra, false);
            CrearCaja("Atril_Madera", aud.transform, new Vector3(-2.2f, 1.05f, 6.2f), new Vector3(0.65f, 1.1f, 0.55f), matPupitre, true);

            // Genera 6 filas de butacas divididas en bloque izquierdo (-1.8) y derecho (+1.8) con pasillo central
            for (int f = 0; f < 6; f++)
            {
                float zf = 3.6f - f * 1.9f;
                CrearCaja($"Butacas_Izq_{f}", aud.transform, new Vector3(-1.8f, 0.42f, zf), new Vector3(2.4f, 0.84f, 0.62f), matAzulFICCT, true);
                CrearCaja($"Butacas_Der_{f}", aud.transform, new Vector3(1.8f, 0.42f, zf), new Vector3(2.4f, 0.84f, 0.62f), matAzulFICCT, true);
            }
        }

        /// <summary>
        /// Instala el sistema de iluminación de un piso a lo largo de su corredor principal:
        ///   1) Tubos LED emisivos visuales pegados al techo cada 5.2 m.
        ///   2) 5 luces puntuales blancas encendidas (circuito normal).
        ///   3) 4 luces puntuales rojas inicialmente apagadas (intensidad 0) que se registran en
        ///      lucesEmergencia para encenderse y parpadear cuando se activa la alarma de incendio.
        /// </summary>
        static void AgregarIluminacionNivel(int piso, float y, Transform contPiso, Transform contNorm, Transform contEmer, List<Light> lucesNormales, List<Light> lucesEmergencia)
        {
            // En PB el pasillo continuo corre por svgY=165 (lado Parqueo); en pisos 1..4 corre por el centro (svgY=268)
            float zPas = piso == 0 ? SvgZ(165f) : SvgZ(268f);
            // Cota vertical de las fuentes de luz justo debajo del cielorraso del nivel
            float yLuz = y + AlturaPiso - 0.32f;

            // Luminarias visuales de tubos LED distribuidas cada 5.2 m a lo largo de todo el pasillo
            for (float x = -21f; x <= 21f; x += 5.2f)
            {
                CrearCaja($"TuboLED_P{piso}_{x:F0}", contPiso, new Vector3(x, y + AlturaPiso - 0.14f, zPas), new Vector3(1.5f, 0.06f, 0.16f), matTuboLED, false);
            }
            // 5 luces puntuales blancas (encendidas por defecto, intensidad 5.5, rango 15 m)
            float[] normXs = { -20f, -10f, 0f, 10f, 20f };
            for (int i = 0; i < normXs.Length; i++)
            {
                lucesNormales.Add(CrearLuz($"LuzNormal_P{piso}_{i + 1}", contNorm, new Vector3(normXs[i], yLuz, zPas), new Color(0.96f, 0.98f, 1f), 5.5f, 15f));
            }
            // 4 luces puntuales rojas de emergencia (intensidad inicial 0 -> apagadas hasta que suene la alarma)
            float[] emerXs = { -19f, -4f, 9f, 21f };
            for (int i = 0; i < emerXs.Length; i++)
            {
                lucesEmergencia.Add(CrearLuz($"LuzEmer_P{piso}_{i + 1}", contEmer, new Vector3(emerXs[i], yLuz, zPas), new Color(1f, 0.14f, 0.10f), 0f, 16f));
            }
        }

        /// <summary>
        /// Construye una pared modular con un vano de puerta centrado (orientada a lo largo de X o de Z):
        ///   - Crea el dintel superior sobre la puerta y los dos tramos laterales (con opción de ventanas
        ///     altas de pasillo con marco de aluminio y vidrio).
        ///   - Si esSalidaEmergencia es true, agrega marcos rojos llamativos a ambos lados del vano.
        ///   - Si incluirHojaPuerta es true, crea un pivote de bisagra abierto (85° corta-humo o 78° normal)
        ///     con su hoja en la capa Interactuable y un NavMeshModifier(ignoreFromBuild=true) para que
        ///     los agentes IA no queden bloqueados por la hoja de la puerta al calcular rutas.
        /// </summary>
        static GameObject CrearParedConPuerta(string nombre, Transform padre, Vector3 centroBase, float largoTotal, bool aLoLargoDeX, float anchoVano, float altoVano, Material mat, bool incluirHojaPuerta, bool esCortaHumo, bool esSalidaEmergencia, bool conVentanasAltasPasillo)
        {
            // Contenedor ubicado en el centro inferior del muro (Y = piso del nivel)
            GameObject cont = CrearContenedor(nombre, padre);
            cont.transform.position = centroBase;

            // Calcula el ancho de cada pared lateral sobrante a izquierda/derecha del vano y la altura del dintel superior
            float tramoLateral = Mathf.Max(0f, (largoTotal - anchoVano) * 0.5f);
            float altoDintel = AlturaPiso - altoVano;

            // Dintel sólido sobre el vano de la puerta (cierra desde altoVano hasta AlturaPiso)
            Vector3 tamDintel = aLoLargoDeX ? new Vector3(anchoVano, altoDintel, GrosorPared) : new Vector3(GrosorPared, altoDintel, anchoVano);
            CrearCaja("Dintel", cont.transform, new Vector3(0f, altoVano + altoDintel * 0.5f, 0f), tamDintel, mat, true);

            // Solo genera muros laterales si el tramo sobrante supera los 5 cm
            if (tramoLateral > 0.05f)
            {
                // Distancia desde el centro del vano hasta el centro de cada tramo lateral
                float desplazamiento = anchoVano * 0.5f + tramoLateral * 0.5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    if (conVentanasAltasPasillo && aLoLargoDeX && tramoLateral >= 1.2f)
                    {
                        // Estilo aulas FICCT: muro inferior de 2.15 m, ventana alta vidriada (0.90 m), marco de aluminio y cerramiento superior
                        float cx = s * desplazamiento;
                        CrearCaja(s < 0 ? "LadoInf_Izq" : "LadoInf_Der", cont.transform, new Vector3(cx, 1.075f, 0f), new Vector3(tramoLateral, 2.15f, GrosorPared), mat, true);
                        CrearCaja(s < 0 ? "VentAlta_Izq" : "VentAlta_Der", cont.transform, new Vector3(cx, 2.60f, 0f), new Vector3(tramoLateral - 0.14f, 0.90f, 0.08f), matVidrio, true);
                        CrearCaja(s < 0 ? "MarcoAlu_Izq" : "MarcoAlu_Der", cont.transform, new Vector3(cx, 2.18f, 0f), new Vector3(tramoLateral - 0.10f, 0.06f, 0.14f), matAluminio, false);
                        CrearCaja(s < 0 ? "LadoSup_Izq" : "LadoSup_Der", cont.transform, new Vector3(cx, 3.325f, 0f), new Vector3(tramoLateral, 0.55f, GrosorPared), mat, true);
                    }
                    else
                    {
                        // Muro lateral sólido a toda altura orientado según aLoLargoDeX
                        Vector3 pos = aLoLargoDeX ? new Vector3(s * desplazamiento, AlturaPiso * 0.5f, 0f) : new Vector3(0f, AlturaPiso * 0.5f, s * desplazamiento);
                        Vector3 tam = aLoLargoDeX ? new Vector3(tramoLateral, AlturaPiso, GrosorPared) : new Vector3(GrosorPared, AlturaPiso, tramoLateral);
                        CrearCaja(s < 0 ? "Lado_Izq" : "Lado_Der", cont.transform, pos, tam, mat, true);
                    }
                }
            }

            // Si es una salida de emergencia, añade jambas rojas de alta visibilidad a los costados del vano
            if (esSalidaEmergencia)
            {
                Vector3 posIzq = aLoLargoDeX ? new Vector3(-anchoVano * 0.5f, altoVano * 0.5f, 0f) : new Vector3(0f, altoVano * 0.5f, -anchoVano * 0.5f);
                Vector3 posDer = aLoLargoDeX ? new Vector3(anchoVano * 0.5f, altoVano * 0.5f, 0f) : new Vector3(0f, altoVano * 0.5f, anchoVano * 0.5f);
                Vector3 tamMarco = aLoLargoDeX ? new Vector3(0.18f, altoVano, 0.34f) : new Vector3(0.34f, altoVano, 0.18f);
                CrearCaja("Marco_Emer_1", cont.transform, posIzq, tamMarco, matPuertaEmergencia, false);
                CrearCaja("Marco_Emer_2", cont.transform, posDer, tamMarco, matPuertaEmergencia, false);
            }

            // Construye la puerta articulada mediante un objeto pivote "Bisagra" para poder abrirla o cerrarla rotando en Y
            if (incluirHojaPuerta)
            {
                GameObject bisagra = new GameObject(esCortaHumo ? "Bisagra_PuertaCortaHumo" : "Bisagra_Puerta");
                bisagra.transform.SetParent(cont.transform, false);
                // Coloca el pivote justo en un borde del vano y deja la puerta abierta inicialmente (85° corta-humo / 78° normal)
                bisagra.transform.localPosition = aLoLargoDeX ? new Vector3(-anchoVano * 0.5f + 0.05f, 0f, 0f) : new Vector3(0f, 0f, -anchoVano * 0.5f + 0.05f);
                bisagra.transform.localRotation = Quaternion.Euler(0f, esCortaHumo ? 85f : 78f, 0f);
                bisagra.layer = capaInteractuable;

                // Calcula tamaño y desplazamiento de la hoja respecto a la bisagra para que gire desde el extremo y no desde su centro
                float anchoHoja = anchoVano - 0.12f;
                Vector3 tamHoja = aLoLargoDeX ? new Vector3(anchoHoja, altoVano - 0.06f, 0.08f) : new Vector3(0.08f, altoVano - 0.06f, anchoHoja);
                Vector3 posHoja = aLoLargoDeX ? new Vector3(anchoHoja * 0.5f, (altoVano - 0.06f) * 0.5f, 0f) : new Vector3(0f, (altoVano - 0.06f) * 0.5f, anchoHoja * 0.5f);

                // Crea la hoja con collider en la capa Interactuable y la excluye del horneado del NavMesh (ignoreFromBuild = true)
                GameObject hoja = CrearCaja("Hoja_Puerta", bisagra.transform, posHoja, tamHoja, esCortaHumo ? matPuertaCortaHumo : matPuertaMadera, true);
                hoja.layer = capaInteractuable;
                NavMeshModifier mod = hoja.AddComponent<NavMeshModifier>();
                mod.ignoreFromBuild = true;
            }

            return cont;
        }

        /// <summary>
        /// Construye un paño de fachada exterior con ventana corrida de piso a techo:
        /// antepecho inferior de concreto (1.05 m), franja continua de vidrio transparente (1.80 m) con
        /// collider para contener al jugador, 3 perfiles horizontales de aluminio y dintel superior (0.75 m).
        /// </summary>
        static void CrearParedVentanaContinua(string nombre, Transform padre, Vector3 centroBase, float largo, bool aLoLargoDeX)
        {
            // Contenedor centrado en la base del tramo de fachada
            GameObject cont = CrearContenedor(nombre, padre);
            cont.transform.position = centroBase;

            // Antepecho inferior de concreto blanco (desde Y=0 hasta Y=1.05 m)
            Vector3 tamInf = aLoLargoDeX ? new Vector3(largo, 1.05f, GrosorPared) : new Vector3(GrosorPared, 1.05f, largo);
            CrearCaja("Antepecho", cont.transform, new Vector3(0f, 0.525f, 0f), tamInf, matConcretoBlanco, true);

            // Vidrio corrido semitransparente con collider (desde Y=1.05 hasta Y=2.85 m)
            Vector3 tamVid = aLoLargoDeX ? new Vector3(largo, 1.80f, 0.08f) : new Vector3(0.08f, 1.80f, largo);
            CrearCaja("Vidrio_Ventana", cont.transform, new Vector3(0f, 1.95f, 0f), tamVid, matVidrio, true);

            // Tres travesaños horizontales metálicos de carpintería de aluminio (inferior, medio y superior)
            Vector3 tamAlu = aLoLargoDeX ? new Vector3(largo, 0.07f, 0.14f) : new Vector3(0.14f, 0.07f, largo);
            CrearCaja("MarcoAluminio_Inf", cont.transform, new Vector3(0f, 1.08f, 0f), tamAlu, matAluminio, false);
            CrearCaja("MarcoAluminio_Med", cont.transform, new Vector3(0f, 2.25f, 0f), tamAlu, matAluminio, false);
            CrearCaja("MarcoAluminio_Sup", cont.transform, new Vector3(0f, 2.82f, 0f), tamAlu, matAluminio, false);

            // Dintel superior de concreto blanco (desde Y=2.85 hasta Y=3.60 m)
            Vector3 tamSup = aLoLargoDeX ? new Vector3(largo, 0.75f, GrosorPared) : new Vector3(GrosorPared, 0.75f, largo);
            CrearCaja("Dintel", cont.transform, new Vector3(0f, 3.225f, 0f), tamSup, matConcretoBlanco, true);
        }

        /// <summary>
        /// Construye una baranda de protección tubular (usada en el Balcón P1, Terraza P4 y tope de escalera P4):
        /// zócalo de concreto, 3 barras horizontales metálicas, parantes verticales cada ~2.2 m y un
        /// BoxCollider invisible de 3.2 m de altura ("Tope_AntiCaida") para impedir saltos o caídas al vacío.
        /// </summary>
        static void CrearBarandaTubular3Barras(string nombre, Transform padre, Vector3 centroBase, float largo, bool aLoLargoDeX)
        {
            // Contenedor orientado; si la baranda corre a lo largo de Z se rota 90° en Y para reutilizar las mismas coordenadas locales
            GameObject cont = CrearContenedor(nombre, padre);
            cont.transform.position = centroBase;
            if (!aLoLargoDeX) cont.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            // Zócalo inferior de concreto con collider
            CrearCaja("Zocalo", cont.transform, new Vector3(0f, 0.12f, 0f), new Vector3(largo, 0.24f, 0.20f), matConcretoBlanco, true);
            // Tres pasamanos/barras horizontales metálicas a 0.45 m, 0.78 m y 1.12 m de altura
            float[] alturas = { 0.45f, 0.78f, 1.12f };
            for (int i = 0; i < alturas.Length; i++)
                CrearCaja($"BarraHoriz_{i + 1}", cont.transform, new Vector3(0f, alturas[i], 0f), new Vector3(largo, 0.06f, 0.08f), matMetalOscuro, false);

            // Parantes verticales espaciados uniformemente cada ~2.2 m (mínimo 2 tramos)
            int parantes = Mathf.Max(2, Mathf.RoundToInt(largo / 2.2f));
            for (int i = 0; i <= parantes; i++)
            {
                float px = -largo * 0.5f + (largo / parantes) * i;
                CrearCaja($"Parante_{i}", cont.transform, new Vector3(px, 0.68f, 0f), new Vector3(0.06f, 0.96f, 0.08f), matMetalOscuro, false);
            }

            // Pared invisible física (solo BoxCollider) de 3.2 m de alto para evitar caídas accidentales desde balcones o escaleras
            GameObject tope = new GameObject("Tope_AntiCaida");
            tope.transform.SetParent(cont.transform, false);
            tope.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            tope.layer = capaEscenario;
            BoxCollider bc = tope.AddComponent<BoxCollider>();
            bc.size = new Vector3(largo, 3.2f, 0.20f);
        }

        /// <summary>
        /// Construye la barrera vehicular de control de acceso del parqueo: caja amarilla del motor y
        /// un brazo horizontal segmentado en 6 tramos alternando rojo y blanco (operador módulo i % 2).
        /// </summary>
        static void ConstruirBarreraParqueo(Transform padre, Vector3 pos)
        {
            GameObject cont = CrearContenedor("Barrera_Parqueo", padre);
            cont.transform.position = pos;
            // Base/caja amarilla del motor de la barrera
            CrearCaja("Caja_Motor", cont.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.45f, 1.1f, 0.45f), matBanderaAmarillo, true);
            // Brazo dividido en 6 segmentos alternando rojo (pares) y blanco (impares) para señalización vial
            for (int i = 0; i < 6; i++)
                CrearCaja($"Brazo_{i}", cont.transform, new Vector3(0.5f + i * 0.65f, 0.92f, 0f), new Vector3(0.65f, 0.10f, 0.08f), (i % 2 == 0) ? matBanderaRojo : matBlancoPuro, true);
        }

        /// <summary>
        /// Crea un vehículo estilizado de baja carga poligonal (3 cajas: chasis con collider, cabina
        /// vidriada y techo) orientado en el ángulo rotY para ambientar la zona de parqueo del campus.
        /// </summary>
        static void CrearAutoSimple(string nombre, Transform padre, Vector3 pos, Material matCar, float rotY)
        {
            GameObject auto = CrearContenedor(nombre, padre);
            auto.transform.position = pos;
            auto.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            // Chasis principal con collider para que el jugador y la IA rodeen los autos estacionados
            CrearCaja("Chasis", auto.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.9f, 0.75f, 4.1f), matCar, true);
            // Cabina de vidrio y lámina superior del techo puramente visuales
            CrearCaja("Cabina", auto.transform, new Vector3(0f, 1.15f, -0.15f), new Vector3(1.7f, 0.60f, 2.2f), matVidrio, false);
            CrearCaja("TechoAuto", auto.transform, new Vector3(0f, 1.48f, -0.15f), new Vector3(1.68f, 0.08f, 2.0f), matCar, false);
        }

        /// <summary>
        /// Crea una banca estándar del campus universitario compuesta por asiento de madera con collider,
        /// respaldar y dos soportes metálicos oscuros, rotada según rotY.
        /// </summary>
        static void CrearBancaCampus(string nombre, Transform padre, Vector3 pos, float rotY)
        {
            GameObject b = CrearContenedor(nombre, padre);
            b.transform.position = pos;
            b.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            // Asiento (con collider para colisión física), respaldar y patas metálicas
            CrearCaja("Asiento", b.transform, new Vector3(0f, 0.45f, 0f), new Vector3(2.2f, 0.08f, 0.50f), matPupitre, true);
            CrearCaja("Respaldar", b.transform, new Vector3(0f, 0.78f, -0.22f), new Vector3(2.2f, 0.35f, 0.06f), matPupitre, false);
            CrearCaja("Pata_1", b.transform, new Vector3(-0.9f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.44f), matMetalOscuro, false);
            CrearCaja("Pata_2", b.transform, new Vector3(0.9f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.44f), matMetalOscuro, false);
        }

        /// <summary>
        /// Construye un árbol frondoso escalable mediante primitivas: un tronco cilíndrico con collider
        /// y tres esferas achatadas formando el follaje (sin collider para ahorrar física y permitir
        /// caminar bajo la copa) variando el tono de verde entre copa superior y laterales.
        /// </summary>
        static void CrearArbolCampus(string nombre, Transform padre, Vector3 pos, float escala)
        {
            GameObject a = CrearContenedor(nombre, padre);
            a.transform.position = pos;
            // Tronco cilíndrico escalado proporcionalmente (conserva su CapsuleCollider por defecto)
            GameObject tronco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tronco.name = "Tronco";
            tronco.transform.SetParent(a.transform, false);
            tronco.transform.localPosition = new Vector3(0f, 1.9f * escala, 0f);
            tronco.transform.localScale = new Vector3(0.55f * escala, 1.9f * escala, 0.55f * escala);
            tronco.GetComponent<Renderer>().sharedMaterial = matTronco;
            tronco.layer = capaEscenario;

            // Tres volúmenes esféricos desplazados formando una copa irregular y orgánica; se destruye su collider
            Vector3[] offs = { new Vector3(0f, 4.3f, 0f), new Vector3(-1.0f, 3.8f, 0.6f), new Vector3(1.1f, 3.9f, -0.5f) };
            for (int i = 0; i < offs.Length; i++)
            {
                GameObject copa = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                copa.name = $"Copa_{i}";
                copa.transform.SetParent(a.transform, false);
                copa.transform.localPosition = offs[i] * escala;
                copa.transform.localScale = new Vector3(3.4f, 2.4f, 3.4f) * escala;
                copa.GetComponent<Renderer>().sharedMaterial = i == 0 ? matCesped : matArbusto;
                Object.DestroyImmediate(copa.GetComponent<Collider>());
                copa.layer = capaEscenario;
            }
        }

        /// <summary>
        /// Crea un tramo del cerco perimetral que delimita físicamente el recinto jugable del campus:
        /// un murete bajo de concreto blanco (0.7 m) coronado por una reja metálica oscura (1.8 m), ambos con collider.
        /// </summary>
        static void CrearCercoPerimetral(string nombre, Transform padre, Vector3 centro, float largo, bool aLoLargoDeX)
        {
            GameObject c = CrearContenedor(nombre, padre);
            c.transform.position = centro;
            // Adapta las dimensiones en X o Z según la orientación del tramo de cerco
            Vector3 tamBase = aLoLargoDeX ? new Vector3(largo, 0.7f, 0.3f) : new Vector3(0.3f, 0.7f, largo);
            Vector3 tamReja = aLoLargoDeX ? new Vector3(largo, 1.8f, 0.12f) : new Vector3(0.12f, 1.8f, largo);
            CrearCaja("Murete", c.transform, new Vector3(0f, 0.35f, 0f), tamBase, matConcretoBlanco, true);
            CrearCaja("Reja", c.transform, new Vector3(0f, 1.6f, 0f), tamReja, matMetalOscuro, true);
        }

        /// <summary>
        /// Crea una placa identificatoria institucional azul FICCT con texto blanco centrado en 3D
        /// para rotular aulas, laboratorios, oficinas, baños y zonas especiales sobre cada puerta.
        /// </summary>
        static void CrearLetreroAula(Transform padre, string texto, Vector3 pos, Quaternion rot)
        {
            GameObject cont = CrearContenedor($"Letrero_{texto.Replace("\n", "_")}", padre);
            cont.transform.position = pos;
            cont.transform.rotation = rot;
            // Fondo rectangular azul marino y texto TextMeshPro adelantado 3.5 cm (-0.035 en Z) para evitar Z-fighting
            CrearCaja("Placa", cont.transform, Vector3.zero, new Vector3(2.0f, 0.45f, 0.05f), matAzulFICCT, false);
            CrearLetrero3D("Texto", cont.transform, texto, new Vector3(0f, 0f, -0.035f), Quaternion.identity, 1.55f, Color.white);
        }

        /// <summary>
        /// Crea una señalética de evacuación verde emisiva ("SALIDA PRINCIPAL" / "SALIDA DE EMERGENCIA")
        /// visible incluso en condiciones de apagón o humo gracias a su material auto-iluminado.
        /// </summary>
        static void CrearLetreroSalida(Transform padre, string texto, Vector3 pos, Quaternion rot)
        {
            GameObject cont = CrearContenedor($"Senal_{texto}", padre);
            cont.transform.position = pos;
            cont.transform.rotation = rot;
            // Placa verde emisiva más ancha (2.5 m) y texto blanco grande adelantado 5 cm (-0.05 en Z)
            CrearCaja("Placa", cont.transform, Vector3.zero, new Vector3(2.5f, 0.55f, 0.08f), matLetreroEmergencia, false);
            CrearLetrero3D("Texto", cont.transform, texto, new Vector3(0f, 0f, -0.05f), Quaternion.identity, 2.0f, Color.white);
        }

        /// <summary>
        /// Instancia un objeto con componente TextMeshPro en espacio de mundo 3D (no UI Canvas),
        /// configurado centrado, en negrita y con un RectTransform de 14x4 unidades para evitar cortes de texto.
        /// </summary>
        static void CrearLetrero3D(string nombre, Transform padre, string texto, Vector3 localPos, Quaternion localRot, float fontSize, Color color)
        {
            // Crea el GameObject hijo y fija su transformación local respecto a la placa o muro padre
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;

            // Añade y configura el componente TextMeshPro 3D (renderizado por Signed Distance Field, siempre nítido)
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = texto;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            // Define el área de maquetación del texto para soportar etiquetas largas o multilínea
            RectTransform rt = tmp.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(14f, 4f);
        }

        /// <summary>
        /// Crea una fuente de luz puntual (Point Light) en la posición indicada sin sombras en tiempo
        /// real (LightShadows.None) para mantener un rendimiento fluido con decenas de luminarias en 5 pisos.
        /// Si la intensidad inicial es <= 0.01 (luces de emergencia), la luz se crea desactivada.
        /// </summary>
        static Light CrearLuz(string nombre, Transform padre, Vector3 pos, Color color, float intensidad, float rango)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = pos;
            // Configura los parámetros fotométricos de la luz puntual
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensidad;
            l.range = rango;
            l.shadows = LightShadows.None;
            // Las luces normales arrancan encendidas; las de emergencia (intensidad 0) arrancan apagadas
            l.enabled = intensidad > 0.01f;
            return l;
        }

        /// <summary>
        /// Primitiva constructiva fundamental de todo el script: crea un cubo 3D escalado y posicionado
        /// en coordenadas locales, le asigna la capa Escenario y su sharedMaterial (para no instanciar
        /// copias innecesarias del material en memoria), y elimina su BoxCollider cuando es puramente visual.
        /// </summary>
        static GameObject CrearCaja(string nombre, Transform padre, Vector3 localPos, Vector3 escala, Material mat, bool conCollider)
        {
            // Instancia la primitiva Cube (1x1x1 m), la nombra y la anida bajo su padre en coordenadas locales
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = escala;
            go.layer = capaEscenario;
            // Usa sharedMaterial (no material) porque estamos en tiempo de Editor y queremos referenciar el asset .mat sin duplicarlo
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            // Si el objeto es solo decorativo, destruye su Collider con DestroyImmediate (obligatorio en scripts de Editor)
            if (!conCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }

        /// <summary>
        /// Crea un GameObject vacío en la capa Escenario que actúa como carpeta organizadora en la
        /// jerarquía de Unity (por ejemplo por piso, sala, fachada o bloque de mobiliario).
        /// </summary>
        static GameObject CrearContenedor(string nombre, Transform padre)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.layer = capaEscenario;
            return go;
        }

        /// <summary>
        /// Crea un GameObject vacío posicionado en coordenadas absolutas de mundo para servir como
        /// waypoint de navegación o punto de anclaje de eventos de la simulación (fuegos, extintores, rescates).
        /// </summary>
        static GameObject CrearAncla(string nombre, Transform padre, Vector3 pos)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = pos;
            return go;
        }

        /// <summary>
        /// Busca en la escena activa un GameObject por nombre y, si existe, lo elimina inmediatamente
        /// con DestroyImmediate para limpiar construcciones anteriores antes de regenerar el escenario.
        /// </summary>
        static void EliminarSiExiste(string nombre)
        {
            GameObject obj = GameObject.Find(nombre);
            if (obj != null) Object.DestroyImmediate(obj);
        }
    }
}
