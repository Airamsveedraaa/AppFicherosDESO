# 🗂️ Simulador de Sistemas de Ficheros v1.0.0

**🇪🇸 Español · 🇬🇧 English below**

---

## 🇪🇸 Primera versión estable

Aplicación de escritorio para Windows que resuelve y **dibuja** ejercicios de sistemas de ficheros **FAT**, **Unix/EXT** y **NTFS** tal y como se hacen en *Diseño y Estructura de los Sistemas Operativos* (Tema 5).

### 📥 Instalación
1. Descarga `SimuladorFicheros_v1.0.0.zip` (abajo, en *Assets*).
2. Descomprímelo donde quieras.
3. Abre `SimuladorFicheros.exe`. *(Opcional: ejecuta `INSTALAR (Crear Acceso Directo).bat` para tener el icono en el escritorio.)*

**Requisitos**: Windows 10/11 de 64 bits. **No hace falta instalar .NET**: va incluido en el ejecutable (comprobado en un equipo sin .NET).

> 💡 Si Windows SmartScreen avisa, pulsa *Más información → Ejecutar de todas formas* (el ejecutable no está firmado).

### ✨ Novedades
- **Tres sistemas sobre el mismo ejercicio**: describe el disco y el árbol una vez y cambia entre FAT, Unix y NTFS.
- **Dibujo como en las soluciones de clase**: fila de bloques del disco, tabla FAT, directorios con su tabla, tabla de i-nodos, bloques de apuntadores, rutas de enlaces simbólicos y MFT con extensiones.
- **Cálculos paso a paso**: tipo y tamaño de la FAT, tamaño máximo de fichero, nº máximo de ficheros, apuntadores por bloque, extensiones por entrada, mapas de bits y espacio libre.
- **Accesos a disco**: lista numerada de bloques leídos para un registro lógico, un byte o el fichero completo, siguiendo enlaces duros y simbólicos.
- **Datos incompletos**: lo que no da el enunciado se deduce (sector, bloque, nº de bloques…).
- **Bloques fijados**: ficheros contiguos desde un bloque o listas exactas (cadenas FAT no contiguas, extensiones NTFS).
- **Opciones de cada enunciado**: recorrido en anchura o profundidad, apuntadores contiguos o desde el final del disco, `.` y `..`, FAT en memoria, superbloque con o sin mapas de bits…
- **8 ejercicios del libro de problemas** precargados, guardar/abrir ejercicios (`.fsx`) y exportar el dibujo a PNG.
- Verificado contra las soluciones oficiales de *El de siempre*, *Enlaces inFATigables*, *Pelegrin returns*, *Mes de mudanza*, *Yo me quedo en casa*, *Podado de árboles*, *Nada tiene fácil solución* y *A falta de pan buenas son tortas*.

📖 [Guía de usuario](https://github.com/Airamsveedraaa/AppFicherosDESO/blob/main/GUIA_DE_USUARIO.md) · 🚀 [Guía rápida](https://github.com/Airamsveedraaa/AppFicherosDESO/blob/main/GUIA_RAPIDA.md) (también incluidas en el ZIP)

---

## 🇬🇧 First stable release

Windows desktop application that solves and **draws** **FAT**, **Unix/EXT** and **NTFS** file system exercises the way they are done in the *Operating Systems Design and Structure* course (Unit 5). The interface is in Spanish.

### 📥 Installation
1. Download `SimuladorFicheros_v1.0.0.zip` (below, under *Assets*).
2. Unzip it anywhere.
3. Run `SimuladorFicheros.exe`. *(Optional: run `INSTALAR (Crear Acceso Directo).bat` to get a desktop shortcut.)*

**Requirements**: 64-bit Windows 10/11. **No .NET installation needed**: it is bundled in the executable (tested on a machine without .NET).

> 💡 If Windows SmartScreen warns you, click *More info → Run anyway* (the executable is not signed).

### ✨ What's new
- **Three file systems, one exercise**: describe the disk and the tree once and switch between FAT, Unix and NTFS.
- **Drawings that match the course solutions**: disk block row, FAT table, directory tables, i-node table, pointer blocks, symbolic link paths and the MFT with extents.
- **Step-by-step calculations**: FAT type and size, maximum file size, maximum number of files, pointers per block, extents per entry, bitmaps and free space.
- **Disk accesses**: numbered list of the blocks read to reach a logical record, a byte or the whole file, following hard and symbolic links.
- **Incomplete data**: whatever the exercise does not give is derived (sector, block size, number of blocks…).
- **Fixed blocks**: files contiguous from a given block or exact block lists (non-contiguous FAT chains, NTFS extents).
- **Per-exercise options**: breadth- or depth-first traversal, pointer blocks next to the data or from the end of the disk, `.` and `..`, FAT in memory, superblock with or without bitmaps…
- **8 exercises from the course problem book** built in, save/open exercises (`.fsx`) and export the drawing as PNG.
- Checked against the official solutions of 8 exercises from the problem book.

📖 [User guide](https://github.com/Airamsveedraaa/AppFicherosDESO/blob/main/GUIA_DE_USUARIO.md) · 🚀 [Quick guide](https://github.com/Airamsveedraaa/AppFicherosDESO/blob/main/GUIA_RAPIDA.md) (Spanish, also included in the ZIP)

---

**SHA-256**
- `SimuladorFicheros_v1.0.0.zip`: `874A5FDAED5A5B43CBC86E845713CC088B9D92B99EF24924C64EFA9B82402DA2`
- `SimuladorFicheros.exe`: `3F48D54B2C2410CCA7E4C17EBD52C9F99DEB81E01E372592C571B75CB63C11AD`
