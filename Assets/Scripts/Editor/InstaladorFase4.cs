/* ============================================================================
 * GUÍA DE ESTUDIO Y DEFENSA ORAL — InstaladorFase4.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT DE EDITOR?
 *   Automatiza el montaje de la Fase 4 (cierre completo del simulacro: Shader
 *   Graph de señales de salida en 3 estados, corte de iluminación normal +
 *   sirena de alarma, 3 personas rescatables, 2 pulsadores de alarma manuales,
 *   zona segura de encuentro, HUD de misiones en vivo y pantalla final de
 *   resultados con botón Reiniciar) sobre `Modulo236_FICCT.unity`.
 *   Además expone en el menú superior dos comandos integradores:
 *   - FICCT > 4. Instalar Sistemas Fase 4 (...)
 *   - FICCT > ★ Instalar TODAS las Fases (2 + 3 + 4)
 *   - FICCT > ★ Reconstruir TODO (Modulo 236 Real + Fases 2, 3 y 4)
 *
 * ¿QUÉ OBJETOS / COMPONENTES GENERA O CONECTA EN LA ESCENA?
 *   1. Material `Mat_SenalSalida_SG.mat` basado en el Shader Graph personalizado
 *      `SG_SenalSalidaFICCT.shadergraph`, aplicado a las señales de Planta Baja
 *      y a 8 nuevas señales luminosas en Pisos 1..4 (`Senales_Salida_PisosSuperiores`)
 *      controladas por `SenalSalidaControlador` (Normal / Emergencia / Bloqueada).
 *   2. Configura `LucesAlarma` con todas las luces `LuzEmer_*`, las luces
 *      normales `LuzNormal_*` (que se cortan al sonar la alarma) y los tubos LED
 *      (`TuboLED_*` / `Fluorescente_*`) con `Mat_M236_TuboApagado`; y configura
 *      la sirena `Alarma.wav` (2D global) y temporizador de 18s en `GestorEmergencia`.
 *   3. Crea bajo `Sistema_Misiones_Fase4`:
 *      - `Personas_Rescatables_3`: 3 estudiantes atrapados/heridos (Aula 14 P1,
 *        Aula 23 P2 y Lab 41 P4) con `NavMeshAgent`, `CapsuleCollider` trigger,
 *        chaleco naranja, luz baliza de ayuda, etiqueta 3D y `PersonaRescatable`.
 *      - `Pulsadores_Alarma`: 2 pulsadores rojos interactivos con [E] (Hall PB y
 *        Hall Piso 2) con `BoxCollider`, luz indicadora y `PulsadorAlarmaInteractivo`.
 *      - Adjunta `ZonaSeguraEncuentro` a `Zona_PuntoEncuentro`.
 *      - Adjunta `GestorSimulacroFICCT` y construye `HUD_Fase4` en el Canvas `HUD`
 *        (cronómetro, panel de misiones en vivo, aviso de zona segura y
 *        `PanelResultados_FICCT` con botón `REINICIAR SIMULACRO [R]`).
 *
 * NOTA CLAVE PARA LA DEFENSA (CARPETA `Editor/`):
 *   Este script está dentro de `Assets/Scripts/Editor/`. Unity EXCLUYE toda la
 *   carpeta `Editor` al compilar el `.exe` final: este código solo se ejecuta
 *   dentro del Editor de Unity para generar y conectar los objetos en la escena,
 *   mientras que al `.exe` únicamente pasan la escena ya guardada y los scripts
 *   de runtime (`GestorSimulacroFICCT`, `SenalSalidaControlador`, `PersonaRescatable`, etc.).
 * ============================================================================ */

// Colecciones genéricas (List<T>) para agrupar luces y tubos LED de la escena.
using System.Collections.Generic;
// TextMeshPro para carteles 3D y textos de interfaz del HUD de Fase 4 y pantalla de resultados.
using TMPro;
// API del Editor de Unity (MenuItem, SerializedObject, AssetDatabase, EditorUtility).
using UnityEditor;
// EditorSceneManager para marcar la escena modificada y guardarla en disco.
using UnityEditor.SceneManagement;
// Clases base del motor Unity (GameObject, Transform, Light, Shader, Material, AudioSource, etc.).
using UnityEngine;
// Navegación NavMesh para los 3 estudiantes rescatables (NavMeshAgent).
using UnityEngine.AI;
// Gestión de escena activa (Scene, SceneManager).
using UnityEngine.SceneManagement;
// Componentes UI (Canvas, Image, Button, RectTransform).
using UnityEngine.UI;

// Espacio de nombres común de herramientas de Editor del proyecto FICCT.
namespace FICCT.EditorTools
{
    /// <summary>
    /// Instala y conecta todos los sistemas de la Fase 4 sobre Modulo236_FICCT.unity:
    /// - Material con Shader Graph (SG_SenalSalidaFICCT.shadergraph) en señales de salida (3 estados)
    /// - Corte total de luces normales y tubos LED en LucesAlarma + sirena Alarma.wav
    /// - 3 personas atrapadas/heridas rescatables con [E] (Pisos 1, 2 y 4)
    /// - 2 pulsadores de alarma contra incendios interactivos con [E] (PB y Piso 2)
    /// - ZonaSeguraEncuentro en la Plaza de Adoquines + HUD de misiones en vivo + Pantalla de Resultados con Reiniciar
    /// Menú en Unity: FICCT > 4. Instalar Sistemas Fase 4 (Rescates, Misiones, Shader Graph y Resultados)
    /// </summary>
    // Clase estática de Editor (solo expone comandos de menú para ensamblar la escena).
    public static class InstaladorFase4
    {
        // Altura estándar por piso del edificio Módulo 236 (3.6m) para calcular cotas Y.
        const float AlturaPiso = 3.6f;

