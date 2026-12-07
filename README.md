# master_mx_4_utils (Windows)

Utilidades para el equipo pensadas para lanzarse desde la **rueda de acciones del Logitech MX Master 4** (Logi Options+).
Cada utilidad es un pequeño programa en C# que se compila a un `.exe` sin ventana de consola, para que al pulsarlo desde el ratón no aparezca nada en pantalla salvo el efecto.

> Esta es la rama `windows`. Otros sistemas operativos tendrán su propia rama.

## Estructura

```
scripts/   Código fuente de cada utilidad (.cs)
exes/      Ejecutables compilados, listos para asignar en Logi Options+
build.ps1  Compila todos los scripts/*.cs a exes/*.exe
```

## Utilidades

| Ejecutable | Qué hace |
|---|---|
| `extender_pantalla.exe` | Alterna entre **extender** pantallas y **solo pantalla principal**. Si hay más de una pantalla activa, deja solo la principal; si solo hay una, extiende. Internamente llama a `DisplaySwitch.exe /internal` o `/extend`. |

## Asignar una utilidad a la rueda de acciones

1. Abre **Logi Options+** y selecciona el MX Master 4.
2. Entra en la **rueda de acciones** (Actions Ring) y elige un hueco.
3. Selecciona la acción **Abrir aplicación** (Open application) y apunta al `.exe` de la carpeta `exes/`.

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
2. Ejecuta `.\build.ps1` → se genera `exes/<nombre>.exe`.
3. Añádelo a la tabla de utilidades de este README y asígnalo en Logi Options+.

Por defecto se referencia `System.Windows.Forms.dll`; si una utilidad necesita otra librería, añade su `/r:` en `build.ps1`.
