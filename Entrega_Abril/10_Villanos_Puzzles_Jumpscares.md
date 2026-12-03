# 10 · Villanos, puzzles y jump scares nuevos

Todo es **propuesta** salvo los recursos gráficos y de audio, que ya están en el proyecto (ver "Qué ya está en el zip"). Nada está conectado a las escenas ni probado en Unity.

Tema: un campus de electrónica donde la IA FRANCIS controla todo. Los enemigos nuevos son máquinas del campus (dron, limpiador, altavoz) más uno humano-robótico (profesor), y cada uno enseña una regla distinta al jugador.

## Villanos

| Enemigo | Idea de terror | Regla que enseña | Cómo se evita | Zona sugerida |
|---|---|---|---|---|
| **FRANCIS** (jefe) | Cara en monitores que te sigue; sabe tu nombre | Todo está vigilado | Apagarlo por fases | Núcleo |
| **Sombra del pasillo** (sprite existente sin uso) | Solo avanza en la oscuridad | La luz protege | Linterna: retrocede | Piso 2 y 3 |
| **Dron vigía** (nuevo) | Un ojo rojo que gira; si te ve, chilla y llama a los demás | El sigilo | Esconderse, lata como distracción | Hall, Tecnología |
| **Limpiador** (nuevo) | Robot de piso que persigue el ruido, con un motor que ruge | Hacer ruido tiene precio | Rocas lo bloquean; lata lo desvía | Planta baja, Aula 2 |
| **Altavoz Eco** (nuevo) | Imita la voz de un estudiante y llama tu nombre | No creer en lo que oyes | Salir de su radio, apagarlo con fusible | Laboratorio, Núcleo |
| **Profesor estático** (nuevo) | Solo se mueve cuando no lo iluminas | Mirar importa | Mantener la linterna sobre él | Aula 2, Piso 3 |

**Dificultad progresiva sin bloquear:** cada enemigo es evitable y ninguno hay que vencerlo. La progresión sugerida es Sombra → Dron → Limpiador → Altavoz → Profesor → FRANCIS.

## Jump scares

Se disparan al perder, con la cara del enemigo que te atrapó (`DefeatJumpScare.NextFace = "dron"`, etc.). Todos duran cerca de 1 s, empiezan con 80 ms de negro y respetan *Reducir destellos*.

| Causa de la derrota | Cara | Sonido | Detalle |
|---|---|---|---|
| FRANCIS | Cara robótica gritando | Grito electrónico + golpe grave | Lentes brillantes |
| Dron | Ojo rojo enorme | Chillido agudo | Pupila que se contrae |
| Limpiador | Cara de caja con dientes | Motor rugiendo | Cepillos abajo |
| Altavoz | Cono rojo como boca | Voz distorsionada | Ondas cian |
| Profesor | Máscara de tiza agrietada | Chirrido de tiza | Ojos rojos |

Reglas de diseño: máximo un susto por derrota, nunca durante un puzzle sin pérdida real, y volumen limitado por el volumen maestro del juego.

## Puzzles propuestos

| # | Puzzle | Mecánica | Pista | Si fallas | Recompensa | Enemigo ligado |
|---|---|---|---|---|---|---|
| 1 | **Cableado de colores** (Laboratorio) | Unir 4 pares de cables por color | Diagrama pegado en el pizarrón | Chispazo, ruido que atrae al Limpiador | Abre puerta del laboratorio | Limpiador |
| 2 | **Tinta que solo se ve con la linterna** | El código de la caja fuerte aparece solo bajo el haz | Una palabra escrita en el pizarrón | Nada, es de exploración | Código de 4 dígitos | Sombra |
| 3 | **Compuertas lógicas** (Núcleo) | Combinar interruptores con AND/OR para encender 3 luces | Tabla de verdad en un libro | La luz se apaga y avanza FRANCIS | Acceso al servidor | FRANCIS |
| 4 | **Sintonizar la radio** | Girar una perilla hasta oír una voz clara que dicta un número | Frecuencia en un papel | El Altavoz Eco repite tu posición | Código de ascensor | Altavoz |
| 5 | **Orden de fusibles** | Reponer 3 fusibles en el orden del pizarrón | Orden en un aula | Se resetea y suena una alarma | Restaura la luz de una zona | Dron |
| 6 | **Congelar al profesor** | Cruzar el aula sin dejar de alumbrar al profesor | Aviso en una nota | Jump scare del profesor | Atajo al Piso 3 | Profesor |
| 7 | **Atraer y bloquear** | Lanzar una lata para que el Limpiador choque con una roca y abra el paso | Roca bloqueando un pasillo | Persecución corta | Acceso a un objeto opcional | Limpiador |

