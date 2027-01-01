<p align="center"><img src="docs/portada.png" alt="SinixZero: tu Windows 11, a cero"></p>

<p align="center">
  <a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="https://img.shields.io/github/v/release/proyect-cpu/SinixZero?include_prereleases&label=beta&color=3ee0e6" alt="Última beta"></a>
  <a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="https://img.shields.io/github/downloads/proyect-cpu/SinixZero/total?label=descargas&color=4d96ff" alt="Descargas"></a>
  <img src="https://img.shields.io/badge/Windows-11-4d96ff" alt="Windows 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licencia-MIT-7c6cff" alt="Licencia MIT"></a>
</p>

<p align="center"><b>Lleva Windows 11 a cero:</b> sin telemetría, Copilot, avisos de Edge, anuncios ni servicios que no usas.<br>
Creado por <a href="https://github.com/proyect-cpu">sinixmo</a> · <a href="https://github.com/proyect-cpu/SinixZero/releases"><b>Descargar</b></a> · <a href="README.en.md">English</a></p>

![Recorrido por SinixZero](docs/demo.webp)

- **99 ajustes explicados.** Cada uno dice qué cambia, qué pierdes y si es seguro, moderado o inseguro.
- **Se puede deshacer, también todo de una vez.** Guarda el valor original antes de cada cambio y te enseña el antes y el después.
- **Vigila.** Si una actualización de Windows deshace un ajuste, te avisa.
- **Limpia el disco y la memoria**, y te enseña qué va a borrar antes de hacerlo.
- **Pesa poco.** Es un solo `.exe`, sin instalar nada: unos 76 MB al abrirlo y 17 MB en segundo plano.

> **Es una beta.** Se ha probado en pocos equipos. Lee en las [notas de la versión](NOTAS.md) qué está probado, qué falla y qué no se puede deshacer.

## Probarlo

