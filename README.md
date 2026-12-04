# ManzanaTierraVR — Unity 6 / Quest 3 y 3S

Experiencia educativa en Realidad Virtual: una **manzana que se descompone por niveles** y una **Tierra de 60 cm que se abre por capas**, en una habitación blanca minimalista. Todo el contenido (mallas, texturas, materiales y escena) se genera por código, de modo que el proyecto es fácil de regenerar y no depende de assets binarios externos.

---

## 1. Requisitos

| Elemento | Versión / dato |
|---|---|
| Unity | **6000.6.6f1** (Unity 6 LTS) |
| Render | **URP** móvil, sin sombras, sin HDR, sin postprocesado |
| XR | **OpenXR 1.19.0**, XR Management 4.7.0, XR Hands 1.10.0, XR Interaction Toolkit 3.7.0 |
| Dispositivo | Meta **Quest 3 / Quest 3S** (Android, Vulkan, IL2CPP, ARM64) |
| Fuente TMP | LiberationSans SDF (importada en `Assets/TextMesh Pro`) |
| Destino | `Builds/ManzanaTierraVR.apk` |

El proyecto se creó fuera de OneDrive para evitar bloqueos de sincronización:
`C:\Users\fedik\UnityProjects\ManzanaTierraVR`.

---

## 2. Estructura

```
Assets/
├─ Scenes/ManzanaTierra.unity          Escena principal (generada)
├─ Scripts/
│  ├─ Core/                            Lógica runtime
│  │  ├─ AppBootstrap.cs               Arranque XR, FFR, 72 Hz, botones B/Y
│  │  ├─ AppleExperience.cs            Niveles 0-3 de la manzana
│  │  ├─ PlanetExperience.cs           Apertura y capas del planeta
│  │  ├─ ParticleCloud.cs              Instanciado GPU de células/moléculas/átomos
│  │  ├─ LabelSystem.cs                Etiquetas TMP 3D tipo billboard
│  │  ├─ GrabSystem.cs                 Agarre con pellizco / seguimiento de mano
│  │  ├─ VRInput.cs                    Mando y hand tracking (InputDevices + XR Hands)
│  │  ├─ HmdPoseDriver.cs              Pose de la HMD
│  │  ├─ MoleculeFactory.cs            H₂O, fructosa, celulosa y átomos CPK
│  │  ├─ MeshUtil.cs / AppleShape.cs / PlanetShape.cs   Geometría procedural
│  │  ├─ RoomBuilder.cs                Habitación, pedestales y sombras
│  │  ├─ WorldButton.cs / AudioManager.cs / DebugHud.cs
│  ├─ Editor/                          Herramientas de configuración y build
│  │  ├─ ProjectSetup.cs               OpenXR, URP, IL2CPP/Vulkan, input
│  │  ├─ SceneBuilder.cs               Construye la escena completa
│  │  ├─ TextureFactory.cs / MaterialFactory.cs / BuildTools.cs
├─ Shaders/                            ParticleCloud, Molecule, UnlitTransparent, Atmosphere
├─ Generated/ContentLibrary.asset      Materiales/texturas/fuente compartidos
├─ Settings/Mobile_RPAsset.asset       URP móvil
└─ XR/Settings/                        Perfiles OpenXR y rasgos Meta
AgentScripts/                          Runners temporales usados por Unity Pipeline
Builds/ManzanaTierraVR.apk             APK generado
```

---

## 3. Regenerar la configuración y la escena

En el Editor hay un menú propio:

1. `ManzanaTierra → 0. Configurar proyecto`
2. `ManzanaTierra → 2. Construir escena`
3. `ManzanaTierra → 3. Verificar build`
4. `ManzanaTierra → 4. Construir APK`

Si trabajas desde la CLI con Unity Pipeline:

```powershell
$p = "C:\Users\fedik\UnityProjects\ManzanaTierraVR"
unity command script recompile --project-path $p
unity command script run --file AgentScripts/SetupAndBuildScene.cs `
  --entry SetupAndBuildScene.Run --project-path $p --timeout 240
