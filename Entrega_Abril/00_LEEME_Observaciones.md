# Entrega de Abril: observaciones generales

**Nada se probó en Unity** (no se pudo abrir el editor). Abre el proyecto con Unity 6000.3.16f1, deja compilar y revisa la consola.

## Contenido
| Tarea | Archivo |
|---|---|
| Audio | `01_Audio_propuestas.md` + `.csv`; WAV en `Assets/_Project/Audio/Propuestas_Abril` |
| Enemigos | `02_Enemigos.md` |
| Objetos | `03_Objetos.md` |
| Linterna | `04_Linterna_integracion.md` + código |
| Análisis | `05_Analisis_recursos.md` |
| Diapositivas | `08_Diapositivas.pptx`: deck **nuevo** de 8 láminas (el zip no traía la original). Imágenes reales del juego; implementado vs propuesta marcado en cada ficha |
| FRANCIS robótico + jump scare | Ver sección abajo |
| Game Over y Victoria | `06_*` |
| Rocas y pilas | `07_Rocas_y_pilas.md` |

## Cambios en archivos existentes
`PlayerVisionController.cs` (luz desde la punta), y los assets `fuse`, `network_module`, `lab_card`, `maintenance_card` (ícono nuevo).

## Hallazgos
No existe sistema de vida; la linterna no gasta batería (decisión de diseño); el arte de Victoria no coincide con el código.

## Dónde pueden fallar
Los `.meta` y prefabs nuevos se escribieron a mano; si Unity reporta error, reimporta el asset. Las manos de la linterna pueden requerir ajuste.

## FRANCIS robótico y jump scare (añadido)
- **Diseño:** humanoide robótico inspirado solo en rasgos genéricos (saco café, lentes que brillan, pelo oscuro despeinado, juntas en cuello y boca). No copia el rostro de ninguna persona real.
- **Sprites:** `Art/Characters/Enemies/Francis/francis_sprites.png` (4 direcciones x 3 fotogramas, 32x32, pivote en los pies, cortados en 12 sprites `francis_<dir>_<n>`). **No están asignados** al encuentro del jefe: eso requiere editar la escena Núcleo en Unity.
- **Jump scare:** `Scripts/UI/DefeatJumpScare.cs`, activado desde `GameFlowView.Render` al entrar en la pantalla de derrota. 80 ms de negro, cara de FRANCIS que crece con temblor, destello y grito (`Resources/JumpScare/`), ~1 s en total. Respeta *Reducir destellos* (sin destello ni temblor).
- **Sin verificar:** compilación, cortes de sprites, volumen del grito y que el susto no se dispare dos veces al reintentar.

## Villanos, puzzles y botones de terror (añadido)
Ver `10_Villanos_Puzzles_Jumpscares.md`. Nuevos recursos en `Art/Characters/Enemies/Secundarios`, `Art/UI/HorrorButtons` y `Resources/JumpScare`. Los mockups de Game Over y Victoria se rehicieron con el estilo del menú. La presentación `08_Diapositivas.pptx` **no** incluye todavía estas novedades.

## Villanos implementados (añadido)
Dron, limpiador, altavoz y profesor tienen ya comportamiento, colisión y captura con jump scare (`SecondaryEnemy2D`, `SecondaryEnemyDirector`). **Sin probar en Unity.** Si algo falla al abrir, revisa la consola; los puzzles y los botones de terror siguen pendientes.
