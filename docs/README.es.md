<p align="center">
  <img src="logo.png" width="84" alt="">
</p>

<h1 align="center">SinixZero</h1>

<p align="center">
  Limpia y ajusta Windows 11, y te dice lo que va a hacer antes de hacerlo.<br>
  Por <a href="https://github.com/proyect-cpu">sinixmo</a>
</p>

<p align="center">
  <a href="AJUSTES.md">Los 99 ajustes</a> ·
  <a href="GUIA.md">Guía</a> ·
  <a href="NOTAS.md">Notas de la versión</a> ·
  <a href="../README.md">English</a>
</p>

<h3 align="center"><a href="https://github.com/proyect-cpu/SinixZero/releases/latest/download/SinixZero.exe">Descargar SinixZero.exe</a></h3>

<p align="center"><sub>Windows 11. Un solo archivo para Intel, AMD y ARM, sin instalar nada.</sub></p>

<p align="center"><img src="es/demo.webp" alt="Buscar ajustes, limpiar, liberar memoria y aplicar lo recomendado" width="860"></p>

Windows 11 viene con telemetría, anuncios en el menú Inicio, Copilot en varios sitios y unos cuantos servicios que casi nadie usa. Casi todo se puede apagar, pero los interruptores están repartidos entre Configuración, el Registro y las directivas.

SinixZero reúne 99 en una ventana. Cada uno dice qué cambia, qué pierdes y si es seguro, moderado o inseguro. Antes guarda el valor original, así que puedes volver atrás.

Es un solo archivo de 750 KB, en español y en inglés.

## Cómo empezar

