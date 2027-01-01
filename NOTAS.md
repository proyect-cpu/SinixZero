# SinixZero 0.7.0 beta 1

**La app ya habla inglés.** Sigue el idioma de tu Windows y se cambia con un botón del menú. Están traducidos los 99 ajustes, la limpieza, los avisos, el informe y el segundo plano.

**Now in English.** It follows the language of your Windows, and a button in the sidebar switches it. All 99 tweaks, the cleaner, messages, report and background mode are translated. See the [English README](https://github.com/proyect-cpu/SinixZero/blob/main/README.en.md).

- Órdenes también en inglés: `--apply recommended`, `--risk`, `--no-restore-point` y `--output`.
- Pesa unos 160 KB más y tarda lo mismo en abrir.
- El inglés lo ha revisado una prueba automática, que no deja textos sin traducir. Si alguna frase suena rara, dilo en [Issues](https://github.com/proyect-cpu/SinixZero/issues).

## Gasta mucho menos

| Mismo portátil, mismo recorrido | Antes | Ahora |
| --- | --- | --- |
| Memoria en el Administrador de tareas, ventana quieta | 58 MB | De 8 a 17 MB |
| Lo mismo, tras usar todas las páginas y parar | 85 MB | 11 MB |
| Memoria reservada, ventana quieta | 86 MB | 67 MB |
| Procesador hasta terminar de abrirse | 3,0 s | 2,3 s |
| Procesador al deslizar Inicio | 63 % de un núcleo | 26 % |

Mientras usas las páginas sube, hasta 73 MB, y vuelve a bajar cuando paras.

> **Si usas la 0.6.0, cámbiala por esta.** Al limpiar **Caché de internet de Windows**, la 0.6.0 podía borrar los adjuntos que abriste y editaste desde Outlook clásico sin guardarlos en otra carpeta. Esta versión ya no toca esa carpeta.

## Novedades de la 0.6.1

- **Deshacer todo** desde Reparar, y una página con cada valor de antes y de ahora para guardar o compartir.
- **Aviso si algo deshace tus ajustes**, con el segundo plano encendido.
- **Arranque** muestra también las apps de la Tienda.
- Portadas nuevas: el cero se completa por piezas, una por cada cosa que arreglas, y el logo se cierra contigo.
- Atajos de teclado y mejores nombres para los lectores de pantalla.
- **Sin ventana:** `--aplicar recomendado` o tu selección guardada, para preparar varios equipos. Solo aplica lo Seguro, salvo que pidas más.

- **Modo Juego de verdad:** mientras juegas pone lo de fondo en modo eficiencia y lo devuelve al salir. Se nota si tienes cosas trabajando detrás; si no, no cambia nada.
- **Limpieza encuentra mucho más:** reconoce la caché de programas que no están en su lista, como Zen, Opera o los lanzadores de juegos. Añade **Marcar todo lo seguro** y puede cerrar lo que esté abierto, si aceptas.
- **Liberar memoria** anuncia cuánto va a soltar antes de pulsarlo, mide bien lo ganado y dice qué no tocó y por qué.

## Más rápida

Medido en el mismo portátil, comparado con esta misma versión antes de optimizarla:

| | Antes | Ahora |
| --- | --- | --- |
| Abrir la app | 3,2 s | 1,6 s |
| Ajustes, la primera vez, hasta que responde | 1,7 s | 0,3 s |
| Buscar o filtrar ajustes, hasta ver todo | Hasta 1,1 s | Menos de 0,05 s |
| Cambiar de tema | 0,6 s | 0,2 a 0,4 s |
| Procesador en Inicio, sin tocar nada | 40 % de un núcleo | 1 a 3 % |

## Fallos arreglados

- **Marcar recomendados** no hacía ni decía nada si ya los tenías aplicados. Ahora lo explica y te ofrece los demás ajustes seguros.
- **Liberar espacio** se quedaba en nada si lo marcado era de un programa abierto. Ahora dice cuál es, ofrece cerrarlo y enseña qué borró y qué no.
- **No tocar**, en Memoria, tardaba en responder.
- La ganancia de memoria se medía demasiado pronto y salía menos de la mitad de la real.
- La limpieza de Temp respeta más trabajos: archivos `.zip`, `.txt`, `.js`, `.css` y bases de datos.
- Duplicados ya no cuenta como copia un enlace al mismo archivo, ni ofrece borrar piezas de programas. Comprueba otra vez la copia que se queda antes de borrar.
- Dos ventanas de SinixZero a la vez ya no pueden pisarse los valores originales que permiten deshacer.
- Si das el permiso de administrador con otra cuenta, las preferencias se guardan en la tuya.
- Deshacer un servicio ya no lo enciende si estaba parado.

## Lo básico

Versión de prueba para Windows 11, creada por sinixmo. Funciona, pero **se ha probado en pocos equipos**: un PC con Windows 11 Home y dos equipos desechables de GitHub, con Windows 11 Enterprise (ARM) y Windows Server 2025. En el tuyo puede fallar algo que aquí no falló.

## Antes de empezar

1. Descomprime el `.zip` y abre `SinixZero.exe`. No se instala.
2. Windows puede avisarte de que no conoce la app, porque **no está firmada**. Comprueba primero que el archivo coincide con su `SHA256`. Si no te convence, compílala tú con `compilar.ps1`.
3. Para mirar sin cambiar nada, abre `SinixZero.exe --demo` desde una terminal.
4. Deja marcado **Crear antes un punto de restauración** y haz copia de lo que no quieras perder.

## Qué incluye

- 99 ajustes con su nivel de riesgo, lo que pierdes con cada uno y un botón para deshacerlo.
- Modos **Recomendado** y **Juego**, que protege lo que Vanguard necesita.
- Limpieza de Windows, navegadores, juegos y programas. También archivos grandes, duplicados y desinstalación.
- Aviso de los ajustes que cambiaron después de una actualización de Windows.
- Control de los programas de inicio y reparaciones de Microsoft.
- Liberación de memoria, con un modo en segundo plano que usa unos 17 MB y no puede pasar de 67. Viene apagado. También puede liberar al entrar en un juego y soltar lo que llevas 10 minutos sin usar. Un historial apunta cada vez.
- La ventana quieta ocupa de 8 a 17 MB en el Administrador de tareas y el desplazamiento con rueda o panel táctil sigue el ritmo de la pantalla.
- Inicio con el procesador, la memoria y el disco en vivo, y lo siguiente que conviene hacer.

## Qué se ha probado de verdad

| Parte | Estado |
| --- | --- |
| Ajustes | 83 de 99 aplicados y deshechos en Windows, uno a uno y muchos a la vez, con los valores iguales al terminar |
| Apps incluidas | 11 de 14 quitadas de verdad |
| Limpieza | Unos 3,5 GB borrados. Historial, contraseñas y cookies quedaron iguales. En Temp borró la basura y respetó los trabajos de prueba |
| Memoria en segundo plano | Con la RAM al 80 %, hizo que un programa en reposo soltara 4 GB a los 15 segundos. Se abre y se cierra bien, y no deja rastro al apagarlo |
| Programas olvidados | En un PC con 16 GB en uso normal, soltó 750 MB él solo a los 15 minutos de abrirse |
| Servicios de otros programas | Uno de prueba pasó de 540 MB a 0. No eligió ninguno de Windows |
| Modo Juego | Con una ventana de prueba a pantalla completa frenó 33 procesos y los devolvió todos igual. Falta probarlo con partidas largas de juegos reales |
| Botones | La prueba pulsa los de la demo en cada cambio del código y falla si uno no hace nada a la vista |
| Aviso de ajustes deshechos | Reconoció el ajuste cambiado, avisó una sola vez y no dio falsos avisos. Falta ver el globo en un equipo de diario |
| Arranque, limpieza a fondo de la memoria y punto de restauración | Funcionan |
| Reparaciones: disco, `DISM`, `sfc`, piezas antiguas de Windows Update, DNS y red | Terminan sin errores |

La prueba de los ajustes confirma que el cambio se escribe, se reconoce y se deshace. No confirma que se note el efecto de cada uno.

## Fallos conocidos

- **Widgets:** Windows puede impedir que una app los quite. Si pasa, hazlo en Configuración > Personalización > Barra de tareas.
- **Trabajos guardados en Temp:** la limpieza aparta las carpetas que parecen trabajos, pero mira el tipo de archivo. Uno poco común puede escaparse. Pulsa **Ver archivos** antes de borrar.

## Sin probar todavía

- Quitar las apps Copilot, LinkedIn y Power Automate, y desactivar el servicio de Fax. No estaban en ningún equipo de prueba.
- Qué pasa tras reiniciar con los dos ajustes inseguros o con la red restablecida.
- Liberar memoria al entrar en un juego: los equipos de prueba no avisan de la pantalla completa.
- El segundo plano durante varios días seguidos o mientras juegas.
- Windows 11 Pro, equipos de empresa y otras versiones.

## Lo que no se puede deshacer

- **Lo que borra Archivos sobrantes** no va a la papelera.
- **Las apps que quites** hay que instalarlas otra vez, y pierden sus datos locales.
- **Si borras** `C:\ProgramData\SinixZero\originales.json`, se pierde la copia con la que funciona **Deshacer**.

## Si algo va mal

1. Pulsa **Deshacer** en el ajuste, o **Reparar > Deshacer todo**.
2. Si no basta, busca «Restaurar sistema» en Windows y elige el punto llamado **SinixZero**.
3. Cuenta qué pasó en la pestaña **Issues** del proyecto, con tu versión de Windows y el nombre del ajuste.
