# 📖 Guía de Usuario - Simulador de Sistemas de Ficheros

## 🎯 ¿Qué es esta aplicación?

Este simulador resuelve y **dibuja** ejercicios de sistemas de ficheros **FAT**, **Unix/EXT** y **NTFS** tal y como se trabajan en el Tema 5 de *Diseño y Estructura de los Sistemas Operativos*.

Le describes el ejercicio (el disco, el árbol de directorios y los datos del sistema de ficheros) y la aplicación te devuelve:

- 🗂️ **El dibujo del disco**: bloque a bloque, con el BOOT, la FAT, el superbloque, la tabla de i-nodos o la MFT, los bloques de directorio con su tabla, los datos de cada fichero, las rutas de los enlaces simbólicos y los bloques de apuntadores.
- 📊 **Las tablas**: la tabla FAT, la tabla de i-nodos o la MFT con sus extensiones.
- 🧮 **Los cálculos paso a paso**: tipo y tamaño de la FAT, tamaño máximo de un fichero, nº máximo de ficheros, apuntadores por bloque, extensiones por entrada, mapas de bits…
- 💽 **Los accesos a disco**: qué bloques hay que leer, y en qué orden, para llegar a un registro lógico o recorrer un fichero entero.

**En términos simples**: es como tener las soluciones del libro de problemas, pero para cualquier enunciado que le metas.

---

## 📥 Instalación y Primer Uso

### Requisitos Previos
- **Sistema Operativo**: Windows 10 o Windows 11 (64-bit)
- **Nada más**: el ejecutable lleva .NET incluido, no hay que instalar nada.