```

> **Importante:** `ProjectSetup` fuerza `selectedBuildTargetGroup = Android`. La validación de OpenXR de Unity usa ese valor (no `activeBuildTarget`); si se queda en `Standalone`, `MetaQuestFeature` no existe para ese grupo y el build falla con `NullReferenceException`. También fija `activeInputHandler = 1` (Input System Package, New), porque `Both` no es compatible con Android y genera advertencias de rendimiento.

La escena coloca al usuario en el origen, mirando hacia `+Z`:

- Manzana: `(-0,18, 1,45, 0,58)` m — a ~60 cm, al alcance del brazo.
- Planeta: `(0,40, 1,50, 0,78)` m — diámetro 60 cm.
- Botones `Descomponer`, `Recomponer` y `Abrir planeta` a ~45-60 cm, bajo los objetos.

---

## 4. Controles

### En Quest (mandos Touch / Touch Plus)

| Acción | Control |
|---|---|
| Descomponer la manzana (nivel 0 → 1 → 2 → 3) | **Gatillo** (o botón *Descomponer*) |
| Recomponer / cerrar el planeta | **B/Y** (o botón *Recomponer*) |
| Abrir/cerrar el planeta | **Gatillo** sobre el planeta (o botón *Abrir planeta*) |
| Girar el planeta | Empujarlo con la mano o el mando |
| Sacar una capa | Pellizcar la capa y tirar de ella; suelta para que vuelva |
| Girar una molécula o átomo | Pellizcarlo y mover la mano; suelta para que vuelva a su sitio |
| Acercar/empujar partículas | Mover la mano abierta cerca de la nube de partículas (shader instanciado) |

### Hand tracking

El proyecto usa XR Hands. Si el sistema no reconoce la pinza, se puede	forzar el modo mando desde la Configuración de Quest; el código admite ambas fuentes simultáneamente (`HandSource.Controller` / `HandSource.Hand`).

### Atajos de teclado (solo Editor / build de desarrollo)

| Tecla | Acción |
|---|---|
| `Espacio` | Descomponer un nivel |
| `B` | Recomponer / cerrar planeta |
| `1` … `4` | Ir directamente al nivel 0, 1, 2 o 3 |
| `O` | Abrir/cerrar planeta |
| `R` | Reiniciar manzana y planeta |

El HUD muestra FPS y el estado actual.

---

## 5. Contenido por niveles

| Nivel | Elementos |
|---|---|
| 0 — Entera | Piel, Pulpa, Semillas, Tallo |
| 1 — Células | Célula, Pared celular, Núcleo |
| 2 — Moléculas | Agua (H2O), Fructosa, Celulosa |
| 3 — Átomos CPK | Carbono (C), Hidrógeno (H), Oxígeno (O) |

Planeta: **Corteza, Manto, Núcleo externo, Núcleo interno, Atmósfera y Océanos**. Las etiquetas aparecen al apuntar/acercarse, son billboards TMP con línea guía corta y usan nombres breves para mantenerse legibles (~20 px/grado).

---

## 6. Build e instalación

### Desde el menú del Editor

`ManzanaTierra → 4. Construir APK` → `Builds/ManzanaTierraVR.apk`.

### Desde CLI

```powershell
$p = "C:\Users\fedik\UnityProjects\ManzanaTierraVR"
unity command script run --file AgentScripts/RunBuild.cs `
  --entry RunBuild.Apk --project-path $p --timeout 1800
```

### Instalar en el visor

```powershell
adb devices
adb install -r "C:\Users\fedik\UnityProjects\ManzanaTierraVR\Builds\ManzanaTierraVR.apk"
```

Si el visor tiene instalada una versión anterior con otro certificado, desinstálala antes:

```powershell
adb uninstall com.fedik.manzanatierra
adb install "C:\Users\fedik\UnityProjects\ManzanaTierraVR\Builds\ManzanaTierraVR.apk"
```

Para abrir la app directamente:

```powershell
adb shell monkey -p com.fedik.manzanatierra -c android.intent.category.LAUNCHER 1
```

---

## 7. Rendimiento y verificación en Quest

### Objetivo

- **72 fps estables** (objetivo ideal 90 fps).
- Menos de **300 draw calls** y menos de **1 M triángulos**.
- Menos de **1-3 ms** en `Update`.
- Sin asignaciones por frame: las partículas se reconstruyen solo al cambiar de nivel.
- Iluminación horneada + una direccional sin sombras.
- FFR (`foveatedRenderingLevel = 2`), **Latency Optimization = Prioritize Input Polling** y ASW del sistema si hace falta.

