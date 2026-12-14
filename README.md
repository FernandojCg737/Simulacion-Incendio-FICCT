# Simulacro de Incendio — Módulo 236 FICCT (UAGRM) en Unity 6

Proyecto del **Segundo Parcial de Programación Gráfica**: simulacro de incendio jugable en primera persona ambientado en una réplica arquitectónica 1:1 de **5 niveles** (**Planta Baja + Pisos 1, 2, 3 y 4**) del **Módulo 236 de la Facultad de Ingeniería en Ciencias de la Computación y Telecomunicaciones (FICCT - UAGRM)**, desarrollado con **Unity 6.4 (`6000.4.9f1`)** y **Universal Render Pipeline (URP 17.4)**.

- **Video demostrativo de gameplay (2 min 08 seg):** [`Video/Video_Simulacro_FICCT_Modulo236.mp4`](Video/Video_Simulacro_FICCT_Modulo236.mp4)

---

## Controles

| Tecla / Control | Acción |
| :--- | :--- |
| **`W`, `A`, `S`, `D`** | Caminar / desplazarse |
| **Ratón** | Mirar alrededor y apuntar |
| **`Shift` izquierdo** | Correr (de pie) |
| **`C` (alternar) / `Ctrl` izquierdo (mantener)** | **Agacharse** (reduce el daño al cruzar humo denso: `3.5 HP/s` vs `12 HP/s` de pie) |
| **`E`** | **Interactuar** (recoger extintor, activar pulsador de alarma, abrir/cerrar puertas y puerta corta-humo, rescatar autoridades/docentes/auxiliar y guiar desorientados) |
| **`Clic Izquierdo` o `F`** | **Disparar extintor** (apaga fuegos pequeños; los fuegos grandes no se apagan) |
| **`Enter`** | Finalizar simulacro al estar dentro del **Punto de Encuentro** |
| **`R`** | Reiniciar simulacro (disponible en la pantalla de resultados) |
| **`Esc`** | Liberar / volver a bloquear el cursor del ratón |

---

## Misiones y Sistema de Puntaje Ponderado (Prioridad al Decano)

1. **Rescate Prioritario y Personal FICCT (5 personajes humanos articulados realistas):**
   - **`[PRIORIDAD MÁXIMA — +500 pts]` Decano Ing. Miguel Peinado (Piso 3 — Decanato):** oficina ejecutiva hiperrealista; sentado trabajando detrás de su escritorio. Al pulsar **`E`**, se levanta, sale al NavMesh y evacúa contigo. *(Es obligatorio salvarlo para aprobar la evacuación prioritaria.)*
   - **`[+250 pts]` Vicedecano FICCT (Piso 3 — Vicedecanato):** oficina ejecutiva; sentado trabajando en su escritorio.
   - **`[+150 pts]` Docente Ing. Kenji Kawaida Villegas (Piso 1 — Aula 14):** enseñando Programación Gráfica junto a la pizarra.
   - **`[+150 pts]` Docente FICCT (Piso 2 — Aula 23):** enseñando en aula.
   - **`[+150 pts]` Auxiliar de Laboratorio (Piso 4 — Lab 41):** trabajando junto a los equipos y rack de servidores.
2. **Activar el Pulsador de Alarma (`[+100 pts]` — Misión Extra 1):**
   - Localiza el pulsador rojo en **Planta Baja** o **Piso 2** y actívalo con **`E`** (si no se pulsa antes de `18 s`, el sensor automático activa la emergencia).
3. **Cerrar la Puerta Corta-Humo (`[+100 pts]` — Misión Extra 2):**
   - En el pasillo del **Piso 2**, cierra con **`E`** la **Puerta Corta-Humo** para frenar la oleada de fuego y humo hacia el Hall del Piso 2.
4. **Guiar estudiantes desorientados (`[+50 pts c/u]`):**
   - Dos estudiantes (chaleco amarillo en **Piso 1** y **Piso 3**) se desorientan al sonar la alarma; pulsa **`E`** para guiarlos a la salida.
5. **Usar el Extintor en fuegos pequeños (`[+50 pts c/u]`):**
   - Recoge un extintor rojo con **`E`** (PB, Piso 2 o Piso 4) con sistema **anti-clipping dinámico** (`SphereCast` en `LateUpdate()`) y mantén **Clic Izquierdo** para apagar fuegos pequeños. Los **fuegos grandes** en Lab 41/42 y Salida Principal no se apagan y obligan a evacuar.
6. **Evacuar al Punto de Encuentro:**
   - Cuando se derrumba la **Salida Principal**, evacúa por la **Salida de Emergencia** (pasillo entre baños) hasta el **Punto de Encuentro** en la Plaza de Adoquines para ver la **Pantalla de Resultados** con desglose de puntajes.

---

## Mapa de Requerimientos (Dónde está implementado cada punto)

