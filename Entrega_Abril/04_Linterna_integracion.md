# 04 · Linterna en la mano

**Código:** `Scripts/Player/PlayerFlashlightVisual.cs` (nuevo) y `PlayerVisionController.cs` (editado). **Sprite:** `Resources/Flashlight/linterna_mano.png` (derivado de `Art/Items/linterna.png`). **Tests:** `Tests/EditMode/PlayerFlashlightVisualTests.cs`.

## Cómo funciona
- Se muestra al tener la linterna; gris si está apagada, normal si está encendida.
- La posición de la mano se toma de una tabla por dirección (frente, espalda, izquierda, derecha) y fotograma (0 a 2), leyendo el número del nombre del sprite del Animator.
- Delante del cuerpo salvo al mirar hacia arriba, donde va detrás.
- El haz de luz nace de la punta de la linterna; el trazado anti-pared existente se mantiene.
- El jugador vive en la escena Bootstrap, así que la linterna lo acompaña en las transiciones de escenario.

## Sin verificar (no se abrió Unity)
- Que compile y que los tests pasen.
- Que la mano coincida en cada fotograma (medida a ojo, ±1 px). Ajustar la tabla `HandOffsets` si se ve separada.
- Que no se superponga mal con la expresión del frente (el sprite frontal tiene lienzo distinto, 23×25).
- Que el material y la capa de orden coincidan con los del jugador.