### Pasos de Instalación
1. Descarga el archivo `SimuladorFicheros_v1.0.0.zip` desde la sección de [Releases](https://github.com/Airamsveedraaa/AppFicherosDESO/releases)
2. Extrae el contenido del ZIP en una carpeta de tu elección (por ejemplo: `C:\Programas\SimuladorFicheros`)
3. Haz doble clic en `SimuladorFicheros.exe`
4. *(Opcional)* Ejecuta `INSTALAR (Crear Acceso Directo).bat` para tener el icono en el escritorio

> **💡 Consejo**: Si Windows muestra una advertencia de seguridad (SmartScreen), haz clic en "Más información" y luego en "Ejecutar de todas formas". Es normal en aplicaciones descargadas de Internet que no están firmadas.

> **⏱️ Nota**: La primera vez tarda un par de segundos más en abrirse, porque se descomprime a sí misma.

---

## 🖥️ Pantalla de Inicio

![Pantalla de inicio](docs/img/01_inicio.png)

Elige el sistema con el que quieres empezar: **FAT** (azul), **Unix / EXT** (rojo) o **NTFS** (verde). No te preocupes por elegir mal: dentro se puede cambiar en cualquier momento.

---

## 🧭 La Pantalla de Trabajo

![Pantalla de trabajo con FAT](docs/img/02_fat_el_de_siempre.png)

### 1. Barra Superior
- **← Inicio**: vuelve a la pantalla de inicio.
- **FAT / Unix / EXT / NTFS**: cambia de sistema **sin perder el ejercicio**. El árbol y el disco se mantienen, así que los apartados tipo *"convierte este sistema a FAT"* se resuelven con un clic.
- **Título**: el nombre del ejercicio (sale en el dibujo y en los ficheros que guardes).
- **Ejemplo + Cargar**: carga uno de los ejercicios resueltos del libro de problemas.
- **Nuevo / Abrir… / Guardar…**: empezar de cero, abrir o guardar un ejercicio (ficheros `.fsx`).
- **Exportar imagen…**: guarda el dibujo completo como PNG (ideal para apuntes o para comparar con tu solución).

### 2. Panel Izquierdo - Los Datos del Ejercicio
- **Árbol de directorios**: los ficheros y directorios del enunciado.
- **Disco**: capacidad, geometría, sector, bloque y registro lógico.
- **Parámetros FAT / Unix / NTFS**: solo se ve el del sistema elegido.

### 3. Panel Derecho - Los Resultados
Tres pestañas: **Dibujo**, **Cálculos paso a paso** y **Accesos a disco**. Todo se recalcula **al momento** cada vez que cambias un dato.

Si falta algún dato o hay algo incoherente (dos ficheros en el mismo bloque, un enlace que apunta a algo que no existe…), aparece un **aviso naranja** encima de las pestañas explicando qué pasa.

---

## 🌳 El Árbol de Directorios

### Añadir elementos
Selecciona un directorio en el árbol y pulsa:

| Botón | Qué crea |
|---|---|
| 📁 **Directorio** | Un directorio vacío (ocupa 1 bloque) |
| 📄 **Fichero** | Un fichero regular |
| 🔗 **Enlace duro** | Otro nombre para un fichero que ya existe (comparte sus bloques / su i-nodo) |
| ↪ **Enlace simb.** | Un fichero que contiene la ruta de otro (ocupa 1 bloque con la ruta) |

Lo nuevo se crea **dentro del directorio seleccionado** (o junto al fichero seleccionado). Con **▲ ▼** cambias el orden y con **🗑** borras el elemento (y todo lo que tenga dentro).

> **⚠️ Importante**: el orden de los hijos en el árbol **es el orden del recorrido**. Ponlos en el mismo orden que el dibujo del enunciado, de izquierda a derecha.

### Editar un elemento
Al seleccionar un elemento aparece su editor debajo del árbol:

- **Nombre** y **Tipo**.
- **Tamaño** y su unidad: *Registros lógicos*, *Bytes*, *KB*, *MB* o *Bloques*.
  - Los directorios con tamaño 0 ocupan 1 bloque. Si el enunciado dice que `/` ocupa 2 KB, ponlo.
- **Apunta a** (solo enlaces): la ruta absoluta del destino (`/B/E`) o simplemente su nombre (`E`).
- **Bloques fijados**: solo si el enunciado dice dónde está el fichero.

### 📌 Bloques fijados
| Escribes | Significa |
|---|---|
| *(vacío)* | Asignación automática: los primeros bloques libres |
| `69` | El primer bloque es el 69 y el resto van contiguos (69, 70, 71…) |
| `3-5, 12, 6, 13` | Lista exacta de bloques, **en ese orden** |

La lista exacta sirve para ficheros no contiguos: cadenas raras en la FAT (como en *Mes de mudanza*) o ficheros fragmentados en NTFS (como en *Nada tiene fácil solución*). Si fijas bloques y dejas el tamaño a 0, el tamaño sale del nº de bloques de la lista.

En un **directorio**, un bloque fijado como `14` solo fija su primer bloque: si ocupa más, el resto se reparte automáticamente.

---

## 💾 Los Datos del Disco

> **Regla de oro**: lo que el enunciado **no** dé, déjalo a **0**. La aplicación lo deduce del resto y te explica cómo en la pestaña de cálculos.

| Campo | Ejemplo del enunciado | Qué pones |
|---|---|---|
| **Capacidad** | "disco de 32 MBytes" | `32` `MB` |
| **Caras × cilindros × sectores/pista** | "4 superficies, 256 cilindros, 32 sectores por pista" | `4` `256` `32` |
| **Nº total de sectores** | "tiene 524.288 sectores" | `524288` |
| **Tamaño de sector** | "sectores de 256 bytes" | `256` `Bytes` |
| **El bloque se saca de** | ver abajo | |
| **Registro lógico** | "registros lógicos de 1 Kbyte" | `1` `KB` |
| **Recorrido del árbol** | "recorriendo el árbol en profundidad" | *En profundidad* |

**El bloque se saca de…**
- **Tamaño de bloque**: "bloques de 1 KB" → `1 KB`.
- **Nº de sectores por bloque**: "el bloque es el doble que el sector" → `2`.
- **Nº de bloques del disco**: "el último bloque es el 1023" → `1024`.

> **💡 Consejo**: los números aceptan coma o punto decimal: `9,5` y `9.5` valen igual.

---

## 🔵 Parámetros FAT

| Campo | Qué es |
|---|---|
| **Tipo de FAT** | *Auto* elige según el nº de bloques (≤ 4.096 → FAT12, ≤ 65.536 → FAT16, si no FAT32). O fuerza uno si lo dice el enunciado. |
| **BOOT** | En bloques, o en bytes/KB ("el boot ocupa 4096 bytes"). |
| **Copias de la FAT** | Normalmente 2. |
| **Los directorios incluyen . y ..** | Desmárcalo si la solución del ejercicio no los pone. |
| **La FAT está cargada en memoria** | Para los accesos: si no está en memoria, cada bloque de la FAT que haga falta cuenta como un acceso. |

**Cómo se dibuja**: `BOOT | FAT (1ª copia) | FAT (2ª copia) | datos`. El directorio `/` es el primer bloque de datos. En la **tabla FAT** cada casilla tiene arriba el siguiente bloque de la cadena (o `EOF`), abajo el nº de bloque, y `X` en los bloques reservados.

---

## 🔴 Parámetros Unix

![Unix: El de siempre](docs/img/03_unix_el_de_siempre.png)

| Campo | Qué es |
|---|---|
| **BOOT / Superbloque** | Tamaño en bloques o en bytes/KB. |
| **El superbloque contiene el mapa de bits de…** | Si no lo contiene, el mapa ocupa sus propios bloques justo después. Marca *No hay mapas de bits* si el enunciado lo dice. |
| **Nº de i-nodos** | O déjalo a 0 y pon el **Tamaño de la tabla de i-nodos**. |
| **Tamaño de un i-nodo** | Si lo da el enunciado ("128 bytes", "medio bloque" → `0,5 Bloques`). Si es 0, se calcula como *info + apuntadores*. |
| **Bytes de info del i-nodo** | La parte de información sin los apuntadores. |
| **Apuntadores directos / Indirecto simple, doble, triple** | La estructura del i-nodo. |
| **Bits por apuntador** | 16, 32… |
| **Bloques de apuntadores y rutas** | *Contiguos a los datos* (se intercalan donde hacen falta) o *Desde el final del disco* (se toman del último bloque hacia abajo). |
| **Nº del primer i-nodo** | Normalmente 1 (el del directorio `/`). |
| **Primer bloque de datos** | Solo si el enunciado lo fija ("el primer bloque de datos es el 72"). |

**Cómo se dibuja**: `BOOT | Superbloque | mapas | tabla de i-nodos | datos`. Los i-nodos se numeran en el orden del recorrido. Un enlace duro **comparte i-nodo** con su destino. Un enlace simbólico tiene **su propio i-nodo** y un bloque con la ruta.

En la **tabla de i-nodos** cada columna es un i-nodo: arriba los nombres que lo usan (`A/C` si hay un enlace duro), las casillas `0, 1, 2…` son los apuntadores directos e `IS`, `ID`, `IT` los indirectos simple, doble y triple.

![Unix con apuntadores desde el final](docs/img/05_unix_desde_el_final.png)

---

## 🟢 Parámetros NTFS

![NTFS: Nada tiene fácil solución](docs/img/04_ntfs_nada_tiene.png)

| Campo | Qué es |
|---|---|
| **BOOT** | 0 si "no tiene boot". |
| **Tamaño de la MFT** | O déjalo a 0 y usa el **% del disco** (12,5 % por defecto). |
| **Tamaño de una entrada** | O déjalo a 0 y se suma: cabecera + información estándar + nombre + descriptor de seguridad + datos. |
| **Campos de la entrada** | En bytes. Ojo con las unidades del enunciado: "6128 bits" → `766`; "nombres de 256 caracteres" → `256`. |
| **Datos (residentes)** | "Se pueden almacenar en la MFT ficheros de hasta 16 KB" → `16384`. |
| **Tamaño máx. de extensión** | "una extensión puede llegar a 64 MB". |
| **Bits por extensión** | Solo si lo da el enunciado ("las extensiones ocupan 4 bytes" → `32`). Si es 0 se calcula. |
| **Entradas reservadas / Entrada de /** | 16 y 5 por defecto. |

**Cómo se dibuja**: `BOOT | MFT | datos`. Los ficheros pequeños son **residentes** (sus datos van dentro de la entrada). Los grandes se guardan en **extensiones**, y en la columna *Datos* de la MFT aparecen como parejas *1er bloque, nº de bloques*. Un directorio guarda en *Datos* las entradas de sus hijos.

---

## 🧮 Pestaña "Cálculos paso a paso"

![Cálculos paso a paso](docs/img/07_calculos.png)

Explica cada número con su fórmula, en el orden en que lo harías en el examen:

- **Disco**: sectores, capacidad, tamaño de bloque, nº de bloques, registros por bloque.
- **FAT**: bits necesarios → tipo de FAT, tamaño de la FAT en bytes y en bloques, cadenas de cada fichero, tamaño máximo de un fichero.
- **Unix**: tamaño del i-nodo, tabla de i-nodos, apuntadores por bloque, tamaño máximo de un fichero (y sus límites por el apuntador y por el disco), nº máximo de ficheros, mapas de bits.
- **NTFS**: tamaño y nº de entradas, bits por extensión, extensiones por entrada, tamaño máximo con una entrada, ficheros por directorio, qué ficheros son residentes.
- **Gestión del espacio libre**: tamaño del mapa de bits y de la lista enlazada.

Puedes seleccionar y copiar cualquier línea.

---

## 💽 Pestaña "Accesos a disco"

1. Elige el **fichero** (o escribe su ruta, por ejemplo `/B/D/F`).
2. Elige qué quieres hacer:
   - **Registro lógico nº** → el registro que pide el enunciado (empiezan en 1).
   - **Byte nº** → un desplazamiento en bytes (empieza en 0).
   - **Recorrer entero** → leer el fichero completo.
3. Pulsa **Calcular accesos**.

Sale la lista numerada de lecturas, como en las soluciones:

```
1. i-nodo 1 de / (B2)
2. Bloque del directorio / (B5)
3. i-nodo 3 de B (B2)
...
15. 4º bloque de datos de E (B21) — indirecto simple, posición 0
Total: 15 accesos a disco.
```

Las líneas en gris con ℹ son explicaciones (por ejemplo, en qué bloque cae el registro) y no cuentan como accesos. Se siguen los enlaces simbólicos (se lee la ruta y se vuelve a empezar desde `/`) y los enlaces duros.

---

## 📚 Ejemplos Incluidos

| Ejemplo | Qué enseña |
|---|---|
| **El de siempre** | FAT16 y Unix sobre el mismo árbol, enlace duro y simbólico |
| **Enlaces inFATigables** | FAT32, bloques fijados, enlace simbólico hacia un enlace duro |
| **Pelegrin returns (FAT)** | FAT16 con un fichero de 560 bloques fijados |
| **Mes de mudanza** | FAT16 con ficheros no contiguos (cadenas en la FAT) |
| **Yo me quedo en casa** | Unix en profundidad, apuntadores y rutas desde el final del disco |
| **Podado de árboles** | Unix con un fichero grande que usa el indirecto doble |
| **Nada tiene fácil solución** | NTFS con un fichero fragmentado en 4 extensiones |
| **A falta de pan buenas son tortas** | NTFS y Unix: nº máximo de ficheros y tamaño máximo |

> **💡 Consejo**: carga un ejemplo y cámbiale datos para ver qué pasa. Es la forma más rápida de aprender a introducir un enunciado nuevo.

![FAT: Enlaces inFATigables](docs/img/06_fat_infatigables.png)

---

## ✍️ Ejemplo Completo: Introducir un Enunciado

Vamos a meter *El de siempre* desde cero:

> *Disco con 256 pistas, 16 sectores y 2 caras. Sector de 256 bytes. El último bloque es el 1023. Registros lógicos de 1 KB. FAT16, el boot ocupa tres bloques. A tiene 15 registros y E tiene 8. Entre A y C hay un hard-link y F es un soft-link a E.*

#### **Paso 1: El disco**
1. Pulsa **Nuevo**.
2. **Capacidad**: `0` (no la da: se deduce).
3. **Caras × cilindros × sectores/pista**: `2` `256` `16`.
4. **Tamaño de sector**: `256` `Bytes`.
5. **El bloque se saca de**: *Nº de bloques del disco* → `1024`.
6. **Registro lógico**: `1` `KB`.

#### **Paso 2: El árbol**
1. Borra lo que trae el ejercicio nuevo (selecciona y 🗑).
2. Con `/` seleccionado: 📄 **Fichero** → nombre `A`, tamaño `15` *Registros lógicos*.
3. Con `/` seleccionado: 📁 **Directorio** → nombre `B`.
4. Con `B` seleccionado: 🔗 **Enlace duro** → nombre `C`, apunta a `/A`.
5. Con `B` seleccionado: 📁 **Directorio** → `D`; y dentro de `D`: ↪ **Enlace simb.** → `F`, apunta a `/B/E`.
6. Con `B` seleccionado: 📄 **Fichero** → `E`, `8` *Registros lógicos*.
7. Si `E` ha quedado antes que `D`, usa ▲ ▼ para dejar el orden `C, D, E`.

#### **Paso 3: La FAT**
1. **Tipo de FAT**: `FAT16`. **BOOT**: `3 Bloques`. **Copias**: `2`.
2. Desmarca **. y ..** (la solución de este ejercicio no los dibuja).

#### **Paso 4: Comprueba**
En el dibujo debe salir: BOOT 0-2, FAT 3, copia 4, `/` en el 5, A/C del 6 al 13, B en el 14, D en el 15, E del 16 al 19 y el enlace F en el 20 con la ruta `/B/E`. Pulsa **Unix / EXT**, rellena sus parámetros (boot 1 bloque, superbloque 2 KB, 24 i-nodos, 246 bytes de info, 3 directos, simple y doble, 16 bits) y tendrás el apartado 2.

---

## ❓ Problemas Frecuentes

**"No se puede determinar el tamaño de bloque / el nº de bloques"**
Falta algún dato del disco. Revisa que haya capacidad o geometría + sector, y la forma de sacar el bloque.

**"El bloque X lo usan a la vez A y B"**
Has fijado bloques que se pisan. Revisa los *Bloques fijados* de esos ficheros.

**"El enlace … apunta a '…', que no existe"**
Revisa el campo *Apunta a*: ruta absoluta (`/D1/B`) o un nombre que exista.

**Los bloques no salen en el mismo orden que la solución**
- Comprueba el **recorrido** (anchura / profundidad).
- Comprueba el **orden de los hijos** en el árbol (▲ ▼).
- En Unix, comprueba dónde van los **bloques de apuntadores** (contiguos o desde el final).
- Comprueba si la solución incluye **. y ..** en los directorios.

**Mi profesor usa otra convención**
Casi todo es configurable: nº del primer i-nodo, entrada de `/` en la MFT, entradas reservadas, primer bloque de datos, bits por extensión…

---

## 🛠️ Para Desarrolladores

- Compilar y ejecutar: `dotnet run --project FileSystemVisualizer`
- Tests contra las soluciones oficiales: `dotnet test FileSystemVisualizer.Tests`
- Generar el `.exe` y el ZIP de la release: doble clic en `GenerarZip.bat` (sale en `Release_Build/`)
- Abrir directamente un ejemplo: `SimuladorFicheros.exe --ejemplo "El de siempre" --sistema Unix`

Más detalles de la arquitectura en el [README](README.md).
