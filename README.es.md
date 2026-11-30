# AlternarAudio

[English](README.md)

Una app chica para Windows 11 que cambia la salida de audio con un clic o un atajo, y siempre muestra cuál está en uso.

![Ventana de configuración](docs/settings-es.jpg)

## Qué hace

- **Un clic:** clic izquierdo en el ícono de la bandeja (o en el botón opcional de la barra de tareas) para alternar.
- **Siempre a la vista:** el ícono muestra la salida activa: parlantes, auriculares, auriculares con micrófono o monitor.
- **Tu atajo:** `Ctrl + Alt + F11` de fábrica; se graba desde Configuración.
- **Elegís las salidas:** cuáles participan, su orden, nombre e ícono. Los nombres quedan en la app; no cambia nada en Windows.
- **También las llamadas:** cambia el dispositivo de comunicaciones predeterminado.
- **Estética de Windows 11:** tema claro y oscuro, color de acento y esquinas redondeadas.
- **Liviana:** espera los avisos de Windows en vez de consultar todo el tiempo. En la PC de desarrollo usó 0 ms de CPU en 60 segundos de reposo y unos 7 MB de RAM propia. La app no tiene código de red.

La interfaz está en español o inglés, según Windows.

## Cuándo sirve

Sirve para **alternar entre dos o más salidas de audio en Windows 11**: cambiar el dispositivo de reproducción predeterminado con un atajo, pasar de parlantes a auriculares desde la bandeja o la barra de tareas, o ver qué salida de sonido está activa. No reparte el audio por app, no reproduce en varias salidas a la vez ni cambia el micrófono.

[SoundSwitch](https://github.com/Belphemur/SoundSwitch) es una app conocida con el mismo fin.

## Instalar

1. Descargá `AlternarAudio.exe` desde Releases y guardalo en una carpeta definitiva.
2. Abrilo. Clic derecho en el ícono → **Configuración**, y activá **Iniciar con Windows** si querés.

El `.exe` no está firmado, así que SmartScreen puede mostrar una advertencia. Si preferís, compilalo vos.

**Requisitos:** Windows 11 de 64 bits (.NET Framework 4.8 ya viene incluido).

## Compilar

No hay que instalar nada: usa el compilador que trae Windows.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File tests\test.ps1
```

## Para tener en cuenta

- Windows no ofrece una API pública para cambiar la salida. Como otras apps de este tipo, usa la interfaz no documentada `IPolicyConfig`, que una actualización podría romper.
- Si otro programa ya tiene un atajo, Windows se lo da directo a ese programa y la app no puede detectarlo al grabar.
- Las apps con una salida propia elegida a mano la siguen usando.
- Por ahora se probó en una sola PC: tema oscuro, una escala de pantalla, salidas de monitor (HDMI/DisplayPort) y analógica. Faltan Bluetooth, USB y tema claro. Los reportes son bienvenidos.

## Desinstalar

Desactivá **Iniciar con Windows**, elegí **Salir** en el menú y borrá el archivo. Las preferencias están en `HKCU\Software\AlternarAudio`; podés borrar esa clave.

## Licencia

[MIT](LICENSE), de ouros. Información para asistentes de IA: [llms.txt](llms.txt) y [AGENTS.md](AGENTS.md). Hecha con ayuda de Claude Code.
