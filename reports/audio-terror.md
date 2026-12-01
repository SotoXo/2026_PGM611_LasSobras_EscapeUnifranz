# Audio de terror de EscapeUNIFRANZ

Audio de partida en `feature/limber-audio-terror` (`680d7a0`). Integración aplicada a la carpeta principal `C:/Users/Usuario/EscapeUNIFRANZ`, con sus cambios locales de historia, mapa, carritos y ascensor. Proyecto Unity 6000.3.16f1. Las asignaciones nuevas viven en [HorrorAudioCatalog.asset](../Assets/_Project/Resources/Audio/HorrorAudioCatalog.asset). Las escenas y prefabs conservan sus referencias. El menú y Bootstrap conservan sus instancias de `ProjectAudioHooks`.

## Archivos y procedencia

- [Catálogo por evento](audio-catalogo.csv) con clip original, recurso en Unity, bus, escena o sistema, ganancia de fuente, variante y perfil de reproducción.
- [Inventario analizado](audio-inventario.csv) con 146 pares WAV/OGG del ZIP y 45 WAV del proyecto. Incluye formato, duración en ambas presentaciones, pico, RMS, energía diferencial y distribución temporal de energía de los WAV. Se midió la señal, incluidos pasos y transitorios de la interfaz. La percepción, el balance de mezcla y los bucles quedan para escucha manual.
- `Assets/_Project/Audio/SFX` y `Audio/Ambience` contienen los efectos y fondos incorporados. `Audio/Campaign` conserva sus archivos originales y sus GUID. El catálogo actualizado usa pistas derivadas del paquete para menú, exploración, descubrimiento, peligro, persecución, núcleo, victoria y derrota.
- Se usan 87 de las 146 fuentes únicas del paquete. Las parejas WAV/OGG cuentan una sola vez. Los WAV de origen están identificados por clip en el catálogo y en los metadatos del importador. Hay variantes de pasos, impactos, gotas, interfaz, cierres y descargas. Los efectos de criatura seleccionados se reprocesaron como actuadores y fallos eléctricos.
- Los efectos sintetizados que continúan en el catálogo incluyen respiración, pulso y algunas resonancias de lata. Los fondos nuevos combinan fragmentos del paquete, filtrado y tonos bajos. En el menú, `UmbralCampus` y `VigilanciaMenu` entran simultáneamente por Music y Ambience. La primera interferencia ambiental se programa entre 2,8 y 4,5 segundos.
- El [README original del paquete](../Assets/_Project/Audio/Licenses/RetroHorrorSFXPack.txt) acredita a Chris Lucas «oGnomo» y documenta CC0 1.0 Universal. Los recursos previos se identifican por su procedencia en el repositorio. El repositorio incluye `Tools/generate-campaign-audio.cjs` para las pistas y efectos que éste genera. Para los WAV previos restantes se conserva su procedencia en el historial de Git.
- El motor de mezcla se actualizó en `ProjectAudioHooks.cs`. Se añadieron `HorrorAudioCatalog.cs`, `IntroAudioTrack.cs` y `HorrorAudioCatalogTests.cs`. Los puntos de integración están en `Core/GameFlowController`, `UI`, `Player`, `Hazards`, `World`, `Narrative`, `Encounters/FrancisSystemNodeInteractable` y `Map/CampusMapView`. El commit de la rama enumera cada archivo creado y modificado.

## Cobertura

