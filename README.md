# master_mx_4_utils (Windows)

Utilidades para el equipo pensadas para lanzarse desde la **rueda de acciones del Logitech MX Master 4** (Logi Options+).
Cada utilidad es un pequeño programa en C# que se compila a un `.exe` sin ventana de consola, para que al pulsarlo desde el ratón no aparezca nada en pantalla salvo el efecto.

> Esta es la rama `windows`. Otros sistemas operativos tendrán su propia rama.

## Estructura

```
scripts/       Código fuente de cada utilidad (.cs)
perfiles/      Perfiles exportados de la rueda de acciones (Actions Ring)
exes/          Ejecutables (.exe) y lanzadores (.js), listos para asignar en Logi Options+
build.ps1      Compila todos los scripts/*.cs a exes/*.exe y crea exes/*.js
lanzador.js    Plantilla de los exes/*.js: lanzan lanzador.ps1 oculto (con wscript, sin ventana de terminal)
lanzador.ps1   Ejecuta una utilidad compilando su .cs al vuelo
```

## Utilidades

| Ejecutable | Qué hace |
|---|---|
| `extender_pantalla.exe` | Alterna entre **extender** pantallas y **solo pantalla principal**. Si hay más de una pantalla activa, deja solo la principal; si solo hay una, extiende. Internamente llama a `DisplaySwitch.exe /internal` o `/extend`. |
| `ventana_flotante.exe` | Pone la ventana en foco **siempre encima** del resto. Si se vuelve a lanzar sobre la misma ventana, deja de estar encima. Solo hay una ventana flotante a la vez: al lanzarlo sobre otra, la anterior vuelve a ser normal y la flotante pasa a ser la nueva. La ventana flotante lleva un **borde azul fino** (Windows 11; no se ve si está maximizada). Mientras hay una ventana flotando queda un proceso vigilando que vuelve a poner el azul si el programa lo borra (p. ej. Windows Terminal al cambiar de foco); no consume CPU y se cierra solo al soltarla, fijar otra o cerrarla. |
| `pegar_texto_plano` | Quita el formato de lo copiado (negritas, colores, tablas...) y lo pega como texto plano. Si lo copiado son archivos, pega sus rutas. El portapapeles se queda con la versión sin formato. |
| `copiar_ruta` | En el Explorador o el escritorio, copia la ruta absoluta de lo seleccionado (varios elementos → una ruta por línea). Sin nada seleccionado, copia la ruta de la carpeta abierta. Tiene en cuenta la pestaña activa. |
| `no_sleep` | Activa/desactiva el modo **no sleep**, para dejar el equipo trabajando sin vigilancia (procesos largos, agentes de IA, descargas...) sin que se suspenda ni se bloquee por inactividad a mitad. Mientras está activo el equipo no se suspende ni apaga la pantalla, y si no se toca teclado ni ratón durante un minuto pulsa F15 (tecla inexistente en teclados normales, ninguna aplicación la usa) para que el sistema no considere al usuario inactivo. Muestra un **panel** (abajo a la derecha; se puede arrastrar u ocultar con `—`) con el PID del proceso, los segundos de inactividad y las pulsaciones simuladas, un botón **Probar ahora** (pulsa F15 al momento) y otro **Desactivar**; al desactivar, el panel se pone gris y desaparece junto con el proceso. La casilla **Vista local** hace que el panel se vea en pantalla pero no salga en capturas, grabaciones ni pantalla compartida, para que no estorbe al capturar o grabar (preferencia en `HKCU\Software\MX4Utils\NoSleep`). También hay un icono verde en la bandeja (clic: mostrar/ocultar el panel). |
| `historial_portapapeles` | Abre el historial del portapapeles de Windows (como Win+V). Al elegir un elemento se pega en la ventana que tenía el foco. Si el historial está desactivado, Windows ofrece activarlo. |

## Asignar una utilidad a la rueda de acciones

1. Abre **Logi Options+** y selecciona el MX Master 4.
2. Entra en la **rueda de acciones** (Actions Ring) y elige un hueco.
3. Selecciona la acción **Abrir aplicación** (Open application) y apunta al `.js` (o al `.exe`) de la carpeta `exes/`.

### `.js` o `.exe`: Smart App Control

Si Windows tiene **Smart App Control** activado, bloquea los `.exe` de `exes/` porque no están firmados: al pulsar la acción no pasa nada (el bloqueo aparece en el Visor de eventos → `Microsoft-Windows-CodeIntegrity/Operational`).
En ese caso asigna el **`.js`**: Windows lo abre con `wscript`, que lanza la utilidad con PowerShell (ambos de Microsoft) sin abrir ninguna ventana, compilando el `.cs` al vuelo. Tarda algo más (menos de 1 s) pero no se bloquea.

No uses accesos directos (`.lnk`): Logi Options+ guarda solo el programa al que apuntan y pierde los argumentos. Tampoco `conhost`/consola: con Windows Terminal como terminal predeterminado se abre una ventana de terminal.
Sin Smart App Control, el `.exe` es la opción más rápida.

No muevas la carpeta del proyecto después de asignarlo, o Logi Options+ dejará de encontrar el ejecutable.

## Compilar

No hace falta instalar nada: se usa el compilador `csc.exe` de .NET Framework que ya trae Windows.

```powershell
.\build.ps1
```

Si PowerShell bloquea la ejecución del script:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

## Añadir una utilidad nueva

1. Crea `scripts/<nombre>.cs` con un `static void Main()`.
2. Ejecuta `.\build.ps1` → se generan `exes/<nombre>.exe` y `exes/<nombre>.js`.
3. Añádelo a la tabla de utilidades de este README y asígnalo en Logi Options+.

Por defecto se referencia `System.Windows.Forms.dll`; si una utilidad necesita otra librería, añade su `/r:` en `build.ps1`.