> Unity OpenXR solo expone `TryGetDisplayRefreshRate(out float)` en esta versión; **no hay setter**. El visor decide 72 Hz por defecto. Para solicitar 90 Hz haría falta la extensión `XR_FB_display_refresh_rate` (Meta XR SDK). `AppBootstrap.prefer90Hz` queda como documentación de esa intención.

### Medición recomendada

1. Instala **OVR Metrics Tool** desde Meta Quest Store y activa la superposición de FPS / GPU / CPU.
2. Alternativamente, conecta el visor por USB y usa **Unity Profiler** (`Profiler → Android Player`), filtrando por `Rendering`, `Scripts` y `GC.Alloc`.
3. Recorre los cuatro niveles de la manzana, abre/cierra el planeta y agarra algunos objetos para calentar el pipeline.
4. Anota:
   - FPS medio y percentil 1 % (bajadas).
   - `DrawCalls` y `Triangles` en el Profiler.
   - `GC.Alloc` por frame (debe ser 0 tras la inicialización).
   - Consumo de batería y temperatura tras 10 minutos.

### Ajustes rápidos si baja el FPS

| Síntoma | Ajuste |
|---|---|
| GPU limitada | Subir FFR a 3 en `AppBootstrap` (`display.foveatedRenderingLevel = 3f`) |
| Muchos draw calls | Reducir `MaxParticles` en `ParticleCloud` o el número de lotes (ahora 1023 instancias/lote) |
| CPU limitada | Bajar complejidad de `AppleShape.CreateBody` (rings/segments) y `PlanetShape` |
| Calor / batería | Bajar resolución de render en `Mobile_RPAsset` (`RenderScale = 0,9`) |
| 72 Hz inestables | Activar ASW en el visor y mantener 72 Hz como objetivo |

---

## 8. Solución de problemas

| Problema | Causa / solución |
|---|---|
| `NullReferenceException` en `MetaQuestFeature.CreateValidationRules` al compilar | `selectedBuildTargetGroup` en `Standalone`. Ejecuta `ProjectSetup.Run()` (ya lo corrige). |
| `Active Input Handling is set to "Both"` en Android | `ProjectSetup` fija el modo **Input System (New)**; los atajos usan `Keyboard.current`. |
| `Dynamic Batching has been removed` | `m_SupportsDynamicBatching` debe ser `0` en `Mobile_RPAsset`. `ProjectSetup` lo aplica. |
| `GameObject references runtime script in scene file` | La clase MonoBehaviour debe estar en un archivo con su mismo nombre (`HmdPoseDriver.cs`, `FloatBob.cs`). Ya corregido. |
| `AppleLeaf: abnormal mesh bounds` | Se producía con `sin(π)` negativo por precisión; se usa `Mathf.Max(0f, ...)`. Ya corregido. |
| No aparecen etiquetas con subíndices | La fuente LiberationSans no tiene `₂`; se usa `H2O` en lugar de `H₂O`. |
| `There are no audio listeners` | La cámara principal lleva `AudioListener`. Ya corregido. |
| El visor no entra en 90 Hz | Limitación del paquete OpenXR indicada arriba; es normal que se quede en 72 Hz. |
| MCP de Unity sin conexión | El bridge remoto `http://127.0.0.1:8080/mcp` no estaba disponible durante el desarrollo; se usó Unity Pipeline en su lugar. |

---

## 9. Notas de implementación

- Las partículas se dibujan con `Graphics.DrawMeshInstanced` en lotes de **1023**; la CPU solo reconstruye las matrices al cambiar de nivel.
- `VRInput` consulta `InputDevices` para mandos y `XR Hands` para articulaciones, sin Input Actions ni LINQ en el bucle.
- Las etiquetas son TMP 3D con `billboard` hacia la cámara, línea guía corta y fundido suave.
- La habitación es una caja con normales invertidas y se combina con `StaticBatchingUtility.Combine`.
- Toda la geometría procedural se crea en `MeshUtil`, `AppleShape`, `PlanetShape` y `MoleculeFactory`.

---

**Estado:** proyecto configurado, escena generada y APK compilado para Quest 3/3S. Para validar al 100 % la sensación de agarre y los FPS, abre la app en el visor siguiendo el apartado 7.