| Funcionalidad | Implementación disponible en esta rama | Pendiente o condición |
| --- | --- | --- |
| Menú y opciones | Música oscura, viento, zumbido e interferencia espaciada. Foco por entrada, apertura y cierre de panel, cambios de ajustes y comienzo de partida con fundido. | Escuchar los niveles en auriculares y móvil. |
| Introducción | Ambiente y eventos para las tres pantallas existentes. Pista separada de marcas para los seis planos animados, con control de intensidad y cancelación. | Conectado al reloj de los seis planos de `IntroCinematic` en el proyecto principal. |
| Tutorial y campaña | Ambiente de práctica, de recepción y zonas interiores. Cambios de escena, reaparición y retorno con limpieza de voces y fundidos. | Recorrer el tutorial y comprobar cambios de zona y reaparición. |
| Jugador | Pasos por distancia efectiva, familias separadas de pasos para suelo duro, madera, polvo, exterior e interior, cadencia adaptable, respiración por esfuerzo, linterna, daño y golpe terminal. | No hay estado de sprint en la base. La cadencia y la respiración usan velocidad real, que ya varía con entrada analógica. |
| Inventario y objetos | Latas llenas y vacías, lanzamiento, impactos de suelo, pared y blindaje, llaves, tarjetas, objetos de misión, uso válido y error. Liberación del paso de llave en el evento de inventario. | Comprobar que cada origen se oye a su distancia real. |
| Carritos | Motor ligado a desplazamiento, alerta, persecución, reinicio, colisión, inmovilización, daño y destrucción. El audio usa el estado de simulación independientemente de la iluminación del sprite. | Enganches integrados con la visibilidad y el comportamiento actuales. |
| Pisos y maquinaria | Ambiente propio para planta baja y pisos 2 a 5, laboratorios, núcleo y práctica. Ventilación localizada en el cuarto de servicios del laboratorio y servidor de Francis. | Verificar balance y transición en parejas de escenas contiguas. |
| Terror y tensión | Base de exploración, alertas y persecuciones reales, pulso asociado al peligro y a las vidas, recuperación progresiva. Interferencias y golpes espaciados en exploración. | Ajuste auditivo de los niveles y de los intervalos. |
| Ascensor | Llamada al habilitar selector, selección, confirmación o denegación, desbloqueo, apertura y cierre, tracción con vibración, llegada y limpieza al cancelar. | Enganches integrados con la cabina y el selector actuales. |
| Puzles | Inicio, selección de puerto, progreso válido, error y finalización en los puzles de terminal. Instalación, giro, falta de pieza y desbloqueo en el circuito del ascensor. | Integrado con la placa rediseñada. |
| Mapa y objetivos | Abrir, cerrar, seleccionar sector, cambio de objetivo, consecución cuando hay progreso cuantificado y accesos desbloqueados por el estado real. | Integrado con las pestañas de piso y sector del mapa rediseñado. |
| Francis y final | Patrón de señal electrónica en contacto, cortes de energía, descubrimiento del núcleo, alarmas y fases de desactivación. Derrota y victoria con su propia pista, limpieza del peligro y botones de reinicio/retorno. | Escuchar la llegada al núcleo y el fundido a victoria de principio a fin. |

## Mezcla, espacio y presupuesto

Se usa `EscapeUNIFRANZ.mixer`. `Master` controla el nivel general. `Music` lleva pistas y capas de tensión, `Ambience` lleva fondos y ventilación, `SFX` lleva acciones, entorno, amenazas y efectos de cinemática, `UI` lleva botones y notificaciones, y `Voices` lleva las señales electrónicas de Francis. `GameOptions` sigue aplicando sus seis parámetros expuestos, su silencio y las preferencias guardadas. El nivel general predeterminado sigue en 80 %.

La espacialización usa el plano XY del jugador y mantiene la cámara como oyente de Unity. `SpatialBlend = 0` y `DopplerLevel = 0`. La fuente se coloca en el evento y la ganancia sigue una curva suave desde 1,1 unidades hasta 12 para efectos, 9 para motores y 7 para maquinaria. El paneo se limita a ±0,66 en efectos, ±0,52 en motores y ±0,56 en maquinaria. La tracción de cabina es centrada, con prioridad 48 y reducción progresiva del fondo durante el viaje.

El sistema usa hasta ocho voces de mundo, tres de interfaz, tres motores de carrito y una fuente de maquinaria. Hay dos voces para fundir música, dos para fundir el ambiente del sector, tres capas de edificio, dos capas de peligro y una voz de tracción. Máximo de 25 fuentes de reproducción simultánea para este sistema. Las voces se crean según demanda y se reutilizan. Las señales críticas pueden reemplazar efectos menos prioritarios. Los carritos elegibles se evalúan cada 0,12 s con la lista de la zona. Las posiciones de impactos se conservan mientras suenan. El azar sonoro tiene su propia secuencia.

Las pistas largas y el viento usan Vorbis en streaming. Los bucles breves de motor, tracción y ambientes usan Vorbis comprimido en memoria. Los golpes cortos e interfaz usan PCM precargado. Los perfiles por defecto se heredan en Standalone y Android. La pausa atenúa música y fondos, suspende los efectos del mundo y mantiene la interfaz. Los motores y la maquinaria salen del presupuesto activo al alejarse o dejar de corresponder a la escena. No se realizan raycasts de oclusión.

La tensión combina avisos temporales ya emitidos por cámaras y narrativa, los estados alerta/persecución de los carritos y la salud real. La mezcla deriva progresivamente a la capa de persecución. Perder al enemigo inicia una recuperación más lenta que el ascenso. El rango de los motores sirve para mezclar los emisores, mientras que la tensión musical depende de una reacción de amenaza real o de la salud. Los fondos se atenúan con la tensión y recuperan su nivel cuando baja.

## Integración en el proyecto abierto

- `IntroCinematic` activa el ambiente, avanza la pista con el tiempo normalizado de cada plano y corta sus efectos al saltar, finalizar o desactivar la vista. Bootstrap mantiene la referencia a la cinemática de seis planos y al selector de ruta del proyecto actual.
- El mapa reproduce un clic al cambiar de piso o sector. Los carritos registran sus motores a partir del movimiento real. El selector de ascensor reproduce selección y confirmación, el circuito reproduce instalación y error, y la tracción termina en llegada, cancelación o cierre del viaje.
- Las pruebas y la compilación de Windows de la integración se ejecutan sobre una copia de los Assets, Packages y ProjectSettings actuales. El editor abierto conserva el destino Android.