1. [Descarga SinixZero.exe](https://github.com/proyect-cpu/SinixZero/releases/latest/download/SinixZero.exe) y ábrelo.
2. Todavía no está firmado, así que Windows puede enseñar un aviso azul: «Windows protegió su PC». Si lo bajaste de aquí, pulsa **Más información** y después **Ejecutar de todas formas**.
3. Pulsa **Dejarlo en cero** y revisa la lista antes de aplicar.

Para curiosear antes sin cambiar nada en tu equipo, abre la demo desde una terminal:

```powershell
.\SinixZero.exe --demo
```

En la [página de versiones](https://github.com/proyect-cpu/SinixZero/releases) hay también un zip con la licencia y las notas, y el SHA256 de cada archivo. Si no te fías de una descarga, puedes [compilarlo tú](GUIA.md#compilar) con el compilador que trae Windows.

Sigue siendo una beta probada en muy pocos equipos. Las [notas de la versión](NOTAS.md) dicen qué se ha probado y qué no.

## Qué trae

### Ajustes

![La lista de ajustes, cada uno con su nivel de riesgo](es/tweaks.webp)

Telemetría, Copilot y otras funciones de IA, Edge, anuncios, rendimiento, juegos, servicios, apps incluidas y algunas preferencias. Puedes buscar, filtrar por riesgo o dejar que marque lo que conviene en tu equipo. «Ver qué cambia» enseña los valores exactos del Registro antes de aplicar nada.

Después de una actualización de Windows, comprueba si tus ajustes siguen en su sitio y te enseña cuáles se deshicieron.

### Limpieza

![Resultado de la limpieza por navegadores, Windows, programas y juegos](es/cleanup.webp)

Archivos temporales, cachés de navegadores, lanzadores de juegos, controladores viejos y registros. También encuentra programas que no tiene en su lista, porque todo lo que usa Chromium o Firefox por dentro guarda su caché igual. Las cookies y el historial nunca vienen marcados. Hay pestañas para archivos grandes, duplicados y programas instalados.

### Memoria

![Uso de memoria y los programas que más ocupan](es/memory.webp)

Pide a los programas en reposo que suelten la memoria que no usan, y deja en paz el que tienes delante. A los diez segundos vuelve a medir y te dice cuánto queda de lo ganado. Si te sobra RAM, también te lo dice.

### Modo Juego

Mientras hay un juego a pantalla completa, los programas de fondo pasan al modo de eficiencia de Windows, y vuelven a como estaban al salir. No toca las llamadas, el sonido, lo que graba ni Vanguard.

Lo que ayude depende de lo que tengas abierto. En un programa de prueba, con un Core Ultra 7 155H, ocho tareas de fondo lo bajaban a 55 fps y el modo Juego lo subió a 68. Sin nada trabajando detrás no hubo diferencia.

## Qué no hace

- Tocar Defender, el firewall, el control de cuentas ni los servicios de Windows Update.
- Desinstalar Edge ni WebView2. Otras apps los necesitan.
- Marcarte un ajuste inseguro.
- Hacer que un equipo moderno vaya el doble de rápido. Notarás menos ruido y más privacidad, no milagros.

Hay dos cosas que no se deshacen desde la app: los archivos que borras con la limpieza y las apps incluidas que quitas. Esas hay que instalarlas otra vez desde la Tienda.

## ¿Me puedo fiar?

Es normal desconfiar de un programa que pide permiso de administrador. Esto es lo que puedes comprobar:

- No tiene código de red. No recoge nada ni envía nada.
- [Cada ajuste](AJUSTES.md) está publicado con el valor exacto que cambia, y las rutas de la limpieza están en [limpieza.json](../src/limpieza.json) y, las de navegadores y programas que detecta, en [Limpieza.cs](../src/Limpieza.cs). La lista de ajustes sale del propio programa, y las pruebas fallan si no coinciden.
- Cada cambio en el código se [compila y se prueba a la vista](https://github.com/proyect-cpu/SinixZero/actions). Las pruebas aplican, deshacen y limpian de verdad en equipos desechables.
- Se compila con lo que ya trae Windows, así que no tienes que fiarte de la descarga.

### Avisos de antivirus

Algunos antivirus marcan SinixZero. El 1 de enero de 2027, [VirusTotal](https://www.virustotal.com/gui/file/d22133ee5f4f2b28438faaa456d7975bcd3eea34bd9d77a671d3d6914c873ff2) daba 12 de 70 para la versión 0.7.1, entre ellos Microsoft y Bitdefender. Siete de los 12 dan el mismo nombre, el de Bitdefender. Los nombres son genéricos («Variant», «ML», «Anomalous»), no un virus conocido. El Defender de mi PC no encontró nada.

Creo que son falsas alarmas. El programa es nuevo, no está firmado y cambia el Registro, los servicios y otros procesos, que es también lo que hace un virus. Lo estoy reclamando a los fabricantes. La 0.7.1 también dejó de usar una orden de PowerShell codificada, pero el resultado no cambió.

No desactives tu antivirus para usarlo. Si el tuyo lo bloquea y no lo tienes claro, espera, o lee el código y [compílalo tú](GUIA.md#compilar).

### Pruebas

Sigue siendo nuevo y se ha probado en pocos equipos. Si te funciona, o si no, [cuéntamelo](https://github.com/proyect-cpu/SinixZero/issues/new/choose).

## Cuánto gasta

Con la ventana abierta y quieta ocupa entre 8 y 17 MB en el Administrador de tareas. Sube hasta unos 73 MB mientras recorres las páginas y vuelve a bajar cuando paras. El segundo plano, que es opcional, reserva unos 17 MB.

En la [guía](GUIA.md#cuánto-gasta) hay más cifras y cómo se midieron.

## Para varios equipos

```powershell
Start-Process .\SinixZero.exe '--aplicar recomendado --resultado resultado.txt' -Wait
```

Ábrelo como administrador. Solo aplica ajustes seguros, salvo que pidas más. Aquí están [todas las opciones](GUIA.md#sin-ventana).

## Cuéntame

Los fallos y las ideas van en [Issues](https://github.com/proyect-cpu/SinixZero/issues/new/choose). Para corregir una traducción o añadir un ajuste, mira [CONTRIBUTING](../CONTRIBUTING.md). Para problemas de seguridad, [SECURITY](../SECURITY.md).

Hecho por [sinixmo](https://github.com/proyect-cpu), con [licencia MIT](../LICENSE).
