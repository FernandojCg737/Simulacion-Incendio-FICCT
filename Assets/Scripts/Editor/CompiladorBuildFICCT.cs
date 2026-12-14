/* ============================================================================
 * GUÍA DE ESTUDIO Y DEFENSA ORAL — CompiladorBuildFICCT.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT DE EDITOR?
 *   Automatiza la compilación del proyecto hacia un ejecutable independiente
 *   de Windows de 64 bits (`SimulacroIncendioFICCT.exe`) desde un botón en el
 *   menú superior de Unity: FICCT > 5. Generar Build Ejecutable Windows (.exe).
 *   De esta forma, el simulacro puede ejecutarse en cualquier PC Windows sin
 *   necesidad de tener instalado ni abierto el Editor de Unity.
 *
 * ¿QUÉ OBJETOS / COMPONENTES GENERA O CONECTA EN LA ESCENA?
 *   Este script NO crea ni modifica GameObjects ni componentes dentro de la
 *   escena. En su lugar, lee la escena ya armada (`Modulo236_FICCT.unity`),
 *   configura los metadatos del ejecutable (`PlayerSettings`), crea la carpeta
 *   de salida `Build_Windows` fuera del proyecto y dispara el compilador
 *   oficial de Unity (`BuildPipeline.BuildPlayer`) para empaquetar el `.exe`.
 *
 * NOTA CLAVE PARA LA DEFENSA (CARPETA `Editor/`):
 *   Este archivo vive dentro de `Assets/Scripts/Editor/`. Unity reconoce de
 *   forma especial cualquier carpeta llamada `Editor` y EXCLUYE todos sus
 *   scripts del compilado final (`.exe`). Esto es obligatorio porque aquí se
 *   usan librerías exclusivas del entorno de desarrollo (`UnityEditor`,
 *   `BuildPipeline`, `PlayerSettings`, `EditorUtility`) que no existen en el
 *   juego final en tiempo de ejecución.
 * ============================================================================ */

// Librería estándar de .NET para verificar archivos y armar rutas/carpetas en disco.
using System.IO;
// Librería exclusiva del Editor de Unity (menús, BuildPipeline, PlayerSettings, etc.).
using UnityEditor;
// Subespacio de nombres para leer el informe de compilación (BuildReport y BuildSummary).
using UnityEditor.Build.Reporting;
// Librería base de Unity (Debug, Application, FullScreenMode, etc.).
using UnityEngine;

// Espacio de nombres que agrupa todas nuestras herramientas de automatización en el Editor.
namespace FICCT.EditorTools
{
    /// <summary>
    /// Compila el ejecutable autónomo para Windows (.exe) sin necesidad de abrir Unity para jugar.
    /// Menú en Unity: FICCT > 5. Generar Build Ejecutable Windows (.exe)
    /// </summary>
    // Clase estática: no hereda de MonoBehaviour porque nunca se adjunta a un GameObject; solo expone un comando de menú.
    public static class CompiladorBuildFICCT
    {
        // Ruta relativa (desde la raíz del proyecto Unity) de la escena principal que se incluirá en el ejecutable.
        const string RutaEscenaPrincipal = "Assets/Scenes/Modulo236_FICCT.unity";

