# 03 · Catálogo de objetos

Existentes (E) leídos de `Data/Narrative/Items`; nuevos (N) son propuestas sin implementar.

| Nombre | Estado | Categoría | Ubicación | Recogida | Acción y efecto | Tipo y aviso al jugador | Necesidad que cubre |
|---|---|---|---|---|---|---|---|
| Linterna | E | Ayuda | Junto a recepción (Entrada) | E | F enciende/apaga; ilumina la dirección de mirada | Reutilizable, no consume | Visibilidad |
| Llave de ARCA | E | Acceso | Cafetería (Hall) | E | Abre ARCA | Reutilizable | Progresión |
| Tarjeta de laboratorio | E | Acceso | Emitida en ARCA | Automática | Autoriza laboratorio | Reutilizable | Progresión |
| Tarjeta de mantenimiento | E | Acceso | Emitida en Piso 2 | Automática | Abre el gabinete del Hall | Reutilizable | Progresión |
| Batería portátil | E | Interacción | Sala dental (Entrada) | E | Alimenta el panel de Entrada | Consumible | Puzle de energía |
| Fusible de respaldo | E | Interacción | Piso 2 | E | Repara el circuito de Simulación | Consumible | Puzle |
| Módulo de red | E | Interacción | Gabinete del Hall | Con tarjeta | Se instala en Tecnología | Consumible | Puzle |
| Pieza del circuito | E | Interacción | Ascensor | E | Panel del ascensor | Único | Puzle |
| Lata de refresco | E | Ataque (distracción) | Expendedoras | 2 interacciones | G la lanza; los carritos investigan | Consumible, apilable, recuperable | Sigilo |
| **Pilas AA** | N | Recuperación | Aulas y oficinas | E | Recargan la linterna | Consumible; indicador de carga en el inventario | Tensión. **Requiere** que la linterna gaste batería (hoy no gasta) |
| **Botiquín** | N | Recuperación | Enfermería y Hall | E | Cura una herida | Consumible, limitado | **Requiere** crear un sistema de vida (hoy la derrota es de un golpe) |
| **Extintor** | N | Ataque | Pasillos | E | Aturde robots 4 s en cono corto | Limitado (2 usos); contador | Defensa activa |
| **Llave inglesa** | N | Interacción con el entorno | Taller | E | Abre cajas y paneles trabados | Reutilizable | Atajos opcionales |
| **Apuntes de clase** | N | Ayuda | Aulas | E | Revelan una pista de código en el diario | Único | Pistas |

**Comunicación de disponibilidad:** el icono se atenúa cuando se agota, hay contador en el inventario y un mensaje al recoger ("PILAS x1").
**Rocas (ver 07):** sirven de obstáculo para el Limpiador y para encaminar al jugador.
