# Todos los ajustes y qué cambia cada uno

[Volver a la página principal](README.es.md) · [English](TWEAKS.md)

Esta lista se genera desde el programa. Antes de cambiar un valor, SinixZero guarda el original para que puedas deshacerlo. Las apps que quites son la excepción: hay que instalarlas otra vez desde la Tienda.

99 ajustes: 73 seguros, 24 moderados y 2 inseguros.

[Telemetría](#telemetría) · [Copilot e IA](#copilot-e-ia) · [Microsoft Edge](#microsoft-edge) · [Anuncios y avisos](#anuncios-y-avisos) · [Rendimiento y sistema](#rendimiento-y-sistema) · [Juegos](#juegos) · [Servicios](#servicios) · [Apps incluidas](#apps-incluidas) · [Personalización](#personalización)

## Telemetría

### Enviar solo los datos de diagnóstico obligatorios

*Seguro, recomendado.* Limita la telemetría de Windows al mínimo que admiten Home y Pro.

Qué pierdes: Microsoft sigue recibiendo los datos obligatorios. El apagado total solo existe en Enterprise y Education. No podrás entrar en el programa Insider. [Documentación oficial](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-system).

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection\AllowTelemetry = 1
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection\DoNotShowFeedbackNotifications = 1
```

### Desactivar el identificador de publicidad

*Seguro, recomendado.* Las apps dejan de usar un identificador tuyo para personalizar anuncios.

Qué pierdes: Verás la misma cantidad de anuncios en las apps, pero menos personalizados.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo\Enabled = 0
```

### Desactivar sugerencias basadas en tu diagnóstico

*Seguro, recomendado.* Windows deja de usar tus datos de diagnóstico para darte consejos y ofertas.

Qué pierdes: No pierdes ninguna función.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Privacy\TailoredExperiencesWithDiagnosticDataEnabled = 0
```

### No recopilar lo que escribes ni tu voz

*Moderado.* Desactiva el diccionario personal de escritura y el reconocimiento de voz en línea.

Qué pierdes: El dictado por voz (Win + H) puede dejar de funcionar y las sugerencias al escribir serán menos precisas.

```text
Registro: HKCU\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy\HasAccepted = 0
Registro: HKCU\Software\Microsoft\Input\TIPC\Enabled = 0
Registro: HKCU\Software\Microsoft\InputPersonalization\RestrictImplicitInkCollection = 1
Registro: HKCU\Software\Microsoft\InputPersonalization\RestrictImplicitTextCollection = 1
Registro: HKCU\Software\Microsoft\InputPersonalization\TrainedDataStore\HarvestContacts = 0
```

### No guardar ni subir el historial de actividad

*Seguro, recomendado.* Windows no registra qué apps y archivos abres para enviarlo a tu cuenta.

Qué pierdes: No podrás continuar actividades de este equipo en otro dispositivo.

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\System\PublishUserActivities = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\System\UploadUserActivities = 0
```

### Que Windows no pida tu opinión

*Seguro, recomendado.* Quita las encuestas y sus tareas programadas.

Qué pierdes: No pierdes ninguna función.

```text
Registro: HKCU\Software\Microsoft\Siuf\Rules\NumberOfSIUFInPeriod = 0
Tarea programada: \Microsoft\Windows\Feedback\Siuf\DmClient → deshabilitada
Tarea programada: \Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload → deshabilitada
```

### Desactivar tareas de mejora de la experiencia

*Seguro, recomendado.* Detiene las tareas programadas que reúnen datos de uso de Windows y de tus dispositivos USB.

Qué pierdes: No pierdes ninguna función.

```text
Tarea programada: \Microsoft\Windows\Customer Experience Improvement Program\Consolidator → deshabilitada
Tarea programada: \Microsoft\Windows\Customer Experience Improvement Program\UsbCeip → deshabilitada
```

### Desactivar el servicio de telemetría (DiagTrack)

*Moderado.* Apaga el servicio que envía los datos de diagnóstico a Microsoft.

Qué pierdes: El soporte de Microsoft tendrá menos información de tus fallos. Una actualización grande puede volver a activarlo.

```text
Servicio: DiagTrack → deshabilitado
Servicio: dmwappushservice → deshabilitado
```

### Desactivar el análisis de compatibilidad

*Moderado.* Detiene la tarea que revisa tus programas y a veces usa mucho disco y procesador.

Qué pierdes: Windows Update puede tardar más en ofrecerte la próxima versión o no avisarte de programas incompatibles.

```text
Tarea programada: \Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser → deshabilitada
Tarea programada: \Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser Exp → deshabilitada
```

### Reducir la telemetría de Office

*Seguro, recomendado.* Word, Excel y los demás dejan de enviar datos de diagnóstico, tanto opcionales como obligatorios.

Qué pierdes: Office sigue enviando los datos que necesita para funcionar, como la licencia. [Documentación oficial](https://learn.microsoft.com/microsoft-365-apps/privacy/manage-privacy-controls).

```text
Registro: HKCU\Software\Policies\Microsoft\office\common\clienttelemetry\sendtelemetry = 3
```

### No registrar qué programas abres

*Seguro, recomendado.* Windows deja de anotar tus programas para ordenar el menú Inicio.

Qué pierdes: Desaparece la lista de «más usadas», y la ventana Ejecutar (Win+R) puede dejar de recordar lo que escribes.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Start_TrackProgs = 0
```

### No dar tu lista de idiomas a las webs

*Seguro, recomendado.* Las páginas web no reciben de Windows tus idiomas.

Qué pierdes: Alguna web puede abrirse en otro idioma la primera vez.

```text
Registro: HKCU\Control Panel\International\User Profile\HttpAcceptLanguageOptOut = 1
```

### Que el buscador no mire en tu nube

*Seguro, recomendado.* El buscador de Windows deja de consultar OneDrive, Outlook y otras cuentas.

Qué pierdes: Los archivos que solo están en la nube no saldrán en el buscador de Windows.

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search\AllowCloudSearch = 0
```

## Copilot e IA

### Desinstalar Copilot

*Seguro, recomendado.* Quita la app Copilot de tu usuario. Es el método que funciona hoy, porque la directiva antigua no afecta a la app nueva.

Qué pierdes: Puedes volver a instalarla desde Microsoft Store. Se borran los datos locales de la app. [Documentación oficial](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai).

```text
App: desinstalar Microsoft.Copilot para tu usuario
```

### Quitar Copilot de la barra de tareas

*Seguro, recomendado.* Oculta el botón y desactiva el panel antiguo de Copilot.

Qué pierdes: Microsoft marca esta directiva como obsoleta. En versiones recientes úsala junto con «Desinstalar Copilot». [Documentación oficial](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai).

```text
Registro: HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot\TurnOffWindowsCopilot = 1
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShowCopilotButton = 0
```

### Bloquear Recall

*Seguro, recomendado.* Impide que Windows guarde capturas de lo que haces en pantalla.

Qué pierdes: Si ya usabas Recall, se borran las capturas guardadas y no se recuperan al revertir. Solo afecta a equipos Copilot+. [Documentación oficial](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai).

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\AllowRecallEnablement = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\DisableAIDataAnalysis = 1
```

### Desactivar «Hacer clic para»

*Seguro, recomendado.* Quita las acciones de IA que aparecen sobre texto e imágenes en pantalla.

Qué pierdes: Microsoft documenta esta directiva para versiones Insider, así que en otras puede no tener efecto. [Documentación oficial](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai).

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\DisableClickToDo = 1
```

### Quitar la IA de Paint y del Bloc de notas

*Seguro, recomendado.* Desactiva reescribir textos, generar imágenes y rellenar con IA.

Qué pierdes: También se desactiva «Quitar fondo» en Paint.

```text
Registro: HKLM\SOFTWARE\Policies\WindowsNotepad\DisableAIFeatures = 1
Registro: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\DisableCocreator = 1
Registro: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\DisableGenerativeFill = 1
Registro: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\DisableImageCreator = 1
Registro: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\DisableGenerativeErase = 1
Registro: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\DisableRemoveBackground = 1
```

### Que el servicio de IA no arranque solo

*Moderado.* El servicio WSAIFabricSvc pasa a inicio manual y solo se abre si una app lo pide.

Qué pierdes: Las funciones de IA de equipos Copilot+ pueden tardar más o fallar.

```text
Servicio: WSAIFabricSvc → manual
```

### Quitar Copilot y la IA de Edge

*Seguro, recomendado.* Oculta el botón de Copilot, la barra lateral, la ayuda para redactar y los modelos de IA locales.

Qué pierdes: Pierdes también las demás herramientas de la barra lateral. Edge mostrará «Administrado por tu organización». [Documentación oficial](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/hubssidebarenabled).

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\HubsSidebarEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\Microsoft365CopilotChatIconEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\CopilotNewTabPageEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\ComposeInlineEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\GenAILocalFoundationalModelSettings = 1
```

### Quitar la IA de Google Chrome

*Seguro, recomendado.* Desactiva Gemini, el modo IA, «Ayúdame a escribir» y el modelo que Chrome descarga en tu disco.

Qué pierdes: Chrome mostrará «Tu organización gestiona tu navegador».

```text
Registro: HKLM\SOFTWARE\Policies\Google\Chrome\GeminiSettings = 1
Registro: HKLM\SOFTWARE\Policies\Google\Chrome\AIModeSettings = 1
Registro: HKLM\SOFTWARE\Policies\Google\Chrome\GenAILocalFoundationalModelSettings = 1
Registro: HKLM\SOFTWARE\Policies\Google\Chrome\HelpMeWriteSettings = 2
Registro: HKLM\SOFTWARE\Policies\Google\Chrome\HistorySearchSettings = 2
Registro: HKLM\SOFTWARE\Policies\Google\Chrome\TabCompareSettings = 2
```

### Quitar Copilot de Word, Excel, PowerPoint y OneNote

*Seguro, recomendado.* Desactiva Copilot dentro de las apps de Office.

Qué pierdes: No podrás usar Copilot en Office, aunque lo pagues.

```text
Registro: HKCU\Software\Microsoft\Office\16.0\Word\Options\EnableCopilot = 0
Registro: HKCU\Software\Microsoft\Office\16.0\Excel\Options\EnableCopilot = 0
Registro: HKCU\Software\Microsoft\Office\16.0\PowerPoint\Options\Enable Copilot in Settings = 0
Registro: HKCU\Software\Microsoft\Office\16.0\OneNote\Options\Copilot\CopilotEnabled = 0
Registro: HKCU\Software\Microsoft\Office\16.0\OneNote\Options\Copilot\CopilotNotebooksEnabled = 0
Registro: HKCU\Software\Microsoft\Office\16.0\OneNote\Options\Copilot\CopilotSkittleEnabled = 0
```

## Microsoft Edge

### Que Edge deje de pedir ser el predeterminado

*Seguro, recomendado.* Quita la comprobación al abrir Edge y la campaña para cambiar tu navegador y buscador.

Qué pierdes: No pierdes ninguna función. Edge mostrará «Administrado por tu organización». [Documentación oficial](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/defaultbrowsersettingscampaignenabled).

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\DefaultBrowserSettingEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\DefaultBrowserSettingsCampaignEnabled = 0
```

### Quitar avisos, bienvenida y recomendaciones de Edge

*Seguro, recomendado.* Sin pantalla de bienvenida, ventanas de consejos, encuestas, Rewards, compras ni promociones.

Qué pierdes: Pierdes el comparador de precios y los cupones de Edge. [Documentación oficial](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/showrecommendationsenabled).

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\HideFirstRunExperience = 1
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\ShowRecommendationsEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\SpotlightExperiencesAndRecommendationsEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\UserFeedbackAllowed = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\ShowMicrosoftRewards = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\EdgeShoppingAssistantEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\MicrosoftEdgeInsiderPromotionEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\AddressBarTrendingSuggestEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\WalletDonationEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\ShowAcrobatSubscriptionButton = 0
```

### Quitar las noticias de la pestaña nueva

*Seguro, recomendado.* La pestaña nueva de Edge abre sin contenido de Microsoft ni carga anticipada.

Qué pierdes: Pierdes las noticias y el tiempo en esa página. [Documentación oficial](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/newtabpagecontentenabled).

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\NewTabPageContentEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\NewTabPagePrerenderEnabled = 0
```

### Que Edge no se quede abierto en segundo plano

*Seguro, recomendado.* Desactiva el arranque anticipado y los procesos que siguen activos al cerrar Edge.

Qué pierdes: Edge tarda un poco más en abrir. Sus extensiones no te avisan con el navegador cerrado. [Documentación oficial](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/startupboostenabled).

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\StartupBoostEnabled = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\BackgroundModeEnabled = 0
```

### Reducir la telemetría de Edge

*Seguro, recomendado.* Edge no envía datos opcionales de uso ni usa tu historial para personalizar anuncios y noticias.

Qué pierdes: No pierdes ninguna función importante. [Documentación oficial](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/diagnosticdata).

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\DiagnosticData = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Edge\PersonalizationReportingEnabled = 0
```

## Anuncios y avisos

### Quitar anuncios y sugerencias del menú Inicio

*Seguro, recomendado.* Sin apps promocionadas ni avisos sobre tu cuenta de Microsoft.

Qué pierdes: No pierdes ninguna función.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Start_IrisRecommendations = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Start_AccountNotifications = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-338388Enabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SystemPaneSuggestionsEnabled = 0
```

### Quitar consejos y pantallas de «termina de configurar»

*Seguro, recomendado.* Windows deja de interrumpirte con consejos, ofertas y recordatorios de configuración.

Qué pierdes: Tampoco verás los consejos útiles ni el recordatorio de copia de seguridad.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-310093Enabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-338389Enabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-338393Enabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-353694Enabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-353696Enabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SoftLandingEnabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement\ScoobeSystemSettingEnabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.Suggested\Enabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.BackupReminder\Enabled = 0
```

### Impedir que se instalen apps promocionadas

*Seguro, recomendado.* Windows no añade por su cuenta juegos ni apps de terceros.

Qué pierdes: No pierdes ninguna función. No quita las apps que ya tienes.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SilentInstalledAppsEnabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\PreInstalledAppsEnabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\OemPreInstalledAppsEnabled = 0
```

### Quitar anuncios del Explorador de archivos

*Seguro, recomendado.* Sin promociones de OneDrive ni Microsoft 365 en las carpetas.

Qué pierdes: OneDrive tampoco mostrará sus avisos dentro del Explorador.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShowSyncProviderNotifications = 0
```

### Quitar Bing del buscador de Windows

*Seguro, recomendado.* El menú Inicio busca solo en tu equipo, sin resultados web ni imágenes destacadas.

Qué pierdes: Ya no podrás buscar en internet desde el menú Inicio.

```text
Registro: HKCU\Software\Policies\Microsoft\Windows\Explorer\DisableSearchBoxSuggestions = 1
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\SearchSettings\IsDynamicSearchBoxEnabled = 0
```

### Quitar consejos de la pantalla de bloqueo

*Seguro, recomendado.* Sin datos curiosos ni sugerencias sobre la imagen.

Qué pierdes: No pierdes ninguna función.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-338387Enabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\RotatingLockScreenOverlayEnabled = 0
```

### Quitar anuncios de Microsoft 365 en Configuración

*Seguro, recomendado.* La página principal de Configuración deja de ofrecerte suscripciones.

Qué pierdes: Tampoco verás ahí avisos sobre tu cuenta de Microsoft.

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent\DisableConsumerAccountStateContent = 1
```

### Quitar apps de la Tienda al buscar

*Seguro, recomendado.* El buscador no propone instalar apps de Microsoft Store.

Qué pierdes: Para instalar apps tendrás que abrir la Tienda.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\SearchSettings\IsStoreSuggestionsEnabled = 0
```

### Desactivar los widgets

*Seguro.* Quita el panel de noticias y el tiempo de la barra de tareas y de la pantalla de bloqueo.

Qué pierdes: Pierdes el acceso rápido al tiempo y las noticias. Las versiones recientes de Windows suelen rechazar este cambio: si falla, quítalos en Configuración > Personalización > Barra de tareas.

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Dsh\AllowNewsAndInterests = 0
```

### Impedir apps de fabricantes al conectar dispositivos

*Seguro, recomendado.* Conectar un ratón o teclado ya no instala su programa por sorpresa.

Qué pierdes: Si quieres esa app, tendrás que descargarla de la web del fabricante.

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\Device Metadata\PreventDeviceMetadataFromNetwork = 1
```

### Quitar los extras de Brave

*Moderado.* Desactiva la cartera, las recompensas, la VPN, las noticias, Talk y la IA del navegador Brave.

Qué pierdes: Si guardas criptomonedas en la cartera de Brave, copia antes sus palabras de recuperación. Brave mostrará que está administrado.

```text
Registro: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveWalletDisabled = 1
Registro: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveRewardsDisabled = 1
Registro: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveVPNDisabled = 1
Registro: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveNewsDisabled = 1
Registro: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveTalkDisabled = 1
Registro: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveAIChatEnabled = 0
```

### Quitar el icono «Más información sobre esta imagen»

*Seguro, recomendado.* Desaparece del escritorio cuando usas fondos de Contenido destacado.

Qué pierdes: No pierdes ninguna función. El fondo sigue cambiando.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel\{2cc5ca98-6485-489a-920e-b3e88a6ccce3} = 1
```

### Ocultar «Recomendaciones» del menú Inicio

*Seguro.* Deja más sitio para tus apps ancladas.

Qué pierdes: No verás tus archivos recientes en el menú Inicio. Algunas ediciones de Windows ignoran este ajuste.

```text
Registro: HKCU\Software\Policies\Microsoft\Windows\Explorer\HideRecommendedSection = 1
```

## Rendimiento y sistema

### Que Windows Update no reinicie mientras lo usas

*Seguro, recomendado.* Las actualizaciones se instalan, pero Windows no reinicia con tu sesión abierta.

Qué pierdes: Acuérdate de reiniciar: algunos parches de seguridad no protegen hasta entonces.

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU\NoAutoRebootWithLoggedOnUsers = 1
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU\AUOptions = 4
```

### Abrir antes los programas de inicio

*Seguro, recomendado.* Quita la espera que Windows añade antes de abrir tus programas al arrancar.

Qué pierdes: En equipos lentos, los primeros segundos pueden ir más cargados.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize\Startupdelayinmsec = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize\WaitForIdleState = 0
```

### Añadir «Finalizar tarea» a la barra de tareas

*Seguro, recomendado.* Cierra un programa bloqueado con clic derecho en su icono.

Qué pierdes: Al finalizar una tarea se pierde lo que no hayas guardado.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings\TaskbarEndTask = 1
```

### Mostrar las extensiones de los archivos

*Seguro, recomendado.* Verás «foto.jpg.exe» en vez de «foto.jpg». Ayuda a detectar virus.

Qué pierdes: Al cambiar un nombre, no borres la extensión.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\HideFileExt = 0
```

### Quitar las transparencias

*Seguro, recomendado.* Reduce un poco el trabajo de la tarjeta gráfica. Se nota sobre todo en equipos modestos.

Qué pierdes: La barra de tareas y los menús se ven opacos.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\EnableTransparency = 0
```

### No compartir actualizaciones con otros equipos

*Seguro, recomendado.* Windows no usa tu conexión para enviar actualizaciones a otras personas.

Qué pierdes: Si tienes varios equipos en casa, cada uno descargará sus actualizaciones.

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization\DODownloadMode = 0
```

### Desactivar el inicio rápido

*Moderado.* Cada apagado es completo. Ayuda si el equipo falla al encender o si usas también Linux.

Qué pierdes: El equipo puede tardar más en arrancar. No mejora la velocidad.

```text
Registro: HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Power\HiberbootEnabled = 0
```

### Desactivar las actualizaciones automáticas

*Inseguro.* Windows no descarga nada hasta que tú pulsas «Buscar actualizaciones».

Qué pierdes: Si lo olvidas, tu equipo queda sin parches de seguridad y expuesto a ataques conocidos.

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU\NoAutoUpdate = 1
```

### Impedir que las apps de la Tienda sigan en segundo plano

*Moderado.* Las apps de Microsoft Store solo trabajan cuando las abres.

Qué pierdes: No te llegarán avisos de correo, alarmas ni mensajes de esas apps mientras estén cerradas.

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy\LetAppsRunInBackground = 2
```

### Que Windows Update no cambie tus controladores

*Moderado.* Evita que sustituya el controlador de tu tarjeta gráfica o de sonido.

Qué pierdes: Tendrás que actualizar tú los controladores, incluidos sus arreglos de seguridad. [Documentación oficial](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-update).

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\ExcludeWUDriversInQualityUpdate = 1
```

### Bloquear programas que instala la placa base

*Moderado.* Algunos fabricantes usan la BIOS para instalar su programa en cada Windows nuevo.

Qué pierdes: Puede dejar de funcionar la utilidad del fabricante o un antirrobo incluido en la BIOS.

```text
Registro: HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\DisableWpbtExecution = 1
```

### Abrir los menús más rápido

*Seguro, recomendado.* Reduce de 400 a 100 milisegundos la espera de los submenús clásicos.

Qué pierdes: No pierdes ninguna función.

```text
Registro: HKCU\Control Panel\Desktop\MenuShowDelay = 100
```

### Quitar animaciones de ventanas

*Seguro, recomendado.* Las ventanas y la barra de tareas responden sin efectos.

Qué pierdes: Windows se ve menos fluido.

```text
Registro: HKCU\Control Panel\Desktop\WindowMetrics\MinAnimate = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarAnimations = 0
```

### Permitir rutas de archivo largas

*Seguro, recomendado.* Evita errores con carpetas de más de 260 caracteres en los programas compatibles.

Qué pierdes: No pierdes ninguna función. [Documentación oficial](https://learn.microsoft.com/windows/win32/fileio/maximum-file-path-limitation).

```text
Registro: HKLM\SYSTEM\CurrentControlSet\Control\FileSystem\LongPathsEnabled = 1
```

### No recibir novedades de Windows antes de tiempo

*Seguro, recomendado.* Las funciones nuevas llegan cuando ya las ha recibido todo el mundo. Los parches de seguridad siguen llegando igual.

Qué pierdes: Tardarás más en ver las funciones nuevas.

```text
Registro: HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings\IsContinuousInnovationOptedIn = 0
```

### No cargar el Explorador antes de abrirlo

*Seguro, recomendado.* Libera la memoria que Windows reserva para abrir el Explorador más rápido.

Qué pierdes: El Explorador puede tardar un poco más en abrirse la primera vez.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShouldPrelaunchFileExplorer = 0
```

### Cortar internet mientras el equipo duerme

*Moderado.* Evita que un portátil gaste batería o se caliente en la mochila.

Qué pierdes: No llegarán mensajes ni descargas mientras duerme. Solo afecta a equipos con suspensión moderna.

```text
Registro: HKLM\SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9\ACSettingIndex = 0
Registro: HKLM\SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9\DCSettingIndex = 0
```

## Juegos

### Desactivar la grabación de juegos en segundo plano

*Seguro, recomendado.* Apaga la captura de Xbox Game Bar, que puede restar rendimiento al jugar.

Qué pierdes: No podrás grabar partidas con Game Bar. Otros grabadores siguen funcionando.

```text
Registro: HKCU\System\GameConfigStore\GameDVR_Enabled = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR\AppCaptureEnabled = 0
```

### Desactivar la integridad de memoria

*Inseguro.* Puede dar más fotogramas en algunos juegos y equipos.

Qué pierdes: Quitas una protección contra virus que atacan el núcleo de Windows. Vanguard (Valorant y League of Legends) puede exigirla para dejarte jugar.

```text
Registro: HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity\Enabled = 0
```

### Activar el modo de juego

*Seguro, recomendado.* Windows da prioridad al juego y no instala controladores mientras juegas.

Qué pierdes: No pierdes ninguna función.

```text
Registro: HKCU\Software\Microsoft\GameBar\AutoGameModeEnabled = 1
```

### Quitar la aceleración del ratón

*Seguro.* El puntero recorre siempre la misma distancia. Ayuda a apuntar en juegos.

Qué pierdes: Al principio el ratón se sentirá distinto.

```text
Registro: HKCU\Control Panel\Mouse\MouseSpeed = 0
Registro: HKCU\Control Panel\Mouse\MouseThreshold1 = 0
Registro: HKCU\Control Panel\Mouse\MouseThreshold2 = 0
```

### Quitar el aviso al pulsar Mayús cinco veces

*Seguro.* No interrumpe tus partidas con la ventana de teclas especiales.

Qué pierdes: Si usas teclas especiales por accesibilidad, no lo marques.

```text
Registro: HKCU\Control Panel\Accessibility\StickyKeys\Flags = 506
```

### Programación de GPU por hardware

*Moderado.* La tarjeta gráfica organiza su propia memoria. Hace falta para generar fotogramas con DLSS.

Qué pierdes: En algunos equipos causa tirones. Requiere una tarjeta compatible.

```text
Registro: HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode = 2
```

### Que el mando no abra la barra de juegos

*Seguro.* El botón central del mando deja de abrir Xbox Game Bar.

Qué pierdes: Tendrás que abrir la barra con Windows + G.

```text
Registro: HKCU\Software\Microsoft\GameBar\UseNexusForGameBarEnabled = 0
```

## Servicios

### Modo demostración de tiendas

*Seguro, recomendado.* Servicio para equipos en exposición. En casa no sirve de nada.

Qué pierdes: No pierdes ninguna función.

```text
Servicio: RetailDemo → deshabilitado
```

### Registro remoto

*Seguro, recomendado.* Permite a otros equipos cambiar tu Registro. Apagado estás más seguro.

Qué pierdes: Solo lo necesitan algunos administradores de empresa.

```text
Servicio: RemoteRegistry → deshabilitado
```

### Mapas sin conexión

*Seguro, recomendado.* Mantiene al día los mapas descargados.

Qué pierdes: Las apps que usen mapas de Windows sin conexión no podrán abrirlos.

```text
Servicio: MapsBroker → deshabilitado
Tarea programada: \Microsoft\Windows\Maps\MapsUpdateTask → deshabilitada
```

### Fax

*Seguro, recomendado.* Envía y recibe faxes con un módem.

Qué pierdes: No podrás usar un fax conectado a este equipo.

```text
Servicio: Fax → deshabilitado
```

### Programa Windows Insider

*Seguro, recomendado.* Solo hace falta para recibir versiones de prueba de Windows.

Qué pierdes: No recibirás versiones Insider.

```text
Servicio: wisvc → deshabilitado
```

### Compartir música de Windows Media Player

*Seguro, recomendado.* Comparte la biblioteca del reproductor antiguo con otros equipos de la red.

Qué pierdes: Una tele o consola no podrá abrir esa biblioteca.

```text
Servicio: WMPNetworkSvc → deshabilitado
```

### SysMain (carga anticipada de programas)

*Moderado.* Prepara en memoria los programas que más usas. Apágalo solo si ves que ocupa el disco sin parar.

Qué pierdes: Tus programas pueden abrir más lento, sobre todo con un disco duro. En un SSD apenas se nota. Microsoft recomienda no desactivarlo. [Documentación oficial](https://learn.microsoft.com/windows/iot/iot-enterprise/optimize/services).

```text
Servicio: SysMain → deshabilitado
```

### Índice de búsqueda

*Moderado.* Mantiene un índice de tus archivos y puede usar bastante disco en equipos lentos.

Qué pierdes: Buscar archivos será mucho más lento y Outlook puede no encontrar correos.

```text
Servicio: WSearch → deshabilitado
```

### Cola de impresión

*Moderado.* Apágalo solo si nunca imprimes.

Qué pierdes: No podrás imprimir, ni siquiera con «Imprimir en PDF».

```text
Servicio: Spooler → deshabilitado
```

### Servicios de Xbox

*Moderado.* Inicio de sesión, partidas guardadas y juego en red de Xbox.

Qué pierdes: Dejarán de funcionar Game Pass, Minecraft y otros juegos con cuenta de Xbox.

```text
Servicio: XblAuthManager → deshabilitado
Servicio: XblGameSave → deshabilitado
Servicio: XboxNetApiSvc → deshabilitado
```

### Ubicación

*Moderado.* Da tu posición a Windows y a las apps.

Qué pierdes: Fallarán «Encontrar mi dispositivo», la zona horaria automática y las apps que usan tu ubicación.

```text
Servicio: lfsvc → deshabilitado
```

### Informe de errores

*Moderado.* Envía a Microsoft datos de los programas que se cierran por un fallo.

Qué pierdes: Será más difícil averiguar por qué falla un programa. Microsoft recomienda no desactivarlo. [Documentación oficial](https://learn.microsoft.com/windows/iot/iot-enterprise/optimize/services).

```text
Servicio: WerSvc → deshabilitado
```

## Apps incluidas

### Centro de opiniones

*Seguro, recomendado.* App para enviar comentarios a Microsoft.

Qué pierdes: Puedes volver a instalarla desde Microsoft Store.

```text
App: desinstalar Microsoft.WindowsFeedbackHub para tu usuario
```

### Noticias y El tiempo

*Seguro, recomendado.* Las dos apps de Microsoft con contenido de MSN.

Qué pierdes: Puedes volver a instalarlas desde Microsoft Store.

```text
App: desinstalar Microsoft.BingNews para tu usuario
App: desinstalar Microsoft.BingWeather para tu usuario
```

### Solitario

*Seguro.* Colección de juegos de cartas con anuncios.

Qué pierdes: Puedes perder el progreso que no esté guardado en tu cuenta.

```text
App: desinstalar Microsoft.MicrosoftSolitaireCollection para tu usuario
```

### Clipchamp

*Moderado.* Editor de vídeo de Microsoft.

Qué pierdes: Puedes perder los proyectos guardados solo en este equipo.

```text
App: desinstalar Clipchamp.Clipchamp para tu usuario
```

### Microsoft 365 Copilot

*Seguro, recomendado.* Portal de Microsoft 365. No es Word, Excel ni PowerPoint, que siguen instalados.

Qué pierdes: Puedes volver a instalarla desde Microsoft Store.

```text
App: desinstalar Microsoft.MicrosoftOfficeHub para tu usuario
```

### Outlook nuevo

*Moderado.* App de correo incluida en Windows. No quita el Outlook clásico de Office.

Qué pierdes: Si es tu app de correo, tendrás que instalarla y configurar tus cuentas otra vez.

```text
App: desinstalar Microsoft.OutlookForWindows para tu usuario
```

### Microsoft Teams

*Moderado.* Chat y videollamadas.

Qué pierdes: No la quites si la usas para clases o trabajo.

```text
App: desinstalar MSTeams para tu usuario
```

### Enlace Móvil

*Moderado.* Conecta tu teléfono con Windows.

Qué pierdes: No verás las notificaciones, mensajes ni fotos de tu teléfono en el equipo.

```text
App: desinstalar Microsoft.YourPhone para tu usuario
```

### Dev Home

*Seguro, recomendado.* Panel para programadores que Microsoft ya retiró.

Qué pierdes: No pierdes ninguna función.

```text
App: desinstalar Microsoft.Windows.DevHome para tu usuario
```

### LinkedIn

*Seguro, recomendado.* App que viene promocionada en algunos equipos.

Qué pierdes: Puedes usar LinkedIn en la web. Puedes volver a instalarla desde Microsoft Store.

```text
App: desinstalar 7EE7776C.LinkedInforWindows para tu usuario
```

### Power Automate

*Moderado.* Crea tareas automáticas en tu equipo.

Qué pierdes: Dejarán de ejecutarse los flujos que tengas creados.

```text
App: desinstalar Microsoft.PowerAutomateDesktop para tu usuario
```

### Microsoft To Do

*Moderado.* Lista de tareas.

Qué pierdes: Las tareas siguen en tu cuenta, pero no te llegarán avisos aquí.

```text
App: desinstalar Microsoft.Todos para tu usuario
```

### Asistencia rápida

*Moderado.* Permite que otra persona controle tu equipo a distancia. Los estafadores la usan mucho.

Qué pierdes: Nadie de confianza podrá ayudarte con ella hasta que la instales otra vez.

```text
App: desinstalar MicrosoftCorporationII.QuickAssist para tu usuario
```

## Personalización

### Usar el tema oscuro

*Seguro.* Windows y las apps compatibles se ven oscuros.

Qué pierdes: No pierdes ninguna función.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme = 0
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\SystemUsesLightTheme = 0
```

### Barra de tareas a la izquierda

*Seguro.* El botón Inicio vuelve a su sitio clásico.

Qué pierdes: No pierdes ninguna función.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarAl = 0
```

### Ocultar el botón Vista de tareas

*Seguro.* Deja más espacio en la barra de tareas.

Qué pierdes: Puedes seguir abriéndola con Win + Tab.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShowTaskViewButton = 0
```

### Mostrar el buscador solo como icono

*Seguro.* Cambia el cuadro de búsqueda de la barra de tareas por una lupa.

Qué pierdes: No pierdes ninguna función.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Search\SearchboxTaskbarMode = 1
```

### Un clic abre la última ventana usada

*Seguro.* Al pulsar un programa con varias ventanas, vuelves a la última.

Qué pierdes: Para ver las miniaturas, deja el ratón encima del icono.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\LastActiveClick = 1
```

### Abrir el Explorador en «Este equipo»

*Seguro.* Verás tus discos en vez de los archivos recientes.

Qué pierdes: No pierdes ninguna función.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\LaunchTo = 1
```

### Mostrar los archivos ocultos

*Seguro.* Verás las carpetas que Windows esconde.

Qué pierdes: No borres archivos ocultos si no sabes qué son.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Hidden = 1
```

### Quitar el panel del móvil del menú Inicio

*Seguro.* Oculta la columna de Enlace Móvil.

Qué pierdes: No verás la batería ni los mensajes del móvil en el menú Inicio.

```text
Registro: HKCU\Software\Microsoft\Windows\CurrentVersion\Start\Companions\Microsoft.YourPhone_8wekyb3d8bbwe\IsEnabled = 0
```

### Recuperar el menú completo del clic derecho

*Seguro.* Muestra todas las opciones sin pasar por «Mostrar más opciones».

Qué pierdes: Pierdes el menú nuevo, con sus iconos de copiar y pegar.

```text
Registro: HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32\(Predeterminado) = (vacío)
Registro: HKCU\Software\Classes\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}\InprocServer32\(Predeterminado) = (vacío)
```

### Quitar Galería del Explorador

*Seguro.* Desaparece del panel izquierdo.

Qué pierdes: No pierdes fotos. Siguen en la carpeta Imágenes.

```text
Registro: HKCU\Software\Classes\CLSID\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}\System.IsPinnedToNameSpaceTree = 0
```
