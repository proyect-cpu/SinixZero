# SinixZero 0.7.1 beta 1

[English](../RELEASE_NOTES.md)

> Si usas la 0.6.0, actualiza. Al limpiar «Caché de internet de Windows», esa versión podía borrar adjuntos abiertos y editados desde Outlook clásico.

> Algunos antivirus marcan SinixZero. VirusTotal daba [12 de 70](https://www.virustotal.com/gui/file/d22133ee5f4f2b28438faaa456d7975bcd3eea34bd9d77a671d3d6914c873ff2) para la 0.7.1, con nombres genéricos. Creo que son falsas alarmas y las estoy reclamando. No desactives tu antivirus para usarlo. [Más sobre esto](README.es.md#avisos-de-antivirus).

## Novedades de la 0.7.1

- Las órdenes que manda a PowerShell, para quitar apps y crear el punto de restauración, ya no van codificadas ni se saltan la política de ejecución. No escondían nada, pero es algo habitual en los virus. No redujo los avisos de los antivirus.

## Novedades de la 0.7.0

- La app también está en inglés. Sigue el idioma de Windows y se cambia con un botón del menú. Las órdenes también valen en inglés: `--apply recommended`.
- Gasta mucha menos memoria. En el mismo portátil, con la ventana quieta, el Administrador de tareas pasó de 58 MB a entre 8 y 17. Tras recorrer todas las páginas, de 85 a 11 MB cuando dejas de usarla.
- El aro de cada página tiene un solo degradado y se enciende según completas cosas.
- El menú cabe entero en una ventana pequeña. Antes podía esconderse la última sección.
- Abrir una página por primera vez ya no da tirones.

## Qué se ha probado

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

## Fallos conocidos

- Windows puede negarse a quitar los widgets. Hazlo en Configuración > Personalización > Barra de tareas.
- La limpieza aparta las carpetas de Temp que parecen trabajos, pero mira el tipo de archivo. Pulsa **Ver archivos** si guardas cosas ahí.

## Si algo va mal

Pulsa **Deshacer** en el ajuste, o **Reparar > Deshacer todo**. Si no basta, abre Restaurar sistema en Windows y elige el punto llamado SinixZero. Después cuéntamelo en [Issues](https://github.com/proyect-cpu/SinixZero/issues).

Lo que borra la limpieza no va a la papelera, y las apps que quites hay que instalarlas otra vez.
