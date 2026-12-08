// Plantilla: build.ps1 la copia como exes\<nombre>.js para cada utilidad.
// Al abrir exes\<nombre>.js (Windows lo ejecuta con wscript, que no tiene consola) lanza
// lanzador.ps1 -Nombre <nombre> con PowerShell totalmente oculto.
var fso = new ActiveXObject("Scripting.FileSystemObject");
var nombre = fso.GetBaseName(WScript.ScriptFullName);
var raiz = fso.GetParentFolderName(fso.GetParentFolderName(WScript.ScriptFullName));
new ActiveXObject("WScript.Shell").Run(
    'powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "' + raiz + '\\lanzador.ps1" -Nombre ' + nombre,
    0, false);
