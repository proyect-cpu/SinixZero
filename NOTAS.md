# SinixZero 0.7.0 beta 1

[Español más abajo](#en-español)

> If you are on 0.6.0, please update. Cleaning "Windows internet cache" in that version could delete attachments opened and edited from classic Outlook.

## What's new

- The app is now in English too. It follows the language of Windows, and a button in the sidebar switches it. The command line also accepts English: `--apply recommended`.
- Much lower memory use. On the same laptop, with the window idle, Task Manager went from 58 MB to between 8 and 17. After visiting every page it went from 85 to 11 MB, once you stop using it.
- The ring on each page has a single gradient, and lights up as you complete things.
- The whole menu fits in a small window. The last item could end up hidden.
- Opening a page for the first time no longer stutters.

## What has been tested

Tested on one Windows 11 Home PC and on GitHub's throwaway machines with Windows 11 Enterprise (ARM) and Windows Server 2025. It may fail on yours in ways it didn't here.

| Part | Result |
| --- | --- |
| Tweaks | 83 of 99 applied and undone for real. Values were the same at the end. |
| Built-in apps | 11 of 14 removed for real. |
| Cleanup | About 3.5 GB deleted. History, passwords and cookies were intact. |
| Memory | Freed 1.1 GB in normal use, 1.0 GB ten seconds later. |
| Game mode | With a full-screen test window, it slowed down 33 processes and restored all of them. Not tested with long sessions of real games. |
| Buttons | A test presses the ones in the demo, in both languages, and fails if one does nothing. |

The tweak tests confirm that a change is written, detected and undone. They don't confirm that you will notice its effect.

Not tested yet: removing the Copilot, LinkedIn and Power Automate apps; turning off the Fax service; restarting with the two unsafe tweaks on; leaving the background mode running for several days; Windows 11 Pro.

## Known problems

- Windows may refuse to remove the widgets. Do it in Settings > Personalization > Taskbar.
- The cleaner sets aside Temp folders that look like someone's work, but it judges by file type. Check **See files** if you keep things there.

## If something goes wrong

Press **Undo** on the tweak, or **Repair > Undo all**. If that isn't enough, open System Restore in Windows and choose the point called SinixZero. Then tell me in [Issues](https://github.com/proyect-cpu/SinixZero/issues).

Files deleted by the cleaner don't go to the Recycle Bin, and removed apps have to be reinstalled.

---

## En español

> Si usas la 0.6.0, actualiza. Al limpiar «Caché de internet de Windows», esa versión podía borrar adjuntos abiertos y editados desde Outlook clásico.

### Novedades

- La app también está en inglés. Sigue el idioma de Windows y se cambia con un botón del menú. Las órdenes también valen en inglés: `--apply recommended`.
- Gasta mucha menos memoria. En el mismo portátil, con la ventana quieta, el Administrador de tareas pasó de 58 MB a entre 8 y 17. Tras recorrer todas las páginas, de 85 a 11 MB cuando dejas de usarla.
- El aro de cada página tiene un solo degradado y se enciende según completas cosas.
- El menú cabe entero en una ventana pequeña. Antes podía esconderse la última sección.
- Abrir una página por primera vez ya no da tirones.

### Qué se ha probado

En un PC con Windows 11 Home y en equipos desechables de GitHub, con Windows 11 Enterprise (ARM) y Windows Server 2025. En el tuyo puede fallar algo que aquí no falló.

| Parte | Resultado |
| --- | --- |
| Ajustes | 83 de 99 aplicados y deshechos de verdad. Los valores quedaron iguales. |
| Apps incluidas | 11 de 14 quitadas de verdad. |
| Limpieza | Unos 3,5 GB borrados. Historial, contraseñas y cookies, intactos. |
| Memoria | Liberó 1,1 GB en uso normal, y 1,0 GB a los diez segundos. |
| Modo Juego | Con una ventana de prueba a pantalla completa frenó 33 procesos y los devolvió todos. Falta probarlo con partidas largas de juegos reales. |
| Botones | Una prueba pulsa los de la demo, en los dos idiomas, y falla si uno no hace nada. |

Las pruebas de los ajustes confirman que el cambio se escribe, se reconoce y se deshace. No confirman que notes su efecto.

Sin probar todavía: quitar las apps Copilot, LinkedIn y Power Automate; apagar el servicio de Fax; reiniciar con los dos ajustes inseguros; dejar el segundo plano varios días; Windows 11 Pro.

### Fallos conocidos

- Windows puede negarse a quitar los widgets. Hazlo en Configuración > Personalización > Barra de tareas.
- La limpieza aparta las carpetas de Temp que parecen trabajos, pero mira el tipo de archivo. Pulsa **Ver archivos** si guardas cosas ahí.

### Si algo va mal

Pulsa **Deshacer** en el ajuste, o **Reparar > Deshacer todo**. Si no basta, abre Restaurar sistema en Windows y elige el punto llamado SinixZero. Después cuéntamelo en [Issues](https://github.com/proyect-cpu/SinixZero/issues).

Lo que borra la limpieza no va a la papelera, y las apps que quites hay que instalarlas otra vez.