| Requerimiento del Enunciado | Dónde está implementado |
| :--- | :--- |
| **1. Ambiente real Módulo 236 FICCT** (5 niveles fieles a los planos SVG y maqueta: PB abierta con columnas, Cancha izquierda, Parqueo/Biblioteca derecha, torre sobresaliente de escaleras en U, 2 ascensores embebidos, Decanato/Vicedecanato hiperrealistas P3, Auditorio y Labs 41–48 P4) | Escena `Assets/Scenes/Modulo236_FICCT.unity`, generador `Assets/Scripts/Editor/ConstructorModulo236.cs` y `Assets/Scripts/LimiteEscenario.cs`. |
| **2. Multitud en movimiento** (25 personas con NavMesh multi-piso, actividad normal previa, evacuación con velocidades/rutas variadas, 2 desorientados guiables con `E`) | `Assets/Scripts/Ambiente/NPCModulo236.cs`, `Assets/Scripts/Ambiente/GestorMultitud.cs`, `Assets/Scripts/Ambiente/MirarCamara.cs`, `Assets/Scenes/Modulo236_FICCT/NavMesh-Modulo236_FICCT.asset` e `Assets/Scripts/Editor/InstaladorFase3.cs`. |
| **3.1 Rescate de autoridades, docentes y auxiliar** (5 personajes humanos articulados con puntaje ponderado y prioridad máxima al Decano Miguel Peinado) | `Assets/Scripts/Misiones/PersonaRescatable.cs` e `Assets/Scripts/Editor/InstaladorFase4.cs` (`CrearPersonajeHumanoRescatable`). |
| **3.2 Misiones extra** (Pulsador de Alarma + Puerta Corta-Humo) | `Assets/Scripts/Misiones/PulsadorAlarmaInteractivo.cs`, `Assets/Scripts/Interaccion/PuertaInteractiva.cs`, `Assets/Scripts/Interaccion/IInteractuable.cs` e `Assets/Scripts/Interaccion/InteractorJugador.cs`. |
| **3.3 Pantalla de resultados, puntaje ponderado y reinicio** | `Assets/Scripts/Misiones/GestorSimulacroFICCT.cs`, `Assets/Scripts/Misiones/ZonaSeguraEncuentro.cs` y panel `HUD/HUD_Fase4/PanelResultados_FICCT`. |
| **4.1 Extintor (Raycast + partículas + anti-clipping)** | `Assets/Scripts/Emergencia/ExtintorRecogible.cs`, `Assets/Scripts/Emergencia/ControladorExtintor.cs` (`SphereCastNonAlloc` + retracción anti-clipping en `LateUpdate`) y `Assets/Scripts/Emergencia/FocoIncendio.cs`. |
| **4.2 Propagación por corrutinas + agacharse con daño diferencial** | `Assets/Scripts/Emergencia/PropagadorIncendio.cs` (4 oleadas por corrutinas frenadas por Puerta Corta-Humo), `Assets/Scripts/Emergencia/ZonaHumo.cs`, `Assets/Scripts/ControladorPrimeraPersona.cs` y `Assets/Scripts/Emergencia/SaludJugador.cs`. |
| **4.3 Ruta bloqueada dinámica con `NavMeshObstacle` (`Carve`)** | `Assets/Scripts/Emergencia/BloqueoRutaDinamico.cs` (derrumbe en Salida Principal a los `18 s` con `carving = true` y recálculo de ruta hacia Salida de Emergencia). |
| **4.4 Señalización con Shader Graph de 3 estados + corte de luz** | `Assets/Materiales/FICCT/SG_SenalSalidaFICCT.shadergraph`, `Assets/Scripts/Ambiente/SenalSalidaControlador.cs` (`MaterialPropertyBlock`: `Normal`, `Emergencia`, `SalidaBloqueada`) y `Assets/Scripts/Emergencia/LucesAlarma.cs` (apagón de luces normales y tubos LED). |

---

## Optimización de Rendimiento (Unity Profiler)

- `Physics.SphereCastNonAlloc` con buffer fijo `RaycastHit[16]` en `ControladorExtintor.cs` (`0 GC Alloc`).
- `MaterialPropertyBlock` + `Shader.PropertyToID` en `SenalSalidaControlador.cs` (sin clonar materiales).
- Caché de `LayerMask` en `Awake()` y actualización por cambio de estado (`dirty flags` + `StringBuilder`) en los textos `TextMeshProUGUI`.
- Luces puntuales interiores sin sombras dinámicas (`LightShadows.None`) para mantener FPS altos con los 5 pisos y 30 agentes `NavMeshAgent`.

---

## Cómo abrir en Unity y generar el ejecutable

- **Requisitos:** Unity 6.4 (`6000.4.9f1`) con URP 17.4, ProBuilder, AI Navigation e Input System.
- Abrir la carpeta `SimulacroIncendioFICCT` en Unity Hub y cargar `Assets/Scenes/Modulo236_FICCT.unity`.
- Menús de automatización en la barra superior **`FICCT`**:
  - `FICCT > ★ Reconstruir TODO (Modulo 236 Real + Fases 2, 3 y 4)`
  - `FICCT > 5. Generar Build Ejecutable Windows (.exe)` (compila en `../Build_Windows/SimulacroIncendioFICCT.exe`).
