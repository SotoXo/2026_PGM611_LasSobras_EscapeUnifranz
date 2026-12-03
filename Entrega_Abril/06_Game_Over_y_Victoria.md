# 06 · Pantallas de Game Over y Victoria

**Existentes:** `Art/UI/GameOver/pantalla gameover.png` ("GAME OVER", CONTINUAR, SALIR AL MENU) y `Art/UI/Victory/PantallaVictoria.png` (corona, "VICTORIA", VOLVER MENU), ambos en rojo o verde saturado sobre negro. Código en `GameFlowView` (botones `retryButton`, `defeatMenuButton`, `victoryCreditsButton`, `victoryMenuButton`).

**Mockups:** `06_mockup_game_over.png` y `06_mockup_victoria.png` (320×180 escalados ×4, fuente PixelTerror 5×7, paleta del proyecto).

## Game Over: "SIN SEÑAL"
- **Condición:** `ShowDefeat` (contacto con amenaza); se muestra la causa (`DefeatReason`).
- **Composición:** título rojo con gotas de sangre arriba, subtítulo ámbar "FRANCIS cerró el acceso", dos botones centrados.
- **Botones:** REINTENTAR (último punto) → último checkpoint; VOLVER AL MENÚ → `MainMenu`.
- **Contraste:** texto claro sobre fondo `#090E14`; botón seleccionado con borde cian.

## Victoria: "ACCESO LIBRE"
- **Condición:** `QueueVictory` tras apagar a FRANCIS y salir por la vía de emergencia.
- **Mensaje:** "FRANCIS fue apagado. El campus recupera la luz."
- **Botones:** VER CRÉDITOS → créditos; VOLVER AL MENÚ → `MainMenu`. Coinciden con los botones del código.

## Observaciones
- El arte actual de Victoria solo tiene "VOLVER MENU"; debe añadir el botón de créditos.
- Los mockups no están integrados en Unity; hay que pasarlos a arte final y asignarlos a las pantallas existentes.
- Los textos sin tilde del arte actual ("MENU") conviene corregirlos.
