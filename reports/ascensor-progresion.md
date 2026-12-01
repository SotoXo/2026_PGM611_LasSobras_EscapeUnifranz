# Ascensor y permisos de campaña

El ascensor comunica cinco destinos del catálogo de zonas. La reparación del circuito habilita el primer destino de Aulas. Los demás permisos se adquieren en orden y se conservan en el guardado de partida.

## Pisos y credenciales

| Destino y punto de llegada | Condición de entrada | Credencial disponible en el piso |
| --- | --- | --- |
| Planta baja · `entrada` · `from_aula2_elevator` | Retorno permitido. El circuito debe estar operativo para subir desde planta baja. | Pieza del circuito en los puntos existentes de planta baja. |
| Piso 2 · `aula2` · `from_elevator` | Resolver el circuito con su pieza. | Tarjeta del ascensor en `(24.01, 10.67)`. |
| Piso 3 · `piso3_aulas` · `from_elevator` | Tarjeta del ascensor del piso 2. | Fusible del ascensor en `(27.00, 15.74)`. |
| Piso 4 · `piso4_aulas` · `from_elevator` | Fusible del ascensor del piso 3. | Módulo del ascensor en `(12.21, 16.08)`. |
| Piso 5 · `piso5_aulas` · `from_elevator` | Módulo del ascensor del piso 4. | Autorización del núcleo en `(32.27, 16.08)`. |

Hall y ARCA tienen accesos de planta baja al mismo sistema. El selector usa Entrada como destino canónico de retorno. Simulación (`piso2`), Tecnología (`piso3`) y Laboratorio (`lab_software`) conservan su recorrido narrativo. La puerta del laboratorio hacia `nucleo_ia` exige la autorización de piso 5, `SecurityNodeDisabled` y `NucleoUnlocked`.

Las cuatro credenciales son objetos clave del inventario. Sus IDs de recogida coinciden con sus IDs de inventario. Los iconos reutilizan los sprites editables de tarjeta de mantenimiento, fusible, módulo de red y tarjeta de laboratorio.

## Integración con mapa y objetivos

| Datos | API y evento |
| --- | --- |
| Pisos, destinos y puntos de llegada | `ElevatorAccess.Floors` y `ElevatorAccess.FloorIndex(zoneId)`. |
| Acceso y motivo de bloqueo | `ElevatorAccess.IsAuthorized(state, index)` y `ElevatorAccess.ExplainBlock(state, zoneId)`. |
| Piso actual | `GameState.CurrentZoneId` con `GameState.LocationChanged`. |
| Destino y lectura temporal durante el viaje | `SceneFlowController.ActiveElevatorJourney` y `ElevatorJourneyChanged`. El valor vuelve a `null` cuando termina o se cancela. |
| Llegada completada | `SceneFlowController.ElevatorTravelCompleted(origen, destino)`, después de la apertura y la restitución de controles. |
| Recogida y permisos persistentes | `GameState.InventoryChanged` y `GameState.FlagChanged`. Los permisos son `ElevatorFloor2Authorized` a `ElevatorFloor5Authorized` y `ElevatorCoreAuthorized`. |
| Marcadores descubiertos | `MinimapTrackable2D.MarkerId` coincide con el ID de la credencial. `GameState.MapKnowledgeChanged` actualiza el conocimiento del mapa. |
| Objetivo pendiente | `NarrativeZoneObjectives` publica los pasos `<id>_buscar` y `<id>_recogido`. El texto de búsqueda omite el punto exacto. |

Las cargas normales aplican la misma autorización que el selector. La carga de una partida anterior puede retomar el checkpoint registrado antes de que existieran las nuevas credenciales. Los viajes siguientes aplican los permisos de la partida.

## Integración de ramas

Al integrar las escenas `Z07_Aula2` a `Z10_Piso5Aulas`, preserva el hijo `ProgresionAscensor` bajo el contexto de zona junto con los cambios de carritos y mapa. En `ZoneExitInteractable.cs`, conserva la autorización y el bloqueo de viajes junto con los requisitos narrativos de las puertas. En la rama de mapa y objetivos, conserva `GameplayModeController.AllowsPlayerInput` en la apertura del selector y en la comprobación de embarque al integrar `NarrativeController.cs` y `ElevatorDoorAnimation.cs`. `ElevatorProgressionSetup.Build` instala de nuevo las credenciales y el umbral en las escenas existentes.
