# master_mx_4_utils (Windows)

Utilidades para el equipo pensadas para lanzarse desde la **rueda de acciones del Logitech MX Master 4** (Logi Options+).
Cada utilidad es un pequeño programa en C# que se compila a un `.exe` sin ventana de consola, para que al pulsarlo desde el ratón no aparezca nada en pantalla salvo el efecto.

> Esta es la rama `windows`. Otros sistemas operativos tendrán su propia rama.

## Estructura

```
scripts/       Código fuente (.cs) e indicador junto al cursor (.ps1)
perfiles/      Perfiles exportados de la rueda de acciones (Actions Ring)
exes/          Ejecutables (.exe) y lanzadores (.js), listos para asignar en Logi Options+
build.ps1      Compila todos los scripts/*.cs a exes/*.exe y crea exes/*.js
lanzador.js    Plantilla de los exes/*.js: lanzan lanzador.ps1 oculto (con wscript, sin ventana de terminal)
lanzador.ps1   Ejecuta la utilidad; normalmente compila su .cs al vuelo
```

## Utilidades

| Ejecutable | Qué hace |
|---|---|
| `extender_pantalla.exe` | Alterna entre **extender** pantallas y **solo pantalla principal**. Si hay más de una pantalla activa, deja solo la principal; si solo hay una, extiende. Internamente llama a `DisplaySwitch.exe /internal` o `/extend`. |
| `ventana_flotante.exe` | Pone la ventana en foco **siempre encima** del resto. Si se vuelve a lanzar sobre la misma ventana, deja de estar encima. Solo hay una ventana flotante a la vez: al lanzarlo sobre otra, la anterior vuelve a ser normal y la flotante pasa a ser la nueva. La ventana flotante lleva un **borde azul fino** (Windows 11; no se ve si está maximizada). Mientras hay una ventana flotando queda un proceso vigilando que vuelve a poner el azul si el programa lo borra (p. ej. Windows Terminal al cambiar de foco); no consume CPU y se cierra solo al soltarla, fijar otra o cerrarla. |
| `pegar_texto_plano` | Quita el formato de lo copiado (negritas, colores, tablas...) y lo pega como texto plano. Si lo copiado son archivos, pega sus rutas. El portapapeles se queda con la versión sin formato. |
| `copiar_ruta` | Con el Explorador o el escritorio en primer plano, copia la ruta absoluta de lo seleccionado (varios elementos → una ruta por línea). Sin nada seleccionado, copia la ruta de la carpeta abierta. Tiene en cuenta la pestaña activa. |
| `no_sleep` | Activa/desactiva el modo **no sleep**, para dejar el equipo trabajando sin vigilancia (procesos largos, agentes de IA, descargas...) sin que se suspenda ni se bloquee por inactividad a mitad. Mientras está activo el equipo no se suspende ni apaga la pantalla, y si no se toca teclado ni ratón durante un minuto pulsa F15 (tecla inexistente en teclados normales, ninguna aplicación la usa) para que el sistema no considere al usuario inactivo. Muestra un **panel** (abajo a la derecha; se puede arrastrar u ocultar con `—`) con el PID del proceso, los segundos de inactividad y las pulsaciones simuladas, un botón **Probar ahora** (pulsa F15 al momento) y otro **Desactivar**; al desactivar, el panel se pone gris y desaparece junto con el proceso. La casilla **No capturar** hace que el panel se vea en pantalla pero no salga en capturas, grabaciones ni pantalla compartida, para que no estorbe al capturar o grabar (preferencia en `HKCU\Software\MX4Utils\NoSleep`). También hay un icono verde en la bandeja (clic: mostrar/ocultar el panel). |
| `historial_portapapeles` | Abre el historial del portapapeles de Windows (como Win+V). Al elegir un elemento se pega en la ventana que tenía el foco. Si el historial está desactivado, Windows ofrece activarlo. |

## Preparar Windows

1. Guarda la carpeta completa en una ruta fija: los lanzadores `exes/*.js` necesitan `lanzador.ps1` y los fuentes de `scripts/` en sus ubicaciones originales.
2. Si Windows pregunta con qué abrir un `.js` de `exes/`, elige **Microsoft Windows Based Script Host** y pulsa **Siempre** si vas a usarlo desde Logi Options+ sin que vuelva a preguntar. **Solo una vez** sirve para una prueba. Si ya hay otro programa asociado, usa clic derecho → **Abrir con** → **Elegir otra aplicación**. No elijas VS Code ni Node.js para estos lanzadores.
3. Ten **Logi Options+** instalado y el MX Master 4 configurado si vas a usar la rueda de acciones. Para ejecutar los `.js` deben estar habilitados **Windows Script Host** (`wscript.exe`) y **Windows PowerShell** (`powershell.exe`), incluidos en Windows. El código usa **.NET Framework**, también incluido en Windows 10 y 11. **No necesitas instalar Node.js, npm ni el SDK de .NET**.

Tras clonar la rama `windows`, puedes usar los archivos incluidos en `exes/` sin compilar. Comprueba que las acciones de Logi Options+ apuntan a tu ruta local, también si importas un perfil de `perfiles/`. Solo necesitas `build.ps1` si cambias los fuentes o tienes que regenerar los ejecutables y lanzadores.

## Asignar una utilidad a la rueda de acciones

1. Abre **Logi Options+** y selecciona el MX Master 4.
2. Entra en la **rueda de acciones** (Actions Ring) y elige un hueco.
3. Selecciona la acción **Ejecutar archivo** y apunta al `.js` (o al `.exe`) de la carpeta `exes/`.

