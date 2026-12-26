# 🚀 Guía Rápida - Simulador de Sistemas de Ficheros

## ⚡ Inicio Rápido en 4 Pasos

### 💾 Paso 1: El Disco
Lo que no diga el enunciado → **0**.
```
Capacidad:              32 MB
Caras×cilindros×sect.:  4 × 256 × 32
Tamaño de sector:       0            (se deduce: 32 MB / 32768 = 1 KB)
Bloque:                 2 sectores por bloque
Registro lógico:        256 Bytes
```

### 🌳 Paso 2: El Árbol
Selecciona un directorio y añade dentro:
```
📁 Directorio   📄 Fichero   🔗 Enlace duro   ↪ Enlace simbólico
```
- **Tamaño**: registros lógicos, bytes, KB, MB o bloques.
- **Bloques fijados**: vacío = automático · `69` = desde el 69 contiguo · `3-5, 12, 6` = lista exacta.
- **Apunta a** (enlaces): `/D1/B` o simplemente `B`.
- El **orden de los hijos** es el orden del recorrido (▲ ▼ para cambiarlo).

### ⚙️ Paso 3: El Sistema
Elige **FAT**, **Unix / EXT** o **NTFS** arriba (se puede cambiar sin perder nada) y rellena sus parámetros.

### 👀 Paso 4: Resultados
- **Dibujo** → disco + tabla FAT / i-nodos / MFT.
- **Cálculos paso a paso** → todas las fórmulas.
- **Accesos a disco** → fichero + registro → **Calcular accesos**.

---

## 🔵 FAT en 10 segundos
```
Tipo:      Auto  (≤4096 bloques FAT12 · ≤65536 FAT16 · si no FAT32)
BOOT:      3 Bloques   (o 4096 Bytes)
Copias:    2
. y ..:    según la solución del ejercicio
```
Disco: `BOOT | FAT | copia FAT | / | datos…`
Tamaño FAT = nº bloques × bits por entrada.

## 🔴 Unix en 10 segundos
```
BOOT / Superbloque:   1 Bloque / 2 KB
Mapas de bits:        dentro del superbloque (o no)
Nº de i-nodos:        24          (o tamaño de la tabla)
Info del i-nodo:      246 bytes   (o tamaño del i-nodo: 128 B, 0,5 Bloques…)
Apuntadores:          3 directos + simple + doble · 16 bits
Apuntadores y rutas:  contiguos  |  desde el final del disco
```
Disco: `BOOT | Superbloque | mapas | tabla i-nodos | datos…`
Enlace duro = mismo i-nodo · Enlace simbólico = i-nodo propio + bloque con la ruta.

## 🟢 NTFS en 10 segundos
```
MFT:              32 MB   (o % del disco)
Entrada:          cabecera + inf. estándar + nombre + desc. seguridad + datos
Datos residentes: 16384 bytes
Extensión máx.:   64 MB
Reservadas:       16  ·  Entrada de /: 5
```
Disco: `BOOT | MFT | datos…`
Fichero pequeño = residente · grande = extensiones `(1er bloque, nº de bloques)`.

---

## 📋 Ejemplos Listos para Cargar

Arriba a la derecha: **Ejemplo** → elige → **Cargar**.

| Ejemplo | Sistema |
|---|---|
| El de siempre | FAT16 + Unix |
| Enlaces inFATigables | FAT32 |
| Pelegrin returns (FAT) | FAT16 |
| Mes de mudanza | FAT16 (cadenas no contiguas) |
| Yo me quedo en casa | Unix (desde el final, en profundidad) |
| Podado de árboles | Unix (indirecto doble) |
| Nada tiene fácil solución | NTFS (extensiones) |
| A falta de pan buenas son tortas | NTFS + Unix |

---

## 🧾 Equivalencias Típicas del Enunciado

| El enunciado dice… | Pones… |
|---|---|
| "el último bloque es el 1023" | Bloque desde *Nº de bloques del disco* → `1024` |
| "el bloque es el doble que el sector" | *Nº de sectores por bloque* → `2` |
| "el bloque es igual al sector" | *Nº de sectores por bloque* → `1` |
| "cada i-nodo ocupa medio bloque" | Tamaño de un i-nodo → `0,5` `Bloques` |
| "el boot ocupa 4096 bytes" | BOOT → `4096` `Bytes` |
| "no hay boot" | BOOT → `0` |
| "descriptores de 6128 bits" | Descriptor de seguridad → `766` |
| "recorriendo el árbol en profundidad" | Recorrido → *En profundidad* |
| "bloques de apuntadores desde el último bloque" | Unix → *Desde el final del disco* |
| "todos los bloques son contiguos al primero" | Bloques fijados → el primer bloque (`100`) |

---

## ⌨️ Atajos Útiles

- **Guardar…** / **Abrir…** → ejercicios en ficheros `.fsx`.
- **Exportar imagen…** → el dibujo completo en PNG.
- Los números aceptan `9,5` y `9.5`.
- El aviso naranja te dice qué falta o qué está mal.

---

📖 ¿Necesitas más detalle? Mira la [Guía de Usuario completa](GUIA_DE_USUARIO.md).