        // Atributo [MenuItem]: registra una opción clickeable en la barra superior de Unity bajo "FICCT".
        [MenuItem("FICCT/5. Generar Build Ejecutable Windows (.exe)")]
        // =========================================================================
        // MÉTODO: GenerarBuildWindows()
        // PROPÓSITO:
        //   Valida que exista la escena principal, configura los datos del producto
        //   en PlayerSettings, prepara la carpeta externa `Build_Windows`, ejecuta
        //   la compilación StandaloneWindows64 e informa el resultado en consola.
        // =========================================================================
        public static void GenerarBuildWindows()
        {
            // Paso 1: Verificar en el disco que el archivo de la escena principal realmente existe.
            if (!File.Exists(RutaEscenaPrincipal))
            {
                // Si no existe la escena, mostramos un error claro en la consola de Unity.
                Debug.LogError($"[FICCT] No se encontró la escena principal en {RutaEscenaPrincipal}.");
                // Detenemos el método inmediatamente para no intentar compilar un proyecto vacío o roto.
                return;
            }

            // Paso 2: Configuración de Player Settings para que el ejecutable tenga datos de entrega profesional.
            // Define el nombre de la institución/compañía en los metadatos del .exe y en la ruta de guardado de Windows.
            PlayerSettings.companyName = "FICCT - UAGRM";
            // Define el título del producto/ventana que verá el usuario al abrir el simulacro.
            PlayerSettings.productName = "Simulacro Incendio FICCT Modulo 236";
            // Configura pantalla completa sin bordes (FullScreenWindow) para una transición fluida en presentaciones.
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            // Permite redimensionar la ventana si el usuario cambia a modo ventana (Alt+Enter).
            PlayerSettings.resizableWindow = true;

            // Paso 3: Calcular una carpeta de salida fuera de Assets/ (excluida del repositorio Git para no subir archivos pesados).
            // Application.dataPath apunta a ".../SimulacroIncendioFICCT/Assets"; su padre es la raíz del proyecto Unity.
            string raizProyecto = Directory.GetParent(Application.dataPath).FullName;
            // Subimos un nivel más para ubicarnos en la carpeta general del proyecto ("2do Proyecto").
            string carpetaPadre = Directory.GetParent(raizProyecto).FullName;
            // Construimos de forma segura la ruta ".../2do Proyecto/Build_Windows".
            string carpetaBuild = Path.Combine(carpetaPadre, "Build_Windows");
            // Creamos la carpeta en disco (si ya existe, CreateDirectory no hace nada y no da error).
            Directory.CreateDirectory(carpetaBuild);

            // Definimos la ruta completa del archivo ejecutable final (.exe) dentro de esa carpeta.
            string rutaExe = Path.Combine(carpetaBuild, "SimulacroIncendioFICCT.exe");

            // Paso 4: Armar la estructura BuildPlayerOptions con todos los parámetros que requiere Unity para compilar.
            BuildPlayerOptions opciones = new BuildPlayerOptions
            {
                // Arreglo con las escenas que se incluirán en el juego (solo nuestra escena principal).
                scenes = new[] { RutaEscenaPrincipal },
                // Ruta exacta donde Unity escribirá el archivo .exe y su carpeta _Data.
                locationPathName = rutaExe,
                // Plataforma destino: Windows de 64 bits de escritorio.
                target = BuildTarget.StandaloneWindows64,
                // Sin banderas especiales de depuración (compilación estándar de producción).
                options = BuildOptions.None
            };

            // Informamos en la consola que el proceso de compilación está comenzando y dónde quedará el resultado.
            Debug.Log($"[FICCT] Iniciando compilación de Build Windows en: {rutaExe}");
            // Llamamos al pipeline oficial de compilación de Unity; bloquea hasta terminar y devuelve un BuildReport.
            BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
            // Extraemos el resumen (estado final, tamaño en bytes, tiempo total y cantidad de errores).
            BuildSummary resumen = reporte.summary;

            // Paso 5: Evaluar si la compilación terminó exitosamente.
            if (resumen.result == BuildResult.Succeeded)
            {
                // Convertimos el tamaño total de bytes a megabytes (dividiendo entre 1024 * 1024).
                float mb = resumen.totalSize / (1024f * 1024f);
                // Imprimimos un mensaje de éxito indicando tamaño en MB, duración en segundos y ruta del .exe.
                Debug.Log($"[FICCT] ¡Build Windows completado con ÉXITO! ({mb:F1} MB en {resumen.totalTime.TotalSeconds:F1}s) → {rutaExe}");
                // Abrimos automáticamente el Explorador de Windows señalando el archivo .exe recién creado (solo fuera de batchmode).
                if (!Application.isBatchMode)
                    EditorUtility.RevealInFinder(rutaExe);
            }
            else
            {
                // Si la compilación falló o fue cancelada, registramos el motivo y el total de errores en la consola.
                Debug.LogError($"[FICCT] Error al generar el Build Windows: {resumen.result} (Errores: {resumen.totalErrors})");
            }
        }

        /// <summary>
        /// Método invocable desde línea de comandos (-executeMethod FICCT.EditorTools.CompiladorBuildFICCT.ReconstruirYCompilarBatch)
        /// para reconstruir la escena completa y generar el ejecutable Windows (.exe) sin intervención manual.
        /// </summary>
        public static void ReconstruirYCompilarBatch()
        {
            InstaladorFase4.ReconstruirTodoCompleto();
            GenerarBuildWindows();
        }
    }
}