        // Registra el botón de instalación individual de Fase 4 en el menú FICCT.
        [MenuItem("FICCT/4. Instalar Sistemas Fase 4 (Rescates, Misiones, Shader Graph y Resultados)")]
        // =========================================================================
        // MÉTODO: InstalarFase4()
        // PROPÓSITO:
        //   Punto de entrada principal de la Fase 4: valida la escena, limpia una
        //   instalación previa, crea y aplica el Shader Graph a todas las señales
        //   de salida, configura el corte de luces normales y la sirena, genera las
        //   3 personas rescatables y los 2 pulsadores de alarma, habilita la zona
        //   segura de encuentro, construye el HUD de misiones y pantalla de
        //   resultados con GestorSimulacroFICCT y guarda la escena y assets.
        // =========================================================================
        public static void InstalarFase4()
        {
            // Obtenemos la escena actualmente abierta en Unity.
            Scene escena = SceneManager.GetActiveScene();
            // Comprobamos que la escena sea válida antes de modificarla.
            if (!escena.IsValid())
            {
                Debug.LogError("[FICCT] Abre primero la escena Modulo236_FICCT.unity.");
                return;
            }

            // Obtenemos el índice de la capa física "Interactuable" (para Raycast con tecla E).
            int capaInteractuable = LayerMask.NameToLayer("Interactuable");
            // Si no existiera la capa, usamos Default (0) como respaldo.
            if (capaInteractuable < 0) capaInteractuable = 0;

            // Eliminar contenedor previo de Fase 4 si se re-ejecuta para evitar duplicados.
            GameObject previo = GameObject.Find("Sistema_Misiones_Fase4");
            if (previo != null) Object.DestroyImmediate(previo);

            // Creamos el objeto raíz que agrupará todos los sistemas generados en Fase 4.
            GameObject raizF4 = new GameObject("Sistema_Misiones_Fase4");

            // 1. Crear Material basado en nuestro Shader Graph (SG_SenalSalidaFICCT.shadergraph) y aplicarlo a las señales de salida.
            Material matSenalSG = CrearMaterialShaderGraphSenal();
            ConfigurarSenalesShaderGraph(matSenalSG, raizF4.transform);

            // 2. Configurar corte de luces normales + tubos LED apagados en LucesAlarma + sirena en GestorEmergencia.
            ConfigurarCorteLucesYAlarma();

            // 3. Colocar los 5 personajes humanos articulados realistas rescatables con [E] y puntaje ponderado:
            //    - PRIORIDAD MÁXIMA (+500 pts): Decano Ing. Miguel Peinado (Piso 3 - Decanato, sentado trabajando)
            //    - Vicedecano FICCT (+250 pts, Piso 3 - Vicedecanato, sentado trabajando)
            //    - Docente Ing. Kenji Kawaida Villegas (+150 pts, Piso 1 - Aula 14, enseñando Programación Gráfica)
            //    - Docente FICCT (+150 pts, Piso 2 - Aula 23, enseñando)
            //    - Auxiliar de Laboratorio (+150 pts, Piso 4 - Lab 41, junto a computadoras/servidor)
            Transform puntoEncuentro = BuscarTransform("PuntoEncuentro_Centro");
            Transform salidaDecano = BuscarTransform("Ancla_Decano_SalidaNavMesh");
            Transform salidaVicedecano = BuscarTransform("Ancla_Vicedecano_SalidaNavMesh");

            GameObject contRescates = new GameObject("Personas_Rescatables_FICCT");
            contRescates.transform.SetParent(raizF4.transform, false);

            // 1) ★ DECANO ING. MIGUEL PEINADO (Piso 3 - Decanato, PRIORIDAD MÁXIMA: +500 pts)
            // Fiel a la foto: piel trigueña cálida, cabello negro corto peinado, camisa celeste clara manga corta,
            // lentes colgando en el pecho, reloj plateado en muñeca izquierda, carpeta/documento en mano y pantalón negro.
            AparienciaHumana apDecano = new AparienciaHumana
            {
                idMat = "DecanoMiguel",
                colorPiel = new Color(0.76f, 0.56f, 0.42f),
                colorCabello = new Color(0.08f, 0.08f, 0.09f),
                colorPrendaSup = new Color(0.84f, 0.90f, 0.96f), // Camisa celeste/blanca fina de cuadros
                colorCamisaInt = Color.white,
                colorCorbata = new Color(0.14f, 0.24f, 0.44f),
                colorPantalon = new Color(0.10f, 0.10f, 0.12f), // Pantalón negro formal
                colorZapato = new Color(0.07f, 0.07f, 0.08f),
                escalaAltura = 1.03f,
                factorAnchoTorso = 1.08f,
                esMangaCorta = true,
                usaLentesEnPecho = true,
                tieneRelojPlateado = true,
                sostieneDocumento = true
            };
            CrearPersonajeHumanoRescatable(
                "Rescatable_Decano_MiguelPeinado", "Decano Ing. Miguel Peinado", "Piso 3 - Decanato",
                PersonaRescatable.RolRescatable.Decano, 500, true, true, false,
                contRescates.transform,
                BuscarPos("Ancla_Decano_MiguelPeinado", new Vector3(24.42f, 3 * AlturaPiso + 0.02f, -6.06f)),
                Quaternion.Euler(0f, -90f, 0f),
                salidaDecano, puntoEncuentro, apDecano, capaInteractuable);

            // 2) VICEDECANO FICCT (Piso 3 - Vicedecanato: +250 pts)
            // Fiel a la foto: complexión robusta/gordita, piel clara, cabello rapado grisáceo corto,
            // camisa blanca manga corta abotonada con bolsillo y pantalón oscuro.
            AparienciaHumana apVicedecano = new AparienciaHumana
            {
                idMat = "Vicedecano",
                colorPiel = new Color(0.88f, 0.72f, 0.61f),
                colorCabello = new Color(0.32f, 0.32f, 0.34f), // Cabello rapado grisáceo
                colorPrendaSup = new Color(0.97f, 0.97f, 0.98f), // Camisa blanca manga corta
                colorCamisaInt = Color.white,
                colorCorbata = Color.gray,
                colorPantalon = new Color(0.10f, 0.13f, 0.18f), // Pantalón azul oscuro/negro
                colorZapato = new Color(0.08f, 0.08f, 0.09f),
                escalaAltura = 0.95f,
                factorAnchoTorso = 1.40f, // Complexión robusta/gordita fiel a la foto
                esMangaCorta = true,
                cabelloRapado = true
            };
            CrearPersonajeHumanoRescatable(
                "Rescatable_Vicedecano_FICCT", "Vicedecano FICCT", "Piso 3 - Vicedecanato",
                PersonaRescatable.RolRescatable.Vicedecano, 250, false, true, false,
                contRescates.transform,
                BuscarPos("Ancla_Vicedecano_FICCT", new Vector3(24.42f, 3 * AlturaPiso + 0.02f, 6.06f)),
                Quaternion.Euler(0f, -90f, 0f),
                salidaVicedecano, puntoEncuentro, apVicedecano, capaInteractuable);

            // 3) DOCENTE ING. KENJI KAWAIDA VILLEGAS (Piso 1 - Aula 14: +150 pts, Programación Gráfica!)
            // Fiel a la foto: saco azul marino formal, camisa blanca, corbata azul marino, lentes metálicos
            // rectangulares puestos, cabello negro peinado de lado, enseñando junto a la pizarra.
            AparienciaHumana apKenji = new AparienciaHumana
            {
                idMat = "DocenteKenji",
                colorPiel = new Color(0.89f, 0.74f, 0.62f),
                colorCabello = new Color(0.07f, 0.07f, 0.08f),
                colorPrendaSup = new Color(0.14f, 0.19f, 0.31f), // Saco azul marino elegante
                colorCamisaInt = new Color(0.98f, 0.98f, 0.99f), // Camisa blanca impecable
                colorCorbata = new Color(0.16f, 0.25f, 0.45f),   // Corbata azul marino
                colorPantalon = new Color(0.13f, 0.17f, 0.28f),  // Pantalón de traje azul marino
                colorZapato = new Color(0.07f, 0.07f, 0.08f),
                escalaAltura = 1.00f,
                factorAnchoTorso = 1.02f,
                tieneSacoYCorbata = true,
                usaLentesPuestos = true,
                sostieneMarcador = true
            };
            CrearPersonajeHumanoRescatable(
                "Rescatable_Docente_KenjiKawaida", "Docente Ing. Kenji Kawaida Villegas", "Piso 1 - Aula 14",
                PersonaRescatable.RolRescatable.Docente, 150, false, false, true,
                contRescates.transform,
                BuscarPos("Ancla_Docente_Aula14", new Vector3(-9.8f, 1 * AlturaPiso + 0.05f, -5.4f)),
                Quaternion.Euler(0f, 90f, 0f),
                null, puntoEncuentro, apKenji, capaInteractuable);

            // 4) DOCENTE FICCT (Piso 2 - Aula 23: +150 pts, enseñando en aula)
            AparienciaHumana apDocente2 = new AparienciaHumana
            {
                idMat = "DocenteAula23",
                colorPiel = new Color(0.83f, 0.66f, 0.52f),
                colorCabello = new Color(0.15f, 0.11f, 0.09f),
                colorPrendaSup = new Color(0.32f, 0.46f, 0.66f), // Camisa formal azul acero
                colorCamisaInt = Color.white,
                colorCorbata = new Color(0.55f, 0.14f, 0.16f),
                colorPantalon = new Color(0.18f, 0.19f, 0.22f),
                colorZapato = new Color(0.22f, 0.14f, 0.09f),
                escalaAltura = 0.99f,
                factorAnchoTorso = 1.00f,
                sostieneMarcador = true
            };
            CrearPersonajeHumanoRescatable(
                "Rescatable_Docente_Aula23", "Docente FICCT (Aula 23)", "Piso 2 - Aula 23",
                PersonaRescatable.RolRescatable.Docente, 150, false, false, true,
                contRescates.transform,
                BuscarPos("Ancla_Docente_Aula23", new Vector3(-10.3f, 2 * AlturaPiso + 0.05f, 8.4f)),
                Quaternion.Euler(0f, 90f, 0f),
                null, puntoEncuentro, apDocente2, capaInteractuable);

            // 5) AUXILIAR DE LABORATORIO (Piso 4 - Lab 41: +150 pts, bata blanca sobre polo técnico)
            AparienciaHumana apAuxiliar = new AparienciaHumana
            {
                idMat = "AuxiliarLab41",
                colorPiel = new Color(0.84f, 0.68f, 0.55f),
                colorCabello = new Color(0.10f, 0.09f, 0.08f),
                colorPrendaSup = new Color(0.95f, 0.96f, 0.98f), // Bata blanca de laboratorio
                colorCamisaInt = new Color(0.12f, 0.48f, 0.72f), // Polo técnico azul/cian
                colorCorbata = Color.clear,
                colorPantalon = new Color(0.16f, 0.24f, 0.38f),  // Pantalón jean azul oscuro
                colorZapato = new Color(0.14f, 0.14f, 0.16f),
                escalaAltura = 0.98f,
                factorAnchoTorso = 0.98f,
                tieneBataLab = true
            };
            CrearPersonajeHumanoRescatable(
                "Rescatable_Auxiliar_Lab41", "Auxiliar de Laboratorio (Lab 41)", "Piso 4 - Lab 41",
                PersonaRescatable.RolRescatable.AuxiliarLaboratorio, 150, false, false, false,
                contRescates.transform,
                BuscarPos("Ancla_Auxiliar_Lab41", new Vector3(-3.3f, 4 * AlturaPiso + 0.05f, 6.3f)),
                Quaternion.identity,
                null, puntoEncuentro, apAuxiliar, capaInteractuable);

            // 4. Colocar 2 Pulsadores de Alarma interactivos con [E] usando anclas exactas (Hall PB y Hall Piso 2).
            Material matAlarmaRoja = ObtenerOCrearMat("Mat_M236_PulsadorRojo", new Color(0.88f, 0.08f, 0.08f));
            Material matBlanco = ObtenerOCrearMat("Mat_M236_BlancoPuro", Color.white);
            GameObject contPulsadores = new GameObject("Pulsadores_Alarma");
            contPulsadores.transform.SetParent(raizF4.transform, false);

            // Pulsador 1: Hall de Planta Baja (rotado 180° para mirar hacia el hall).
            CrearPulsadorAlarma("Pulsador_Alarma_PlantaBaja", contPulsadores.transform,
                BuscarPos("Ancla_PulsadorAlarma_PB", new Vector3(15.2f, 1.45f, -3.4f)), Quaternion.Euler(0f, 180f, 0f), matAlarmaRoja, matBlanco, capaInteractuable);
            // Pulsador 2: Hall del Piso 2.
            CrearPulsadorAlarma("Pulsador_Alarma_Piso2", contPulsadores.transform,
                BuscarPos("Ancla_PulsadorAlarma_P2", new Vector3(4.0f, 2 * AlturaPiso + 1.45f, 5.2f)), Quaternion.identity, matAlarmaRoja, matBlanco, capaInteractuable);

            // 5. Configurar el trigger de meta ZonaSeguraEncuentro en el objeto Zona_PuntoEncuentro (Plaza de Adoquines).
            GameObject zonaSegura = GameObject.Find("Zona_PuntoEncuentro");
            if (zonaSegura != null && zonaSegura.GetComponent<ZonaSeguraEncuentro>() == null)
            {
                zonaSegura.AddComponent<ZonaSeguraEncuentro>();
            }

            // 6. Construir HUD de Misiones en vivo + Pantalla de Resultados completa y conectar GestorSimulacroFICCT.
            GestorSimulacroFICCT gestorSim = raizF4.AddComponent<GestorSimulacroFICCT>();
            InstalarHUDYResultados(gestorSim);

            // Marcamos la escena modificada, la guardamos y persistimos todos los materiales creados.
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();

            // Confirmamos el montaje exitoso de la Fase 4 en la consola de Unity.
            Debug.Log("[FICCT] Fase 4 instalada: 3 personas rescatables, pulsadores de alarma, Shader Graph de 3 estados en señales, corte de luces normales y Pantalla de Resultados completa.");
        }