Para `copiar_ruta.js`, pulsa la acción con el Explorador o el escritorio en primer plano. El script espera a que la rueda devuelva el foco a una de esas ventanas; si cambias antes a otra aplicación, no usa una ventana del Explorador que esté en segundo plano.

### Indicador junto al cursor

Las acciones que incluyen este indicador muestran un círculo pequeño que sigue al puntero sin quitar el foco de la ventana:

| Símbolo | Qué significa |
|---|---|
| **… Tres puntos** | La acción sigue en curso. |
| **✓ Check verde** | La acción terminó correctamente. Si copia al portapapeles, ya puedes pegar con `Ctrl+V`. |
| **✕ Cruz roja** | La acción falló o agotó su tiempo. No des por hecho que lo que tienes en el portapapeles es un resultado nuevo. |

El resultado se muestra brevemente y desaparece solo. En `copiar_ruta.js`, espera al **✓ verde** antes de cambiar de ventana. Si se agotan los **5 segundos**, se detiene solo el proceso de copia. Asignar `copiar_ruta.exe` directamente no muestra el indicador.

El componente reutilizable es [`scripts/action_cursor_indicator.ps1`](scripts/action_cursor_indicator.ps1). Se llama desde el lanzador de cada acción, no directamente desde Logitech. El lanzador proporciona el proceso que debe vigilar, los textos de estado y el tiempo límite. El indicador considera que hubo éxito si el proceso termina con código `0` dentro del plazo.

### Avanzado → Ejecutar: pasar argumentos

Usa **Ejecutar archivo** para abrir un archivo directamente. Si necesitas argumentos, usa **Avanzado → Ejecutar**. Escribe la ruta del ejecutable, `||` y los argumentos. Pon entre comillas cada argumento que sea una ruta con espacios. `||` es un separador de Logi Options+, no un operador que deba escribirse en la terminal.

```text
C:\Windows\System32\notepad.exe || "C:\Mi carpeta\ejemplo.txt"
C:\Windows\System32\wscript.exe || "C:\Mi carpeta\lanzador.js" opcion
```

Para lanzar un `.js` con argumentos, pon `wscript.exe` antes de `||` y la ruta del script como primer argumento. Así varios botones pueden usar el mismo script con argumentos distintos, siempre que el script los acepte. Al especificar `wscript.exe` no dependes de la asociación predeterminada de los `.js`.

### Acción múltiple: ejecutar y cambiar de perfil

1. Crea una **Acción múltiple** en el hueco o carpeta que quieras.
2. Añade primero la acción de la utilidad y, después, **Cambiar perfil**. Selecciona el perfil de destino. Comprueba que la macro funciona antes de quitar el botón directo de la rueda.
3. Si también quieres **volver a abrir la rueda**, activa un atajo global en **Inicio → Actions Ring → Configuración → Atajo de teclado**. Comprueba que abre la rueda a mano y añádelo a la macro como **Pulsación de teclas**, después de **Cambiar perfil**. Si se dispara antes de que la rueda anterior se cierre, prueba una espera de 300–500 ms entre los dos pasos.

**Cambiar perfil** por sí solo cierra la rueda; el nuevo perfil aparece al abrirla de nuevo. Si solo quieres navegar por grupos de acciones sin cerrarla, usa una **carpeta** dentro del mismo perfil. Además, con estos lanzadores, la macro continúa una vez iniciado el proceso: no espera al **✓ verde** ni comprueba si la utilidad terminó correctamente.

### `.js` o `.exe`: Smart App Control

Si Windows tiene **Smart App Control** activado, bloquea los `.exe` de `exes/` porque no están firmados: al pulsar la acción no pasa nada (el bloqueo aparece en el Visor de eventos → `Microsoft-Windows-CodeIntegrity/Operational`).
En ese caso asigna el **`.js`**: Windows lo abre con `wscript`, que lanza la utilidad con PowerShell (ambos de Microsoft) sin abrir una consola. `copiar_ruta.js` usa su `.exe` si Windows lo permite, para evitar el tiempo de compilación. Si no puede iniciarlo, compila el `.cs` al vuelo como los demás lanzadores; esa compilación cuenta dentro del límite de cinco segundos. Si el equipo tiene bloqueado Windows Script Host o PowerShell, consulta con TI.

No uses accesos directos (`.lnk`): Logi Options+ guarda solo el programa al que apuntan y pierde los argumentos. Tampoco `conhost`/consola: con Windows Terminal como terminal predeterminado se abre una ventana de terminal.
Si Windows admite los `.exe`, son la opción más rápida. Esto importa especialmente para `ventana_flotante`, `historial_portapapeles` y `pegar_texto_plano`, que actúan sobre la ventana en primer plano: si usas el `.js`, no cambies de ventana mientras arranca. `extender_pantalla` y `no_sleep` no dependen de qué aplicación tenga el foco, así que el arranque en frío solo retrasa el efecto.

No muevas la carpeta del proyecto después de asignarlo, o Logi Options+ dejará de encontrar el ejecutable.

## Compilar

No hace falta instalar nada: se usa el compilador `csc.exe` de .NET Framework que ya trae Windows.

```powershell
.\build.ps1
```

Si el equipo administrado bloquea la compilación o la ejecución de scripts, usa los ejecutables incluidos si están permitidos o consulta con TI sobre el método aprobado.

## Añadir una utilidad nueva

1. Crea `scripts/<nombre>.cs` con un `static void Main()`.
2. Ejecuta `.\build.ps1` → se generan `exes/<nombre>.exe` y `exes/<nombre>.js`.
3. Añádelo a la tabla de utilidades de este README y asígnalo en Logi Options+.

Por defecto se referencia `System.Windows.Forms.dll`; si una utilidad necesita otra librería, añade su `/r:` en `build.ps1`.
