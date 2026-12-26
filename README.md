# 🗂️ Simulador de Sistemas de Ficheros · File System Simulator

**🇪🇸 [Español](#-español) · 🇬🇧 [English](#-english)**

![Dibujo de un ejercicio FAT · FAT exercise drawing](docs/img/06_fat_infatigables.png)

---

## 🇪🇸 Español

Aplicación de escritorio para Windows (.NET 9, WPF) que resuelve y **dibuja** ejercicios de sistemas de ficheros **FAT**, **Unix/EXT** y **NTFS** tal y como se hacen en la asignatura *Diseño y Estructura de los Sistemas Operativos* (Tema 5): fila de bloques del disco, tabla FAT, bloques de directorio, tabla de i-nodos, bloques de apuntadores y MFT con extensiones. Además saca los **cálculos paso a paso** y la **secuencia de accesos a disco** para leer un registro o recorrer un fichero.

### 📥 Descarga
Descarga `SimuladorFicheros_v1.0.0.zip` de [Releases](https://github.com/Airamsveedraaa/AppFicherosDESO/releases), descomprímelo y abre `SimuladorFicheros.exe`. Es un único ejecutable autocontenido para Windows 10/11 de 64 bits: **no hace falta instalar .NET**.

📖 [Guía de usuario](GUIA_DE_USUARIO.md) · 🚀 [Guía rápida](GUIA_RAPIDA.md)

### ✨ Qué hace
- **Un mismo ejercicio, tres sistemas**: describes el disco y el árbol de directorios una vez y cambias entre FAT, Unix y NTFS sin perder nada.
- **Dibujo como en las soluciones de clase**: BOOT, copias de la FAT, superbloque, mapas de bits, tabla de i-nodos, MFT, directorios con su tabla (`.`, `..`, nombre, tipo, bloque), datos con su rango de registros, rutas de enlaces simbólicos y bloques de apuntadores. Los tramos largos se resumen con `…`.
- **Cálculos paso a paso**: tipo y tamaño de la FAT, tamaño máximo de fichero (y sus límites), nº máximo de ficheros, apuntadores por bloque, extensiones por entrada, mapas de bits, lista de bloques libres…
- **Accesos a disco**: la lista numerada de bloques leídos para llegar a un registro, a un byte o para recorrer un fichero, siguiendo enlaces duros y simbólicos y con la FAT en memoria o no.
- **Datos incompletos**: lo que no da el enunciado se deja a 0 y se deduce (sector, bloque, nº de bloques…).
- **Bloques fijados por el enunciado**: `60` (contiguo desde el 60) o `3-5, 12, 6` (lista exacta: cadenas FAT no contiguas, extensiones NTFS).
- **8 ejercicios del libro de problemas** precargados, guardar/abrir ejercicios (`.fsx`) y exportar el dibujo a PNG.

### 📐 Convenciones (las de las soluciones de clase)
- **FAT**: `BOOT | FAT | copias | datos`. El directorio `/` es el primer bloque de datos (también en FAT12/16). Tipo automático: ≤ 4.096 bloques FAT12, ≤ 65.536 FAT16, si no FAT32. Tamaño de la FAT = nº de bloques × bits por entrada.
- **Unix**: `BOOT | Superbloque | mapa de i-nodos | mapa de bloques | tabla de i-nodos | datos` (los mapas pueden ir dentro del superbloque o no existir). Los i-nodos se numeran en el orden del recorrido (desde el 1 por defecto). Un enlace duro comparte i-nodo; un enlace simbólico tiene i-nodo propio y un bloque con la ruta. Los bloques de apuntadores (y de rutas) van **contiguos a los datos** o **desde el final del disco hacia abajo**.
- **NTFS**: `BOOT | MFT | datos`. Las 16 primeras entradas están reservadas, `/` es la entrada 5 y los ficheros van desde la 16. Un fichero es residente si cabe en la entrada; si no, se guarda en extensiones `(1er bloque, nº de bloques)`. Bits por extensión = ⌈log2 nº bloques⌉ + ⌈log2 bloques de la extensión máxima⌉.
- **Recorrido**: en anchura por defecto (configurable a profundidad). Los registros lógicos se numeran desde 1 y los bytes desde 0.

### 🛠️ Desarrollo
```powershell
dotnet run --project FileSystemVisualizer          # ejecutar
dotnet test FileSystemVisualizer.Tests             # tests contra las soluciones oficiales
.\GenerarZip.bat                                   # .exe + ZIP de la release en Release_Build/
```
Abrir directamente un ejemplo: `SimuladorFicheros.exe --ejemplo "El de siempre" --sistema Unix`.

Los tests comprueban los motores contra las soluciones de *El de siempre* (FAT16 y Unix, incluidos los 15 y 12 accesos), *Enlaces inFATigables*, *Pelegrin returns*, *Mes de mudanza*, *Yo me quedo en casa*, *Podado de árboles*, *Nada tiene fácil solución* y *A falta de pan buenas son tortas*.

---

## 🇬🇧 English

Windows desktop application (.NET 9, WPF) that solves and **draws** **FAT**, **Unix/EXT** and **NTFS** file system exercises exactly the way they are done in the *Operating Systems Design and Structure* course (Unit 5, University of Huelva): the disk as a row of blocks, the FAT table, directory blocks, the i-node table, pointer blocks and the MFT with its extents. It also shows the **step-by-step calculations** and the **sequence of disk accesses** needed to read a record or traverse a file.

> The user interface is in Spanish, as in the course.

### 📥 Download
Download `SimuladorFicheros_v1.0.0.zip` from [Releases](https://github.com/Airamsveedraaa/AppFicherosDESO/releases), unzip it and run `SimuladorFicheros.exe`. It is a single self-contained executable for 64-bit Windows 10/11: **no .NET installation required**.

📖 [User guide (Spanish)](GUIA_DE_USUARIO.md) · 🚀 [Quick guide (Spanish)](GUIA_RAPIDA.md)

### ✨ Features
- **One exercise, three file systems**: describe the disk and the directory tree once and switch between FAT, Unix and NTFS without losing anything.
- **Drawings that match the course solutions**: BOOT, FAT copies, superblock, bitmaps, i-node table, MFT, directories with their table (`.`, `..`, name, type, block), data blocks with their record range, symbolic link paths and pointer blocks. Long runs are collapsed with `…`.
- **Step-by-step calculations**: FAT type and size, maximum file size (and its limits), maximum number of files, pointers per block, extents per entry, bitmaps, free-block list…
- **Disk accesses**: the numbered list of blocks read to reach a record, a byte, or to traverse a whole file, following hard and symbolic links, with the FAT in memory or not.
- **Incomplete data**: whatever the exercise does not give is left as 0 and derived (sector, block size, number of blocks…).
- **Blocks fixed by the exercise**: `60` (contiguous from block 60) or `3-5, 12, 6` (exact list: non-contiguous FAT chains, NTFS extents).
- **8 exercises from the course problem book** built in, save/open exercises (`.fsx`) and export the drawing as PNG.

### 📐 Conventions (as in the course solutions)
- **FAT**: `BOOT | FAT | copies | data`. The `/` directory is the first data block (also in FAT12/16). Automatic type: ≤ 4,096 blocks FAT12, ≤ 65,536 FAT16, otherwise FAT32. FAT size = number of blocks × bits per entry.
- **Unix**: `BOOT | Superblock | i-node bitmap | block bitmap | i-node table | data` (bitmaps may live inside the superblock or not exist). I-nodes are numbered in traversal order (from 1 by default). A hard link shares the i-node; a symbolic link has its own i-node and a block holding the path. Pointer (and path) blocks are placed **next to the data** or **from the end of the disk downwards**.
- **NTFS**: `BOOT | MFT | data`. The first 16 entries are reserved, `/` is entry 5 and files start at entry 16. A file is resident if it fits in its entry; otherwise it is stored as extents `(first block, number of blocks)`. Bits per extent = ⌈log2 blocks⌉ + ⌈log2 blocks of the largest extent⌉.
- **Traversal**: breadth-first by default (depth-first available). Logical records are numbered from 1, bytes from 0.

### 🛠️ Development
```powershell
dotnet run --project FileSystemVisualizer          # run
dotnet test FileSystemVisualizer.Tests             # tests against the official solutions
.\GenerarZip.bat                                   # .exe + release ZIP in Release_Build/
```
Open an example directly: `SimuladorFicheros.exe --ejemplo "El de siempre" --sistema Unix`.

---

## 🏗️ Arquitectura · Architecture (MVVM)

```
FileSystemVisualizer/
├── Models/Core/
│   ├── FsNode.cs           Árbol de directorios · Directory tree (shared by all systems)
│   ├── Parameters.cs       Disco, FAT, Unix, NTFS, ejercicio · Disk and FS parameters
│   └── Layout.cs           Disco disperso, celdas, tablas · Sparse disk, cells, tables
├── Services/
│   ├── Engines/
│   │   ├── DiskInfo.cs     Geometría y tamaños · Geometry and sizes
│   │   ├── EngineCommon.cs Asignador, enlaces, rutas, "…" · Allocator, links, paths
│   │   ├── FatEngine.cs    FAT
│   │   ├── UnixEngine.cs   Unix (i-nodos · i-nodes)
│   │   └── NtfsEngine.cs   NTFS (MFT, extensiones · extents)
│   ├── ExampleLibrary.cs   Ejercicios del libro · Built-in exercises
│   ├── ExerciseStorage.cs  Guardar/abrir · Save/open (JSON)
│   └── NavigationService.cs
├── ViewModels/             SelectionViewModel, ExerciseViewModel
├── Views/                  SelectionView, ExerciseView
├── Helpers/                RelayCommand, converters
└── Resources/              Icono · Icon
FileSystemVisualizer.Tests/ Tests contra las soluciones · Tests against the solutions
scripts/                    PackageRelease.ps1, Setup.bat
docs/                       Apuntes, problemas, soluciones, capturas · Course material, screenshots
```

## 📄 Licencia · License
Proyecto educativo para la asignatura *Diseño y Estructura de los Sistemas Operativos* (Universidad de Huelva). · Educational project for the *Operating Systems Design and Structure* course (University of Huelva).

**Autor · Author**: Airam
