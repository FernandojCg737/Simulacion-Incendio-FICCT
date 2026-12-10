using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace FICCT.EditorTools
{
    /// <summary>
    /// Construye de forma modular y reproducible el escenario de 4 pisos del Módulo 236 (FICCT - UAGRM),
    /// reutilizando al jugador, HUD y componentes de emergencia de la escena base.
    /// Menú en Unity: FICCT > 1. Construir Escenario Modulo 236
    /// </summary>
    public static class ConstructorModulo236
    {
        const string RutaEscenaBase = "Assets/Scenes/Escenario.unity";
        const string RutaEscenaModulo = "Assets/Scenes/Modulo236_FICCT.unity";
        const string CarpetaMateriales = "Assets/Materiales/FICCT";

        const int CantidadPisos = 4;        // Piso 0 (Planta Baja), Piso 1, Piso 2, Piso 3
        const float AlturaPiso = 3.6f;
        const float GrosorLosa = 0.20f;
        const float GrosorPared = 0.24f;
        const float AnchoPuerta = 1.8f;
        const float AltoPuerta = 2.4f;
        const float AltoBaranda = 1.15f;

        static int capaEscenario;
        static int capaInteractuable;

        // Paleta de materiales URP del Módulo 236
        static Material matFachada;
        static Material matParedInterior;
        static Material matAcentoAzul;
        static Material matPisoInterior;
        static Material matPatio;
        static Material matEscalera;
        static Material matBaranda;
        static Material matPuerta;
        static Material matPuertaEmergencia;
        static Material matPuertaCortaHumo;
        static Material matPizarra;
        static Material matPupitre;
        static Material matMonitor;
        static Material matCesped;
        static Material matPuntoEncuentro;
        static Material matVidrio;
        static Material matLetreroEmergencia;
        static Material matMetalOscuro;

        [MenuItem("FICCT/1. Construir Escenario Modulo 236")]
        public static void ConstruirEscenario()
        {
            capaEscenario = LayerMask.NameToLayer("Escenario");
            if (capaEscenario < 0) capaEscenario = 0;
            capaInteractuable = LayerMask.NameToLayer("Interactuable");
            if (capaInteractuable < 0) capaInteractuable = 0;

            PrepararMateriales();

            // Abrir escena base y guardarla como nueva escena del Módulo 236 para conservar Jugador, HUD y referencias
            if (!File.Exists(RutaEscenaBase))
            {
                Debug.LogError($"No se encontró la escena base en {RutaEscenaBase}");
                return;
            }

            Scene escena = EditorSceneManager.OpenScene(RutaEscenaBase, OpenSceneMode.Single);
            EditorSceneManager.SaveScene(escena, RutaEscenaModulo);
            escena = EditorSceneManager.OpenScene(RutaEscenaModulo, OpenSceneMode.Single);

            // Eliminar edificio pequeño antiguo o instancia previa del Módulo 236
            EliminarSiExiste("Edificio");
            EliminarSiExiste("Modulo236_FICCT");
            EliminarSiExiste("Navegacion");

            // Crear raíz del Módulo 236
            GameObject raiz = new GameObject("Modulo236_FICCT");
            raiz.layer = capaEscenario;

            var lucesNormales = new List<Light>();
            var lucesEmergencia = new List<Light>();
            var waypointsParent = CrearContenedor("Puntos_Referencia", raiz.transform);

            // 1. Patio central, punto de encuentro y cierre perimetral
            ConstruirPatioYPerimetro(raiz.transform, waypointsParent.transform);

            // 2. Los 4 pisos (Planta Baja + Pisos 1, 2 y 3)
            for (int piso = 0; piso < CantidadPisos; piso++)
            {
                ConstruirPiso(piso, raiz.transform, lucesNormales, lucesEmergencia, waypointsParent.transform);
            }

            // 3. Techo superior (encima del Piso 3)
            ConstruirTecho(raiz.transform);

            // 4. Dos núcleos de escaleras completos (Oeste Principal y Este Emergencia)
            ConstruirTorreEscalera("Escalera_Oeste_Principal", -18.0f, -12.0f, raiz.transform, lucesNormales, lucesEmergencia);
            ConstruirTorreEscalera("Escalera_Este_Emergencia", 12.0f, 18.0f, raiz.transform, lucesNormales, lucesEmergencia);

            // 5. Detalles de fachada institucional FICCT y señalética principal
            ConstruirFachadaYCarteles(raiz.transform);

            // 6. Puntos de anclaje clave para Fases 2, 3 y 4
            CrearAnclasSimulacion(waypointsParent.transform);

            // 7. Reubicar jugador en Piso 2 (frente al Laboratorio de Cómputo) y ajustar límites
            ConfigurarJugadorYLimites();

            // 8. Reubicar focos de fuego / luces de alarma existentes a la nueva arquitectura
            ConfigurarEmergenciaBase(lucesEmergencia);

            // 9. Configurar y hornear NavMesh multi-piso
            HornearNavMesh(raiz);

            // 10. Registrar escena en Build Settings y guardar
            RegistrarEnBuildSettings(RutaEscenaModulo);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena, RutaEscenaModulo);
            AssetDatabase.SaveAssets();

            Debug.Log("[FICCT] Escenario Módulo 236 (4 pisos + 2 escaleras + laboratorio + patio + NavMesh) construido y guardado en " + RutaEscenaModulo);
        }

        static void PrepararMateriales()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materiales"))
                AssetDatabase.CreateFolder("Assets", "Materiales");
            if (!AssetDatabase.IsValidFolder(CarpetaMateriales))
                AssetDatabase.CreateFolder("Assets/Materiales", "FICCT");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");

            matFachada = ObtenerOCrearMaterial("Mat_FICCT_Fachada", urpLit, new Color(0.92f, 0.89f, 0.84f), 0.15f);
            matParedInterior = ObtenerOCrearMaterial("Mat_FICCT_ParedInterior", urpLit, new Color(0.95f, 0.94f, 0.91f), 0.10f);
            matAcentoAzul = ObtenerOCrearMaterial("Mat_FICCT_AcentoAzul", urpLit, new Color(0.11f, 0.24f, 0.45f), 0.35f);
            matPisoInterior = ObtenerOCrearMaterial("Mat_FICCT_PisoInterior", urpLit, new Color(0.80f, 0.78f, 0.75f), 0.25f);
            matPatio = ObtenerOCrearMaterial("Mat_FICCT_Patio", urpLit, new Color(0.62f, 0.60f, 0.57f), 0.10f);
            matEscalera = ObtenerOCrearMaterial("Mat_FICCT_Escalera", urpLit, new Color(0.50f, 0.52f, 0.54f), 0.15f);
            matBaranda = ObtenerOCrearMaterial("Mat_FICCT_Baranda", urpLit, new Color(0.18f, 0.21f, 0.25f), 0.65f, 0.6f);
            matPuerta = ObtenerOCrearMaterial("Mat_FICCT_Puerta", urpLit, new Color(0.48f, 0.30f, 0.17f), 0.25f);
            matPuertaEmergencia = ObtenerOCrearMaterial("Mat_FICCT_PuertaEmergencia", urpLit, new Color(0.72f, 0.16f, 0.16f), 0.35f);
            matPuertaCortaHumo = ObtenerOCrearMaterial("Mat_FICCT_PuertaCortaHumo", urpLit, new Color(0.36f, 0.40f, 0.44f), 0.45f, 0.4f);
            matPizarra = ObtenerOCrearMaterial("Mat_FICCT_Pizarra", urpLit, new Color(0.96f, 0.98f, 0.99f), 0.65f);
            matPupitre = ObtenerOCrearMaterial("Mat_FICCT_Pupitre", urpLit, new Color(0.69f, 0.50f, 0.31f), 0.25f);
            matMonitor = ObtenerOCrearMaterial("Mat_FICCT_Monitor", urpLit, new Color(0.08f, 0.16f, 0.26f), 0.70f, 0.2f, new Color(0.10f, 0.30f, 0.55f));
            matCesped = ObtenerOCrearMaterial("Mat_FICCT_Cesped", urpLit, new Color(0.24f, 0.48f, 0.23f), 0.05f);
            matPuntoEncuentro = ObtenerOCrearMaterial("Mat_FICCT_PuntoEncuentro", urpLit, new Color(0.12f, 0.62f, 0.34f), 0.20f, 0f, new Color(0.04f, 0.20f, 0.09f));
            matLetreroEmergencia = ObtenerOCrearMaterial("Mat_FICCT_LetreroEmergencia", urpLit, new Color(0.10f, 0.75f, 0.30f), 0.3f, 0f, new Color(0.12f, 0.90f, 0.35f));
            matMetalOscuro = ObtenerOCrearMaterial("Mat_FICCT_MetalOscuro", urpLit, new Color(0.15f, 0.16f, 0.18f), 0.60f, 0.75f);
            matVidrio = ObtenerOCrearMaterialTransparente("Mat_FICCT_Vidrio", urpLit, new Color(0.55f, 0.78f, 0.92f, 0.35f));
        }

        static Material ObtenerOCrearMaterial(string nombre, Shader shader, Color color, float smoothness, float metallic = 0f, Color? emision = null)
        {
            string ruta = $"{CarpetaMateriales}/{nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (emision.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emision.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material ObtenerOCrearMaterialTransparente(string nombre, Shader shader, Color color)
        {
            string ruta = $"{CarpetaMateriales}/{nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = shader;
            mat.SetFloat("_Surface", 1f); // Transparent en URP
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.85f);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // =========================================================================
        // 1. PATIO CENTRAL (PUNTO DE ENCUENTRO) Y PERÍMETRO CERRADO
        // =========================================================================
        static void ConstruirPatioYPerimetro(Transform raiz, Transform waypointsParent)
        {
            GameObject cont = CrearContenedor("Patio_y_Perimetro", raiz);

            // Suelo completo del predio (cubre debajo del edificio y todo el patio)
            CrearCaja("Suelo_Patio_General", cont.transform, new Vector3(0f, -GrosorLosa * 0.5f, 1.5f), new Vector3(44f, GrosorLosa, 35f), matPatio, true);

            // Zona Segura / Punto de Encuentro en el centro del patio
            CrearCaja("Zona_PuntoEncuentro_Piso", cont.transform, new Vector3(0f, 0.015f, -7.5f), new Vector3(10f, 0.03f, 7f), matPuntoEncuentro, false);
            GameObject triggerZona = new GameObject("Zona_PuntoEncuentro");
            triggerZona.transform.SetParent(cont.transform, false);
            triggerZona.transform.position = new Vector3(0f, 1.5f, -7.5f);
            BoxCollider triggerSegura = triggerZona.AddComponent<BoxCollider>();
            triggerSegura.isTrigger = true;
            triggerSegura.size = new Vector3(10f, 3f, 7f);

            // Señal en el patio: "PUNTO DE ENCUENTRO"
            CrearCaja("Poste_PuntoEncuentro", cont.transform, new Vector3(0f, 1.4f, -11.3f), new Vector3(0.18f, 2.8f, 0.18f), matAcentoAzul, true);
            CrearCaja("Tablero_PuntoEncuentro", cont.transform, new Vector3(0f, 2.6f, -11.3f), new Vector3(4.2f, 1.0f, 0.15f), matPuntoEncuentro, true);
            CrearLetrero3D("Texto_PuntoEncuentro", cont.transform, "PUNTO DE ENCUENTRO\nMÓDULO 236 - FICCT", new Vector3(0f, 2.6f, -11.20f), Quaternion.Euler(0f, 180f, 0f), 3.6f, Color.white);

            // Jardineras laterales en el patio (decoración con colisión coherente)
            CrearJardinera("Jardinera_Oeste", cont.transform, new Vector3(-7.5f, 0f, -11.5f));
            CrearJardinera("Jardinera_Este", cont.transform, new Vector3(7.5f, 0f, -11.5f));

            // Muro y reja perimetral cerrando el patio al Sur, Oeste y Este (evita salir del escenario)
            float altoCerco = 3.0f;
            // Sur (Z = -15.0)
            CrearCaja("Muro_Perimetral_Sur_Base", cont.transform, new Vector3(0f, 0.6f, -15.0f), new Vector3(41.5f, 1.2f, 0.35f), matFachada, true);
            CrearCaja("Reja_Perimetral_Sur_Sup", cont.transform, new Vector3(0f, 2.1f, -15.0f), new Vector3(41.5f, 1.8f, 0.12f), matBaranda, true);
            // Oeste del patio (X = -20.6, Z = -15 a -6)
            CrearCaja("Muro_Perimetral_Oeste", cont.transform, new Vector3(-20.6f, altoCerco * 0.5f, -10.5f), new Vector3(0.35f, altoCerco, 9.2f), matFachada, true);
            // Este del patio (X = +20.6, Z = -15 a -6)
            CrearCaja("Muro_Perimetral_Este", cont.transform, new Vector3(20.6f, altoCerco * 0.5f, -10.5f), new Vector3(0.35f, altoCerco, 9.2f), matFachada, true);

            // Waypoints de llegada al Punto de Encuentro
            CrearAncla("PuntoEncuentro_Centro", waypointsParent, new Vector3(0f, 0.05f, -7.5f));
            CrearAncla("PuntoEncuentro_Oeste", waypointsParent, new Vector3(-3.2f, 0.05f, -7.5f));
            CrearAncla("PuntoEncuentro_Este", waypointsParent, new Vector3(3.2f, 0.05f, -7.5f));
        }

        static void CrearJardinera(string nombre, Transform padre, Vector3 pos)
        {
            GameObject j = CrearContenedor(nombre, padre);
            j.transform.position = pos;
            CrearCaja("Borde", j.transform, new Vector3(0f, 0.25f, 0f), new Vector3(3.4f, 0.5f, 2.2f), matFachada, true);
            CrearCaja("Cesped", j.transform, new Vector3(0f, 0.52f, 0f), new Vector3(3.0f, 0.1f, 1.8f), matCesped, false);
            CrearCaja("Tronco", j.transform, new Vector3(0f, 1.4f, 0f), new Vector3(0.30f, 1.8f, 0.30f), matPuerta, true);
            GameObject copa = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            copa.name = "Copa";
            copa.transform.SetParent(j.transform, false);
            copa.transform.localPosition = new Vector3(0f, 2.7f, 0f);
            copa.transform.localScale = new Vector3(2.2f, 1.8f, 2.2f);
            copa.GetComponent<Renderer>().sharedMaterial = matCesped;
            copa.layer = capaEscenario;
        }

        // =========================================================================
        // 2. CONSTRUCCIÓN DE CADA PISO (0 = Planta Baja, 1, 2 = Lab, 3)
        // =========================================================================
        static void ConstruirPiso(int piso, Transform raiz, List<Light> lucesNormales, List<Light> lucesEmergencia, Transform waypointsParent)
        {
            float y = piso * AlturaPiso;
            string nombrePiso = piso == 0 ? "Piso_0_PlantaBaja" : $"Piso_{piso}";
            GameObject cont = CrearContenedor(nombrePiso, raiz);
            GameObject contLucesNorm = CrearContenedor($"LucesNormales_P{piso}", cont.transform);
            GameObject contLucesEmer = CrearContenedor($"LucesEmergencia_P{piso}", cont.transform);

            // --- LOSAS DE PISO (excepto hueco de escaleras en pisos 1..3) ---
            // Losa Ala Norte (Aulas + Pasillo Norte: X [-12, +12], Z [+6, +17.5])
            CrearCaja($"Losa_Norte_P{piso}", cont.transform, new Vector3(0f, y - GrosorLosa * 0.5f, 11.75f), new Vector3(24f, GrosorLosa, 11.5f), matPisoInterior, true);
            // Losa Lobbies Escaleras (X [-18,-12] y [+12,+18], Z [+6, +9.5])
            CrearCaja($"Losa_LobbyOeste_P{piso}", cont.transform, new Vector3(-15f, y - GrosorLosa * 0.5f, 7.75f), new Vector3(6f, GrosorLosa, 3.5f), matPisoInterior, true);
            CrearCaja($"Losa_LobbyEste_P{piso}", cont.transform, new Vector3(15f, y - GrosorLosa * 0.5f, 7.75f), new Vector3(6f, GrosorLosa, 3.5f), matPisoInterior, true);
            // Losa Ala Oeste (Aulas + Pasillo Galería: X [-20.5, -11.5], Z [-6, +6])
            CrearCaja($"Losa_AlaOeste_P{piso}", cont.transform, new Vector3(-16.0f, y - GrosorLosa * 0.5f, 0f), new Vector3(9.0f, GrosorLosa, 12.0f), matPisoInterior, true);
            // Losa Ala Este (Aulas + Pasillo Galería: X [+11.5, +20.5], Z [-6, +6])
            CrearCaja($"Losa_AlaEste_P{piso}", cont.transform, new Vector3(16.0f, y - GrosorLosa * 0.5f, 0f), new Vector3(9.0f, GrosorLosa, 12.0f), matPisoInterior, true);

            // --- PARED EXTERIOR NORTE (Z = +17.5, X [-12, +12]) ---
            CrearCaja($"Pared_NorteExt_P{piso}", cont.transform, new Vector3(0f, y + AlturaPiso * 0.5f, 17.5f), new Vector3(24f, AlturaPiso, GrosorPared), matFachada, true);

            // --- AULAS DEL ALA NORTE (Z [+9.5, +17.5]) ---
            // Paredes divisorias en X = -12 y X = +12 (separan aulas del bloque de escaleras)
            CrearCaja($"Pared_DivNorteOeste_P{piso}", cont.transform, new Vector3(-12f, y + AlturaPiso * 0.5f, 13.5f), new Vector3(GrosorPared, AlturaPiso, 8.0f), matParedInterior, true);
            CrearCaja($"Pared_DivNorteEste_P{piso}", cont.transform, new Vector3(12f, y + AlturaPiso * 0.5f, 13.5f), new Vector3(GrosorPared, AlturaPiso, 8.0f), matParedInterior, true);

            if (piso == 2)
            {
                // PISO 2: GRAN LABORATORIO DE CÓMPUTO FICCT (X [-12, +4], Z [+9.5, +17.5]) + Aula 236-22 (X [+4, +12])
                CrearCaja("Pared_DivLab_P2", cont.transform, new Vector3(4f, y + AlturaPiso * 0.5f, 13.5f), new Vector3(GrosorPared, AlturaPiso, 8.0f), matParedInterior, true);

                // Fachada interior del Laboratorio (Z = +9.5) con DOS puertas (en X = -8 y X = 0)
                CrearParedConPuerta("Pared_Lab_PuertaOeste", cont.transform, new Vector3(-8f, y, 9.5f), 8f, true, AnchoPuerta, AltoPuerta, matParedInterior, true, false);
                CrearParedConPuerta("Pared_Lab_PuertaEste", cont.transform, new Vector3(0f, y, 9.5f), 8f, true, AnchoPuerta, AltoPuerta, matParedInterior, true, false);
                CrearLetreroAula(cont.transform, "LAB. CÓMPUTO FICCT\n236-21", new Vector3(-4f, y + 2.85f, 9.34f), Quaternion.identity);
                AmoblarLaboratorio(cont.transform, y);

                // Aula 236-22 (X [+4, +12])
                CrearParedConPuerta("Pared_Aula236_22", cont.transform, new Vector3(8f, y, 9.5f), 8f, true, AnchoPuerta, AltoPuerta, matParedInterior, true, false);
                CrearLetreroAula(cont.transform, "AULA 236-22", new Vector3(8f, y + 2.85f, 9.34f), Quaternion.identity);
                AmoblarAula(cont.transform, new Vector3(8f, y, 13.5f), 0f, "236-22");

                // PUERTA CORTA-HUMO atravesando el Pasillo Norte del Piso 2 en X = +4.0 (Z [+6.0, +9.5])
                CrearParedConPuerta("PuertaCortaHumo_Piso2", cont.transform, new Vector3(4.0f, y, 7.75f), 3.5f, false, 1.9f, 2.4f, matParedInterior, true, true);
                CrearLetreroAula(cont.transform, "PUERTA CORTA-HUMO", new Vector3(3.84f, y + 2.85f, 7.75f), Quaternion.Euler(0f, 90f, 0f));

                CrearAncla("WP_P2_Lab_Oeste", waypointsParent, new Vector3(-8f, y + 0.05f, 13.5f));
                CrearAncla("WP_P2_Lab_Este", waypointsParent, new Vector3(0f, y + 0.05f, 13.5f));
                CrearAncla("WP_P2_Aula22", waypointsParent, new Vector3(8f, y + 0.05f, 13.5f));
            }
            else
            {
                // Pisos 0, 1 y 3: 3 aulas/espacios de 8m x 8m en el Ala Norte
                CrearCaja($"Pared_DivN1_P{piso}", cont.transform, new Vector3(-4f, y + AlturaPiso * 0.5f, 13.5f), new Vector3(GrosorPared, AlturaPiso, 8.0f), matParedInterior, true);
                CrearCaja($"Pared_DivN2_P{piso}", cont.transform, new Vector3(4f, y + AlturaPiso * 0.5f, 13.5f), new Vector3(GrosorPared, AlturaPiso, 8.0f), matParedInterior, true);

                string[] nombresNorte = piso == 0
                    ? new[] { "SECRETARÍA FICCT", "HALL PRINCIPAL 236", "AULA 236-01" }
                    : new[] { $"AULA 236-{piso}1", $"AULA 236-{piso}2", $"AULA 236-{piso}3" };

                float[] centrosX = { -8f, 0f, 8f };
                for (int i = 0; i < 3; i++)
                {
                    bool esHallAbierto = (piso == 0 && i == 1);
                    if (esHallAbierto)
                    {
                        // Hall principal con gran arco abierto (4.0m) hacia el pasillo
                        CrearParedConPuerta($"Pared_Hall_P{piso}", cont.transform, new Vector3(centrosX[i], y, 9.5f), 8f, true, 4.0f, 2.8f, matParedInterior, false, false);
                    }
                    else
                    {
                        CrearParedConPuerta($"Pared_{nombresNorte[i]}", cont.transform, new Vector3(centrosX[i], y, 9.5f), 8f, true, AnchoPuerta, AltoPuerta, matParedInterior, true, false);
                        AmoblarAula(cont.transform, new Vector3(centrosX[i], y, 13.5f), 0f, nombresNorte[i]);
                    }
                    CrearLetreroAula(cont.transform, nombresNorte[i], new Vector3(centrosX[i], y + 2.85f, 9.34f), Quaternion.identity);
                    CrearAncla($"WP_P{piso}_Norte_{i + 1}", waypointsParent, new Vector3(centrosX[i], y + 0.05f, 13.5f));
                }
            }

            // --- AULAS ALA OESTE (X [-20.5, -14.5], Z [-6, +6]) ---
            ConstruirAlaLateral("Oeste", -1, piso, y, cont.transform, waypointsParent);

            // --- AULAS ALA ESTE (X [+14.5, +20.5], Z [-6, +6]) ---
            ConstruirAlaLateral("Este", +1, piso, y, cont.transform, waypointsParent);

            // --- FACHADA INTERIOR HACIA EL PATIO (Z = +6.0 y X = ±11.5) ---
            if (piso == 0)
            {
                // PLANTA BAJA: Cerrada hacia el patio con DOS SALIDAS obligatorias (Principal y Emergencia)
                // 1) Frente Norte hacia patio (Z = +6.0, X [-11.5, +11.5]) con SALIDA PRINCIPAL en X = 0 (ancho 3.2m)
                CrearParedConPuerta("FachadaPB_SalidaPrincipal", cont.transform, new Vector3(0f, y, 6.0f), 23.0f, true, 3.2f, 2.7f, matFachada, false, false, true);
                CrearLetreroSalida(cont.transform, "SALIDA PRINCIPAL", new Vector3(0f, y + 3.05f, 6.18f), Quaternion.Euler(0f, 180f, 0f));
                CrearLetreroSalida(cont.transform, "SALIDA PRINCIPAL", new Vector3(0f, y + 3.05f, 5.82f), Quaternion.identity);

                // 2) Frente Ala Oeste hacia patio (X = -11.5, Z [-6, +6]): muro con ventanales cerrados (sin salida)
                CrearParedConVentana("FachadaPB_OesteVentanas", cont.transform, new Vector3(-11.5f, y, 0f), 12.0f, false);

                // 3) Frente Ala Este hacia patio (X = +11.5, Z [-6, +6]): SALIDA DE EMERGENCIA en Z = -1.5 (ancho 2.4m)
                CrearCaja("FachadaPB_Este_TramoNorte", cont.transform, new Vector3(11.5f, y + AlturaPiso * 0.5f, 2.85f), new Vector3(GrosorPared, AlturaPiso, 6.3f), matFachada, true);
                CrearParedConPuerta("FachadaPB_SalidaEmergencia", cont.transform, new Vector3(11.5f, y, -1.5f), 2.4f, false, 2.4f, 2.5f, matFachada, false, false, false, true);
                CrearCaja("FachadaPB_Este_TramoSur", cont.transform, new Vector3(11.5f, y + AlturaPiso * 0.5f, -4.35f), new Vector3(GrosorPared, AlturaPiso, 3.3f), matFachada, true);
                CrearLetreroSalida(cont.transform, "SALIDA DE EMERGENCIA", new Vector3(11.68f, y + 2.95f, -1.5f), Quaternion.Euler(0f, 90f, 0f));
                CrearLetreroSalida(cont.transform, "SALIDA DE EMERGENCIA", new Vector3(11.32f, y + 2.95f, -1.5f), Quaternion.Euler(0f, -90f, 0f));

                // Cierre sur de los pasillos laterales en Planta Baja (Z = -6.0)
                CrearCaja("CierreSur_PasilloOeste_P0", cont.transform, new Vector3(-13.0f, y + AlturaPiso * 0.5f, -6.0f), new Vector3(3.0f, AlturaPiso, GrosorPared), matFachada, true);
                CrearCaja("CierreSur_PasilloEste_P0", cont.transform, new Vector3(13.0f, y + AlturaPiso * 0.5f, -6.0f), new Vector3(3.0f, AlturaPiso, GrosorPared), matFachada, true);
            }
            else
            {
                // PISOS 1, 2 Y 3: Galerías abiertas hacia el patio con barandas de concreto + tope invisible anti-caída
                CrearBarandaConTope($"Baranda_Norte_P{piso}", cont.transform, new Vector3(0f, y, 6.0f), 23.0f, true);
                CrearBarandaConTope($"Baranda_Oeste_P{piso}", cont.transform, new Vector3(-11.5f, y, 0f), 12.0f, false);
                CrearBarandaConTope($"Baranda_Este_P{piso}", cont.transform, new Vector3(11.5f, y, 0f), 12.0f, false);
                CrearBarandaConTope($"Baranda_SurOeste_P{piso}", cont.transform, new Vector3(-13.0f, y, -6.0f), 3.0f, true);
                CrearBarandaConTope($"Baranda_SurEste_P{piso}", cont.transform, new Vector3(13.0f, y, -6.0f), 3.0f, true);
            }

            // Waypoints de pasillos de este piso
            CrearAncla($"WP_P{piso}_PasilloNorte_Oeste", waypointsParent, new Vector3(-8f, y + 0.05f, 7.75f));
            CrearAncla($"WP_P{piso}_PasilloNorte_Centro", waypointsParent, new Vector3(0f, y + 0.05f, 7.75f));
            CrearAncla($"WP_P{piso}_PasilloNorte_Este", waypointsParent, new Vector3(8f, y + 0.05f, 7.75f));
            CrearAncla($"WP_P{piso}_PasilloOeste", waypointsParent, new Vector3(-13.0f, y + 0.05f, 0f));
            CrearAncla($"WP_P{piso}_PasilloEste", waypointsParent, new Vector3(13.0f, y + 0.05f, 0f));

            // Iluminación Normal y de Emergencia en los pasillos de cada piso
            float yLuz = y + AlturaPiso - 0.35f;
            lucesNormales.Add(CrearLuz($"LuzNormal_NorteOeste_P{piso}", contLucesNorm.transform, new Vector3(-8f, yLuz, 7.75f), new Color(1f, 0.96f, 0.88f), 5.5f, 15f));
            lucesNormales.Add(CrearLuz($"LuzNormal_NorteEste_P{piso}", contLucesNorm.transform, new Vector3(8f, yLuz, 7.75f), new Color(1f, 0.96f, 0.88f), 5.5f, 15f));
            lucesNormales.Add(CrearLuz($"LuzNormal_Oeste_P{piso}", contLucesNorm.transform, new Vector3(-13f, yLuz, 0f), new Color(1f, 0.96f, 0.88f), 4.5f, 13f));
            lucesNormales.Add(CrearLuz($"LuzNormal_Este_P{piso}", contLucesNorm.transform, new Vector3(13f, yLuz, 0f), new Color(1f, 0.96f, 0.88f), 4.5f, 13f));

            lucesEmergencia.Add(CrearLuz($"LuzEmer_NorteCentro_P{piso}", contLucesEmer.transform, new Vector3(0f, yLuz, 7.75f), new Color(1f, 0.15f, 0.10f), 0f, 16f));
            lucesEmergencia.Add(CrearLuz($"LuzEmer_Oeste_P{piso}", contLucesEmer.transform, new Vector3(-13f, yLuz, 3.0f), new Color(1f, 0.15f, 0.10f), 0f, 14f));
            lucesEmergencia.Add(CrearLuz($"LuzEmer_Este_P{piso}", contLucesEmer.transform, new Vector3(13f, yLuz, 3.0f), new Color(1f, 0.15f, 0.10f), 0f, 14f));
        }

        static void ConstruirAlaLateral(string lado, int signo, int piso, float y, Transform padre, Transform waypointsParent)
        {
            // signo = -1 (Oeste), +1 (Este)
            float xExt = signo * 20.5f;
            float xPasillo = signo * 14.5f;
            float xCentroAula = signo * 17.5f;

            // Paredes exteriores (X = ±20.5, Z = +6, Z = -6) y divisoria central (Z = 0)
            CrearCaja($"Pared_{lado}Ext_P{piso}", padre, new Vector3(xExt, y + AlturaPiso * 0.5f, 0f), new Vector3(GrosorPared, AlturaPiso, 12.0f), matFachada, true);
            CrearCaja($"Pared_{lado}Norte_P{piso}", padre, new Vector3(xCentroAula, y + AlturaPiso * 0.5f, 6.0f), new Vector3(6.0f, AlturaPiso, GrosorPared), matFachada, true);
            CrearCaja($"Pared_{lado}Sur_P{piso}", padre, new Vector3(xCentroAula, y + AlturaPiso * 0.5f, -6.0f), new Vector3(6.0f, AlturaPiso, GrosorPared), matFachada, true);
            CrearCaja($"Pared_{lado}Div_P{piso}", padre, new Vector3(xCentroAula, y + AlturaPiso * 0.5f, 0f), new Vector3(6.0f, AlturaPiso, GrosorPared), matParedInterior, true);

            // 2 aulas por ala y por piso: Z [0, +6] y Z [-6, 0]
            string aulaN = lado == "Oeste" ? $"AULA 236-{piso}4" : $"AULA 236-{piso}6";
            string aulaS = lado == "Oeste" ? $"AULA 236-{piso}5" : $"AULA 236-{piso}7";
            if (piso == 0 && lado == "Este") aulaN = "SALA DE REDES";

            CrearParedConPuerta($"Pared_{aulaN}", padre, new Vector3(xPasillo, y, 3.0f), 6.0f, false, AnchoPuerta, AltoPuerta, matParedInterior, true, false);
            CrearParedConPuerta($"Pared_{aulaS}", padre, new Vector3(xPasillo, y, -3.0f), 6.0f, false, AnchoPuerta, AltoPuerta, matParedInterior, true, false);

            Quaternion rotLetrero = signo < 0 ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.Euler(0f, 90f, 0f);
            float offsetX = signo < 0 ? 0.16f : -0.16f;
            CrearLetreroAula(padre, aulaN, new Vector3(xPasillo + offsetX, y + 2.85f, 3.0f), rotLetrero);
            CrearLetreroAula(padre, aulaS, new Vector3(xPasillo + offsetX, y + 2.85f, -3.0f), rotLetrero);

            AmoblarAula(padre, new Vector3(xCentroAula, y, 3.0f), signo < 0 ? 90f : -90f, aulaN, true);
            AmoblarAula(padre, new Vector3(xCentroAula, y, -3.0f), signo < 0 ? 90f : -90f, aulaS, true);

            CrearAncla($"WP_P{piso}_{lado}_N", waypointsParent, new Vector3(xCentroAula, y + 0.05f, 3.0f));
            CrearAncla($"WP_P{piso}_{lado}_S", waypointsParent, new Vector3(xCentroAula, y + 0.05f, -3.0f));
        }

        // =========================================================================
        // 3. TECHO SUPERIOR DEL EDIFICIO (Y = 14.4m)
        // =========================================================================
        static void ConstruirTecho(Transform raiz)
        {
            float yTecho = CantidadPisos * AlturaPiso;
            GameObject cont = CrearContenedor("Techo_Modulo236", raiz);

            CrearCaja("Techo_BloqueNorte", cont.transform, new Vector3(0f, yTecho + GrosorLosa * 0.5f, 11.75f), new Vector3(36.4f, GrosorLosa, 11.9f), matFachada, true);
            CrearCaja("Techo_AlaOeste", cont.transform, new Vector3(-16.0f, yTecho + GrosorLosa * 0.5f, 0f), new Vector3(9.4f, GrosorLosa, 12.2f), matFachada, true);
            CrearCaja("Techo_AlaEste", cont.transform, new Vector3(16.0f, yTecho + GrosorLosa * 0.5f, 0f), new Vector3(9.4f, GrosorLosa, 12.2f), matFachada, true);

            // Cenefa azul institucional FICCT coronando toda la fachada hacia el patio
            CrearCaja("CenefaAzul_Norte", cont.transform, new Vector3(0f, yTecho + 0.35f, 5.95f), new Vector3(23.5f, 0.7f, 0.35f), matAcentoAzul, false);
            CrearCaja("CenefaAzul_Oeste", cont.transform, new Vector3(-11.45f, yTecho + 0.35f, 0f), new Vector3(0.35f, 0.7f, 12.2f), matAcentoAzul, false);
            CrearCaja("CenefaAzul_Este", cont.transform, new Vector3(11.45f, yTecho + 0.35f, 0f), new Vector3(0.35f, 0.7f, 12.2f), matAcentoAzul, false);
        }

        // =========================================================================
        // 4. TORRES DE ESCALERAS (SWITCHBACK 2 TRAMOS CON RAMPAS SUAVES 19.8° PARA NAVMESH)
        // =========================================================================
        static void ConstruirTorreEscalera(string nombre, float xMin, float xMax, Transform raiz, List<Light> lucesNormales, List<Light> lucesEmergencia)
        {
            GameObject cont = CrearContenedor(nombre, raiz);
            float alturaTotal = CantidadPisos * AlturaPiso;
            float xCentro = (xMin + xMax) * 0.5f;
            float anchoCaja = xMax - xMin; // 6.0m

            // Suelo base del hueco de escalera en Planta Baja
            CrearCaja("Suelo_HuecoEscalera", cont.transform, new Vector3(xCentro, -GrosorLosa * 0.5f, 13.5f), new Vector3(anchoCaja, GrosorLosa, 8.0f), matEscalera, true);

            // Paredes exteriores de la torre de escalera (altura completa 4 pisos)
            float xExterior = xMin < 0 ? xMin : xMax;
            CrearCaja("Pared_Torre_Exterior", cont.transform, new Vector3(xExterior, alturaTotal * 0.5f, 11.75f), new Vector3(GrosorPared, alturaTotal, 11.6f), matFachada, true);
            CrearCaja("Pared_Torre_Norte", cont.transform, new Vector3(xCentro, alturaTotal * 0.5f, 17.5f), new Vector3(anchoCaja, alturaTotal, GrosorPared), matFachada, true);

            // Tramo 1 (interior, cerca del pasillo) y Tramo 2 (exterior, regresa al lobby superior)
            bool esOeste = xMin < 0;
            float xTramo1 = esOeste ? xCentro + 1.35f : xCentro - 1.35f; // Lado interior
            float xTramo2 = esOeste ? xCentro - 1.35f : xCentro + 1.35f; // Lado exterior
            float anchoTramo = 2.65f;

            for (int p = 0; p < CantidadPisos - 1; p++)
            {
                float yBase = p * AlturaPiso;
                float yMedio = yBase + AlturaPiso * 0.5f;
                float ySup = (p + 1) * AlturaPiso;

                // Tramo 1: sube de Z = 9.5 (yBase) a Z = 14.5 (yMedio)
                CrearTramoEscalera($"Tramo1_P{p}_a_P{p + 1}", cont.transform, xTramo1, anchoTramo, 9.5f, yBase, 14.5f, yMedio);

                // Descanso intermedio: Z [14.5, 17.3] a yMedio
                CrearCaja($"Descanso_P{p}", cont.transform, new Vector3(xCentro, yMedio - GrosorLosa * 0.5f, 15.9f), new Vector3(anchoCaja - 0.35f, GrosorLosa, 2.85f), matEscalera, true);

                // Tramo 2: sube de Z = 14.5 (yMedio) a Z = 9.5 (ySup)
                CrearTramoEscalera($"Tramo2_P{p}_a_P{p + 1}", cont.transform, xTramo2, anchoTramo, 14.5f, yMedio, 9.5f, ySup);

                // Baranda central separadora entre Tramo 1 y Tramo 2
                CrearCaja($"Divisor_Central_P{p}", cont.transform, new Vector3(xCentro, yMedio, 12.0f), new Vector3(0.14f, AlturaPiso, 5.0f), matBaranda, true);

                // Luz en descanso
                lucesNormales.Add(CrearLuz($"LuzNormal_Esc_{nombre}_P{p}", cont.transform, new Vector3(xCentro, yMedio + 2.8f, 15.5f), new Color(1f, 0.96f, 0.88f), 1.6f, 10f));
                lucesEmergencia.Add(CrearLuz($"LuzEmer_Esc_{nombre}_P{p}", cont.transform, new Vector3(xCentro, yMedio + 2.6f, 16.2f), new Color(1f, 0.15f, 0.10f), 0f, 11f));
            }

            // En Planta Baja: cerrar espacio bajo Tramo 2 (Z = 9.5) para que nadie se meta debajo
            CrearCaja("Cierre_BajoTramo2_PB", cont.transform, new Vector3(xTramo2, 1.0f, 9.6f), new Vector3(anchoTramo, 2.0f, 0.2f), matParedInterior, true);

            // En Piso 3 (último piso): baranda de seguridad en el lado de Tramo 1 (Z = 9.5)
            float yTop = (CantidadPisos - 1) * AlturaPiso;
            CrearBarandaConTope("Baranda_Seguridad_P3", cont.transform, new Vector3(xTramo1, yTop, 9.5f), anchoTramo, true);

            // Carteles indicando el piso en cada descanso/lobby
            for (int p = 0; p < CantidadPisos; p++)
            {
                string etiqueta = p == 0 ? "PLANTA BAJA" : $"PISO {p}";
                CrearLetreroAula(cont.transform, etiqueta, new Vector3(xCentro, p * AlturaPiso + 2.7f, 6.22f), Quaternion.Euler(0f, 180f, 0f));
            }
        }

        static void CrearTramoEscalera(string nombre, Transform padre, float xCentro, float ancho, float zInicio, float yInicio, float zFin, float yFin)
        {
            GameObject tramo = CrearContenedor(nombre, padre);

            // 1) Rampa invisible de colisión + NavMesh (ángulo ~19.8°, ultra suave)
            Vector3 p0 = new Vector3(xCentro, yInicio, zInicio);
            Vector3 p1 = new Vector3(xCentro, yFin, zFin);
            Vector3 delta = p1 - p0;
            float longitud = delta.magnitude + 0.30f; // ligero solape en extremos para unión perfecta del NavMesh
            Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            float grosorRampa = 0.22f;
            Vector3 centroRampa = (p0 + p1) * 0.5f - (rot * Vector3.up) * (grosorRampa * 0.5f);

            GameObject rampa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rampa.name = "Rampa_Colision_NavMesh";
            rampa.transform.SetParent(tramo.transform, false);
            rampa.transform.position = centroRampa;
            rampa.transform.rotation = rot;
            rampa.transform.localScale = new Vector3(ancho, grosorRampa, longitud);
            rampa.layer = capaEscenario;
            // Ocultar MeshRenderer (solo sirve para Physics + NavMesh; los peldaños dan el aspecto visual)
            Object.DestroyImmediate(rampa.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(rampa.GetComponent<MeshFilter>());

            // 2) Peldaños visuales (sin collider para que no traben al jugador ni al NavMesh)
            int peldanos = 10;
            float dz = (zFin - zInicio) / peldanos;
            float dy = (yFin - yInicio) / peldanos;
            for (int i = 0; i < peldanos; i++)
            {
                float py = yInicio + dy * (i + 0.5f);
                float pz = zInicio + dz * (i + 0.5f);
                CrearCaja($"Peldano_{i + 1}", tramo.transform, new Vector3(xCentro, py, pz), new Vector3(ancho, Mathf.Abs(dy) + 0.08f, Mathf.Abs(dz) + 0.04f), matEscalera, false);
            }
        }

        // =========================================================================
        // 5. FACHADA INSTITUCIONAL FICCT (COLUMNAS AZULES Y LETRERO MÓDULO 236)
        // =========================================================================
        static void ConstruirFachadaYCarteles(Transform raiz)
        {
            GameObject cont = CrearContenedor("Fachada_y_Carteles", raiz);
            float altoTotal = CantidadPisos * AlturaPiso;

            // Columnas estructurales azules FICCT a lo largo del patio
            float[] colX = { -11.5f, -4.0f, 4.0f, 11.5f };
            foreach (float cx in colX)
            {
                CrearCaja($"Columna_Norte_{cx}", cont.transform, new Vector3(cx, altoTotal * 0.5f, 5.9f), new Vector3(0.45f, altoTotal, 0.45f), matAcentoAzul, true);
            }
            float[] colZ = { 0f, -6.0f };
            foreach (float cz in colZ)
            {
                CrearCaja($"Columna_Oeste_{cz}", cont.transform, new Vector3(-11.4f, altoTotal * 0.5f, cz), new Vector3(0.45f, altoTotal, 0.45f), matAcentoAzul, true);
                CrearCaja($"Columna_Este_{cz}", cont.transform, new Vector3(11.4f, altoTotal * 0.5f, cz), new Vector3(0.45f, altoTotal, 0.45f), matAcentoAzul, true);
            }

            // Gran letrero institucional en la fachada superior del Módulo 236
            CrearCaja("Cartel_Base_Modulo236", cont.transform, new Vector3(0f, altoTotal + 0.35f, 5.75f), new Vector3(14.0f, 1.3f, 0.2f), matAcentoAzul, false);
            CrearLetrero3D("Cartel_Texto_Modulo236", cont.transform, "MÓDULO 236  -  F.I.C.C.T.  (UAGRM)", new Vector3(0f, altoTotal + 0.35f, 5.62f), Quaternion.identity, 6.0f, Color.white);
        }

        // =========================================================================
        // 6. MOBILIARIO DE AULAS Y LABORATORIO DE CÓMPUTO
        // =========================================================================
        static void AmoblarLaboratorio(Transform padre, float y)
        {
            GameObject lab = CrearContenedor("Mobiliario_Laboratorio_P2", padre);

            // Pizarra en la pared norte (Z = +17.3)
            CrearCaja("Pizarra_Lab", lab.transform, new Vector3(-4f, y + 1.6f, 17.32f), new Vector3(6.0f, 1.4f, 0.08f), matPizarra, false);

            // Rack de servidores (esquina Noroeste — origen ideal del cortocircuito/incendio!)
            CrearCaja("Rack_Servidores_1", lab.transform, new Vector3(-11.0f, y + 1.1f, 16.5f), new Vector3(1.0f, 2.2f, 0.9f), matMetalOscuro, true);
            CrearCaja("Rack_Servidores_2", lab.transform, new Vector3(-9.7f, y + 1.1f, 16.5f), new Vector3(1.0f, 2.2f, 0.9f), matMetalOscuro, true);

            // 3 filas de mesas de cómputo con monitores (dejando pasillos amplios para caminar y evacuar)
            float[] filasZ = { 11.4f, 13.4f, 15.4f };
            float[] bloquesX = { -7.5f, -0.5f };

            foreach (float fz in filasZ)
            {
                foreach (float bx in bloquesX)
                {
                    CrearCaja($"MesaPC_{bx}_{fz}", lab.transform, new Vector3(bx, y + 0.38f, fz), new Vector3(4.2f, 0.76f, 0.75f), matPupitre, true);
                    for (int m = -1; m <= 1; m++)
                    {
                        CrearCaja($"Monitor_{bx}_{fz}_{m}", lab.transform, new Vector3(bx + m * 1.3f, y + 0.98f, fz + 0.15f), new Vector3(0.55f, 0.36f, 0.06f), matMonitor, false);
                    }
                }
            }
        }

        static void AmoblarAula(Transform padre, Vector3 centro, float rotY, string id, bool compacta = false)
        {
            GameObject aula = CrearContenedor($"Mobiliario_{id}", padre);
            aula.transform.position = centro;
            aula.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Pizarra acrílica al fondo
            float zPizarra = compacta ? 2.82f : 3.82f;
            CrearCaja("Pizarra", aula.transform, new Vector3(0f, 1.6f, zPizarra), new Vector3(3.4f, 1.2f, 0.08f), matPizarra, false);

            // Escritorio del docente
            CrearCaja("Escritorio_Docente", aula.transform, new Vector3(-1.4f, 0.38f, zPizarra - 1.1f), new Vector3(1.4f, 0.76f, 0.7f), matPupitre, true);

            // Filas de pupitres dejando espacio despejado cerca de la puerta
            int filas = 2;
            int cols = compacta ? 2 : 3;
            for (int f = 0; f < filas; f++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float px = (c - (cols - 1) * 0.5f) * 1.8f;
                    float pz = -0.3f - f * 1.4f;
                    CrearCaja($"Pupitre_{f}_{c}", aula.transform, new Vector3(px, 0.36f, pz), new Vector3(1.0f, 0.72f, 0.60f), matPupitre, true);
                }
            }
        }

        // =========================================================================
        // 7. ANCLAS PARA FASES 2, 3 Y 4 + JUGADOR + EMERGENCIA BASE + NAVMESH
        // =========================================================================
        static void CrearAnclasSimulacion(Transform padre)
        {
            CrearAncla("SalidaPrincipal_Ancla", padre, new Vector3(0f, 0.05f, 5.5f));
            CrearAncla("SalidaEmergencia_Ancla", padre, new Vector3(11.0f, 0.05f, -1.5f));
            CrearAncla("ZonaBloqueo_SalidaPrincipal", padre, new Vector3(0f, 0.05f, 6.2f));
            CrearAncla("OrigenIncendio_LabPiso2", padre, new Vector3(-10.2f, 2 * AlturaPiso + 0.05f, 15.6f));
            CrearAncla("Ancla_PuertaCortaHumo_P2", padre, new Vector3(4.0f, 2 * AlturaPiso + 0.05f, 7.75f));
            CrearAncla("Ancla_PulsadorAlarma_P2", padre, new Vector3(-1.8f, 2 * AlturaPiso + 1.35f, 9.32f));
            CrearAncla("Ancla_Extintor_P2", padre, new Vector3(-11.0f, 2 * AlturaPiso + 0.05f, 9.0f));
            CrearAncla("Ancla_Extintor_P1", padre, new Vector3(10.5f, 1 * AlturaPiso + 0.05f, 9.0f));

            // 3 puntos sugeridos para personas atrapadas/heridas (Pisos 1, 2 y 3)
            CrearAncla("Rescate_1_LabPiso2", padre, new Vector3(-6.0f, 2 * AlturaPiso + 0.05f, 16.0f));
            CrearAncla("Rescate_2_AulaPiso3", padre, new Vector3(8.0f, 3 * AlturaPiso + 0.05f, 14.0f));
            CrearAncla("Rescate_3_AulaPiso1", padre, new Vector3(-17.5f, 1 * AlturaPiso + 0.05f, -3.0f));
        }

        static void ConfigurarJugadorYLimites()
        {
            GameObject jugador = GameObject.Find("Jugador");
            if (jugador != null)
            {
                // Ubicar jugador en el Pasillo Norte del Piso 2 mirando hacia el Laboratorio y el patio
                jugador.transform.position = new Vector3(-3.5f, 2 * AlturaPiso + 1.0f, 7.75f);
                jugador.transform.rotation = Quaternion.Euler(0f, 10f, 0f);

                // Ajustar CharacterController para subir rampas suaves sin problemas
                CharacterController cc = jugador.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.slopeLimit = 45f;
                    cc.stepOffset = 0.4f;
                }

                // Ampliar límites de seguridad al tamaño total del Módulo 236 + Patio
                LimiteEscenario limite = jugador.GetComponent<LimiteEscenario>();
                if (limite != null)
                {
                    SerializedObject so = new SerializedObject(limite);
                    SerializedProperty propLimites = so.FindProperty("limites");
                    if (propLimites != null)
                    {
                        propLimites.boundsValue = new Bounds(new Vector3(0f, 8f, 1.5f), new Vector3(48f, 24f, 40f));
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
        }

        static void ConfigurarEmergenciaBase(List<Light> lucesEmergencia)
        {
            // Mover cualquier fuego de prueba existente al Laboratorio del Piso 2 (junto al rack de servidores)
            Fuego[] fuegos = Object.FindObjectsByType<Fuego>(FindObjectsSortMode.None);
            for (int i = 0; i < fuegos.Length; i++)
            {
                fuegos[i].transform.position = new Vector3(-10.2f + i * 1.5f, 2 * AlturaPiso + 0.1f, 15.6f);
            }

            // Conectar las nuevas luces de emergencia del Módulo 236 al script LucesAlarma existente
            LucesAlarma lucesAlarma = Object.FindFirstObjectByType<LucesAlarma>();
            if (lucesAlarma != null && lucesEmergencia.Count > 0)
            {
                SerializedObject so = new SerializedObject(lucesAlarma);
                SerializedProperty propLuces = so.FindProperty("luces");
                if (propLuces != null)
                {
                    propLuces.arraySize = lucesEmergencia.Count;
                    for (int i = 0; i < lucesEmergencia.Count; i++)
                    {
                        propLuces.GetArrayElementAtIndex(i).objectReferenceValue = lucesEmergencia[i];
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Reubicar cualquier persona base existente al Pasillo Piso 1 y apuntarla al Punto de Encuentro
            PersonaEvacuando[] personas = Object.FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None);
            GameObject puntoEnc = GameObject.Find("PuntoEncuentro_Centro");
            for (int i = 0; i < personas.Length; i++)
            {
                personas[i].transform.position = new Vector3(-6f + i * 2f, AlturaPiso + 0.05f, 7.75f);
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

        static void HornearNavMesh(GameObject raiz)
        {
            NavMeshSurface surface = raiz.GetComponent<NavMeshSurface>();
            if (surface == null)
                surface = raiz.AddComponent<NavMeshSurface>();

            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = LayerMask.GetMask("Default", "Escenario");
            surface.BuildNavMesh();

            // Persistir NavMeshData como asset en disco para que se conserve al abrir la escena y en el Build
            if (surface.navMeshData != null)
            {
                const string carpetaNav = "Assets/Scenes/Modulo236_FICCT";
                const string rutaNav = carpetaNav + "/NavMesh-Modulo236_FICCT.asset";
                if (!AssetDatabase.IsValidFolder(carpetaNav))
                    AssetDatabase.CreateFolder("Assets/Scenes", "Modulo236_FICCT");

                if (AssetDatabase.LoadAssetAtPath<NavMeshData>(rutaNav) != null)
                    AssetDatabase.DeleteAsset(rutaNav);

                AssetDatabase.CreateAsset(surface.navMeshData, rutaNav);
                EditorUtility.SetDirty(surface);

                NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
                Debug.Log($"[FICCT] NavMesh horneado y guardado en {rutaNav} | Vértices: {tri.vertices.Length}, Triángulos: {tri.indices.Length / 3}");
            }
        }

        static void RegistrarEnBuildSettings(string rutaEscena)
        {
            var escenas = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            escenas.RemoveAll(s => s.path == rutaEscena);
            escenas.Insert(0, new EditorBuildSettingsScene(rutaEscena, true));
            EditorBuildSettings.scenes = escenas.ToArray();
        }

        // =========================================================================
        // UTILIDADES DE CONSTRUCCIÓN MODULAR
        // =========================================================================
        static void CrearParedConPuerta(string nombre, Transform padre, Vector3 centroBase, float largoTotal, bool aLoLargoDeX, float anchoVano, float altoVano, Material mat, bool incluirHojaPuerta, bool esCortaHumo, bool conVentanasLaterales = false, bool esSalidaEmergencia = false)
        {
            GameObject cont = CrearContenedor(nombre, padre);
            cont.transform.position = centroBase;

            float tramoLateral = (largoTotal - anchoVano) * 0.5f;
            float altoDintel = AlturaPiso - altoVano;

            // Dintel superior sobre la puerta
            Vector3 tamDintel = aLoLargoDeX
                ? new Vector3(anchoVano, altoDintel, GrosorPared)
                : new Vector3(GrosorPared, altoDintel, anchoVano);
            CrearCaja("Dintel", cont.transform, new Vector3(0f, altoVano + altoDintel * 0.5f, 0f), tamDintel, mat, true);

            // Tramos izquierdo y derecho
            if (tramoLateral > 0.05f)
            {
                float desplazamiento = anchoVano * 0.5f + tramoLateral * 0.5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 pos = aLoLargoDeX ? new Vector3(s * desplazamiento, 0f, 0f) : new Vector3(0f, 0f, s * desplazamiento);
                    if (conVentanasLaterales && tramoLateral > 2.5f)
                    {
                        CrearParedConVentana(s < 0 ? "Lado_Izq" : "Lado_Der", cont.transform, pos, tramoLateral, aLoLargoDeX);
                    }
                    else
                    {
                        Vector3 tam = aLoLargoDeX
                            ? new Vector3(tramoLateral, AlturaPiso, GrosorPared)
                            : new Vector3(GrosorPared, AlturaPiso, tramoLateral);
                        CrearCaja(s < 0 ? "Lado_Izq" : "Lado_Der", cont.transform, pos + Vector3.up * (AlturaPiso * 0.5f), tam, mat, true);
                    }
                }
            }

            // Marco visual para salida de emergencia
            if (esSalidaEmergencia)
            {
                Vector3 posIzq = aLoLargoDeX ? new Vector3(-anchoVano * 0.5f, altoVano * 0.5f, 0f) : new Vector3(0f, altoVano * 0.5f, -anchoVano * 0.5f);
                Vector3 posDer = aLoLargoDeX ? new Vector3(anchoVano * 0.5f, altoVano * 0.5f, 0f) : new Vector3(0f, altoVano * 0.5f, anchoVano * 0.5f);
                Vector3 tamMarco = aLoLargoDeX ? new Vector3(0.16f, altoVano, 0.30f) : new Vector3(0.30f, altoVano, 0.16f);
                CrearCaja("Marco_Emer_1", cont.transform, posIzq, tamMarco, matPuertaEmergencia, false);
                CrearCaja("Marco_Emer_2", cont.transform, posDer, tamMarco, matPuertaEmergencia, false);
            }

            // Hoja de puerta en bisagra (abierta 75° por defecto para permitir tránsito libre; ignorada por NavMesh bake)
            if (incluirHojaPuerta)
            {
                GameObject bisagra = new GameObject(esCortaHumo ? "Bisagra_PuertaCortaHumo" : "Bisagra_Puerta");
                bisagra.transform.SetParent(cont.transform, false);
                bisagra.transform.localPosition = aLoLargoDeX
                    ? new Vector3(-anchoVano * 0.5f + 0.05f, 0f, 0f)
                    : new Vector3(0f, 0f, -anchoVano * 0.5f + 0.05f);
                bisagra.transform.localRotation = Quaternion.Euler(0f, esCortaHumo ? 85f : 78f, 0f);
                bisagra.layer = capaInteractuable;

                float anchoHoja = anchoVano - 0.12f;
                Vector3 tamHoja = aLoLargoDeX
                    ? new Vector3(anchoHoja, altoVano - 0.06f, 0.08f)
                    : new Vector3(0.08f, altoVano - 0.06f, anchoHoja);
                Vector3 posHoja = aLoLargoDeX
                    ? new Vector3(anchoHoja * 0.5f, (altoVano - 0.06f) * 0.5f, 0f)
                    : new Vector3(0f, (altoVano - 0.06f) * 0.5f, anchoHoja * 0.5f);

                GameObject hoja = CrearCaja("Hoja_Puerta", bisagra.transform, posHoja, tamHoja, esCortaHumo ? matPuertaCortaHumo : matPuerta, true);
                hoja.layer = capaInteractuable;

                // Ignorar hoja al hornear NavMesh (para puertas dinámicas)
                NavMeshModifier mod = hoja.AddComponent<NavMeshModifier>();
                mod.ignoreFromBuild = true;
            }
        }

        static void CrearParedConVentana(string nombre, Transform padre, Vector3 centroBase, float largo, bool aLoLargoDeX)
        {
            GameObject cont = CrearContenedor(nombre, padre);
            cont.transform.localPosition = centroBase;

            // Antepecho inferior (0 a 1.1m)
            Vector3 tamInf = aLoLargoDeX ? new Vector3(largo, 1.1f, GrosorPared) : new Vector3(GrosorPared, 1.1f, largo);
            CrearCaja("Antepecho", cont.transform, new Vector3(0f, 0.55f, 0f), tamInf, matFachada, true);

            // Vidrio intermedio (1.1m a 2.6m) con collider sólido para no atravesar
            Vector3 tamVid = aLoLargoDeX ? new Vector3(largo, 1.5f, 0.08f) : new Vector3(0.08f, 1.5f, largo);
            CrearCaja("Vidrio", cont.transform, new Vector3(0f, 1.85f, 0f), tamVid, matVidrio, true);

            // Franja superior (2.6m a 3.6m)
            Vector3 tamSup = aLoLargoDeX ? new Vector3(largo, 1.0f, GrosorPared) : new Vector3(GrosorPared, 1.0f, largo);
            CrearCaja("DintelVentana", cont.transform, new Vector3(0f, 3.1f, 0f), tamSup, matFachada, true);
        }

        static void CrearBarandaConTope(string nombre, Transform padre, Vector3 centroBase, float largo, bool aLoLargoDeX)
        {
            GameObject cont = CrearContenedor(nombre, padre);
            cont.transform.position = centroBase;

            // Murete bajo de hormigón (0 a 0.95m) + pasamano metálico (1.15m)
            Vector3 tamMurete = aLoLargoDeX ? new Vector3(largo, 0.95f, 0.18f) : new Vector3(0.18f, 0.95f, largo);
            CrearCaja("Murete", cont.transform, new Vector3(0f, 0.475f, 0f), tamMurete, matFachada, true);

            Vector3 tamPasamano = aLoLargoDeX ? new Vector3(largo, 0.08f, 0.22f) : new Vector3(0.22f, 0.08f, largo);
            CrearCaja("Pasamano", cont.transform, new Vector3(0f, AltoBaranda, 0f), tamPasamano, matBaranda, true);

            // Tope invisible superior (evita caídas accidentales por el balcón sin tapar la vista al patio)
            GameObject tope = new GameObject("Tope_AntiCaida");
            tope.transform.SetParent(cont.transform, false);
            tope.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            tope.layer = capaEscenario;
            BoxCollider bc = tope.AddComponent<BoxCollider>();
            bc.size = aLoLargoDeX ? new Vector3(largo, 2.2f, 0.18f) : new Vector3(0.18f, 2.2f, largo);
        }

        static void CrearLetreroAula(Transform padre, string texto, Vector3 pos, Quaternion rot)
        {
            GameObject cont = CrearContenedor($"Letrero_{texto.Replace("\n", "_")}", padre);
            cont.transform.position = pos;
            cont.transform.rotation = rot;
            CrearCaja("Placa", cont.transform, Vector3.zero, new Vector3(1.9f, 0.45f, 0.05f), matAcentoAzul, false);
            CrearLetrero3D("Texto", cont.transform, texto, new Vector3(0f, 0f, -0.035f), Quaternion.identity, 1.8f, Color.white);
        }

        static void CrearLetreroSalida(Transform padre, string texto, Vector3 pos, Quaternion rot)
        {
            GameObject cont = CrearContenedor($"Senal_{texto}", padre);
            cont.transform.position = pos;
            cont.transform.rotation = rot;
            CrearCaja("Placa", cont.transform, Vector3.zero, new Vector3(2.4f, 0.55f, 0.08f), matLetreroEmergencia, false);
            CrearLetrero3D("Texto", cont.transform, texto, new Vector3(0f, 0f, -0.05f), Quaternion.identity, 2.0f, Color.white);
        }

        static void CrearLetrero3D(string nombre, Transform padre, string texto, Vector3 localPos, Quaternion localRot, float fontSize, Color color)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;

            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = texto;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            RectTransform rt = tmp.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(12f, 2f);
        }

        static Light CrearLuz(string nombre, Transform padre, Vector3 pos, Color color, float intensidad, float rango)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensidad;
            l.range = rango;
            l.shadows = LightShadows.None; // Óptimo rendimiento con 4 pisos y 25+ NPCs
            l.enabled = intensidad > 0.01f;
            return l;
        }

        static GameObject CrearCaja(string nombre, Transform padre, Vector3 localPos, Vector3 escala, Material mat, bool conCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = escala;
            go.layer = capaEscenario;
            if (mat != null)
                go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!conCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }

        static GameObject CrearContenedor(string nombre, Transform padre)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.layer = capaEscenario;
            return go;
        }

        static GameObject CrearAncla(string nombre, Transform padre, Vector3 pos)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = pos;
            return go;
        }

        static void EliminarSiExiste(string nombre)
        {
            GameObject obj = GameObject.Find(nombre);
            if (obj != null)
                Object.DestroyImmediate(obj);
        }
    }
}
