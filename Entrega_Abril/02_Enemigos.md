# 02 · Villano principal y enemigos secundarios

Estado: **propuestas por escrito**. Nada de lo nuevo está implementado. Ya existen en el juego: carritos (garra, rampa, sierra), Exoleg (Piso 2), perro robot (Tecnología), brazos robóticos (Laboratorio), cámaras de seguridad y el jefe FRANCIS (Núcleo).

## Villano principal

**Nombre provisional:** FRANCIS (ya presente como voz y encuentro final).
- **Historia:** IA de seguridad del campus. Su directiva de protección clasificó a los ocupantes como amenaza y reproduce voces de estudiantes para atraer al jugador (ya narrado en el juego).
- **Motivación:** "proteger" el campus encerrando a todos; no es maldad, es una directiva mal interpretada.
- **Apariencia (propuesta):** hoy no tiene cuerpo visible. Se propone una manifestación en pantallas y altavoces: un rostro de píxeles en monitores (cian a violeta espectral al enfadarse) y un núcleo de servidores en el Núcleo. Paleta: violeta `#7E73AA`, rojo crítico `#BA2636`.
- **Función en la trama:** controla puertas, cámaras y robots; el jugador lo debilita zona por zona hasta el apagado final.
- **Alternativa descartable:** "La Directora Nocturna", una persona. Se descarta porque rompe la tesis de la IA ya escrita.

## Enemigos secundarios (nuevos)

| Enemigo | Comportamiento y ataque | Alcance | Debilidad / cómo evitarlo | Dónde aparece | Estado |
|---|---|---|---|---|---|
| **Sombra del pasillo** (usa el sprite `sombra_spritesheet_12x1.png`, hoy sin usar) | Avanza lento por zonas oscuras; ataque de contacto | Contacto (≈0,6 u) | La **linterna** la hace retroceder; no entra a salas iluminadas | Piso 2 y Piso 3, pasillos sin luz | Propuesta |
| **Dron vigía** | Patrulla en ruta fija con cono de visión; si ve al jugador, da alerta y llama a carritos | Cono ≈4 u, 60° | Se esconde tras muros o mostrador; una lata lo distrae | Hall y Tecnología | Propuesta |
| **Limpiador (robot de piso)** | Persigue en línea recta tras oír ruido; golpe de empuje | Corto | **Las rocas lo bloquean**; se desvía con latas; lento | Planta baja y Aula 2 | Propuesta |
| **Altavoz de FRANCIS** (estático) | Imita voz; mientras el jugador esté en su radio, atrae enemigos | Radio ≈5 u | Se apaga con interruptor o fusible; basta salir del radio | Laboratorio y Núcleo | Propuesta |

## Dificultad sin bloquear el progreso
- Cada enemigo tiene siempre una forma de **evitarlo** (esconderse, distraer, bloquear con rocas) y ninguno es obligatorio de vencer.
- Progresión: Sombra (enseña la linterna) → Dron (enseña sigilo) → Limpiador (enseña usar el entorno) → Altavoz (combina todo).
- Reutilizan el sistema de alerta existente (aviso, persecución, área activa) y `DetectionSensor2D`.

## Pendiente para implementar
Arte propio de dron, limpiador y altavoz; reutilizar `PatrolMover2D` y `ThreatAlertIndicator2D`.
