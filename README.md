<p align="center"><a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="docs/portada.png" alt="SinixZero, por sinixmo: tu Windows 11, a cero" width="100%"></a></p>

<p align="center">
  <a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="https://img.shields.io/badge/%E2%AC%87%20Descargar-3ee0e6?style=for-the-badge&labelColor=0b1220&color=1aa7b8" alt="Descargar"></a>
  <a href="https://github.com/proyect-cpu/SinixZero/releases"><img src="https://img.shields.io/github/v/release/proyect-cpu/SinixZero?include_prereleases&style=for-the-badge&label=beta&labelColor=0b1220&color=3b82f6" alt="Última beta"></a>
  <img src="https://img.shields.io/badge/Windows-11-4d96ff?style=for-the-badge&labelColor=0b1220" alt="Windows 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licencia-MIT-7c6cff?style=for-the-badge&labelColor=0b1220" alt="MIT"></a>
  <a href="https://github.com/proyect-cpu/SinixZero/stargazers"><img src="https://img.shields.io/github/stars/proyect-cpu/SinixZero?style=for-the-badge&label=%E2%98%85&labelColor=0b1220&color=f5b942" alt="Estrellas"></a>
</p>

<p align="center">
  <b>Quita a Windows 11 la telemetría, Copilot, los anuncios y lo que no usas.</b><br>
  Cada ajuste te dice qué cambia, qué pierdes y qué riesgo tiene. Un solo <code>.exe</code>, sin instalar nada.
</p>

<p align="center">
  <a href="#-pruébalo-sin-riesgo">Probarlo</a> ·
  <a href="#-qué-hace">Qué hace</a> ·
  <a href="#-números-medidos">Números</a> ·
  <a href="#-seguridad">Seguridad</a> ·
  <a href="docs/GUIA.md">Guía completa</a> ·
  <a href="README.en.md">English</a>
</p>

<p align="center"><img src="docs/demo.webp" alt="Recorrido por SinixZero: buscar ajustes, limpiar, liberar memoria y dejar Windows en cero" width="100%"></p>

## 🚀 Pruébalo sin riesgo

1. Descarga el `.zip` de [**Releases**](https://github.com/proyect-cpu/SinixZero/releases) y descomprímelo.
2. Abre una terminal en esa carpeta y lanza la demo, que **no cambia nada en tu equipo**:

```powershell
.\SinixZero.exe --demo
```

3. ¿Te convence? Abre `SinixZero.exe`, pulsa **Dejarlo en cero** y revisa antes de aplicar.

> [!NOTE]
> Es una beta, probada en pocos equipos. En las [notas de la versión](NOTAS.md) está qué se ha probado, qué falla y qué no se puede deshacer.

## ✨ Qué hace

<table>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/ajustes.png"><img src="docs/ajustes.png" alt="99 ajustes explicados"></a>
      <h3>99 ajustes explicados</h3>
      <p>Telemetría, Copilot, Edge, anuncios, servicios, apps y juegos. Con buscador y filtro por riesgo: seguro, moderado o inseguro.</p>
    </td>
    <td width="50%" valign="top">
      <a href="docs/limpieza.png"><img src="docs/limpieza.png" alt="Limpieza a fondo"></a>
      <h3>Limpieza a fondo</h3>
      <p>Windows, navegadores, juegos y programas que ni conoce: los reconoce por la forma de su caché. También archivos grandes y duplicados.</p>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/memoria.png"><img src="docs/memoria.png" alt="Memoria que dice la verdad"></a>
      <h3>Memoria que dice la verdad</h3>
      <p>Anuncia cuánto va a soltar, lo mide a los 10 segundos y te dice qué no tocó y por qué. Nunca el programa que tienes delante.</p>
    </td>
    <td width="50%" valign="top">
      <a href="docs/juego.png"><img src="docs/juego.png" alt="Modo Juego"></a>
      <h3>Modo Juego</h3>
      <p>Mientras juegas, pone lo de fondo en modo eficiencia y lo devuelve al salir. Respeta Vanguard, las llamadas y lo que graba.</p>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/update.png"><img src="docs/update.png" alt="Vigila Windows Update"></a>
      <h3>Vigila Windows Update</h3>
      <p>Si una actualización deshace un ajuste, te enseña cuál, qué valor cambió y qué se instaló justo antes.</p>
    </td>
    <td width="50%" valign="top">
      <a href="docs/reparar.png"><img src="docs/reparar.png" alt="Vuelve atrás cuando quieras"></a>
      <h3>Vuelve atrás cuando quieras</h3>
      <p>Guarda el valor original de cada cambio. Deshaz uno o todo de una vez, y compara el antes con el después.</p>
    </td>
  </tr>
</table>

<details>
<summary><b>Más capturas</b>: Inicio, Arranque y tema claro</summary>
<br>

![Inicio](docs/inicio.png)
![Arranque](docs/arranque.png)
![Tema claro](docs/claro.png)

</details>

## 📊 Números medidos

En un portátil con un Core Ultra 7 155H y 16 GB, sin enchufar.

| | |
| --- | --- |
| **Abrir la app** | De 0,9 a 1,6 segundos |
| **Buscar entre los 99 ajustes** | Menos de 50 ms |
| **Memoria en segundo plano** | 17 MB, con un tope de 67 que impone Windows |
| **Procesador, sin tocar nada** | Del 1 al 3 % de un núcleo |
| **Liberar memoria**, en uso normal | 1,1 GB, y 1,0 GB a los 10 segundos |
| **Modo Juego**, con 8 tareas de fondo | De 55 a 68 imágenes por segundo en un programa de prueba |

Si no tienes nada trabajando detrás, el modo Juego no gana nada, y la app te lo dice. El resto de mediciones está en la [guía](docs/GUIA.md#cuánto-gasta).

## 🛡 Seguridad

- **No toca** Defender, el firewall, el control de cuentas ni los servicios de Windows Update.
- **No desinstala** Edge ni WebView2: otras apps los necesitan.
- **Lo inseguro nunca se marca solo**, y antes tienes que aceptar el riesgo.
- **Las apps que quites no vuelven con Deshacer:** hay que instalarlas otra vez desde la Tienda. Lo que borra la limpieza tampoco se recupera.
- **Se prueba en equipos de usar y tirar.** Cada cambio del código aplica, deshace y limpia de verdad en Windows limpios, y pulsa todos los botones de la demo.
- **El `.exe` no está firmado**, así que SmartScreen puede avisarte. Cada versión lleva su huella `SHA256`, y puedes [compilarlo tú](docs/GUIA.md#compilar) sin instalar nada.

## ⌨️ Para quien prepara varios equipos

```powershell
Start-Process .\SinixZero.exe '--aplicar recomendado --resultado resultado.txt' -Wait
```

Aplica sin abrir la ventana, y solo lo seguro salvo que pidas más. [Todas las opciones](docs/GUIA.md#sin-ventana).

## 💬 ¿Te sirve?

Deja una ⭐: ayuda a que otros lo encuentren. Si algo falla, cuéntalo en [Issues](https://github.com/proyect-cpu/SinixZero/issues).

<p align="center"><a href="https://github.com/proyect-cpu"><img src="docs/firma.png" alt="sinixmo, creador de SinixZero" width="100%"></a></p>

<p align="center">
  SinixZero es un proyecto creado por <a href="https://github.com/proyect-cpu"><b>sinixmo</b></a>.<br>
  <sub>© 2026-2027 sinixmo · Licencia <a href="LICENSE">MIT</a> · Úsalo bajo tu responsabilidad</sub>
</p>
