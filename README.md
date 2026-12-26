# File System Visualizer (DESO · Tema 5)

Aplicación de escritorio para Windows (.NET 9, WPF) que resuelve y **dibuja** ejercicios de sistemas de ficheros **FAT**, **Unix/EXT** y **NTFS** tal y como se hacen en la asignatura *Diseño y Estructura de los Sistemas Operativos*: fila de bloques del disco, tabla FAT, bloques de directorio, tabla de i-nodos, bloques de apuntadores y MFT con extensiones. Además saca los **cálculos paso a paso** y la **secuencia de accesos a disco** para leer un registro o recorrer un fichero.

## Descarga

Descarga `SimuladorFicheros_v1.0.0.zip` de [Releases](https://github.com/Airamsveedraaa/AppFicherosDESO/releases), descomprímelo y abre `SimuladorFicheros.exe`. Es un único ejecutable autocontenido para Windows 10/11 de 64 bits: no hace falta instalar .NET.

📖 [Guía de usuario](GUIA_DE_USUARIO.md) · 🚀 [Guía rápida](GUIA_RAPIDA.md)

![Dibujo de un ejercicio FAT](docs/img/06_fat_infatigables.png)

## Generar el ejecutable

Doble clic en `GenerarZip.bat` (o `scripts/PackageRelease.ps1`): pasa los tests, publica el `.exe` (Release, win-x64, autocontenido y comprimido) y deja en `Release_Build/` la carpeta y el ZIP listos para subir a Releases.

## Uso desde el código fuente

```powershell
cd FileSystemVisualizer
dotnet run
```

1. Elige el sistema en la pantalla de inicio (se puede cambiar luego con las pestañas FAT / Unix / NTFS: el árbol y el disco se mantienen, así que un mismo ejercicio se puede «convertir» de un sistema a otro).
2. Describe el **árbol de directorios**: directorios, ficheros, enlaces duros y simbólicos. El orden de los hijos es el orden del recorrido.
   - **Tamaño**: en registros lógicos, bytes, KB, MB o bloques. Los directorios y las rutas de los enlaces simbólicos ocupan 1 bloque.
   - **Bloques fijados** (si los da el enunciado): `60` = empieza en el 60 y sigue contiguo · `3-5, 12, 6` = lista exacta en ese orden (cadenas no contiguas en la FAT, extensiones en NTFS). Vacío = asignación automática (primeros bloques libres).
3. Rellena el **disco**: capacidad y/o geometría (caras × cilindros × sectores), sector, cómo sale el bloque (tamaño, nº de sectores por bloque o nº de bloques del disco) y registro lógico. Lo que no dé el enunciado se deja a 0 y se deduce.
4. Rellena los **parámetros** del sistema (BOOT, copias de FAT, superbloque, mapas de bits, i-nodos, apuntadores, MFT, extensiones…).
5. Mira las pestañas **Dibujo**, **Cálculos paso a paso** y **Accesos a disco**. Todo se recalcula al momento.

También: cargar los **ejemplos** del libro de problemas, guardar/abrir ejercicios (`.fsx`) y exportar el dibujo a PNG. Los números aceptan coma o punto decimal (`9,5` o `9.5`).

Arranque directo en un ejemplo (útil para probar):

```powershell
dotnet run -- --ejemplo "El de siempre" --sistema Unix
```

## Convenciones (las de las soluciones de clase)

- **FAT**: `BOOT | FAT | copias | datos`. El directorio `/` es el primer bloque de datos (también en FAT12/16). Tipo automático: ≤ 4.096 bloques FAT12, ≤ 65.536 FAT16, si no FAT32. Tamaño de la FAT = nº de bloques × bits por entrada.
- **Unix**: `BOOT | Superbloque | mapa de i-nodos | mapa de bloques | tabla de i-nodos | datos` (los mapas pueden ir dentro del superbloque o no existir). Los i-nodos se numeran en el orden del recorrido (por defecto desde el 1); un enlace duro comparte i-nodo y un enlace simbólico tiene su propio i-nodo y un bloque con la ruta. Los bloques de apuntadores (y de rutas) pueden ir **contiguos a los datos** o **desde el final del disco hacia abajo**.
- **NTFS**: `BOOT | MFT | datos`. Las 16 primeras entradas están reservadas, `/` es la entrada 5 y los ficheros van desde la 16. Un fichero es residente si cabe en el espacio de datos de la entrada; si no, se guarda en extensiones `(1er bloque, nº de bloques)`. Bits por extensión = ⌈log2 nº bloques⌉ + ⌈log2 bloques de la extensión máxima⌉.
- **Recorrido**: en anchura por defecto (configurable a profundidad).
- **Registros lógicos**: se numeran desde 1; los bytes, desde 0.

## Arquitectura (MVVM)

```
FileSystemVisualizer/
├── Models/Core/
│   ├── FsNode.cs           Árbol de directorios común a los tres sistemas
│   ├── Parameters.cs       Disco, FAT, Unix, NTFS y el ejercicio completo
│   └── Layout.cs           Disco disperso, celdas del dibujo, FAT, i-nodos, MFT, cálculos
├── Services/
│   ├── Engines/
│   │   ├── DiskInfo.cs     Resuelve la geometría (deduce lo que falta) y los tamaños
│   │   ├── EngineCommon.cs Asignador de bloques, enlaces, recorrido de rutas, compresión "…"
│   │   ├── FatEngine.cs    FAT: distribución, cadenas, cálculos y accesos
│   │   ├── UnixEngine.cs   Unix: i-nodos, apuntadores directos/indirectos, mapas de bits, accesos
│   │   └── NtfsEngine.cs   NTFS: MFT, residentes, extensiones, índices de directorio
│   ├── ExampleLibrary.cs   Ejercicios del libro de problemas listos para cargar
│   ├── ExerciseStorage.cs  Guardar/abrir ejercicios (JSON)
│   └── NavigationService.cs
├── ViewModels/             SelectionViewModel, ExerciseViewModel
├── Views/                  SelectionView, ExerciseView (dibujo, cálculos y accesos)
└── Helpers/                RelayCommand y conversores
FileSystemVisualizer.Tests/ Tests contra las soluciones oficiales
```

## Tests

```powershell
dotnet test FileSystemVisualizer.Tests
```

Comprueban los motores contra las soluciones de *El de siempre* (FAT16 y Unix, incluidos los 15 y 12 accesos), *Enlaces inFATigables*, *Pelegrin returns*, *Mes de mudanza*, *Yo me quedo en casa*, *Podado de árboles*, *Nada tiene fácil solución* y *A falta de pan buenas son tortas*.

## Documentación

`docs/` contiene los apuntes, la presentación, el libro de problemas y sus soluciones del Tema 5.
