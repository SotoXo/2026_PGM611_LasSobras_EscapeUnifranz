# 05 · Análisis de personajes y objetos actuales

## Ya funciona
| Recurso | Estado actual | Observación | Propuesta | Prioridad |
|---|---|---|---|---|
| Protagonista (4 direcciones × caminar/reposo, 3 fotogramas, 32 px) | Funciona con `PlayerOfficial.controller` | El sprite frontal tiene lienzo de 23×25, los demás 32×32 | Unificar lienzo | Baja |
| Linterna (objeto, ícono, luz) | Funciona; ahora también se ve en la mano | Mano estimada a ojo | Revisar en Unity | Alta |
| Carritos garra, rampa, sierra | Funcionan con atlas de 192×640 | Comparten comportamiento base | Variar velocidad y alcance | Media |
| Latas y expendedoras | Funcionan | Distracción recuperable | Mantener | — |
| Llave, tarjetas, fusible, módulo, pieza | Funcionan en puzles | Ver iconos abajo | — | — |
| Audio (38 WAV + 27 propuestas) | 38 conectados | Las 27 propuestas no están enlazadas | Enlazar tras escuchar | Media |

## Falta o está incompleto
| Recurso | Estado actual | Observación | Propuesta | Prioridad |
|---|---|---|---|---|
| Íconos de tarjetas, módulo de red y fusible | Sin ícono (3) o repetido (fusible usa el de la batería) | Se ve en blanco en el inventario | **Hecho:** PNG exportados desde `.aseprite` y asignados a los 4 assets. Verificar en Unity | Alta |
| Sprite de la sombra | Existe `sombra_spritesheet_12x1.png`, ninguna escena lo usa | Recurso sin función | Usarlo como enemigo del pasillo (ver 02) | Media |
| Sistema de vida | No existe; la derrota es de un golpe | Impide botiquín e indicador de vida | Decidir si se crea | Alta |
| Pantalla de Victoria | El arte tiene un solo botón; el código espera créditos y menú | Inconsistencia | Ver 06 | Alta |
| Arte de Exoleg, perro robot, brazos, FRANCIS | No localicé sprites propios en `Art/Characters` | Verificar | Confirmar con el equipo | Media |
| Pilas AA y rocas | Sprites nuevos, sin colocar en escenas | Falta ubicarlos | Colocar prefabs de rocas | Media |
