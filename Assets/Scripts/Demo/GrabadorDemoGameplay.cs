/*
 * ============================================================================
 * SCRIPT: GrabadorDemoGameplay.cs
 * ============================================================================
 * ¿QUÉ HACE ESTE SCRIPT?
 *   Piloto automático de demostración y capturador de fotogramas a 25 FPS
 *   (1280x720) que SOLO se activa cuando el ejecutable se lanza con el
 *   argumento de línea de comandos "-grabarDemo". Cuando el usuario juega
 *   normalmente haciendo doble clic en el .exe, este script no hace nada.
 *
 *   Recorre en tiempo real el Módulo 236 mostrando todas las mecánicas:
 *   fachada exterior, NPCs en actividad normal, activación del pulsador de
 *   alarma (corte de luz + luces de emergencia + Shader Graph), uso del
 *   extintor sobre fuego pequeño, agacharse en humo, guía de desorientados,
 *   rescate del Docente Ing. Kenji Kawaida Villegas (P1), cierre de Puerta
 *   Corta-Humo y rescate Docente Aula 23 (P2), rescate prioritario del
 *   ★ Decano Ing. Miguel Peinado (+500 pts) y Vicedecano (+250 pts) en sus
 *   oficinas hiperrealistas (P3), fuego grande inapagable y rescate del
 *   Auxiliar de Laboratorio en Lab 41 (P4), Salida Principal bloqueada
 *   (derrumbe + señal roja Shader Graph), evacuación por Salida de Emergencia
 *   y llegada al Punto de Encuentro hasta la Pantalla de Resultados (ÉXITO).
 * ============================================================================
 */

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

public class GrabadorDemoGameplay : MonoBehaviour
{
    const int FPS = 25;
    const float DuracionMaximaDemo = 215f; // Tope estricto < 3m 35s (siempre menor a 4 minutos)

    string carpetaFrames;
    string archivoMeta;
    int numeroFrame;
    bool grabando;
    Texture2D texCaptura;
    float tiempoInicioAlarma = -1f;

    GameObject jugador;
    CharacterController cc;
    ControladorPrimeraPersona ctrlFPS;
    ControladorExtintor ctrlExt;
    Transform cam;