Los puzzles 1, 3 y 5 refuerzan el tema de electrónica; el 2 y el 6 usan la linterna que ya está en el juego.

## Estilo de botones (como la pantalla de inicio)

12 imágenes en `Art/UI/HorrorButtons/` (placa 176×36, fuente PirataOne, texto rojo y gotas), en estados normal, hover y pressed: Reintentar, Menú principal, Ver créditos y Volver al menú. Se construyeron sobre la capa de placa del arte del menú, así que coinciden con "Jugar", "Nueva partida", etc. Los mockups `06_mockup_game_over.png` y `06_mockup_victoria.png` ya usan este estilo.

## Implementación de los villanos (nueva, sin probar en Unity)

Código: `Scripts/Hazards/SecondaryEnemy2D.cs` y `SecondaryEnemyDirector.cs`. No hace falta tocar ninguna escena: el director crea los enemigos al cargarse cada zona, sobre el punto de un mini-auto o una cámara que ya exista.

| Zona | Enemigos |
|---|---|
| Z01_Hall | Dron |
| Z03_Piso2 | Limpiador, Dron |
| Z04_Piso3 | Profesor, Altavoz |
| Z05_LabSoftware | Altavoz, Dron |
| Z07_Aula2 | Profesor, Limpiador |

Para moverlos o quitarlos, edita la tabla `Plans` en `SecondaryEnemyDirector.cs`.

- **Dron:** orbita 2,5 u; si te ve a menos de 4,5 u con línea libre, te persigue a 2,8 y te atrapa. Vuela (ignora muros al moverse), pero los muros bloquean su visión.
- **Limpiador:** patrulla ±3 u; si te ve a menos de 5 u, te persigue a 2,6. Tiene collider: las **rocas y muros lo bloquean**.
- **Altavoz:** fijo con collider. Si te quedas a menos de 5 u más de 2,5 s, avisa y manda al dron y al limpiador a tu posición (cada 12 s).
- **Profesor:** te sigue a 1,9 solo cuando **no** lo iluminas con la linterna encendida (cono de 6 u y 70°). Si lo iluminas, se congela.
- **Derrota:** al tocarte se llama a `GameSessionController.RequestDefeat` con la cara de ese enemigo; el jump scare se activa y el reintento usa el checkpoint de la zona.

### Qué NO está hecho
- **Los 7 puzzles** siguen solo diseñados.
- **Botones de terror** no asignados en `GameFlowView`.
- **Sombra del pasillo** no implementada.
- **Sin probar:** posiciones de aparición (pueden caer junto a un muro), velocidades y rangos, que el sprite se vea con la iluminación y el orden de capas, y que el enemigo no empuje al jugador al chocar.
- Los 4 enemigos no guardan estado entre reinicios: reaparecen al recargar la zona.

## Qué ya está en el zip
- Sprites en `Art/Characters/Enemies/Secundarios` (y la copia que usa el código en `Resources/SecondaryEnemies`).
- 4 caras y 4 gritos en `Resources/JumpScare/` (más la de FRANCIS).
- Botones de terror en `Art/UI/HorrorButtons/`.
- `DefeatJumpScare.cs` con `NextFace`.