        // Atajo de menú que instala secuencialmente las Fases 2, 3 y 4 sobre el escenario ya construido.
        [MenuItem("FICCT/★ Instalar TODAS las Fases (2 + 3 + 4)")]
        // =========================================================================
        // MÉTODO: InstalarTodasLasFases()
        // PROPÓSITO:
        //   Ejecuta en orden estricto los instaladores de Fase 2, Fase 3 y Fase 4
        //   con un solo clic, asegurando todas las dependencias y conexiones.
        // =========================================================================
        public static void InstalarTodasLasFases()
        {
            // Ejecuta Fase 2 (fuego, humo, extintor, agacharse, puertas).
            InstaladorFase2.InstalarFase2();
            // Ejecuta Fase 3 (25 NPCs con NavMesh + bloqueo dinámico NavMeshObstacle).
            InstaladorFase3.InstalarFase3();
            // Ejecuta Fase 4 (Shader Graph, corte de luces, rescates, pulsadores, misiones y resultados).
            InstalarFase4();
            // Confirma finalización completa.
            Debug.Log("[FICCT] ¡Fases 2, 3 y 4 instaladas y conectadas por completo!");
        }

        // Atajo maestro de menú que reconstruye desde cero el edificio completo (Fase 1) y luego instala Fases 2, 3 y 4.
        [MenuItem("FICCT/★ Reconstruir TODO (Modulo 236 Real + Fases 2, 3 y 4)")]
        // =========================================================================
        // MÉTODO: ReconstruirTodoCompleto()
        // PROPÓSITO:
        //   Reconstruye la escena entera desde cero en orden: primero el edificio
        //   y NavMesh de Fase 1 (`ConstructorModulo236.ConstruirEscenario()`) y a
        //   continuación las Fases 2, 3 y 4. Demuestra reproducibilidad total del proyecto.
        // =========================================================================
        public static void ReconstruirTodoCompleto()
        {
            // Fase 1: genera los 5 niveles del Módulo 236, iluminación, jugador, anclas y NavMesh.
            ConstructorModulo236.ConstruirEscenario();
            // Fase 2: instala mecánicas de incendio, humo, extintor y puertas.
            InstaladorFase2.InstalarFase2();
            // Fase 3: instala la multitud de 25 NPCs y el bloqueo dinámico con Carving.
            InstaladorFase3.InstalarFase3();
            // Fase 4: instala Shader Graph, rescates, pulsadores, corte eléctrico y pantalla final.
            InstalarFase4();
            // Informa en consola que la reconstrucción total concluyó correctamente.
            Debug.Log("[FICCT] ¡Módulo 236 real (5 planos + maqueta) + Fases 2, 3 y 4 reconstruidos y guardados!");
        }