    float yawActual;
    float pitchActual;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoIniciarSiSeSolicita()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool activar = false;
        string rutaOut = @"D:\PROGRAMACION GRAFICA\2do Proyecto\_video_frames";

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].Equals("-grabarDemo", StringComparison.OrdinalIgnoreCase))
                activar = true;
            else if (args[i].Equals("-demoFramesDir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                rutaOut = args[i + 1];
        }

        if (!activar) return;

        GameObject go = new GameObject("_GrabadorDemoGameplay");
        DontDestroyOnLoad(go);
        GrabadorDemoGameplay grab = go.AddComponent<GrabadorDemoGameplay>();
        grab.carpetaFrames = rutaOut;
        grab.archivoMeta = Path.Combine(rutaOut, "demo_meta.txt");
    }

    void Start()
    {
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        Time.captureFramerate = FPS;

        if (Directory.Exists(carpetaFrames))
            Directory.Delete(carpetaFrames, true);
        Directory.CreateDirectory(carpetaFrames);

        jugador = GameObject.Find("Jugador");
        if (jugador == null)
        {
            Debug.LogError("[DEMO] No se encontró el GameObject 'Jugador'.");
            Application.Quit();
            return;
        }

        cc = jugador.GetComponent<CharacterController>();
        ctrlFPS = jugador.GetComponent<ControladorPrimeraPersona>();
        ctrlExt = jugador.GetComponent<ControladorExtintor>();
        cam = ctrlFPS != null && ctrlFPS.Camara != null ? ctrlFPS.Camara : jugador.GetComponentInChildren<Camera>()?.transform;

        if (ctrlFPS != null) ctrlFPS.ModoExternoDemo = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;

        yawActual = jugador.transform.eulerAngles.y;
        pitchActual = 0f;

        grabando = true;
        StartCoroutine(BucleCapturaFrames());
        StartCoroutine(EjecutarGuionDemo());
    }

    void OnDestroy()
    {
        if (texCaptura != null) Destroy(texCaptura);
    }

    IEnumerator BucleCapturaFrames()
    {
        yield return new WaitForEndOfFrame();
        texCaptura = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);

        while (grabando)
        {
            yield return new WaitForEndOfFrame();
            if (!grabando) break;

            if (texCaptura.width != Screen.width || texCaptura.height != Screen.height)
            {
                Destroy(texCaptura);
                texCaptura = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            }

            texCaptura.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            texCaptura.Apply(false);

            byte[] jpg = texCaptura.EncodeToJPG(86);
            string ruta = Path.Combine(carpetaFrames, $"frame_{numeroFrame:D6}.jpg");
            File.WriteAllBytes(ruta, jpg);
            numeroFrame++;

            if (numeroFrame / (float)FPS >= DuracionMaximaDemo)
            {
                FinalizarYGuardarMeta("limite_tiempo_demo");
                yield break;
            }
        }
    }

    IEnumerator EjecutarGuionDemo()
    {
        yield return new WaitForSeconds(0.5f);

        // =========================================================================
        // ESCENA 1: FACHADA EXTERIOR MÓDULO 236 (Cancha izq, Parqueo der, Entrada)
        // =========================================================================
        // Vista panorámica breve mostrando la fachada "236", banderas y pórtico
        yield return MirarSuavementeA(new Vector3(26f, 6.5f, -0.3f), 1.4f);
        yield return MirarSuavementeA(new Vector3(14f, 4.5f, -18f), 1.3f); // Cancha a la izquierda
        yield return MirarSuavementeA(new Vector3(14f, 4.5f, 15f), 1.3f);  // Parqueo / Punto de Encuentro a la derecha
        yield return MirarSuavementeA(new Vector3(20f, 1.8f, -0.3f), 0.9f);

        // Entrar por la Entrada Principal abierta con columnas y observar NPCs en actividad normal + señal Shader Graph verde
        yield return CaminarHasta(new Vector3(18.5f, 0.1f, -0.3f), 4.8f, 1.0f, 8f);
        yield return EsperarMirando(new Vector3(9f, 1.6f, 0f), 1.8f);

        // =========================================================================
        // ESCENA 2: ACTIVAR PULSADOR DE ALARMA [E] (CORTE DE LUZ + LUCES EMERGENCIA)
        // =========================================================================
        PulsadorAlarmaInteractivo pulsadorPB = BuscarComponentePorNombre<PulsadorAlarmaInteractivo>("Pulsador_Alarma_PlantaBaja");
        if (pulsadorPB != null)
        {
            yield return CaminarHasta(pulsadorPB.transform.position + new Vector3(0f, 0f, 1.35f), 5.2f, 1.2f, 8f);
            yield return MirarSuavementeA(pulsadorPB.transform.position, 0.7f);
            tiempoInicioAlarma = numeroFrame / (float)FPS;
            pulsadorPB.Interactuar(jugador);
            // Pausa dramática de 2.2s viendo el corte de luces, luces rojas y NPCs comenzando a evacuar
            yield return MirarSuavementeA(new Vector3(6f, 2.0f, 0.5f), 2.2f);
        }

        // =========================================================================
        // ESCENA 3: EXTINTOR + APAGAR FUEGO PEQUEÑO + AGACHARSE EN HUMO (PB)
        // =========================================================================
        ExtintorRecogible extPB = BuscarComponentePorNombre<ExtintorRecogible>("Extintor_PlantaBaja");
        if (extPB != null)
        {
            yield return CaminarHasta(extPB.transform.position + new Vector3(0f, 0f, -1.2f), 5.8f, 1.3f, 8f);
            yield return MirarSuavementeA(extPB.transform.position + Vector3.up * 0.4f, 0.6f);
            extPB.Interactuar(jugador);
            yield return new WaitForSeconds(0.5f);
        }

        FocoIncendio focoPeqPB = BuscarComponentePorNombre<FocoIncendio>("FocoPequeno_Hall_PB");
        if (focoPeqPB != null && ctrlExt != null)
        {
            yield return CaminarHasta(focoPeqPB.transform.position + new Vector3(3.2f, 0f, 0f), 5.8f, 1.1f, 8f);
            yield return MirarSuavementeA(focoPeqPB.transform.position + Vector3.up * 0.55f, 0.5f);

            // Disparar chorro real de espuma CO2 hasta extinguir el fuego pequeño
            ctrlExt.DisparoExternoDemo = true;
            float tSpray = 0f;
            while (focoPeqPB.EstaEncendido && tSpray < 5.5f)
            {
                ApuntarInstantaneoA(focoPeqPB.transform.position + Vector3.up * 0.45f, 8f);
                tSpray += Time.deltaTime;
                yield return null;
            }
            ctrlExt.DisparoExternoDemo = false;
            yield return new WaitForSeconds(0.6f);
        }

        // Demostrar mecánica de AGACHARSE (C) en humo para reducir el daño
        if (ctrlFPS != null)
        {
            ctrlFPS.EstablecerAgachadoExterno(true);
            yield return CaminarHasta(new Vector3(7.5f, 0.1f, -2.2f), 2.8f, 1.0f, 5f);
            yield return new WaitForSeconds(0.6f);
            ctrlFPS.EstablecerAgachadoExterno(false);
            yield return new WaitForSeconds(0.4f);
        }

        // =========================================================================
        // ESCENA 4: PISO 1 — DESORIENTADO + DOCENTE ING. KENJI KAWAIDA VILLEGAS (AULA 14)
        // =========================================================================
        // Subir a Piso 1 y guiar al estudiante desorientado del Piso 1
        NPCModulo236 desP1 = BuscarComponentePorNombre<NPCModulo236>("Persona_Desorientada_P1");
        if (desP1 != null)
        {
            yield return CaminarHasta(desP1.transform.position, 6.2f, 1.7f, 18f);
            yield return MirarSuavementeA(desP1.transform.position + Vector3.up * 1.3f, 0.7f);
            if (desP1.PuedeInteractuar) desP1.Interactuar(jugador);
            yield return new WaitForSeconds(0.7f);
        }

        // Entrar a Aula 14 y rescatar al Docente Ing. Kenji Kawaida Villegas (+150 pts)
        PersonaRescatable kenji = BuscarComponentePorNombre<PersonaRescatable>("Rescatable_Docente_KenjiKawaida");
        if (kenji != null)
        {
            yield return CaminarHasta(kenji.transform.position + new Vector3(1.5f, 0f, 0.4f), 6.2f, 1.4f, 18f);
            yield return MirarSuavementeA(kenji.transform.position + Vector3.up * 1.45f, 1.5f); // Mostrar bien al Ing. Kenji Kawaida!
            kenji.Interactuar(jugador);
            yield return new WaitForSeconds(0.8f);
        }

        // =========================================================================
        // ESCENA 5: PISO 2 — DOCENTE AULA 23 + CERRAR PUERTA CORTA-HUMO [E]
        // =========================================================================
        PersonaRescatable doc23 = BuscarComponentePorNombre<PersonaRescatable>("Rescatable_Docente_Aula23");
        if (doc23 != null)
        {
            yield return CaminarHasta(doc23.transform.position + new Vector3(1.4f, 0f, -0.4f), 6.4f, 1.4f, 22f);
            yield return MirarSuavementeA(doc23.transform.position + Vector3.up * 1.45f, 1.0f);
            doc23.Interactuar(jugador);
            yield return new WaitForSeconds(0.7f);
        }

        // Pasar al Hall del Piso 2 y CERRAR la Puerta Corta-Humo detrás de nosotros (+100 pts)
        PuertaInteractiva puertaCH = BuscarPuertaCortaHumo();
        if (puertaCH != null)
        {
            Vector3 ladoHallCH = puertaCH.transform.position + new Vector3(2.2f, 0f, 0f);
            yield return CaminarHasta(ladoHallCH, 6.2f, 1.2f, 12f);
            yield return MirarSuavementeA(puertaCH.transform.position + Vector3.up * 1.2f, 0.7f);
            if (!puertaCH.EstaCerrada) puertaCH.Interactuar(jugador);
            yield return new WaitForSeconds(0.9f);
        }

        // =========================================================================
        // ESCENA 6: PISO 3 — ★ DECANATO HIPERREALISTA (DECANO ING. MIGUEL PEINADO +500) Y VICEDECANATO (+250)
        // =========================================================================
        PersonaRescatable decano = BuscarComponentePorNombre<PersonaRescatable>("Rescatable_Decano_MiguelPeinado");
        if (decano != null)
        {
            // Entrar por la mampara de vidrio del Decanato hasta el centro de la oficina frente al escritorio
            yield return CaminarHasta(new Vector3(20.6f, 10.85f, -6.06f), 6.2f, 1.1f, 20f);
            // Plano showcase de la oficina hiperrealista y del Decano Miguel Peinado sentado trabajando!
            yield return MirarSuavementeA(decano.transform.position + Vector3.up * 1.15f, 1.6f);
            yield return CaminarHasta(new Vector3(22.5f, 10.85f, -4.4f), 4.6f, 1.1f, 6f);
            yield return MirarSuavementeA(decano.transform.position + Vector3.up * 1.15f, 1.2f);
            // Rescatar al Decano Ing. Miguel Peinado (PRIORIDAD MÁXIMA +500 pts) -> se levanta de su silla y sigue al jugador!
            decano.Interactuar(jugador);
            yield return MirarSuavementeA(decano.transform.position + Vector3.up * 1.35f, 1.2f);
        }

        // Entrar al Vicedecanato y rescatar al Vicedecano (+250 pts)
        PersonaRescatable vicedecano = BuscarComponentePorNombre<PersonaRescatable>("Rescatable_Vicedecano_FICCT");
        if (vicedecano != null)
        {
            yield return CaminarHasta(new Vector3(20.8f, 10.85f, 4.4f), 6.0f, 1.1f, 14f);
            yield return MirarSuavementeA(vicedecano.transform.position + Vector3.up * 1.1f, 1.3f);
            yield return CaminarHasta(new Vector3(22.5f, 10.85f, 4.4f), 4.6f, 1.1f, 6f);
            yield return MirarSuavementeA(vicedecano.transform.position + Vector3.up * 1.1f, 0.9f);
            vicedecano.Interactuar(jugador);
            yield return new WaitForSeconds(0.9f);
        }

        // Si el desorientado del Piso 3 está cerca en el hall, guiarlo también
        NPCModulo236 desP3 = BuscarComponentePorNombre<NPCModulo236>("Persona_Desorientada_P3");
        if (desP3 != null && desP3.PuedeInteractuar && Vector3.Distance(jugador.transform.position, desP3.transform.position) < 18f)
        {
            yield return CaminarHasta(desP3.transform.position, 6.2f, 1.7f, 8f);
            yield return MirarSuavementeA(desP3.transform.position + Vector3.up * 1.3f, 0.6f);
            if (desP3.PuedeInteractuar) desP3.Interactuar(jugador);
            yield return new WaitForSeconds(0.5f);
        }

        // =========================================================================
        // ESCENA 7: PISO 4 — AGACHARSE EN HUMO + FUEGO GRANDE INAPAGABLE + AUXILIAR (LAB 41)
        // =========================================================================
        FocoIncendio focoGrande41 = BuscarComponentePorNombre<FocoIncendio>("FocoGrande_Lab41_P4");
        PersonaRescatable auxLab = BuscarComponentePorNombre<PersonaRescatable>("Rescatable_Auxiliar_Lab41");

        // Subir a Piso 4 y AGACHARSE al entrar a la zona de humo de los laboratorios (demuestra daño reducido!)
        yield return CaminarHasta(new Vector3(0.5f, 14.45f, 1.8f), 6.4f, 1.2f, 20f);
        if (ctrlFPS != null) ctrlFPS.EstablecerAgachadoExterno(true);
        yield return CaminarHasta(new Vector3(-3.6f, 14.45f, 3.6f), 3.4f, 1.0f, 8f);

        if (focoGrande41 != null && ctrlExt != null)
        {
            if (!focoGrande41.EstaEncendido) focoGrande41.Encender();
            yield return MirarSuavementeA(focoGrande41.transform.position + Vector3.up * 0.7f, 0.6f);

            // Rociar 2.4s desde distancia segura (sin quemarse!) para mostrar que el extintor NO puede apagar fuegos GRANDES
            ctrlExt.DisparoExternoDemo = true;
            float tG = 0f;
            while (tG < 2.4f)
            {
                ApuntarInstantaneoA(focoGrande41.transform.position + Vector3.up * 0.7f, 8f);
                tG += Time.deltaTime;
                yield return null;
            }
            ctrlExt.DisparoExternoDemo = false;
            yield return new WaitForSeconds(0.4f);
        }

        if (auxLab != null)
        {
            // Acercarse al umbral de Lab 41 sin tocar el fuego grande y rescatar al Auxiliar de Laboratorio (+150 pts)
            yield return CaminarHasta(new Vector3(-2.6f, 14.45f, 4.6f), 3.6f, 1.1f, 6f);
            yield return MirarSuavementeA(auxLab.transform.position + Vector3.up * 1.2f, 1.2f);
            auxLab.Interactuar(jugador);
            yield return new WaitForSeconds(0.6f);
        }

        // Salir del humo del Piso 4 agachado y volver a ponerse de pie en el Hall Piso 4
        yield return CaminarHasta(new Vector3(1.5f, 14.45f, 1.2f), 3.6f, 1.2f, 6f);
        if (ctrlFPS != null) ctrlFPS.EstablecerAgachadoExterno(false);

        // =========================================================================
        // ESCENA 8: BAJADA A PB -> SALIDA PRINCIPAL BLOQUEADA (DERRUMBE + SHADER ROJO)
        //           -> SALIDA DE EMERGENCIA -> PUNTO DE ENCUENTRO -> PANTALLA DE RESULTADOS
        // =========================================================================
        // Acelerar ligeramente el paso de los rescatados para que bajen pegados al jugador en cámara
        PersonaRescatable[] todosResc = FindObjectsByType<PersonaRescatable>(FindObjectsSortMode.None);
        foreach (var pr in todosResc)
        {
            NavMeshAgent ag = pr.GetComponent<NavMeshAgent>();
            if (ag != null) ag.speed = 6.0f;
        }

        // Bajar por la gran escalera hasta el Hall de Planta Baja
        yield return CaminarHasta(new Vector3(13.5f, 0.1f, -0.3f), 6.2f, 1.3f, 24f);

        // Asegurar que el bloqueo dinámico de la Salida Principal esté activo y mostrarlo en cámara (derrumbe + señal roja Shader Graph!)
        BloqueoRutaDinamico bloqueo = FindFirstObjectByType<BloqueoRutaDinamico>();
        if (bloqueo != null && !bloqueo.EstaBloqueado)
            bloqueo.ActivarBloqueoAhora();

        yield return CaminarHasta(new Vector3(20.5f, 0.1f, -0.3f), 5.8f, 1.2f, 6f);
        yield return MirarSuavementeA(new Vector3(25.5f, 2.2f, -0.3f), 2.4f); // Mostrar derrumbe + letrero rojo parpadeando!

        // Evacuar por el Pasillo Continuo hacia la SALIDA DE EMERGENCIA (extremo Oeste entre baños)
        yield return CaminarHasta(new Vector3(-28.0f, 0.1f, -2.85f), 6.4f, 1.3f, 18f);

        // Rodeando hacia el PUNTO DE ENCUENTRO en la Plaza de Adoquines (lado Parqueo +Z)
        Transform puntoEnc = GameObject.Find("PuntoEncuentro_Centro")?.transform;
        Vector3 destinoPlaza = puntoEnc != null ? puntoEnc.position : new Vector3(4.0f, 0.05f, 16.5f);
        yield return CaminarHasta(destinoPlaza, 6.4f, 1.4f, 16f);

        // Girar hacia el edificio para ver a los rescatados (Decano, Vicedecano, Kenji, Docente, Auxiliar) llegar a salvo!
        yield return MirarSuavementeA(new Vector3(-12f, 1.6f, 10f), 1.4f);

        // Reunir a los rescatados rezagados en la acera exterior si alguno se retrasó en pisos altos para verlos entrar caminando a la plaza
        int idxOff = 0;
        foreach (var pr in todosResc)
        {
            if (pr.EstadoActual == PersonaRescatable.EstadoRescate.SiguiendoJugador)
            {
                float dist = Vector3.Distance(pr.transform.position, destinoPlaza);
                if (dist > 14f)
                {
                    NavMeshAgent ag = pr.GetComponent<NavMeshAgent>();
                    Vector3 entradaPlaza = new Vector3(-6.5f + idxOff * 1.4f, 0.05f, 12.2f);
                    if (ag != null && ag.enabled && NavMesh.SamplePosition(entradaPlaza, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                        ag.Warp(hit.position);
                    idxOff++;
                }
            }
        }

        // Esperar hasta que todos entren al Punto de Encuentro y salte automáticamente la Pantalla de Resultados (ÉXITO)
        float esperaFin = 0f;
        GestorSimulacroFICCT gestorSim = GestorSimulacroFICCT.Instancia;
        while (esperaFin < 11f)
        {
            bool todosASalvo = true;
            foreach (var pr in todosResc)
            {
                if (!pr.EstaASalvo) { todosASalvo = false; break; }
            }
            if (todosASalvo) break;
            esperaFin += Time.deltaTime;
            yield return null;
        }

        // Si todavía no se abrió el panel automáticamente (ej. 1 rescatado frenado en el borde), forzar llegada limpia
        foreach (var pr in todosResc)
        {
            if (!pr.EstaASalvo) pr.MarcarASalvo();
        }
        yield return new WaitForSeconds(0.5f);

        if (gestorSim != null)
        {
            gestorSim.FinalizarSimulacro(true, "¡Rescate PERFECTO! Salvaste al Decano Ing. Miguel Peinado y a todo el personal de la FICCT.");
        }

        // Mantener 5.5 segundos en la Pantalla de Resultados para que el docente lea el desglose completo de puntajes
        yield return new WaitForSeconds(5.5f);

        FinalizarYGuardarMeta("completado_exito");
    }

    void FinalizarYGuardarMeta(string estado)
    {
        grabando = false;
        float duracion = numeroFrame / (float)FPS;
        string meta = $"estado={estado}\nfps={FPS}\nframes={numeroFrame}\nduracion={duracion:F2}\ntiempo_alarma={tiempoInicioAlarma:F2}\n";
        File.WriteAllText(archivoMeta, meta);
        Debug.Log($"[DEMO] Grabación finalizada: {numeroFrame} frames ({duracion:F1}s) | estado={estado}");
        Application.Quit();
    }

    // =========================================================================
    // UTILIDADES DE NAVEGACIÓN SUAVE SOBRE NAVMESH Y CÁMARA CINEMATOGRÁFICA
    // =========================================================================
    IEnumerator CaminarHasta(Vector3 destino, float velocidad, float tolerancia, float maxSegundos)
    {
        NavMeshPath camino = new NavMeshPath();
        Vector3 origenNav = jugador.transform.position;
        Vector3 destNav = destino;

        if (NavMesh.SamplePosition(origenNav, out NavMeshHit hitOrig, 4.0f, NavMesh.AllAreas))
            origenNav = hitOrig.position;
        if (NavMesh.SamplePosition(destNav, out NavMeshHit hitDest, 4.0f, NavMesh.AllAreas))
            destNav = hitDest.position;

        if (!NavMesh.CalculatePath(origenNav, destNav, NavMesh.AllAreas, camino) || camino.corners.Length == 0)
        {
            yield break;
        }

        float tiempoTotal = 0f;
        int indice = 0;
        Vector3 ultimaPosCheck = jugador.transform.position;
        float timerAtasco = 0f;

        while (indice < camino.corners.Length && tiempoTotal < maxSegundos)
        {
            AbrirPuertasCercanasEnCamino();

            Vector3 esquina = camino.corners[indice];
            Vector3 actual = jugador.transform.position;
            Vector3 delta = esquina - actual;
            Vector3 deltaXZ = new Vector3(delta.x, 0f, delta.z);
            float distXZ = deltaXZ.magnitude;
            float distY = Mathf.Abs(delta.y);

            bool esUltima = (indice == camino.corners.Length - 1);
            float tolActual = esUltima ? tolerancia : 0.65f;

            if (distXZ <= tolActual && distY <= 1.6f)
            {
                indice++;
                timerAtasco = 0f;
                continue;
            }

            if (distXZ > 0.05f)
            {
                Vector3 dirXZ = deltaXZ / distXZ;
                // Rotación suave de cámara hacia la dirección de avance
                float targetYaw = Mathf.Atan2(dirXZ.x, dirXZ.z) * Mathf.Rad2Deg;
                yawActual = Mathf.LerpAngle(yawActual, targetYaw, Time.deltaTime * 6.5f);
                float targetPitch = Mathf.Clamp(-Mathf.Atan2(delta.y, Mathf.Max(0.8f, distXZ)) * Mathf.Rad2Deg * 0.45f, -18f, 18f);
                pitchActual = Mathf.Lerp(pitchActual, targetPitch, Time.deltaTime * 5f);
                AplicarRotacionCamara();

                Vector3 mov = dirXZ * (velocidad * Time.deltaTime);
                mov.y = -12f * Time.deltaTime; // Gravedad firme para bajar/subir rampas sin flotar
                if (cc != null) cc.Move(mov);
                else jugador.transform.position += new Vector3(mov.x, 0f, mov.z);
            }

            tiempoTotal += Time.deltaTime;
            timerAtasco += Time.deltaTime;
            if (timerAtasco >= 1.3f)
            {
                if (Vector3.Distance(jugador.transform.position, ultimaPosCheck) < 0.25f)
                {
                    // Avanza suavemente al siguiente vértice del NavMesh si un borde rozó el CharacterController
                    if (cc != null) cc.enabled = false;
                    jugador.transform.position = esquina + Vector3.up * 0.1f;
                    if (cc != null) cc.enabled = true;
                    indice++;
                }
                ultimaPosCheck = jugador.transform.position;
                timerAtasco = 0f;
            }

            yield return null;
        }
    }

    IEnumerator MirarSuavementeA(Vector3 objetivo, float duracion)
    {
        float t = 0f;
        while (t < duracion)
        {
            ApuntarInstantaneoA(objetivo, 5.5f);
            t += Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator EsperarMirando(Vector3 objetivo, float duracion)
    {
        yield return MirarSuavementeA(objetivo, duracion);
    }

    void ApuntarInstantaneoA(Vector3 objetivo, float suavizado)
    {
        Vector3 origen = cam != null ? cam.position : (jugador.transform.position + Vector3.up * 1.6f);
        Vector3 dir = objetivo - origen;
        if (dir.sqrMagnitude < 0.001f) return;

        float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float distHoriz = new Vector2(dir.x, dir.z).magnitude;
        float targetPitch = Mathf.Clamp(-Mathf.Atan2(dir.y, Mathf.Max(0.01f, distHoriz)) * Mathf.Rad2Deg, -65f, 65f);

        yawActual = Mathf.LerpAngle(yawActual, targetYaw, Time.deltaTime * suavizado);
        pitchActual = Mathf.Lerp(pitchActual, targetPitch, Time.deltaTime * suavizado);
        AplicarRotacionCamara();
    }

    void AplicarRotacionCamara()
    {
        jugador.transform.rotation = Quaternion.Euler(0f, yawActual, 0f);
        if (cam != null) cam.localRotation = Quaternion.Euler(pitchActual, 0f, 0f);
    }

    void AbrirPuertasCercanasEnCamino()
    {
        PuertaInteractiva[] puertas = FindObjectsByType<PuertaInteractiva>(FindObjectsSortMode.None);
        Vector3 posJ = jugador.transform.position;
        for (int i = 0; i < puertas.Length; i++)
        {
            PuertaInteractiva p = puertas[i];
            if (p == null || !p.EstaCerrada) continue;
            // Nunca reabrir la Puerta Corta-Humo del Piso 2 una vez cerrada por la misión
            if (p.EsPuertaCortaHumo) continue;
            if (Vector3.Distance(posJ, p.transform.position) <= 2.4f)
                p.Interactuar(jugador);
        }
    }

    T BuscarComponentePorNombre<T>(string nombreObj) where T : Component
    {
        GameObject go = GameObject.Find(nombreObj);
        return go != null ? go.GetComponent<T>() : null;
    }

    PuertaInteractiva BuscarPuertaCortaHumo()
    {
        PuertaInteractiva[] puertas = FindObjectsByType<PuertaInteractiva>(FindObjectsSortMode.None);
        foreach (var p in puertas)
        {
            if (p != null && p.EsPuertaCortaHumo) return p;
        }
        return null;
    }
}