## Verificación de la versión actual

El editor abierto en `C:/Users/Usuario/EscapeUNIFRANZ` recompiló con su destino Android. El catálogo cargó 106 asignaciones, y Bootstrap mostró una referencia al prefab de historia animada con seis planos. El primer plano es «UNIFRANZ / EXTERIOR». Durante la reproducción observada en Unity, los clips `VientoNocturno` y `VibracionMetalDistante` estaban activos.

La compilación de Windows se generó desde la copia de los archivos actuales en `.utmp/audio-integracion/qa`. Su manifiesto incluyó los 103 clips derivados del paquete, el prefab animado, `CampusNoche.png` y el selector de ruta. Pasaron 346 de 346 pruebas Edit Mode. El medidor WASAPI del ejecutable registró un pico de 0,1584 en el menú. El ejecutable actual está en `.utmp/audio-integracion/Builds/Windows-Actual/EscapeUNIFRANZ.exe`.

## Comprobaciones y escucha pendiente

- Unity 6000.3.16f1 con destino Windows x64 compiló el proyecto y ejecutó 308 pruebas Edit Mode. Pasaron las 308, incluidas las 8 comprobaciones del catálogo de audio.
- Unity se abrió con destino Android y la compilación del proyecto en modo batch salió con código 0. Quedan pendientes una build instalable y la validación en dispositivo.
- La comprobación estática encontró un oyente activo en el menú y uno en Bootstrap. Ninguna escena de zona habilitada declara su propio oyente. Todas las llamadas de reproducción del runtime pasan por el gestor de audio.
- Resultados locales en `Library/audio-final-editmode.xml`, `Library/audio-final-editmode.log` y `Library/audio-android.log`. No se entró en Play Mode.

La auditoría de Edit Mode comprueba clips, variantes, perfiles de carga, rutas de mezcla, parámetros expuestos y oyentes de las escenas configuradas. Los escenarios de tiempo real quedan pendientes de escucha. El catálogo y el inventario permiten reproducir la selección.

En una partida de revisión, comprobar la llegada a la introducción y su omisión en los seis planos, posiciones y balance en estéreo, pasos al empujar una pared, diferencias entre latas, motores tras un apagón, detención del motor de cabina al llegar y recuperación tras perder una persecución. Confirmar silencio, volumen por bus, pausa con interfaz, reanudación, reinicio, muerte y victoria. Medir voces y tiempo de CPU en el Audio Profiler en una persecución y en el viaje de ascensor en Windows y Android.

El paquete aporta material ambiental y efectos. Las pistas de campaña se construyeron con ese material y capas tonales. La respiración agitada usa síntesis de ruido filtrado. Si se requiere foley humano para el jugador, el recurso pendiente es una respiración normal y otra agitada separadas, secas, sin voz ni entorno, en mono.
## Revisión con la mayoría del paquete

Los 87 sonidos de origen alimentan 92 eventos o fondos del catálogo. El ambiente de menú empieza al cargar la primera escena. Los fondos de recepción, aulas, laboratorio, práctica y núcleo tienen sus propias mezclas. Las pisadas de material granular se procesaron como crujidos de polvo para los pisos altos. Las variantes evitan una repetición inmediata del mismo clip. Los goteos, ruidos de conducto y vibraciones metálicas entran en posiciones virtuales a intervalos durante la exploración.

Edit Mode pasó 313 de 313 pruebas. El manifiesto de Unity confirmó 103 de 103 clips derivados del paquete en la build, a partir de 87 originales. En el menú del ejecutable, el medidor WASAPI registró 25 de 36 muestras por encima de 0,003 y un pico de 0,2333. La comprobación de presencia cubre todo el catálogo, y la medición de salida cubre el menú.

El ejecutable de esta revisión está en `Builds/Windows-Paquete/EscapeUNIFRANZ.exe`. El ejecutable del seguimiento anterior conserva su ubicación para diferenciar ambas versiones.

## Seguimiento del silencio en Windows

La carga de preferencias recupera el valor predeterminado de cada canal si el volumen guardado queda fuera de 0–1 o no es un número válido. Los valores válidos, incluido cero, y la preferencia de silencio conservan su comportamiento. Se añadieron cuatro pruebas de regresión. La suite Edit Mode pasó 312 de 312 pruebas.

Se generó `Builds/Windows/EscapeUNIFRANZ.exe` y se ejecutó como aplicación Windows. El medidor WASAPI de la sesión del proceso observó ocho muestras con señal superior a 0,003 y un pico de 0,0838 en el menú. El ejecutable se conserva en el worktree de audio. No se entró en Play Mode del editor.
