# 07 · Rocas y pilas (8 bits)

| Archivo | Tamaño | Uso |
|---|---|---|
| `Art/Environment/Rocks/roca_pequena.png` | 32×24 | Obstáculo bajo |
| `Art/Environment/Rocks/roca_mediana.png` | 40×32 | Obstáculo medio, con musgo |
| `Art/Environment/Rocks/roca_grande.png` | 48×40 | Bloquea pasillos |
| `Art/Items/pila_disponible.png` | 32×32 | Pila en el suelo |
| `Art/Items/pila_recogida.png` | 32×32 | Huella punteada tras recogerla |

- Fondo transparente, filtro Point, 64 píxeles por unidad como los demás objetos, paleta gris del proyecto (`paleta_sangre_gris.gpl`).
- **Rocas:** prefabs `Roca_*.prefab` con `RockObstacle2D`, que ajusta un collider al 86 % del ancho y 45 % de la altura de la base.
- **Pilas:** uso propuesto para recargar la linterna, **sujeto a decidir** que la linterna gaste batería. Hoy no gasta.
- **Sin verificar:** que se distingan sobre los fondos del juego y que los prefabs carguen sin error.
