# Every tweak, and exactly what it changes

[Back to the main page](../README.md) · [Español](AJUSTES.md)

This list is generated from the program. Before changing a value, SinixZero saves the original one so you can undo it. Removed apps are the exception: they have to be reinstalled from the Store.

99 tweaks: 73 safe, 24 moderate and 2 unsafe.

[Telemetry](#telemetry) · [Copilot and AI](#copilot-and-ai) · [Microsoft Edge](#microsoft-edge) · [Ads and nags](#ads-and-nags) · [Performance and system](#performance-and-system) · [Games](#games) · [Services](#services) · [Built-in apps](#built-in-apps) · [Personalization](#personalization)

## Telemetry

### Send only required diagnostic data

*Safe, recommended.* Limits Windows telemetry to the minimum that Home and Pro allow.

What you lose: Microsoft still receives the required data. Turning it off completely is only possible on Enterprise and Education. You won't be able to join the Insider program. [Official documentation](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-system).

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection\AllowTelemetry = 1
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection\DoNotShowFeedbackNotifications = 1
```

### Turn off the advertising ID

*Safe, recommended.* Apps stop using an identifier of yours to personalize ads.

What you lose: You'll see the same number of ads in apps, but less personalized.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo\Enabled = 0
```

### Turn off suggestions based on your diagnostic data

*Safe, recommended.* Windows stops using your diagnostic data to give you tips and offers.

What you lose: You don't lose any feature.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Privacy\TailoredExperiencesWithDiagnosticDataEnabled = 0
```

### Don't collect your typing or your voice

*Moderate.* Turns off the personal typing dictionary and online speech recognition.

What you lose: Voice typing (Win + H) may stop working, and typing suggestions will be less accurate.

```text
Registry: HKCU\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy\HasAccepted = 0
Registry: HKCU\Software\Microsoft\Input\TIPC\Enabled = 0
Registry: HKCU\Software\Microsoft\InputPersonalization\RestrictImplicitInkCollection = 1
Registry: HKCU\Software\Microsoft\InputPersonalization\RestrictImplicitTextCollection = 1
Registry: HKCU\Software\Microsoft\InputPersonalization\TrainedDataStore\HarvestContacts = 0
```

### Don't store or upload activity history

*Safe, recommended.* Windows doesn't record which apps and files you open to send it to your account.

What you lose: You won't be able to continue activities from this PC on another device.

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\System\PublishUserActivities = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\System\UploadUserActivities = 0
```

### Stop Windows from asking for feedback

*Safe, recommended.* Removes the surveys and their scheduled tasks.

What you lose: You don't lose any feature.

```text
Registry: HKCU\Software\Microsoft\Siuf\Rules\NumberOfSIUFInPeriod = 0
Scheduled task: \Microsoft\Windows\Feedback\Siuf\DmClient → disabled
Scheduled task: \Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload → disabled
```

### Turn off customer experience tasks

*Safe, recommended.* Stops the scheduled tasks that collect usage data about Windows and your USB devices.

What you lose: You don't lose any feature.

```text
Scheduled task: \Microsoft\Windows\Customer Experience Improvement Program\Consolidator → disabled
Scheduled task: \Microsoft\Windows\Customer Experience Improvement Program\UsbCeip → disabled
```

### Turn off the telemetry service (DiagTrack)

*Moderate.* Shuts down the service that sends diagnostic data to Microsoft.

What you lose: Microsoft support will have less information about your errors. A major update may turn it back on.

```text
Service: DiagTrack → deshabilitado
Service: dmwappushservice → deshabilitado
```

### Turn off compatibility analysis

*Moderate.* Stops the task that scans your programs and sometimes uses a lot of disk and CPU.

What you lose: Windows Update may take longer to offer you the next version, or may not warn you about incompatible programs.

```text
Scheduled task: \Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser → disabled
Scheduled task: \Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser Exp → disabled
```

### Reduce Office telemetry

*Safe, recommended.* Word, Excel and the rest stop sending diagnostic data, both optional and required.

What you lose: Office still sends the data it needs to work, such as the license. [Official documentation](https://learn.microsoft.com/microsoft-365-apps/privacy/manage-privacy-controls).

```text
Registry: HKCU\Software\Policies\Microsoft\office\common\clienttelemetry\sendtelemetry = 3
```

### Don't track which programs you open

*Safe, recommended.* Windows stops recording your programs to sort the Start menu.

What you lose: The "most used" list disappears, and the Run box (Win+R) may stop remembering what you type.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Start_TrackProgs = 0
```

### Don't share your language list with websites

*Safe, recommended.* Web pages don't get your languages from Windows.

What you lose: Some websites may open in another language the first time.

```text
Registry: HKCU\Control Panel\International\User Profile\HttpAcceptLanguageOptOut = 1
```

### Keep Search out of your cloud

*Safe, recommended.* Windows Search stops looking in OneDrive, Outlook and other accounts.

What you lose: Files that are only in the cloud won't show up in Windows Search.

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search\AllowCloudSearch = 0
```

## Copilot and AI

### Uninstall Copilot

*Safe, recommended.* Removes the Copilot app for your user. It's the method that works today, because the old policy doesn't affect the new app.

What you lose: You can reinstall it from the Microsoft Store. The app's local data is deleted. [Official documentation](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai).

```text
App: uninstall Microsoft.Copilot for your user
```

### Remove Copilot from the taskbar

*Safe, recommended.* Hides the button and turns off the old Copilot panel.

What you lose: Microsoft marks this policy as obsolete. On recent versions, use it together with "Uninstall Copilot". [Official documentation](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai).

```text
Registry: HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot\TurnOffWindowsCopilot = 1
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShowCopilotButton = 0
```

### Block Recall

*Safe, recommended.* Prevents Windows from saving snapshots of what you do on screen.

What you lose: If you already used Recall, saved snapshots are deleted and undoing won't bring them back. Only affects Copilot+ PCs. [Official documentation](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai).

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\AllowRecallEnablement = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\DisableAIDataAnalysis = 1
```

### Turn off Click to Do

*Safe, recommended.* Removes the AI actions that appear over text and images on screen.

What you lose: Microsoft documents this policy for Insider versions, so it may have no effect on others. [Official documentation](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai).

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\DisableClickToDo = 1
```

### Remove AI from Paint and Notepad

*Safe, recommended.* Turns off AI text rewriting, image generation and generative fill.

What you lose: "Remove background" in Paint is also turned off.

```text
Registry: HKLM\SOFTWARE\Policies\WindowsNotepad\DisableAIFeatures = 1
Registry: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\DisableCocreator = 1
Registry: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\DisableGenerativeFill = 1
Registry: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\DisableImageCreator = 1
Registry: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\DisableGenerativeErase = 1
Registry: HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint\DisableRemoveBackground = 1
```

### Don't start the AI service automatically

*Moderate.* The WSAIFabricSvc service switches to manual start and only runs if an app asks for it.

What you lose: AI features on Copilot+ PCs may take longer or fail.

```text
Service: WSAIFabricSvc → manual
```

### Remove Copilot and AI from Edge

*Safe, recommended.* Hides the Copilot button, the sidebar, the writing assistant and the local AI models.

What you lose: You also lose the other sidebar tools. Edge will show "Managed by your organization". [Official documentation](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/hubssidebarenabled).

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\HubsSidebarEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\Microsoft365CopilotChatIconEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\CopilotNewTabPageEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\ComposeInlineEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\GenAILocalFoundationalModelSettings = 1
```

### Remove AI from Google Chrome

*Safe, recommended.* Turns off Gemini, AI mode, "Help me write" and the model Chrome downloads to your disk.

What you lose: Chrome will show "Your browser is managed by your organization".

```text
Registry: HKLM\SOFTWARE\Policies\Google\Chrome\GeminiSettings = 1
Registry: HKLM\SOFTWARE\Policies\Google\Chrome\AIModeSettings = 1
Registry: HKLM\SOFTWARE\Policies\Google\Chrome\GenAILocalFoundationalModelSettings = 1
Registry: HKLM\SOFTWARE\Policies\Google\Chrome\HelpMeWriteSettings = 2
Registry: HKLM\SOFTWARE\Policies\Google\Chrome\HistorySearchSettings = 2
Registry: HKLM\SOFTWARE\Policies\Google\Chrome\TabCompareSettings = 2
```

### Remove Copilot from Word, Excel, PowerPoint and OneNote

*Safe, recommended.* Turns off Copilot inside the Office apps.

What you lose: You won't be able to use Copilot in Office, even if you pay for it.

```text
Registry: HKCU\Software\Microsoft\Office\16.0\Word\Options\EnableCopilot = 0
Registry: HKCU\Software\Microsoft\Office\16.0\Excel\Options\EnableCopilot = 0
Registry: HKCU\Software\Microsoft\Office\16.0\PowerPoint\Options\Enable Copilot in Settings = 0
Registry: HKCU\Software\Microsoft\Office\16.0\OneNote\Options\Copilot\CopilotEnabled = 0
Registry: HKCU\Software\Microsoft\Office\16.0\OneNote\Options\Copilot\CopilotNotebooksEnabled = 0
Registry: HKCU\Software\Microsoft\Office\16.0\OneNote\Options\Copilot\CopilotSkittleEnabled = 0
```

## Microsoft Edge

### Stop Edge from asking to be the default

*Safe, recommended.* Removes the check when Edge opens and the campaign to change your browser and search engine.

What you lose: You don't lose any feature. Edge will show "Managed by your organization". [Official documentation](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/defaultbrowsersettingscampaignenabled).

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\DefaultBrowserSettingEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\DefaultBrowserSettingsCampaignEnabled = 0
```

### Remove Edge prompts, welcome screens and recommendations

*Safe, recommended.* No welcome screen, tip pop-ups, surveys, Rewards, shopping or promotions.

What you lose: You lose Edge's price comparison and coupons. [Official documentation](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/showrecommendationsenabled).

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\HideFirstRunExperience = 1
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\ShowRecommendationsEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\SpotlightExperiencesAndRecommendationsEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\UserFeedbackAllowed = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\ShowMicrosoftRewards = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\EdgeShoppingAssistantEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\MicrosoftEdgeInsiderPromotionEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\AddressBarTrendingSuggestEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\WalletDonationEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\ShowAcrobatSubscriptionButton = 0
```

### Remove news from the new tab page

*Safe, recommended.* Edge's new tab opens with no Microsoft content or preloading.

What you lose: You lose the news and weather on that page. [Official documentation](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/newtabpagecontentenabled).

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\NewTabPageContentEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\NewTabPagePrerenderEnabled = 0
```

### Don't let Edge stay open in the background

*Safe, recommended.* Turns off startup boost and the processes that stay active after closing Edge.

What you lose: Edge takes a little longer to open. Its extensions can't notify you while the browser is closed. [Official documentation](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/startupboostenabled).

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\StartupBoostEnabled = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\BackgroundModeEnabled = 0
```

### Reduce Edge telemetry

*Safe, recommended.* Edge doesn't send optional usage data or use your history to personalize ads and news.

What you lose: You don't lose any important feature. [Official documentation](https://learn.microsoft.com/deployedge/microsoft-edge-browser-policies/diagnosticdata).

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\DiagnosticData = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Edge\PersonalizationReportingEnabled = 0
```

## Ads and nags

### Remove ads and suggestions from the Start menu

*Safe, recommended.* No promoted apps or notices about your Microsoft account.

What you lose: You don't lose any feature.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Start_IrisRecommendations = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Start_AccountNotifications = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-338388Enabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SystemPaneSuggestionsEnabled = 0
```

### Remove tips and "finish setting up" screens

*Safe, recommended.* Windows stops interrupting you with tips, offers and setup reminders.

What you lose: You won't see the useful tips or the backup reminder either.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-310093Enabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-338389Enabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-338393Enabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-353694Enabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-353696Enabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SoftLandingEnabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement\ScoobeSystemSettingEnabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.Suggested\Enabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.BackupReminder\Enabled = 0
```

### Prevent promoted apps from being installed

*Safe, recommended.* Windows doesn't add games or third-party apps on its own.

What you lose: You don't lose any feature. It doesn't remove the apps you already have.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SilentInstalledAppsEnabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\PreInstalledAppsEnabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\OemPreInstalledAppsEnabled = 0
```

### Remove ads from File Explorer

*Safe, recommended.* No OneDrive or Microsoft 365 promotions in your folders.

What you lose: OneDrive won't show its notices inside File Explorer either.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShowSyncProviderNotifications = 0
```

### Remove Bing from Windows Search

*Safe, recommended.* The Start menu searches only your PC, with no web results or highlighted images.

What you lose: You won't be able to search the internet from the Start menu.

```text
Registry: HKCU\Software\Policies\Microsoft\Windows\Explorer\DisableSearchBoxSuggestions = 1
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\SearchSettings\IsDynamicSearchBoxEnabled = 0
```

### Remove tips from the lock screen

*Safe, recommended.* No fun facts or suggestions about the picture.

What you lose: You don't lose any feature.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\SubscribedContent-338387Enabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager\RotatingLockScreenOverlayEnabled = 0
```

### Remove Microsoft 365 ads from Settings

*Safe, recommended.* The Settings home page stops offering you subscriptions.

What you lose: You won't see notices about your Microsoft account there either.

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent\DisableConsumerAccountStateContent = 1
```

### Remove Store apps from search

*Safe, recommended.* Search doesn't suggest installing Microsoft Store apps.

What you lose: To install apps you'll have to open the Store.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\SearchSettings\IsStoreSuggestionsEnabled = 0
```

### Turn off widgets

*Safe.* Removes the news and weather panel from the taskbar and the lock screen.

What you lose: You lose quick access to weather and news. Recent Windows versions often reject this change: if it fails, remove them in Settings > Personalization > Taskbar.

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Dsh\AllowNewsAndInterests = 0
```

### Block manufacturer apps when connecting devices

*Safe, recommended.* Plugging in a mouse or keyboard no longer installs its software by surprise.

What you lose: If you want that app, you'll have to download it from the manufacturer's website.

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\Device Metadata\PreventDeviceMetadataFromNetwork = 1
```

### Remove Brave's extras

*Moderate.* Turns off the wallet, rewards, VPN, news, Talk and AI in the Brave browser.

What you lose: If you keep crypto in Brave's wallet, back up its recovery phrase first. Brave will show that it is managed.

```text
Registry: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveWalletDisabled = 1
Registry: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveRewardsDisabled = 1
Registry: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveVPNDisabled = 1
Registry: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveNewsDisabled = 1
Registry: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveTalkDisabled = 1
Registry: HKLM\SOFTWARE\Policies\BraveSoftware\Brave\BraveAIChatEnabled = 0
```

### Remove the "Learn about this picture" icon

*Safe, recommended.* It disappears from the desktop when you use Windows Spotlight backgrounds.

What you lose: You don't lose any feature. The background keeps changing.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel\{2cc5ca98-6485-489a-920e-b3e88a6ccce3} = 1
```

### Hide "Recommended" in the Start menu

*Safe.* Leaves more room for your pinned apps.

What you lose: You won't see your recent files in the Start menu. Some Windows editions ignore this setting.

```text
Registry: HKCU\Software\Policies\Microsoft\Windows\Explorer\HideRecommendedSection = 1
```

## Performance and system

### Don't let Windows Update restart while you're using the PC

*Safe, recommended.* Updates are installed, but Windows doesn't restart while you're signed in.

What you lose: Remember to restart: some security patches don't protect you until you do.

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU\NoAutoRebootWithLoggedOnUsers = 1
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU\AUOptions = 4
```

### Open startup programs sooner

*Safe, recommended.* Removes the delay Windows adds before opening your programs at startup.

What you lose: On slow PCs, the first few seconds may be busier.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize\Startupdelayinmsec = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize\WaitForIdleState = 0
```

### Add "End task" to the taskbar

*Safe, recommended.* Closes a frozen program by right-clicking its icon.

What you lose: Ending a task loses anything you haven't saved.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings\TaskbarEndTask = 1
```

### Show file extensions

*Safe, recommended.* You'll see "photo.jpg.exe" instead of "photo.jpg". Helps you spot viruses.

What you lose: When renaming a file, don't delete the extension.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\HideFileExt = 0
```

### Remove transparency effects

*Safe, recommended.* Slightly reduces the work of the graphics card. Mostly noticeable on modest PCs.

What you lose: The taskbar and menus look opaque.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\EnableTransparency = 0
```

### Don't share updates with other PCs

*Safe, recommended.* Windows doesn't use your connection to send updates to other people.

What you lose: If you have several PCs at home, each one will download its own updates.

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization\DODownloadMode = 0
```

### Turn off fast startup

*Moderate.* Every shutdown is complete. Helps if the PC has trouble starting or if you also use Linux.

What you lose: The PC may take longer to start. It doesn't make it faster.

```text
Registry: HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Power\HiberbootEnabled = 0
```

### Turn off automatic updates

*Unsafe.* Windows downloads nothing until you press "Check for updates".

What you lose: If you forget, your PC is left without security patches and exposed to known attacks.

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU\NoAutoUpdate = 1
```

### Stop Store apps from running in the background

*Moderate.* Microsoft Store apps only work when you open them.

What you lose: You won't get mail notifications, alarms or messages from those apps while they're closed.

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy\LetAppsRunInBackground = 2
```

### Don't let Windows Update change your drivers

*Moderate.* Prevents it from replacing your graphics or sound driver.

What you lose: You'll have to update drivers yourself, including their security fixes. [Official documentation](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-update).

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\ExcludeWUDriversInQualityUpdate = 1
```

### Block programs installed by the motherboard

*Moderate.* Some manufacturers use the BIOS to install their software on every new Windows.

What you lose: The manufacturer's utility or an anti-theft feature built into the BIOS may stop working.

```text
Registry: HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\DisableWpbtExecution = 1
```

### Open menus faster

*Safe, recommended.* Reduces the delay of classic submenus from 400 to 100 milliseconds.

What you lose: You don't lose any feature.

```text
Registry: HKCU\Control Panel\Desktop\MenuShowDelay = 100
```

### Remove window animations

*Safe, recommended.* Windows and the taskbar respond without effects.

What you lose: Windows looks less smooth.

```text
Registry: HKCU\Control Panel\Desktop\WindowMetrics\MinAnimate = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarAnimations = 0
```

### Allow long file paths

*Safe, recommended.* Avoids errors with folders longer than 260 characters in compatible programs.

What you lose: You don't lose any feature. [Official documentation](https://learn.microsoft.com/windows/win32/fileio/maximum-file-path-limitation).

```text
Registry: HKLM\SYSTEM\CurrentControlSet\Control\FileSystem\LongPathsEnabled = 1
```

### Don't get new Windows features early

*Safe, recommended.* New features arrive once everyone else already has them. Security patches keep arriving as usual.

What you lose: You'll wait longer to see new features.

```text
Registry: HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings\IsContinuousInnovationOptedIn = 0
```

### Don't preload File Explorer

*Safe, recommended.* Frees the memory Windows reserves to open File Explorer faster.

What you lose: File Explorer may take a little longer to open the first time.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShouldPrelaunchFileExplorer = 0
```

### Cut internet access while the PC sleeps

*Moderate.* Keeps a laptop from draining its battery or overheating in your bag.

What you lose: No messages or downloads will arrive during sleep. Only affects PCs with modern standby.

```text
Registry: HKLM\SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9\ACSettingIndex = 0
Registry: HKLM\SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9\DCSettingIndex = 0
```

## Games

### Turn off background game recording

*Safe, recommended.* Turns off Xbox Game Bar capture, which can hurt performance while gaming.

What you lose: You won't be able to record gameplay with Game Bar. Other recorders still work.

```text
Registry: HKCU\System\GameConfigStore\GameDVR_Enabled = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR\AppCaptureEnabled = 0
```

### Turn off memory integrity

*Unsafe.* May give you more frames in some games and PCs.

What you lose: You remove a protection against viruses that attack the Windows kernel. Vanguard (Valorant and League of Legends) may require it to let you play.

```text
Registry: HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity\Enabled = 0
```

### Turn on Game Mode

*Safe, recommended.* Windows prioritizes the game and doesn't install drivers while you play.

What you lose: You don't lose any feature.

```text
Registry: HKCU\Software\Microsoft\GameBar\AutoGameModeEnabled = 1
```

### Remove mouse acceleration

*Safe.* The pointer always travels the same distance. Helps with aiming in games.

What you lose: The mouse will feel different at first.

```text
Registry: HKCU\Control Panel\Mouse\MouseSpeed = 0
Registry: HKCU\Control Panel\Mouse\MouseThreshold1 = 0
Registry: HKCU\Control Panel\Mouse\MouseThreshold2 = 0
```

### Remove the prompt when pressing Shift five times

*Safe.* Keeps the Sticky Keys window from interrupting your games.

What you lose: If you use Sticky Keys for accessibility, don't select this.

```text
Registry: HKCU\Control Panel\Accessibility\StickyKeys\Flags = 506
```

### Hardware-accelerated GPU scheduling

*Moderate.* The graphics card manages its own memory. Needed for DLSS frame generation.

What you lose: Causes stutter on some PCs. Requires a compatible card.

```text
Registry: HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode = 2
```

### Don't let the controller open the Game Bar

*Safe.* The controller's center button no longer opens Xbox Game Bar.

What you lose: You'll have to open the bar with Windows + G.

```text
Registry: HKCU\Software\Microsoft\GameBar\UseNexusForGameBarEnabled = 0
```

## Services

### Retail demo mode

*Safe, recommended.* Service for display PCs in stores. Useless at home.

What you lose: You don't lose any feature.

```text
Service: RetailDemo → deshabilitado
```

### Remote Registry

*Safe, recommended.* Lets other PCs change your Registry. You're safer with it off.

What you lose: Only some company administrators need it.

```text
Service: RemoteRegistry → deshabilitado
```

### Offline maps

*Safe, recommended.* Keeps downloaded maps up to date.

What you lose: Apps that use offline Windows maps won't be able to open them.

```text
Service: MapsBroker → deshabilitado
Scheduled task: \Microsoft\Windows\Maps\MapsUpdateTask → disabled
```

### Fax

*Safe, recommended.* Sends and receives faxes with a modem.

What you lose: You won't be able to use a fax connected to this PC.

```text
Service: Fax → deshabilitado
```

### Windows Insider program

*Safe, recommended.* Only needed to receive test versions of Windows.

What you lose: You won't receive Insider builds.

```text
Service: wisvc → deshabilitado
```

### Windows Media Player music sharing

*Safe, recommended.* Shares the old player's library with other devices on the network.

What you lose: A TV or console won't be able to open that library.

```text
Service: WMPNetworkSvc → deshabilitado
```

### SysMain (program preloading)

*Moderate.* Keeps your most used programs ready in memory. Turn it off only if you see it hammering the disk.

What you lose: Your programs may open more slowly, especially on a hard drive. Barely noticeable on an SSD. Microsoft recommends leaving it on. [Official documentation](https://learn.microsoft.com/windows/iot/iot-enterprise/optimize/services).

```text
Service: SysMain → deshabilitado
```

### Search index

*Moderate.* Keeps an index of your files and can use a lot of disk on slow PCs.

What you lose: Searching for files will be much slower, and Outlook may not find emails.

```text
Service: WSearch → deshabilitado
```

### Print spooler

*Moderate.* Turn it off only if you never print.

What you lose: You won't be able to print, not even with "Print to PDF".

```text
Service: Spooler → deshabilitado
```

### Xbox services

*Moderate.* Xbox sign-in, saved games and online play.

What you lose: Game Pass, Minecraft and other games with an Xbox account will stop working.

```text
Service: XblAuthManager → deshabilitado
Service: XblGameSave → deshabilitado
Service: XboxNetApiSvc → deshabilitado
```

### Location

*Moderate.* Gives your position to Windows and apps.

What you lose: "Find my device", automatic time zone and apps that use your location will fail.

```text
Service: lfsvc → deshabilitado
```

### Error reporting

*Moderate.* Sends Microsoft data about programs that crash.

What you lose: It will be harder to find out why a program crashes. Microsoft recommends leaving it on. [Official documentation](https://learn.microsoft.com/windows/iot/iot-enterprise/optimize/services).

```text
Service: WerSvc → deshabilitado
```

## Built-in apps

### Feedback Hub

*Safe, recommended.* App for sending feedback to Microsoft.

What you lose: You can reinstall it from the Microsoft Store.

```text
App: uninstall Microsoft.WindowsFeedbackHub for your user
```

### News and Weather

*Safe, recommended.* Microsoft's two apps with MSN content.

What you lose: You can reinstall them from the Microsoft Store.

```text
App: uninstall Microsoft.BingNews for your user
App: uninstall Microsoft.BingWeather for your user
```

### Solitaire

*Safe.* Collection of card games with ads.

What you lose: You may lose any progress not saved to your account.

```text
App: uninstall Microsoft.MicrosoftSolitaireCollection for your user
```

### Clipchamp

*Moderate.* Microsoft's video editor.

What you lose: You may lose projects saved only on this PC.

```text
App: uninstall Clipchamp.Clipchamp for your user
```

### Microsoft 365 Copilot

*Safe, recommended.* Microsoft 365 portal. It isn't Word, Excel or PowerPoint, which stay installed.

What you lose: You can reinstall it from the Microsoft Store.

```text
App: uninstall Microsoft.MicrosoftOfficeHub for your user
```

### New Outlook

*Moderate.* Mail app included with Windows. Doesn't remove the classic Outlook from Office.

What you lose: If it's your mail app, you'll have to reinstall it and set up your accounts again.

```text
App: uninstall Microsoft.OutlookForWindows for your user
```

### Microsoft Teams

*Moderate.* Chat and video calls.

What you lose: Don't remove it if you use it for school or work.

```text
App: uninstall MSTeams for your user
```

### Phone Link

*Moderate.* Connects your phone to Windows.

What you lose: You won't see your phone's notifications, messages or photos on the PC.

```text
App: uninstall Microsoft.YourPhone for your user
```

### Dev Home

*Safe, recommended.* Developer dashboard that Microsoft already retired.

What you lose: You don't lose any feature.

```text
App: uninstall Microsoft.Windows.DevHome for your user
```

### LinkedIn

*Safe, recommended.* App that comes promoted on some PCs.

What you lose: You can use LinkedIn on the web. You can reinstall it from the Microsoft Store.

```text
App: uninstall 7EE7776C.LinkedInforWindows for your user
```

### Power Automate

*Moderate.* Creates automated tasks on your PC.

What you lose: Any flows you've created will stop running.

```text
App: uninstall Microsoft.PowerAutomateDesktop for your user
```

### Microsoft To Do

*Moderate.* Task list.

What you lose: Your tasks stay in your account, but you won't get reminders here.

```text
App: uninstall Microsoft.Todos for your user
```

### Quick Assist

*Moderate.* Lets another person control your PC remotely. Scammers use it a lot.

What you lose: No one you trust will be able to help you with it until you reinstall it.

```text
App: uninstall MicrosoftCorporationII.QuickAssist for your user
```

## Personalization

### Use dark theme

*Safe.* Windows and compatible apps look dark.

What you lose: You don't lose any feature.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme = 0
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\SystemUsesLightTheme = 0
```

### Taskbar on the left

*Safe.* The Start button goes back to its classic spot.

What you lose: You don't lose any feature.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarAl = 0
```

### Hide the Task View button

*Safe.* Leaves more room on the taskbar.

What you lose: You can still open it with Win + Tab.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShowTaskViewButton = 0
```

### Show search as an icon only

*Safe.* Replaces the search box on the taskbar with a magnifying glass.

What you lose: You don't lose any feature.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Search\SearchboxTaskbarMode = 1
```

### One click opens the last window used

*Safe.* Clicking a program with several windows takes you back to the last one.

What you lose: To see the thumbnails, hover over the icon.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\LastActiveClick = 1
```

### Open File Explorer to "This PC"

*Safe.* You'll see your drives instead of recent files.

What you lose: You don't lose any feature.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\LaunchTo = 1
```

### Show hidden files

*Safe.* You'll see the folders Windows hides.

What you lose: Don't delete hidden files if you don't know what they are.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Hidden = 1
```

### Remove the phone panel from the Start menu

*Safe.* Hides the Phone Link column.

What you lose: You won't see your phone's battery or messages in the Start menu.

```text
Registry: HKCU\Software\Microsoft\Windows\CurrentVersion\Start\Companions\Microsoft.YourPhone_8wekyb3d8bbwe\IsEnabled = 0
```

### Bring back the full right-click menu

*Safe.* Shows every option without going through "Show more options".

What you lose: You lose the new menu, with its copy and paste icons.

```text
Registry: HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32\(Default) = (empty)
Registry: HKCU\Software\Classes\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}\InprocServer32\(Default) = (empty)
```

### Remove Gallery from File Explorer

*Safe.* It disappears from the left panel.

What you lose: You don't lose photos. They're still in the Pictures folder.

```text
Registry: HKCU\Software\Classes\CLSID\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}\System.IsPinnedToNameSpaceTree = 0
```