        // =========================================================================
        // 1. SHADER GRAPH DE 3 ESTADOS PARA SEÑALES DE SALIDA
        // =========================================================================
        // =========================================================================
        // MÉTODO: CrearMaterialShaderGraphSenal()
        // PROPÓSITO:
        //   Importa el shader visual personalizado `SG_SenalSalidaFICCT.shadergraph`,
        //   crea o actualiza el material `Mat_SenalSalida_SG.mat` con ese shader e
        //   inicializa sus propiedades expuestas (`_Color_Base`, `_Pulso`,
        //   `_Intensidad`, `_Velocidad`) en estado Normal (verde fijo).
        // =========================================================================
        static Material CrearMaterialShaderGraphSenal()
        {
            // Rutas fijas del archivo Shader Graph y del material generado en Assets.
            const string rutaSG = "Assets/Materiales/FICCT/SG_SenalSalidaFICCT.shadergraph";
            const string rutaMat = "Assets/Materiales/FICCT/Mat_SenalSalida_SG.mat";

            // Forzamos la importación síncrona del .shadergraph para asegurar que Unity lo haya compilado antes de cargarlo.
            AssetDatabase.ImportAsset(rutaSG, ImportAssetOptions.ForceSynchronousImport);
            // Cargamos el Shader compilado desde el asset de Shader Graph.
            Shader shaderSG = AssetDatabase.LoadAssetAtPath<Shader>(rutaSG);
            // Si aún no cargó por ruta, intentamos buscarlo por nombre en el registro de shaders o caer a URP Lit como respaldo.
            if (shaderSG == null)
            {
                shaderSG = Shader.Find("Shader Graphs/SG_SenalSalidaFICCT")
                    ?? Shader.Find("Universal Render Pipeline/Lit");
                Debug.LogWarning("[FICCT] Usando shader fallback temporal; verifica que SG_SenalSalidaFICCT.shadergraph haya compilado.");
            }

            // Cargamos el material si ya existía en disco, o creamos uno nuevo con el shader de Shader Graph.
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
            if (mat == null)
            {
                mat = new Material(shaderSG);
                AssetDatabase.CreateAsset(mat, rutaMat);
            }
            else
            {
                // Si el material ya existía, garantizamos que apunte al shader actualizado.
                mat.shader = shaderSG;
            }

            // Inicializamos los parámetros personalizados del Shader Graph para el estado 1 (Normal: verde estable sin parpadeo).
            if (mat.HasProperty("_Color_Base")) mat.SetColor("_Color_Base", new Color(0.10f, 0.72f, 0.28f, 1f));
            if (mat.HasProperty("_Pulso")) mat.SetFloat("_Pulso", 0f);
            if (mat.HasProperty("_Intensidad")) mat.SetFloat("_Intensidad", 0.85f);
            if (mat.HasProperty("_Velocidad")) mat.SetFloat("_Velocidad", 0f);

            // Marcamos el material como modificado para guardarlo en disco.
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // =========================================================================
        // MÉTODO: ConfigurarSenalesShaderGraph(Material matSenalSG, Transform raizF4)
        // PROPÓSITO:
        //   1) Busca las señales de salida de Planta Baja creadas en Fase 1, les
        //      asigna el material Shader Graph y les adjunta `SenalSalidaControlador`
        //      (marcando la Salida Principal como bloqueable para cambiar a rojo).
        //   2) Crea 8 señales luminosas adicionales en los pasillos de Pisos 1 a 4
        //      (2 por piso) guiando hacia las escaleras de evacuación.
        // =========================================================================
        static void ConfigurarSenalesShaderGraph(Material matSenalSG, Transform raizF4)
        {
            // Recorremos todos los Transforms de la escena para localizar las señales de salida de Planta Baja.
            Transform[] todos = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            int conectadas = 0;

            foreach (Transform t in todos)
            {
                // Identificamos si corresponde a la señal de Salida Principal o a la de Salida de Emergencia.
                bool esPrincipal = t.name == "Senal_SALIDA PRINCIPAL";
                bool esEmergencia = t.name == "Senal_SALIDA DE EMERGENCIA";
                if (!esPrincipal && !esEmergencia) continue;

                // Buscamos la malla "Placa" (o el primer Renderer hijo) y le aplicamos el material de Shader Graph.
                Transform placa = t.Find("Placa");
                Renderer rend = placa != null ? placa.GetComponent<Renderer>() : t.GetComponentInChildren<Renderer>();
                if (rend != null) rend.sharedMaterial = matSenalSG;

                // Obtenemos el texto 3D de la señal para poder cambiar el rótulo si la salida queda bloqueada.
                TextMeshPro tmp = t.GetComponentInChildren<TextMeshPro>();

                // Añadimos (o reutilizamos) el controlador runtime que cambia el estado del Shader Graph (Normal/Emergencia/Bloqueada).
                SenalSalidaControlador ctrl = t.GetComponent<SenalSalidaControlador>();
                if (ctrl == null) ctrl = t.gameObject.AddComponent<SenalSalidaControlador>();

                // Cableamos sus referencias serializadas mediante SerializedObject.
                SerializedObject so = new SerializedObject(ctrl);
                so.FindProperty("renderizadorPlaca").objectReferenceValue = rend;
                so.FindProperty("textoSenal").objectReferenceValue = tmp;
                // Solo la Salida Principal cambia a estado rojo "BLOQUEADA" cuando cae el derrumbe de Fase 3.
                so.FindProperty("esSalidaPrincipalBloqueable").boolValue = esPrincipal;
                so.ApplyModifiedPropertiesWithoutUndo();
                conectadas++;
            }

            // Añadir además señales de salida luminosas con Shader Graph en los pasillos de Pisos 1, 2, 3 y 4.
            GameObject contSenalesPisos = new GameObject("Senales_Salida_PisosSuperiores");
            contSenalesPisos.transform.SetParent(raizF4, false);

            // Iteramos por los pisos superiores (1 a 4) creando 2 carteles luminosos por nivel (total: 8 señales).
            for (int p = 1; p < 5; p++)
            {
                // Altura sobre el cielo raso/pasillo (3.12m desde el piso de cada nivel).
                float y = p * AlturaPiso + 3.12f;
                // Señales luminosas Shader Graph guiando hacia las Escaleras y Salidas desde el pasillo central (Z ≈ +0.5).
                CrearSenalEmergenciaSG($"SenalSG_Escaleras_P{p}", contSenalesPisos.transform,
                    new Vector3(-10.0f, y, 0.5f), Quaternion.Euler(0f, 90f, 0f), "ESCALERAS / SALIDA →", matSenalSG, false);
                CrearSenalEmergenciaSG($"SenalSG_HallEscaleras_P{p}", contSenalesPisos.transform,
                    new Vector3(7.3f, y, -3.35f), Quaternion.Euler(0f, 180f, 0f), "↓ ESCALERAS DE EVACUACIÓN", matSenalSG, false);
            }

            // Informamos en consola cuántas señales quedaron equipadas con nuestro Shader Graph.
            Debug.Log($"[FICCT] Señales de salida con Shader Graph configuradas: {conectadas} en Planta Baja + 8 en pisos superiores.");
        }

        // =========================================================================
        // MÉTODO: CrearSenalEmergenciaSG(...)
        // PROPÓSITO:
        //   Fábrica auxiliar que construye un letrero luminoso 3D de salida
        //   compuesto por una placa cubo con el material Shader Graph, un texto
        //   TextMeshPro 3D frontal y el componente `SenalSalidaControlador`.
        // =========================================================================
        static void CrearSenalEmergenciaSG(string nombre, Transform padre, Vector3 pos, Quaternion rot, string texto, Material matSG, bool bloqueable)
        {
            // Creamos el contenedor del letrero y definimos su posición y orientación en el mundo.
            GameObject cont = new GameObject(nombre);
            cont.transform.SetParent(padre, false);
            cont.transform.position = pos;
            cont.transform.rotation = rot;

            // Creamos la placa rectangular luminosa (2.2m x 0.45m x 0.08m) con el material Shader Graph.
            GameObject placa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            placa.name = "Placa";
            placa.transform.SetParent(cont.transform, false);
            placa.transform.localScale = new Vector3(2.2f, 0.45f, 0.08f);
            Renderer rend = placa.GetComponent<Renderer>();
            rend.sharedMaterial = matSG;
            // Eliminamos el collider porque es un cartel aéreo decorativo/informativo.
            Object.DestroyImmediate(placa.GetComponent<Collider>());

            // Creamos el texto 3D frontal ligeramente adelantado (-0.05m en Z local) para evitar z-fighting con la placa.
            GameObject txtObj = new GameObject("Texto");
            txtObj.transform.SetParent(cont.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
            tmp.text = texto;
            tmp.fontSize = 1.75f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(6f, 1.5f);

            // Adjuntamos SenalSalidaControlador y conectamos placa, texto y bandera de bloqueable.
            SenalSalidaControlador ctrl = cont.AddComponent<SenalSalidaControlador>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("renderizadorPlaca").objectReferenceValue = rend;
            so.FindProperty("textoSenal").objectReferenceValue = tmp;
            so.FindProperty("esSalidaPrincipalBloqueable").boolValue = bloqueable;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =========================================================================
        // 2. CORTE DE LUCES NORMALES + SIRENA DE ALARMA
        // =========================================================================
        // =========================================================================
        // MÉTODO: ConfigurarCorteLucesYAlarma()
        // PROPÓSITO:
        //   Recolecta automáticamente todas las luces normales (`LuzNormal_*`),
        //   luces de emergencia (`LuzEmer_*`) y luminarias de techo (`TuboLED_*` /
        //   `Fluorescente_*`) de todo el edificio y los asigna a `LucesAlarma` para
        //   simular un corte de energía real cuando suena la alarma. Además configura
        //   el AudioSource 2D global con `Alarma.wav` y el retardo de 18 segundos en
        //   `GestorEmergencia`.
        // =========================================================================
        static void ConfigurarCorteLucesYAlarma()
        {
            // Buscamos todos los componentes Light de la escena para clasificarlos por prefijo de nombre.
            Light[] todasLasLuces = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var normales = new List<Light>();
            var emergencia = new List<Light>();

            foreach (Light l in todasLasLuces)
            {
                // Luces blancas normales de aulas/pasillos (se apagarán al declararse el incendio).
                if (l.name.StartsWith("LuzNormal_"))
                    normales.Add(l);
                // Luces rojas/ámbar de emergencia (se encenderán y parpadearán durante la evacuación).
                else if (l.name.StartsWith("LuzEmer_"))
                    emergencia.Add(l);
            }

            // Buscamos todas las mallas de tubos fluorescentes/LED para cambiarles el material a apagado al cortarse la luz.
            Renderer[] todosRenderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            var tubos = new List<Renderer>();
            foreach (Renderer r in todosRenderers)
            {
                if (r.name.StartsWith("TuboLED_") || r.name.StartsWith("Fluorescente_"))
                    tubos.Add(r);
            }

            // Material gris oscuro sin emisión que reemplaza el brillo blanco de los tubos LED al producirse el apagón.
            Material matTuboApagado = ObtenerOCrearMat("Mat_M236_TuboApagado", new Color(0.28f, 0.30f, 0.32f));

            // Conectamos las tres listas y el material apagado al componente LucesAlarma.
            LucesAlarma lucesAlarma = Object.FindFirstObjectByType<LucesAlarma>();
            if (lucesAlarma != null)
            {
                SerializedObject so = new SerializedObject(lucesAlarma);
                AsignarArray(so, "luces", emergencia);
                AsignarArray(so, "lucesNormales", normales);
                AsignarArray(so, "tubosLEDNormales", tubos);
                so.FindProperty("materialTuboApagado").objectReferenceValue = matTuboApagado;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Configurar sirena Alarma.wav y tiempo previo de 18s en GestorEmergencia (actividad normal antes del incendio).
            GestorEmergencia gestor = Object.FindFirstObjectByType<GestorEmergencia>();
            if (gestor != null)
            {
                // Reutilizamos o añadimos un AudioSource en el objeto del GestorEmergencia.
                AudioSource audioAlarma = gestor.GetComponent<AudioSource>();
                if (audioAlarma == null) audioAlarma = gestor.gameObject.AddComponent<AudioSource>();
                // Cargamos el sonido de sirena de evacuación desde Assets/Audio.
                AudioClip clipAlarma = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Alarma.wav");
                audioAlarma.clip = clipAlarma;
                // Se reproduce en bucle continuo durante toda la emergencia.
                audioAlarma.loop = true;
                // No suena al iniciar la escena; arranca cuando termina el conteo o se presiona un pulsador.
                audioAlarma.playOnAwake = false;
                // spatialBlend = 0f hace que el audio sea 2D (audible uniformemente en los 5 pisos del edificio).
                audioAlarma.spatialBlend = 0f; // 2D audible en todo el edificio
                // Volumen moderado (0.45) para no tapar el sonido 3D del fuego ni resultar molesto en la presentación.
                audioAlarma.volume = 0.45f;

                // Asignamos el retardo de 18 segundos y el AudioSource al GestorEmergencia.
                SerializedObject soG = new SerializedObject(gestor);
                soG.FindProperty("segundosAntesDeEmpezar").floatValue = 18f;
                soG.FindProperty("sonidoAlarma").objectReferenceValue = audioAlarma;
                soG.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // =========================================================================
        // 3. PERSONAJES HUMANOS ARTICULADOS REALISTAS (DECANO, VICEDECANO, DOCENTES, AUXILIAR) Y PULSADORES
        // =========================================================================
        struct AparienciaHumana
        {
            public string idMat;
            public Color colorPiel;
            public Color colorCabello;
            public Color colorPrendaSup;
            public Color colorCamisaInt;
            public Color colorCorbata;
            public Color colorPantalon;
            public Color colorZapato;
            public float escalaAltura;
            public float factorAnchoTorso;
            public bool esMangaCorta;
            public bool tieneSacoYCorbata;
            public bool tieneBataLab;
            public bool usaLentesPuestos;
            public bool usaLentesEnPecho;
            public bool tieneRelojPlateado;
            public bool sostieneDocumento;
            public bool sostieneMarcador;
            public bool cabelloRapado;
        }

        /// <summary>
        /// Construye un personaje humano articulado realista completo (cabeza con rostro, ojos, cejas,
        /// nariz, boca, orejas, cabello y gafas opcionales; cuello; torso con vestimenta real; brazos
        /// articulados con mangas/antebrazos/manos/reloj/carpeta; y piernas articuladas con pantalón y zapatos),
        /// conectado a PersonaRescatable con su rol, puntaje ponderado y postura inicial.
        /// </summary>
        static void CrearPersonajeHumanoRescatable(
            string nombreObj, string nombreVisible, string pista,
            PersonaRescatable.RolRescatable rol, int puntaje, bool prioridadMaxima,
            bool iniciaSentado, bool iniciaEnsenando,
            Transform padre, Vector3 posicion, Quaternion rotacion,
            Transform puntoSalidaSentado, Transform puntoEncuentro,
            AparienciaHumana ap, int capaInteractuable)
        {
            GameObject go = new GameObject(nombreObj);
            go.transform.SetParent(padre, false);
            go.transform.position = posicion;
            go.transform.rotation = rotacion;
            go.layer = capaInteractuable;

            NavMeshAgent agente = go.AddComponent<NavMeshAgent>();
            agente.radius = 0.30f;
            agente.height = 1.80f;
            agente.speed = 4.4f;
            agente.acceleration = 10f;
            agente.angularSpeed = 360f;

            // Collider trigger amplio para interactuar cómodamente con [E] incluso a través del escritorio
            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.90f, 0f);
            col.radius = 0.65f;
            col.height = 1.90f;
            col.isTrigger = true;

            // Materiales personalizados por personaje
            Material matPiel = ObtenerOCrearMat($"Mat_Hum_{ap.idMat}_Piel", ap.colorPiel);
            Material matPelo = ObtenerOCrearMat($"Mat_Hum_{ap.idMat}_Pelo", ap.colorCabello);
            Material matPrenda = ObtenerOCrearMat($"Mat_Hum_{ap.idMat}_Prenda", ap.colorPrendaSup);
            Material matCamisa = ObtenerOCrearMat($"Mat_Hum_{ap.idMat}_Camisa", ap.colorCamisaInt);
            Material matCorbata = ObtenerOCrearMat($"Mat_Hum_{ap.idMat}_Corbata", ap.colorCorbata);
            Material matPantalon = ObtenerOCrearMat($"Mat_Hum_{ap.idMat}_Pantalon", ap.colorPantalon);
            Material matZapato = ObtenerOCrearMat($"Mat_Hum_{ap.idMat}_Zapato", ap.colorZapato);
            Material matBlancoOjo = ObtenerOCrearMat("Mat_Hum_OjoBlanco", Color.white);
            Material matPupila = ObtenerOCrearMat("Mat_Hum_Pupila", new Color(0.06f, 0.06f, 0.08f));
            Material matBoca = ObtenerOCrearMat("Mat_Hum_Boca", new Color(0.62f, 0.34f, 0.30f));
            Material matMetalLente = ObtenerOCrearMat("Mat_Hum_MetalPlateado", new Color(0.78f, 0.80f, 0.84f));
            Material matCarpeta = ObtenerOCrearMat("Mat_Hum_Carpeta", new Color(0.56f, 0.38f, 0.22f));
            Material matCinturon = ObtenerOCrearMat("Mat_Hum_Cinturon", new Color(0.10f, 0.09f, 0.09f));

            // Contenedor raíz del cuerpo humano articulado (escalado según la estatura real del personaje)
            GameObject cuerpo = new GameObject("Cuerpo_Humano_Articulado");
            cuerpo.transform.SetParent(go.transform, false);
            cuerpo.transform.localScale = Vector3.one * ap.escalaAltura;

            float fAncho = ap.factorAnchoTorso;
            float fProf = 1f + (fAncho - 1f) * 0.85f;

            // 1. PIERNAS ARTICULADAS (pivote en cadera Y = 0.84m -> muslo, pantorrilla y zapato)
            Transform piernaIzq = CrearPiernaArticulada("Pierna_Izquierda", cuerpo.transform, new Vector3(-0.105f * Mathf.Min(1.25f, fAncho), 0.84f, 0f), matPantalon, matZapato);
            Transform piernaDer = CrearPiernaArticulada("Pierna_Derecha", cuerpo.transform, new Vector3(0.105f * Mathf.Min(1.25f, fAncho), 0.84f, 0f), matPantalon, matZapato);

            // 2. PELVIS Y CINTURÓN CON HEBILLA METÁLICA
            CrearParte(PrimitiveType.Cube, "Pelvis", cuerpo.transform, new Vector3(0f, 0.86f, 0f), new Vector3(0.38f * fAncho, 0.14f, 0.22f * fProf), matPantalon);
            CrearParte(PrimitiveType.Cube, "Cinturon", cuerpo.transform, new Vector3(0f, 0.93f, 0f), new Vector3(0.40f * fAncho, 0.045f, 0.235f * fProf), matCinturon);
            CrearParte(PrimitiveType.Cube, "Hebilla", cuerpo.transform, new Vector3(0f, 0.93f, 0.12f * fProf), new Vector3(0.06f, 0.05f, 0.02f), matMetalLente);

            // 3. TORSO Y VESTIMENTA REALISTA
            CrearParte(PrimitiveType.Cube, "Torso_Principal", cuerpo.transform, new Vector3(0f, 1.18f, 0f), new Vector3(0.41f * fAncho, 0.50f, 0.23f * fProf), matPrenda);
            // Hombros suavizados
            CrearParte(PrimitiveType.Sphere, "Hombro_Izq", cuerpo.transform, new Vector3(-0.21f * fAncho, 1.38f, 0f), new Vector3(0.14f, 0.14f, 0.16f), matPrenda);
            CrearParte(PrimitiveType.Sphere, "Hombro_Der", cuerpo.transform, new Vector3(0.21f * fAncho, 1.38f, 0f), new Vector3(0.14f, 0.14f, 0.16f), matPrenda);

            if (fAncho > 1.20f)
            {
                // Volumen abdominal natural para la complexión robusta del Vicedecano
                CrearParte(PrimitiveType.Sphere, "Abdomen_Robusto", cuerpo.transform, new Vector3(0f, 1.07f, 0.06f), new Vector3(0.45f * fAncho, 0.36f, 0.30f * fProf), matPrenda);
            }

            if (ap.tieneSacoYCorbata)
            {
                // Camisa blanca en V + corbata formal + solapas del saco (Ing. Kenji Kawaida Villegas)
                CrearParte(PrimitiveType.Cube, "Camisa_Pecho", cuerpo.transform, new Vector3(0f, 1.25f, 0.116f * fProf), new Vector3(0.14f, 0.34f, 0.02f), matCamisa);
                CrearParte(PrimitiveType.Cube, "Corbata_Nudo", cuerpo.transform, new Vector3(0f, 1.38f, 0.128f * fProf), new Vector3(0.055f, 0.055f, 0.025f), matCorbata);
                CrearParte(PrimitiveType.Cube, "Corbata_Cuerpo", cuerpo.transform, new Vector3(0f, 1.19f, 0.127f * fProf), new Vector3(0.058f, 0.34f, 0.02f), matCorbata);
                CrearParte(PrimitiveType.Cube, "Solapa_Izq", cuerpo.transform, new Vector3(-0.085f, 1.27f, 0.124f * fProf), new Vector3(0.055f, 0.28f, 0.022f), matPrenda, Quaternion.Euler(0f, 0f, -10f));
                CrearParte(PrimitiveType.Cube, "Solapa_Der", cuerpo.transform, new Vector3(0.085f, 1.27f, 0.124f * fProf), new Vector3(0.055f, 0.28f, 0.022f), matPrenda, Quaternion.Euler(0f, 0f, 10f));
            }
            else if (ap.tieneBataLab)
            {
                // Bata de laboratorio blanca abierta sobre polo técnico + falda de bata (Auxiliar Lab 41)
                CrearParte(PrimitiveType.Cube, "Polo_Interno", cuerpo.transform, new Vector3(0f, 1.20f, 0.118f * fProf), new Vector3(0.18f, 0.44f, 0.02f), matCamisa);
                CrearParte(PrimitiveType.Cube, "Bata_Falda_Izq", cuerpo.transform, new Vector3(-0.12f, 0.82f, 0f), new Vector3(0.19f, 0.32f, 0.25f), matPrenda);
                CrearParte(PrimitiveType.Cube, "Bata_Falda_Der", cuerpo.transform, new Vector3(0.12f, 0.82f, 0f), new Vector3(0.19f, 0.32f, 0.25f), matPrenda);
                CrearParte(PrimitiveType.Cube, "Credencial_Lab", cuerpo.transform, new Vector3(-0.11f, 1.28f, 0.128f * fProf), new Vector3(0.07f, 0.09f, 0.01f), matCamisa);
            }
            else
            {
                // Camisa abotonada con cuello abierto + bolsillo + botones (Decano Miguel Peinado y Vicedecano)
                CrearParte(PrimitiveType.Cube, "Cuello_Camisa_Izq", cuerpo.transform, new Vector3(-0.07f, 1.42f, 0.10f * fProf), new Vector3(0.08f, 0.06f, 0.06f), matPrenda, Quaternion.Euler(0f, 0f, 20f));
                CrearParte(PrimitiveType.Cube, "Cuello_Camisa_Der", cuerpo.transform, new Vector3(0.07f, 1.42f, 0.10f * fProf), new Vector3(0.08f, 0.06f, 0.06f), matPrenda, Quaternion.Euler(0f, 0f, -20f));
                CrearParte(PrimitiveType.Cube, "Bolsillo_Pecho", cuerpo.transform, new Vector3(-0.12f * fAncho, 1.26f, 0.122f * fProf), new Vector3(0.09f, 0.10f, 0.015f), matPrenda);
                for (int b = 0; b < 4; b++)
                    CrearParte(PrimitiveType.Sphere, $"Boton_{b}", cuerpo.transform, new Vector3(0f, 1.32f - b * 0.09f, 0.125f * fProf), new Vector3(0.018f, 0.018f, 0.012f), matMetalLente);

                if (ap.usaLentesEnPecho)
                {
                    // Detalle característico del Decano Miguel Peinado: lentes colgados en el pecho de la camisa!
                    CrearParte(PrimitiveType.Cube, "LentesPecho_Aro1", cuerpo.transform, new Vector3(0.035f, 1.26f, 0.132f * fProf), new Vector3(0.045f, 0.032f, 0.012f), matMetalLente, Quaternion.Euler(0f, 0f, 78f));
                    CrearParte(PrimitiveType.Cube, "LentesPecho_Aro2", cuerpo.transform, new Vector3(0.045f, 1.20f, 0.132f * fProf), new Vector3(0.045f, 0.032f, 0.012f), matMetalLente, Quaternion.Euler(0f, 0f, 78f));
                }
            }

            // 4. CUELLO Y CABEZA ARTICULADA CON RASGOS FACIALES REALISTAS
            CrearParte(PrimitiveType.Cylinder, "Cuello", cuerpo.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.11f, 0.07f, 0.11f), matPiel);
            GameObject cabezaPivot = new GameObject("Cabeza_Articulada");
            cabezaPivot.transform.SetParent(cuerpo.transform, false);
            cabezaPivot.transform.localPosition = new Vector3(0f, 1.48f, 0f);

            // Cráneo, orejas, ojos con pupilas, cejas, nariz, boca y peinado
            CrearParte(PrimitiveType.Sphere, "Craneo_Rostro", cabezaPivot.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.215f, 0.245f, 0.22f), matPiel);
            CrearParte(PrimitiveType.Sphere, "Oreja_Izq", cabezaPivot.transform, new Vector3(-0.106f, 0.12f, 0f), new Vector3(0.032f, 0.058f, 0.038f), matPiel);
            CrearParte(PrimitiveType.Sphere, "Oreja_Der", cabezaPivot.transform, new Vector3(0.106f, 0.12f, 0f), new Vector3(0.032f, 0.058f, 0.038f), matPiel);
            // Ojos (esclerótica + pupilas) y cejas
            for (int s = -1; s <= 1; s += 2)
            {
                CrearParte(PrimitiveType.Sphere, s < 0 ? "Ojo_Izq" : "Ojo_Der", cabezaPivot.transform, new Vector3(s * 0.042f, 0.142f, 0.095f), new Vector3(0.032f, 0.022f, 0.018f), matBlancoOjo);
                CrearParte(PrimitiveType.Sphere, s < 0 ? "Pupila_Izq" : "Pupila_Der", cabezaPivot.transform, new Vector3(s * 0.042f, 0.142f, 0.103f), new Vector3(0.016f, 0.016f, 0.010f), matPupila);
                CrearParte(PrimitiveType.Cube, s < 0 ? "Ceja_Izq" : "Ceja_Der", cabezaPivot.transform, new Vector3(s * 0.042f, 0.172f, 0.097f), new Vector3(0.042f, 0.012f, 0.014f), matPelo);
            }
            // Nariz y boca
            CrearParte(PrimitiveType.Cube, "Nariz", cabezaPivot.transform, new Vector3(0f, 0.114f, 0.112f), new Vector3(0.028f, 0.042f, 0.028f), matPiel);
            CrearParte(PrimitiveType.Cube, "Boca", cabezaPivot.transform, new Vector3(0f, 0.068f, 0.101f), new Vector3(0.058f, 0.014f, 0.014f), matBoca);

            if (ap.cabelloRapado)
            {
                // Cabello rapado corto ajustado a la cabeza (Vicedecano)
                CrearParte(PrimitiveType.Sphere, "Cabello_Rapado", cabezaPivot.transform, new Vector3(0f, 0.155f, -0.012f), new Vector3(0.218f, 0.195f, 0.218f), matPelo);
            }
            else
            {
                // Cabello peinado con volumen superior, nuca y laterales (Decano, Ing. Kenji, Docente, Auxiliar)
                CrearParte(PrimitiveType.Sphere, "Cabello_Superior", cabezaPivot.transform, new Vector3(0f, 0.185f, -0.015f), new Vector3(0.228f, 0.165f, 0.232f), matPelo);
                CrearParte(PrimitiveType.Cube, "Cabello_Nuca", cabezaPivot.transform, new Vector3(0f, 0.135f, -0.075f), new Vector3(0.210f, 0.155f, 0.095f), matPelo);
                CrearParte(PrimitiveType.Cube, "Cabello_Sien_Izq", cabezaPivot.transform, new Vector3(-0.098f, 0.165f, -0.01f), new Vector3(0.032f, 0.095f, 0.13f), matPelo);
                CrearParte(PrimitiveType.Cube, "Cabello_Sien_Der", cabezaPivot.transform, new Vector3(0.098f, 0.165f, -0.01f), new Vector3(0.032f, 0.095f, 0.13f), matPelo);
            }

            if (ap.usaLentesPuestos)
            {
                // Gafas metálicas rectangulares puestas en el rostro (Ing. Kenji Kawaida Villegas!)
                CrearParte(PrimitiveType.Cube, "Lente_Aro_Izq", cabezaPivot.transform, new Vector3(-0.044f, 0.142f, 0.114f), new Vector3(0.058f, 0.038f, 0.008f), matMetalLente);
                CrearParte(PrimitiveType.Cube, "Lente_Aro_Der", cabezaPivot.transform, new Vector3(0.044f, 0.142f, 0.114f), new Vector3(0.058f, 0.038f, 0.008f), matMetalLente);
                CrearParte(PrimitiveType.Cube, "Lente_Puente", cabezaPivot.transform, new Vector3(0f, 0.145f, 0.115f), new Vector3(0.032f, 0.008f, 0.008f), matMetalLente);
                CrearParte(PrimitiveType.Cube, "Lente_Patilla_Izq", cabezaPivot.transform, new Vector3(-0.095f, 0.142f, 0.058f), new Vector3(0.008f, 0.008f, 0.115f), matMetalLente);
                CrearParte(PrimitiveType.Cube, "Lente_Patilla_Der", cabezaPivot.transform, new Vector3(0.095f, 0.142f, 0.058f), new Vector3(0.008f, 0.008f, 0.115f), matMetalLente);
            }

            // 5. BRAZOS ARTICULADOS (pivote en hombros -> brazo superior, antebrazo, mano, reloj/documento/marcador)
            Material matAntebrazo = ap.esMangaCorta ? matPiel : matPrenda;
            Transform brazoIzq = CrearBrazoArticulado("Brazo_Izquierdo", cuerpo.transform, new Vector3(-0.26f * fAncho, 1.38f, 0f), matPrenda, matAntebrazo, matPiel, ap.tieneRelojPlateado, matMetalLente, ap.sostieneDocumento, matCarpeta, matBlancoOjo, false, matPupila);
            Transform brazoDer = CrearBrazoArticulado("Brazo_Derecho", cuerpo.transform, new Vector3(0.26f * fAncho, 1.38f, 0f), matPrenda, matAntebrazo, matPiel, false, matMetalLente, false, matCarpeta, matBlancoOjo, ap.sostieneMarcador, matPupila);

            // 6. BALIZA LUMINOSA (dorada brillante para el Decano prioritario, naranja cálida para el resto)
            GameObject luzObj = new GameObject("Luz_Ayuda");
            luzObj.transform.SetParent(go.transform, false);
            luzObj.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            Light luz = luzObj.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = prioridadMaxima ? new Color(1f, 0.82f, 0.15f) : new Color(1f, 0.45f, 0.15f);
            luz.intensity = prioridadMaxima ? 4.2f : 2.8f;
            luz.range = prioridadMaxima ? 8.5f : 6.0f;
            luz.shadows = LightShadows.None;

            // 7. ETIQUETA 3D FLOTANTE SOBRE LA CABEZA
            GameObject etq = new GameObject("Etiqueta_Rescate");
            etq.transform.SetParent(go.transform, false);
            etq.transform.localPosition = new Vector3(0f, 2.28f, 0f);
            etq.AddComponent<MirarCamara>();
            TextMeshPro tmp = etq.AddComponent<TextMeshPro>();
            tmp.text = prioridadMaxima ? $"PRIORIDAD (+{puntaje} pts)\n{nombreVisible}" : $"{nombreVisible}\n[E] Rescatar (+{puntaje} pts)";
            tmp.fontSize = prioridadMaxima ? 1.55f : 1.35f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(5.2f, 1.5f);

            // 8. CONECTAR COMPONENTES Y ARTICULACIONES EN PersonaRescatable
            PersonaRescatable pr = go.AddComponent<PersonaRescatable>();
            SerializedObject so = new SerializedObject(pr);
            so.FindProperty("nombrePersona").stringValue = nombreVisible;
            so.FindProperty("ubicacionPista").stringValue = pista;
            so.FindProperty("rol").enumValueIndex = (int)rol;
            so.FindProperty("puntajeRescate").intValue = puntaje;
            so.FindProperty("esPrioridadMaxima").boolValue = prioridadMaxima;
            so.FindProperty("iniciaSentado").boolValue = iniciaSentado;
            so.FindProperty("iniciaEnsenando").boolValue = iniciaEnsenando;
            so.FindProperty("puntoSalidaSentado").objectReferenceValue = puntoSalidaSentado;
            so.FindProperty("cuerpoVisual").objectReferenceValue = cuerpo.transform;
            so.FindProperty("cabezaVisual").objectReferenceValue = cabezaPivot.transform;
            so.FindProperty("brazoIzquierdo").objectReferenceValue = brazoIzq;
            so.FindProperty("brazoDerecho").objectReferenceValue = brazoDer;
            so.FindProperty("piernaIzquierda").objectReferenceValue = piernaIzq;
            so.FindProperty("piernaDerecha").objectReferenceValue = piernaDer;
            so.FindProperty("etiquetaEstado").objectReferenceValue = tmp;
            so.FindProperty("luzAyuda").objectReferenceValue = luz;
            so.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Transform CrearPiernaArticulada(string nombre, Transform padre, Vector3 posCadera, Material matPantalon, Material matZapato)
        {
            GameObject piv = new GameObject(nombre);
            piv.transform.SetParent(padre, false);
            piv.transform.localPosition = posCadera;
            CrearParte(PrimitiveType.Cylinder, "Muslo", piv.transform, new Vector3(0f, -0.21f, 0f), new Vector3(0.155f, 0.22f, 0.155f), matPantalon);
            CrearParte(PrimitiveType.Cylinder, "Pantorrilla", piv.transform, new Vector3(0f, -0.58f, 0f), new Vector3(0.132f, 0.20f, 0.132f), matPantalon);
            CrearParte(PrimitiveType.Cube, "Zapato", piv.transform, new Vector3(0f, -0.795f, 0.045f), new Vector3(0.135f, 0.09f, 0.24f), matZapato);
            return piv.transform;
        }

        static Transform CrearBrazoArticulado(
            string nombre, Transform padre, Vector3 posHombro,
            Material matManga, Material matAntebrazo, Material matPiel,
            bool conReloj, Material matMetal,
            bool conDocumento, Material matCarpeta, Material matPapel,
            bool conMarcador, Material matMarcador)
        {
            GameObject piv = new GameObject(nombre);
            piv.transform.SetParent(padre, false);
            piv.transform.localPosition = posHombro;
            CrearParte(PrimitiveType.Cylinder, "Brazo_Sup", piv.transform, new Vector3(0f, -0.14f, 0f), new Vector3(0.115f, 0.15f, 0.115f), matManga);
            CrearParte(PrimitiveType.Cylinder, "Antebrazo", piv.transform, new Vector3(0f, -0.37f, 0f), new Vector3(0.098f, 0.14f, 0.098f), matAntebrazo);
            CrearParte(PrimitiveType.Sphere, "Mano", piv.transform, new Vector3(0f, -0.53f, 0.01f), new Vector3(0.095f, 0.105f, 0.085f), matPiel);

            if (conReloj)
                CrearParte(PrimitiveType.Cylinder, "Reloj_Plateado", piv.transform, new Vector3(0f, -0.47f, 0f), new Vector3(0.108f, 0.022f, 0.108f), matMetal);

            if (conDocumento)
            {
                // Carpeta marrón con hoja oficial blanca que sostiene el Decano Ing. Miguel Peinado (fiel a la foto!)
                CrearParte(PrimitiveType.Cube, "Carpeta_Decano", piv.transform, new Vector3(0.04f, -0.56f, 0.14f), new Vector3(0.02f, 0.34f, 0.25f), matCarpeta, Quaternion.Euler(20f, 12f, 0f));
                CrearParte(PrimitiveType.Cube, "Hoja_Oficial", piv.transform, new Vector3(0.052f, -0.56f, 0.14f), new Vector3(0.008f, 0.30f, 0.21f), matPapel, Quaternion.Euler(20f, 12f, 0f));
            }

            if (conMarcador)
                CrearParte(PrimitiveType.Cylinder, "Marcador_Pizarra", piv.transform, new Vector3(0f, -0.55f, 0.08f), new Vector3(0.018f, 0.07f, 0.018f), matMarcador, Quaternion.Euler(80f, 0f, 0f));

            return piv.transform;
        }

        static void CrearParte(PrimitiveType tipo, string nombre, Transform padre, Vector3 localPos, Vector3 localScale, Material mat, Quaternion? localRot = null)
        {
            GameObject p = GameObject.CreatePrimitive(tipo);
            p.name = nombre;
            p.transform.SetParent(padre, false);
            p.transform.localPosition = localPos;
            p.transform.localScale = localScale;
            if (localRot.HasValue) p.transform.localRotation = localRot.Value;
            p.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(p.GetComponent<Collider>());
        }

        // =========================================================================
        // MÉTODO: CrearPulsadorAlarma(...)
        // PROPÓSITO:
        //   Construye un pulsador manual de alarma contra incendios montado en
        //   pared (caja roja + botón de vidrio blanco + luz indicadora + rótulo 3D
        //   "ALARMA [E]") con `BoxCollider` trigger en capa `Interactuable` y el
        //   componente `PulsadorAlarmaInteractivo` para disparar la emergencia con [E].
        // =========================================================================
        static void CrearPulsadorAlarma(string nombre, Transform padre, Vector3 pos, Quaternion rot, Material matRojo, Material matBlanco, int capaInteractuable)
        {
            // Creamos el GameObject del pulsador y lo situamos en la pared del Hall correspondiente.
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.layer = capaInteractuable;

            // BoxCollider trigger generoso para que el jugador pueda activarlo cómodamente con [E].
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.55f, 0.65f, 0.45f);
            col.isTrigger = true;

            // Carcasa roja rectangular del pulsador de incendios.
            GameObject caja = GameObject.CreatePrimitive(PrimitiveType.Cube);
            caja.name = "Caja_Alarma";
            caja.transform.SetParent(go.transform, false);
            caja.transform.localScale = new Vector3(0.28f, 0.34f, 0.12f);
            caja.GetComponent<Renderer>().sharedMaterial = matRojo;
            Object.DestroyImmediate(caja.GetComponent<Collider>());

            // Botón central blanco (vidrio rompible) que cambia de color al ser activado.
            GameObject boton = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boton.name = "Boton_Vidrio";
            boton.transform.SetParent(go.transform, false);
            boton.transform.localPosition = new Vector3(0f, 0f, -0.07f);
            boton.transform.localScale = new Vector3(0.16f, 0.18f, 0.04f);
            boton.GetComponent<Renderer>().sharedMaterial = matBlanco;
            Object.DestroyImmediate(boton.GetComponent<Collider>());

            // Pequeña luz roja indicadora encima de la caja para verlo en la penumbra.
            GameObject luzObj = new GameObject("Luz_Pulsador");
            luzObj.transform.SetParent(go.transform, false);
            luzObj.transform.localPosition = new Vector3(0f, 0.25f, -0.15f);
            Light luz = luzObj.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.3f, 0.2f);
            luz.intensity = 2.0f;
            luz.range = 3.5f;
            luz.shadows = LightShadows.None;

            // Rótulo 3D sobre el pulsador indicando su tecla de activación.
            GameObject txtObj = new GameObject("Texto_Alarma");
            txtObj.transform.SetParent(go.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, 0.32f, -0.08f);
            TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
            tmp.text = "ALARMA [E]";
            tmp.fontSize = 1.6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(2.4f, 0.6f);

            // Adjuntamos PulsadorAlarmaInteractivo y cableamos el botón y la luz indicadora.
            PulsadorAlarmaInteractivo pulsador = go.AddComponent<PulsadorAlarmaInteractivo>();
            SerializedObject so = new SerializedObject(pulsador);
            so.FindProperty("renderizadorBoton").objectReferenceValue = boton.GetComponent<Renderer>();
            so.FindProperty("luzIndicadora").objectReferenceValue = luz;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =========================================================================
        // 4. HUD DE MISIONES EN VIVO Y PANTALLA DE RESULTADOS CON REINICIAR
        // =========================================================================
        // =========================================================================
        // MÉTODO: InstalarHUDYResultados(GestorSimulacroFICCT gestor)
        // PROPÓSITO:
        //   Crea dentro del Canvas `HUD` el contenedor `HUD_Fase4` con:
        //   - Cronómetro superior de estado del simulacro.
        //   - Panel lateral derecho `Panel_Misiones_Vivo` con checklist en tiempo real.
        //   - Aviso inferior de llegada al Punto de Encuentro.
        //   - `PanelResultados_FICCT` (oculto al inicio) con título, resumen de
        //     métricas/calificación y botón `REINICIAR SIMULACRO [R]`.
        //   Finalmente conecta todas esas referencias UI y al jugador dentro de
        //   `GestorSimulacroFICCT`.
        // =========================================================================
        static void InstalarHUDYResultados(GestorSimulacroFICCT gestor)
        {
            // Localizamos el Canvas HUD principal de la escena.
            GameObject hud = GameObject.Find("HUD");
            if (hud == null)
            {
                Canvas c = Object.FindFirstObjectByType<Canvas>();
                if (c != null) hud = c.gameObject;
            }
            if (hud == null) return;

            // Eliminamos cualquier HUD_Fase4 previo para re-generarlo limpio.
            Transform viejo = hud.transform.Find("HUD_Fase4");
            if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

            // Contenedor estirado a pantalla completa dentro del Canvas HUD.
            GameObject cont = new GameObject("HUD_Fase4", typeof(RectTransform));
            cont.transform.SetParent(hud.transform, false);
            RectTransform rtCont = cont.GetComponent<RectTransform>();
            rtCont.anchorMin = Vector2.zero;
            rtCont.anchorMax = Vector2.one;
            rtCont.offsetMin = Vector2.zero;
            rtCont.offsetMax = Vector2.zero;

            // Cronómetro arriba al centro mostrando estado ("ESTADO: NORMAL" -> tiempo de evacuación).
            TextMeshProUGUI txtCrono = CrearTexto("TextoCronometro", cont.transform, "ESTADO: NORMAL",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(680f, 36f), 20, Color.white, TextAlignmentOptions.Center);

            // Panel lateral derecho semitransparente con la lista de misiones actualizadas en vivo.
            GameObject cajaMisiones = new GameObject("Panel_Misiones_Vivo", typeof(RectTransform), typeof(Image));
            cajaMisiones.transform.SetParent(cont.transform, false);
            RectTransform rtMis = cajaMisiones.GetComponent<RectTransform>();
            // Anclado y con pivote en la esquina superior derecha (1, 1) con margen de 16 px.
            rtMis.anchorMin = new Vector2(1f, 1f);
            rtMis.anchorMax = new Vector2(1f, 1f);
            rtMis.pivot = new Vector2(1f, 1f);
            rtMis.anchoredPosition = new Vector2(-16f, -16f);
            rtMis.sizeDelta = new Vector2(415f, 265f);
            cajaMisiones.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 0.72f);

            // Texto interno del checklist de misiones (con padding interior de 20px horizontal y 16px vertical).
            TextMeshProUGUI txtMisiones = CrearTexto("TextoListaMisiones", cajaMisiones.transform, "",
                Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20f, -16f), 14.5f, Color.white, TextAlignmentOptions.TopLeft);

            // Aviso verde brillante en la parte inferior central cuando el jugador llega al Punto de Encuentro.
            TextMeshProUGUI txtZona = CrearTexto("TextoAvisoZonaSegura", cont.transform, "",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(820f, 48f), 20, new Color(0.45f, 1f, 0.65f), TextAlignmentOptions.Center);

            // PANTALLA DE RESULTADOS FINAL (overlay oscuro a pantalla completa, oculto hasta finalizar el simulacro).
            GameObject panelRes = new GameObject("PanelResultados_FICCT", typeof(RectTransform), typeof(Image));
            panelRes.transform.SetParent(cont.transform, false);
            RectTransform rtRes = panelRes.GetComponent<RectTransform>();
            rtRes.anchorMin = Vector2.zero;
            rtRes.anchorMax = Vector2.one;
            rtRes.offsetMin = Vector2.zero;
            rtRes.offsetMax = Vector2.zero;
            panelRes.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.11f, 0.88f);

            // Tarjeta central de resultados (680 x 500 px) con fondo azul oscuro elegante.
            GameObject tarjeta = new GameObject("Tarjeta_Resultados", typeof(RectTransform), typeof(Image));
            tarjeta.transform.SetParent(panelRes.transform, false);
            RectTransform rtTarj = tarjeta.GetComponent<RectTransform>();
            rtTarj.anchorMin = new Vector2(0.5f, 0.5f);
            rtTarj.anchorMax = new Vector2(0.5f, 0.5f);
            rtTarj.sizeDelta = new Vector2(740f, 540f);
            tarjeta.GetComponent<Image>().color = new Color(0.10f, 0.14f, 0.22f, 0.96f);

            // Título principal del resultado ("SIMULACRO: ÉXITO" o "FALLIDO").
            TextMeshProUGUI txtTitulo = CrearTexto("TextoTituloResultado", tarjeta.transform, "SIMULACRO: ÉXITO",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(680f, 54f), 34, new Color(0.30f, 0.95f, 0.55f), TextAlignmentOptions.Center);

            // Cuerpo detallado de estadísticas y desglose de puntaje ponderado con prioridad del Decano.
            TextMeshProUGUI txtDetalle = CrearTexto("TextoDetalleResultados", tarjeta.transform, "",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(670f, 365f), 17.5f, Color.white, TextAlignmentOptions.TopLeft);

            // Botón interactivo REINICIAR SIMULACRO ubicado en la parte inferior de la tarjeta.
            GameObject btnObj = new GameObject("BotonReiniciar", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(tarjeta.transform, false);
            RectTransform rtBtn = btnObj.GetComponent<RectTransform>();
            rtBtn.anchorMin = new Vector2(0.5f, 0f);
            rtBtn.anchorMax = new Vector2(0.5f, 0f);
            rtBtn.anchoredPosition = new Vector2(0f, 46f);
            rtBtn.sizeDelta = new Vector2(280f, 52f);
            btnObj.GetComponent<Image>().color = new Color(0.14f, 0.65f, 0.38f, 1f);
            Button btn = btnObj.GetComponent<Button>();

            // Etiqueta de texto centrada dentro del botón de reinicio.
            CrearTexto("TextoBotonReiniciar", btnObj.transform, "REINICIAR SIMULACRO [R]",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 20, Color.white, TextAlignmentOptions.Center);

            // Dejamos el panel de resultados oculto al arrancar el simulacro (se muestra al ganar o morir).
            panelRes.SetActive(false);

            // Conectar todos los elementos del HUD y los scripts del jugador al GestorSimulacroFICCT.
            SerializedObject so = new SerializedObject(gestor);
            so.FindProperty("textoCronometro").objectReferenceValue = txtCrono;
            so.FindProperty("textoListaMisiones").objectReferenceValue = txtMisiones;
            so.FindProperty("textoAvisoZonaSegura").objectReferenceValue = txtZona;
            so.FindProperty("panelResultados").objectReferenceValue = panelRes;
            so.FindProperty("textoTituloResultado").objectReferenceValue = txtTitulo;
            so.FindProperty("textoDetalleResultados").objectReferenceValue = txtDetalle;
            so.FindProperty("botonReiniciar").objectReferenceValue = btn;
            // Conectamos también el controlador y la salud del jugador para bloquear movimiento al finalizar y leer su vida final.
            so.FindProperty("controladorJugador").objectReferenceValue = Object.FindFirstObjectByType<ControladorPrimeraPersona>();
            so.FindProperty("saludJugador").objectReferenceValue = Object.FindFirstObjectByType<SaludJugador>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =========================================================================
        // MÉTODO: CrearTexto(...)
        // PROPÓSITO:
        //   Fábrica auxiliar de componentes TextMeshProUGUI para los paneles del
        //   HUD de Fase 4, con contorno oscuro legible y `raycastTarget = false`.
        // =========================================================================
        static TextMeshProUGUI CrearTexto(string nombre, Transform padre, string texto, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align)
        {
            // Creamos el GameObject UI y configuramos su RectTransform.
            GameObject go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            // Añadimos y estilizamos el TextMeshProUGUI.
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = texto;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = FontStyles.Bold;
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = new Color32(0, 0, 0, 200);
            tmp.raycastTarget = false;
            return tmp;
        }

        // =========================================================================
        // MÉTODO: AsignarArray<T>(SerializedObject so, string propName, List<T> items)
        // PROPÓSITO:
        //   Método genérico auxiliar para volcar una `List<T>` (como listas de
        //   `Light` o `Renderer`) en un arreglo/lista serializada de un componente
        //   mediante `SerializedProperty`.
        // =========================================================================
        static void AsignarArray<T>(SerializedObject so, string propName, List<T> items) where T : Object
        {
            // Buscamos el arreglo serializado por nombre en el componente destino.
            SerializedProperty prop = so.FindProperty(propName);
            // Si no existe esa propiedad, salimos de forma segura.
            if (prop == null) return;
            // Ajustamos el tamaño del arreglo al número de elementos recolectados.
            prop.arraySize = items.Count;
            // Asignamos cada referencia uno por uno en su índice correspondiente.
            for (int i = 0; i < items.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        // =========================================================================
        // MÉTODO: BuscarTransform(string nombre)
        // PROPÓSITO:
        //   Busca un GameObject por nombre exacto en la escena y retorna su
        //   Transform (o null si no existe).
        // =========================================================================
        static Transform BuscarTransform(string nombre)
        {
            // Busca el objeto en la jerarquía activa.
            GameObject go = GameObject.Find(nombre);
            // Devuelve su Transform si fue encontrado, o null en caso contrario.
            return go != null ? go.transform : null;
        }

        // =========================================================================
        // MÉTODO: BuscarPos(string nombre, Vector3 respaldo)
        // PROPÓSITO:
        //   Busca un objeto ancla en la escena y devuelve su posición mundial;
        //   si el ancla no existiera, retorna las coordenadas de respaldo.
        // =========================================================================
        static Vector3 BuscarPos(string nombre, Vector3 respaldo)
        {
            // Busca el GameObject ancla por nombre.
            GameObject go = GameObject.Find(nombre);
            // Retorna su posición real o el respaldo si no se encontró.
            return go != null ? go.transform.position : respaldo;
        }

        // =========================================================================
        // MÉTODO: ObtenerOCrearMat(string nombre, Color color)
        // PROPÓSITO:
        //   Carga o crea un material `.mat` en `Assets/Materiales/FICCT/` con el
        //   shader URP Lit (o Standard como respaldo), asigna su color base y
        //   acabado semimate (smoothness = 0.25) y lo marca para guardar en disco.
        // =========================================================================
        static Material ObtenerOCrearMat(string nombre, Color color)
        {
            // Arma la ruta destino del material dentro de Assets/Materiales/FICCT/.
            string ruta = $"Assets/Materiales/FICCT/{nombre}.mat";
            // Intenta cargar el material existente si ya fue creado antes.
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            // Selecciona URP Lit o Standard si URP no estuviera disponible.
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            // Si no existe en disco, crea el nuevo material y lo guarda como asset.
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            // Asigna shader, color base y suavidad.
            mat.shader = sh;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.25f);
            // Marca el asset como modificado para que `AssetDatabase.SaveAssets()` lo persista.
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
