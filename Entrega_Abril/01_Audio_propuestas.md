# 01 · Audio: selección de sonidos

**Carpeta:** `Assets/_Project/Audio/Propuestas_Abril/` (27 WAV mono, 24 kHz). Se escuchan directamente en Unity (doble clic en el Project) y se comparan las variantes A/B antes de enlazarlas en `ProjectAudioHooks`.

## Honestidad sobre las fuentes
No hubo acceso a internet para buscar ni descargar sonidos de bibliotecas. Todos los archivos son **originales sintetizados** (ruido filtrado, senos y envolventes), igual que los 38 WAV existentes. No hay autor externo, enlace ni atribución. Si el equipo prefiere sonidos reales, las fuentes habituales con licencia libre son freesound.org (filtrar CC0) y kenney.nl (CC0); **no se verificaron ni se descargaron**. Si se añaden, registrar aquí fuente, enlace, autor, licencia y atribución (columnas ya presentes en `01_Audio_catalogo.csv`).

## Lista de uso previsto
| Archivo | Evento | Duración | Bucle | Volumen sugerido | Nota |
|---|---|---|---|---|---|
| `paso_concreto_a.wav` | Pasos del jugador sobre pasillo de concreto (variante A; alternar A/B para evitar repetición) | 0.22 s | No | 0.45 | Reproducir cada 0.38 s al caminar; variar pitch ±5% |
| `paso_concreto_b.wav` | Pasos del jugador sobre pasillo de concreto (variante B; alternar A/B para evitar repetición) | 0.22 s | No | 0.45 | Reproducir cada 0.38 s al caminar; variar pitch ±5% |
| `paso_baldosa_a.wav` | Pasos del jugador sobre baldosa de laboratorio (variante A; alternar A/B para evitar repetición) | 0.22 s | No | 0.45 | Reproducir cada 0.38 s al caminar; variar pitch ±5% |
| `paso_baldosa_b.wav` | Pasos del jugador sobre baldosa de laboratorio (variante B; alternar A/B para evitar repetición) | 0.22 s | No | 0.45 | Reproducir cada 0.38 s al caminar; variar pitch ±5% |
| `paso_alfombra_a.wav` | Pasos del jugador sobre alfombra de aula (variante A; alternar A/B para evitar repetición) | 0.22 s | No | 0.45 | Reproducir cada 0.38 s al caminar; variar pitch ±5% |
| `paso_alfombra_b.wav` | Pasos del jugador sobre alfombra de aula (variante B; alternar A/B para evitar repetición) | 0.22 s | No | 0.45 | Reproducir cada 0.38 s al caminar; variar pitch ±5% |
| `puerta_chirrido_a.wav` | Abrir puerta de aula/oficina (aguda) | 1.2 s | No | 0.5 | Sustituye o se mezcla con door.wav |
| `puerta_chirrido_b.wav` | Abrir puerta pesada de laboratorio (grave y lenta) | 1.6 s | No | 0.5 | Para accesos del Piso 3 |
| `puerta_portazo.wav` | Cerrar puerta con fuerza / cierre al ser perseguido | 0.7 s | No | 0.65 | Atrae enemigos cercanos si se usa como ruido |
| `ascensor_campanilla.wav` | Llegada del ascensor al piso (ding de dos notas) | 1.6 s | No | 0.5 | Se reproduce junto a elevator_arrive.wav |
| `ascensor_motor_bucle.wav` | Motor del ascensor durante el viaje (bucle) | 3.6 s | Sí | 0.35 | Bucle sin corte audible (fundido interno 0.4 s) |
| `recoger_objeto.wav` | Recoger objeto genérico (llave, tarjeta, libro) | 0.35 s | No | 0.55 | Complementa pickup.wav |
| `recoger_pila.wav` | Recoger pila (tres notas ascendentes) | 0.5 s | No | 0.55 | Evento de pila recogida |
| `pila_insertar.wav` | Insertar pila en la linterna (clic doble metálico) | 0.4 s | No | 0.5 | Al recargar la linterna |
| `linterna_on.wav` | Encender linterna (tecla F) | 0.27 s | No | 0.5 | Reemplazar o mezclar con cue FlashlightOn |
| `linterna_off.wav` | Apagar linterna | 0.12 s | No | 0.5 | Cue FlashlightOff |
| `linterna_bateria_baja.wav` | Aviso de batería baja de la linterna (parpadeo eléctrico) | 1.2 s | No | 0.45 | Se repite cada 8 s con batería <20 % |
| `ataque_golpe_a.wav` | Ataque cuerpo a cuerpo del enemigo (garra/sierra) | 0.5 s | No | 0.6 | Sincronizar con el impacto, no con el inicio de la animación |
| `dano_jugador_a.wav` | Daño leve al jugador | 0.35 s | No | 0.6 | Una vida restante: usar dano_jugador_b |
| `dano_jugador_b.wav` | Daño grave / última vida | 0.9 s | No | 0.65 | Seguido de latido |
| `latido_vida_baja.wav` | Latido con vida baja (bucle 1 s) | 1.0 s | Sí | 0.5 | Aumentar volumen al bajar vida |
| `roca_empujar.wav` | Arrastre de roca/escombro (si se vuelve empujable) | 1.0 s | No | 0.4 | Opcional; las rocas actuales son estáticas |
| `roca_impacto.wav` | Lata o robot golpea una roca | 0.8 s | No | 0.5 | Cue CanImpact si el objetivo es una roca |
| `apagon_cae.wav` | Caída de energía de una zona | 2.0 s | No | 0.65 | Evento de apagón |
| `ambiente_zumbido_bucle.wav` | Ambiente de pasillo con zumbido de fluorescentes | 7.5 s | Sí | 0.25 | Bucle: fundido interno de 0.5 s entre final e inicio; sin clic |
| `tension_drone_bucle.wav` | Capa de tensión cuando hay un enemigo cerca | 11.5 s | Sí | 0.3 | Bucle: fundido interno de 0.5 s entre final e inicio; sin clic |
| `tension_riser.wav` | Subida de tensión antes de aparecer el villano | 3.0 s | No | 0.5 | Antes de la persecución |

## Cobertura pedida
Pasos (concreto, baldosa, alfombra), puertas (chirrido, portazo), ascensor (campanilla, motor), recogida y uso de objetos (objeto, pila, insertar pila, linterna), ataque y daño, y eventos de escenario (apagón, roca). Ambiente y tensión: zumbido de fluorescentes, drone de tensión y riser previo al villano.

## Pendiente
- Los archivos **no están conectados** al juego: faltan los bindings en `ProjectAudioHooks` (enum `AudioCue`) y asignarlos al mixer.
- Los niveles de volumen son sugerencias; no se probaron en partida.
- Los bucles tienen fundido interno de 0,5 s; confirmar en juego que no se oye el corte.