1. Descarga el `.zip` de [Releases](https://github.com/proyect-cpu/SinixZero/releases) y descomprímelo.
2. Para verlo **sin cambiar nada en tu equipo**, abre una terminal en esa carpeta y ejecuta la demo:

```powershell
.\SinixZero.exe --demo
```

3. Cuando quieras usarlo de verdad, abre `SinixZero.exe`.

<details>
<summary>Más capturas</summary>

![Lista de ajustes](docs/ajustes.png)
![Lo que cambió Windows Update](docs/update.png)
![Limpieza](docs/limpieza.png)
![Arranque](docs/arranque.png)
![Tema claro](docs/claro.png)

</details>

## Qué incluye

- **Inicio:** cuántas cosas te quedan para llegar a cero, el procesador, la memoria y el disco en vivo, y lo siguiente que conviene hacer.
- **Ajustes:** telemetría, Copilot e IA, Edge, anuncios, rendimiento, juegos, servicios, apps y personalización.
- **Windows Update:** qué ajustes se deshicieron, qué valor cambió y qué se instaló justo después de verlo bien por última vez. También muestra qué actualizaciones fallaron y por qué.
- **Arranque:** apaga los programas que se abren con Windows, también los de la Tienda.
- **Limpieza:** borra restos de Windows, navegadores, juegos y programas. También encuentra archivos grandes, duplicados y programas que ocupan mucho.
- **Memoria:** cómo se reparte la RAM, qué programa la ocupa y cuánto se gana al liberarla. Puede vigilarla en segundo plano con unos 17 MB.
- **Reparar:** deshace todos los ajustes de una vez, guarda una página con cada valor de antes y de ahora, y abre las herramientas de reparación de Microsoft.

## Modos

- **Recomendado** marca todo lo seguro que conviene en tu equipo.
- **Juego** marca lo mismo y tres ajustes más para jugar, frena lo que tienes de fondo durante la partida y bloquea los ajustes que apagan algo que Vanguard (Valorant y League of Legends) puede exigir. Hoy es uno: la integridad de memoria. Si tienes Vanguard instalado, SinixZero empieza en este modo.

Ningún modo marca solo la integridad de memoria, porque apagarla baja tu protección. En Inicio, **Vanguard** comprueba lo que [pide Riot](https://support.riotgames.com/riot/performance/vanguard-security-requirements): TPM 2.0, Secure Boot, integridad de memoria, VBS e IOMMU. SinixZero nunca toca los servicios de Vanguard.

### Qué hace el modo Juego mientras juegas

Cuando hay un juego a pantalla completa, pone los programas de fondo en **modo eficiencia** y les baja la prioridad. Al salir, cada uno vuelve a como estaba. Lo hace el segundo plano, sin permiso de administrador (`src/Juego.cs`).

- **Cuánto ayuda**, medido con un programa de prueba que reparte trabajo en 6 hilos, en un portátil con un Core Ultra 7 155H y sin enchufar:

| Lo que hay de fondo | Sin frenar | Frenado |
| --- | --- | --- |
| Casi nada trabajando | 55 img/s | 55 img/s |
| 8 tareas a medio ritmo | 55 img/s | 68 img/s |
| Todos los núcleos ocupados | De 2 a 11 img/s | 104 img/s |

- No es un juego real, y en otro procesador cambiará. **Si no tienes nada trabajando detrás, no gana nada.**
- No cierra programas. No toca el juego ni su carpeta, Windows, Vanguard, los antitrampas, las llamadas, el sonido, lo que graba, los mandos ni lo que marques con **No tocar**.
- Recomienda además tres ajustes que el modo Recomendado no marca: aceleración del ratón, teclas especiales y el botón central del mando.
- No toca trucos sin base, como Nagle, el temporizador o las prioridades del Registro.

## Qué se recomienda

El modo **Recomendado** marca los ajustes seguros que convienen en tu equipo. No marca:

- Los de apariencia o costumbre, como la posición de la barra de tareas.
- Los que pueden borrar datos tuyos, como quitar Solitario.
- Quitar animaciones y transparencias, si tienes más de 8 GB de memoria.
- Desactivar la grabación de juegos, si tienes la app Xbox.
- Los que rompen Windows Insider, si participas en él.

**Todo lo seguro** marca cada ajuste seguro sin excepciones.

## Niveles de riesgo

| Nivel | Qué significa |
| --- | --- |
| **Seguro** | No rompe funciones habituales. Lo que pierdes aparece en el ajuste. |
| **Moderado** | Puedes perder algo que quizá uses, como la impresora o Game Pass. |
| **Inseguro** | Baja la protección de tu equipo. Nunca se marca solo y tienes que aceptar el riesgo. |

## Usarlo

1. Abre `SinixZero.exe`. Para probarlo sin cambiar nada, usa `SinixZero.exe --demo`.
2. Pulsa **Dejarlo en cero**, elige un perfil o marca ajustes uno a uno. **Ver qué cambia** muestra cada valor exacto.
3. Acepta el permiso de administrador y pulsa **Aplicar**.

Para volver atrás, pulsa **Deshacer** en el ajuste, o **Reparar > Deshacer todo**. SinixZero guarda el valor original antes de cada cambio en `C:\ProgramData\SinixZero\originales.json`. No borres ese archivo si quieres poder deshacer.

Las apps desinstaladas no se recuperan con **Deshacer**: hay que instalarlas otra vez desde Microsoft Store, y sus datos locales se pierden.

## Limpieza

| Parte | Qué hace | ¿Se puede recuperar? |
| --- | --- | --- |
| **Archivos sobrantes** | Mide cachés, temporales, registros e informes de fallos. Eliges qué borrar y puedes ver los archivos antes. | No |
| **Archivos grandes** | Busca archivos tuyos de más de 100 MB. | Sí, van a la papelera |
| **Duplicados** | Compara el contenido, no el nombre. No te deja borrar todas las copias. | Sí, van a la papelera |
| **Programas** | Los ordena por tamaño y abre el desinstalador de cada uno. | Hay que reinstalarlos |

- Los temporales se borran cuando tienen más de 2 días.
- **Los trabajos guardados en la carpeta Temp no se borran.** Una carpeta se aparta entera si tiene algo usado en los últimos 2 días, código, documentos, un proyecto, vídeo, audio o imágenes de peso. **Ver apartadas** te dice cuáles son y por qué. Es una regla por tipo de archivo: revisa con **Ver archivos** si guardas ahí algo poco común.
- Se saltan los archivos en uso y los programas abiertos. Tampoco se siguen enlaces a otras carpetas.
- El historial, las cookies y la papelera nunca vienen marcados. Las contraseñas y los marcadores no se tocan.
- **Reconoce programas que no conoce.** Muchos llevan dentro el motor de Chrome o el de Firefox y ordenan su caché igual: Zen, Opera, Obsidian, los lanzadores de juegos… Se buscan por esa forma y solo se ofrece la caché, nunca sesiones ni datos.
- **Lo que está abierto se salta**, y te lo dice. Si es un navegador, Steam u otro programa del catálogo, puede pedirle que se cierre, como si pulsaras la X. Solo si tú aceptas.
- Al terminar ves cuánto liberó cada cosa y cuánto no se pudo borrar por estar en uso.
- **No hay limpiador del Registro.** Microsoft [no da soporte a esos programas](https://support.microsoft.com/topic/microsoft-support-policy-for-the-use-of-registry-cleaning-utilities-0485f4df-9520-3691-2461-7b0fd54e8b3a).
- En **Reparar** puedes quitar piezas antiguas de Windows Update y la instalación anterior de Windows.

## Memoria

![Memoria](docs/memoria.png)

**Liberar memoria** mira un segundo qué procesos trabajan y suelta solo los que están en reposo. Lo decide proceso a proceso: una pestaña ocupada no impide soltar las otras veinte. Si SinixZero está abierto como administrador, además junta las páginas repetidas, compacta el Registro en memoria y guarda en disco lo pendiente. Después mide lo ganado, y a los 10 segundos comprueba cuánto dura.

- El botón anuncia cuánto va a soltar **antes** de pulsarlo, y cada programa dice si está en reposo o trabajando. Después cuenta lo que ganaste de verdad, cuánto dura y qué no tocó.
- No toca el programa que tienes delante, los que están trabajando, los de Windows ni los de Riot.
- No necesita permiso de administrador.
- **No tocar** deja fuera un programa. Los que recuperan enseguida lo que soltaron descansan media hora cuando se libera sin pedirlo.
- **Limpieza a fondo** junta las páginas repetidas entre programas, compacta el Registro en memoria y vacía la caché de archivos. Vaciar la caché no da más memoria disponible: [Windows ya la cuenta como disponible](https://learn.microsoft.com/en-us/windows-hardware/test/wpt/memory-footprint-optimization-exercise-1). Necesita permiso de administrador.
- **Liberar cuando quede poca** actúa por debajo del 10, 20 o 30 %, y como mucho cada 5 minutos.
- **Soltar lo que dejas olvidado** no espera a que falte memoria: cada 5 minutos mira qué lleva 10 sin hacer nada y lo suelta, si queda menos de la mitad. Cada proceso, una sola vez hasta que vuelva a trabajar. Necesita el segundo plano.
- **Los servicios de otros programas** que están en reposo también se sueltan si SinixZero está abierto como administrador y pulsas **Liberar memoria**. Los de Windows, los antivirus y los antitrampas conocidos, no.
- **Últimas liberaciones** apunta cuándo se liberó, cuánto y por qué.
- **Liberar al entrar en un juego** lo hace una vez, cuando algo se pone a pantalla completa y queda menos de la mitad de la memoria. El juego no se toca. Necesita el segundo plano.
- **La memoria de la gráfica integrada** sale aparte, en total y por programa. Está en la RAM, pero no se puede soltar: solo vuelve al cerrar el programa.
- **Seguir en segundo plano** deja un icono junto al reloj aunque cierres la ventana, y se abre con Windows. Dos veces al día, y nunca durante un juego, comprueba si algo deshizo tus ajustes y te avisa. Viene apagado.
- Si un programa crece sin parar, te avisa: suele ser una fuga y solo se arregla reiniciándolo.

Soltar un programa no lo cierra. Al volver a él puede tardar un momento, porque Windows recupera lo que necesita. Si te sobra memoria, liberar no acelera nada, y la app te lo dice.

## Lo que debes saber

- **La telemetría no se puede apagar del todo en Home y Pro** con la configuración de Windows. Microsoft [solo admite el valor 0 en Enterprise, Education y Server](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-system). SinixZero la deja en el mínimo y te permite desactivar además el servicio que la envía.
- **La directiva clásica para quitar Copilot está obsoleta**, según [Microsoft](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai). Por eso SinixZero desinstala también la app.
- **Edge y Chrome mostrarán que están administrados por tu organización.** Es normal: SinixZero usa sus directivas oficiales.
- **Una actualización grande puede deshacer ajustes.** La sección **Windows Update** te dice cuáles. La actualización que señala es una sospecha por fechas, no una prueba.
- **Las animaciones están activadas** aunque las hayas quitado en Windows. Puedes apagarlas con **Quitar animaciones**; así SinixZero ocupa menos de la mitad de memoria.
- **No esperes un equipo el doble de rápido.** La mejora principal es menos ruido y más privacidad. El rendimiento cambia poco en equipos modernos.
- **No incluye trucos sin efecto demostrado**, como cambiar HPET, desactivar IPv6 o tocar el algoritmo de Nagle.
- **El `.exe` no está firmado**, así que SmartScreen puede avisarte. Puedes compilarlo tú mismo.

SinixZero no toca Defender, el firewall, el control de cuentas ni los servicios de Windows Update, y no desinstala Edge ni WebView2, porque otras apps los necesitan. Los dos únicos ajustes que bajan tu protección, la integridad de memoria y las actualizaciones automáticas, están marcados como inseguros.

## Cuánto gasta

Medido en un portátil con Windows 11 y la pantalla al 200 %. **Memoria propia** es la que reserva el proceso.

| Estado | Memoria propia | Procesador |
| --- | --- | --- |
| En segundo plano | 17 MB (5 MB en la RAM) | 0 ms en 32 segundos |
| Ventana abierta, sin tocarla | De 73 a 86 MB, y hasta 100 tras recorrer todo | Menos del 1 % de un núcleo |
| Inicio, con las gráficas en vivo | Igual | Del 1 al 3 % de un núcleo |

- **El segundo plano no puede pasar de 67 MB:** lo impide un límite de Windows. Si llegara a 50 MB, se cerraría y se abriría de nuevo. En un Windows 11 con procesador ARM usó 34 MB.
- **La ventana se dibuja sin la tarjeta gráfica.** Con ella ocupaba entre 430 y 750 MB en esa pantalla. Tampoco carga su controlador, que WPF abre siempre: está en `src/app.manifest`.
- **El desplazamiento**, con rueda o panel táctil, sigue a la pantalla: de 49 a 56 imágenes por segundo a 60 Hz en un portátil sin enchufar. Solo se dibuja la franja que aparece (`src/Rueda.cs`).
- **Los cambios de página van a unas 120 imágenes por segundo**, porque los mueve el compositor de Windows (`src/Velo.cs`).
- **Se abre en unos 1,6 segundos** en ese portátil; la versión anterior tardaba 3,2.
- **Buscar y filtrar tarda menos de 50 milisegundos.** Las 99 tarjetas se construyen una vez y después solo se ocultan.
- **Las páginas se preparan en los ratos libres**, para que el menú no se trabe la primera vez que entras en cada una.
- Las luces del cero dan media vuelta al entrar en Inicio o al pasar por encima, y se paran.
- .NET guarda en `%LOCALAPPDATA%\SinixZero\arranque.jit` qué código usa la app al abrirse, unos 6 KB, para abrirla antes la próxima vez. Puedes borrarlo.


## Sin ventana

Para preparar varios equipos o repetir una instalación, desde una terminal **como administrador**:

```powershell
Start-Process .\SinixZero.exe '--aplicar recomendado --resultado resultado.txt' -Wait
```

| Opción | Qué hace |
| --- | --- |
| `--aplicar recomendado` | Los ajustes que la app recomienda para ese equipo. No quita apps. |
| `--aplicar mi-sinixzero.json` | Tu selección, guardada desde **Ajustes > Guardar selección**. |
| `--riesgo moderado` o `inseguro` | Permite llegar hasta ese nivel. Sin esto solo aplica lo **Seguro** y salta el resto. |
| `--sin-punto` | No crea el punto de restauración. Sin esto, si Windows no puede crearlo, no cambia nada. |
| `--resultado archivo.txt` | Guarda qué aplicó, qué saltó y por qué. |

Si Vanguard está instalado, salta siempre lo que necesita. Todo se puede deshacer después desde la ventana, menos las apps que tu selección quite. Código de salida: 0 bien, 1 algún ajuste falló, 2 orden mal escrita, 3 falta ser administrador, 4 no hubo punto de restauración.

## Atajos de teclado

| Teclas | Qué hacen |
| --- | --- |
| `Ctrl` + `1` a `7` | Cambia de página |
| `Ctrl` + `F` | Busca un ajuste, o un programa si estás en Programas |
| `Esc` | Borra la búsqueda |

## Compilar

No hay que instalar nada: usa el compilador de .NET Framework incluido en Windows.

```powershell
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

Con `-Paquete` crea además el `.zip` de la versión y su huella SHA256. Con `-Botones` crea `dist\botones\SinixZero.exe`, que abre la demostración, pulsa todos los botones y falla si alguno no hace nada a la vista. Con `-Pruebas` compila y ejecuta las pruebas, que usan un equipo simulado y una clave temporal del Registro.

La acción **Windows limpio** de GitHub aplica, deshace y borra de verdad en equipos que se tiran al terminar. Su prueba, `pruebas/limpio.ps1`, se niega a ejecutarse fuera de GitHub.

## Añadir un ajuste

Todos están en [`src/catalogo.json`](src/catalogo.json). Copia uno parecido y cambia sus datos:

- `riesgo`: `seguro`, `moderado` o `inseguro`. Si dudas, elige el más alto.
- `recomendado`: solo puede ser `true` si es seguro.
- `reinicio`: `ninguno`, `sesion`, `equipo`, `edge` o `chrome`.
- `si`: opcional. Recomienda el ajuste solo en ciertos equipos: `modesto`, `sin-xbox` o `sin-insider`.
- `vanguard`: opcional. `true` si apaga algo que Vanguard necesita. El modo Juego lo bloquea.
- `efecto`: qué deja de funcionar, en palabras sencillas.
- `cambios`: `reg` con `valores`, `servicio` con `inicio`, `tarea` o `app`.

## Añadir algo a la limpieza

Las rutas están en [`src/limpieza.json`](src/limpieza.json). `dias` protege los archivos recientes, `cierra` indica los programas que deben estar cerrados y `marcado` solo puede ser `true` si es seguro. Las pruebas rechazan las rutas que entran en documentos o contraseñas.

## Inspiración

SinixZero está escrito desde cero. Varias ideas y claves del Registro se contrastaron con estos proyectos:

| Proyecto | Qué aprendimos | Qué hace SinixZero |
| --- | --- | --- |
| [WinUtil](https://github.com/ChrisTitusTech/winutil) | Punto de restauración y ajustes por grupos | Guarda además el valor original de cada cambio |
| [Win11Debloat](https://github.com/Raphire/Win11Debloat) | Catálogo de anuncios y avisos, Copilot de Office y extras de Brave | Explica qué pierdes con cada ajuste |
| [privacy.sexy](https://github.com/undergroundwires/privacy.sexy) | Mostrar exactamente qué se cambia | Lo muestra junto al nivel de riesgo |
| [RyTuneX](https://github.com/rayenghanmi/RyTuneX) | Recomendaciones según el equipo, arranque, limpieza y reparación | Explica por qué no recomienda un ajuste y evita los trucos de latencia dudosos |
| [Winhance](https://github.com/memstechtips/Winhance) | Buscador y categorías | Añade filtro por riesgo |
| [RemoveWindowsAI](https://github.com/zoicware/RemoveWindowsAI) | IA de Paint, Bloc de notas y servicios | Usa solo directivas y opciones reversibles, sin borrar archivos del sistema |
| [BleachBit](https://github.com/bleachbit/bleachbit) | Vista previa y limpieza por programa | Añade nivel de riesgo, archivos grandes, duplicados y desinstalación |
| [WinMemoryCleaner](https://github.com/IgorMundstein/WinMemoryCleaner) y [RAMMap](https://learn.microsoft.com/en-us/sysinternals/downloads/rammap) | Partes de la memoria y qué se puede vaciar | Respeta lo que estás usando y mide cuánto dura lo ganado |
| [Optimizer](https://github.com/hellzerg/optimizer) | Un solo `.exe` sobre .NET Framework | Igual, y sin descargar nada |

Referencias oficiales: [directivas de Edge](https://learn.microsoft.com/deployedge/microsoft-edge-policies), [directivas de IA de Windows](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai) y [guía de servicios](https://learn.microsoft.com/windows/iot/iot-enterprise/optimize/services).

## Autor y licencia

¿Te sirve? Deja una ⭐ en el proyecto: ayuda a que otros lo encuentren. Si algo falla, cuéntalo en [Issues](https://github.com/proyect-cpu/SinixZero/issues).

Creado por **sinixmo** ([@proyect-cpu](https://github.com/proyect-cpu)). Licencia [MIT](LICENSE): úsalo bajo tu responsabilidad.
