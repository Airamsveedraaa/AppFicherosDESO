using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace FileSystemVisualizer.Models.Core
{
    public abstract class ObservableObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(name);
            return true;
        }

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public enum QUnit
    {
        Bits,
        Bytes,
        KB,
        MB,
        GB,
        Sectores,
        Bloques
    }

    /// <summary>Cantidad con unidad. Valor 0 = "no lo dice el enunciado".</summary>
    public class Quantity : ObservableObject
    {
        private double _value;
        private QUnit _unit;

        public Quantity() { }
        public Quantity(double value, QUnit unit) { _value = value; _unit = unit; }

        public double Value { get => _value; set => Set(ref _value, value); }
        public QUnit Unit { get => _unit; set => Set(ref _unit, value); }

        [JsonIgnore] public bool IsSet => _value > 0;

        /// <summary>Pasa a bytes. Sectores y bloques necesitan su tamaño.</summary>
        public double ToBytes(long sectorSize = 0, long blockSize = 0) => Unit switch
        {
            QUnit.Bits => Value / 8.0,
            QUnit.Bytes => Value,
            QUnit.KB => Value * 1024,
            QUnit.MB => Value * 1024 * 1024,
            QUnit.GB => Value * 1024L * 1024 * 1024,
            QUnit.Sectores => Value * sectorSize,
            QUnit.Bloques => Value * blockSize,
            _ => Value
        };

        /// <summary>Pasa a bloques, redondeando hacia arriba.</summary>
        public long ToBlocks(long sectorSize, long blockSize)
        {
            if (!IsSet || blockSize <= 0) return 0;
            if (Unit == QUnit.Bloques) return (long)Math.Ceiling(Value);
            return (long)Math.Ceiling(ToBytes(sectorSize, blockSize) / blockSize - 1e-9);
        }

        public override string ToString() => $"{Value:0.###} {Unit}";
    }

    public enum BlockSizeMode
    {
        Directo,            // tamaño de bloque dado
        MultiploSector,     // bloque = k sectores
        DesdeNumeroBloques  // nº de bloques (o último bloque + 1) dado
    }

    public class DiskParameters : ObservableObject
    {
        private int _heads, _cylinders, _sectorsPerTrack;
        private long _totalSectors;
        private BlockSizeMode _blockMode = BlockSizeMode.Directo;
        private int _sectorsPerBlock = 2;
        private long _totalBlocks;

        public Quantity Capacity { get; set; } = new(0, QUnit.MB);
        public Quantity SectorSize { get; set; } = new(0, QUnit.Bytes);
        public Quantity BlockSize { get; set; } = new(1, QUnit.KB);
        public Quantity RecordSize { get; set; } = new(0, QUnit.KB);

        public int Heads { get => _heads; set => Set(ref _heads, value); }
        public int Cylinders { get => _cylinders; set => Set(ref _cylinders, value); }
        public int SectorsPerTrack { get => _sectorsPerTrack; set => Set(ref _sectorsPerTrack, value); }
        /// <summary>Nº total de sectores si el enunciado lo da directamente.</summary>
        public long TotalSectors { get => _totalSectors; set => Set(ref _totalSectors, value); }

        public BlockSizeMode BlockMode { get => _blockMode; set => Set(ref _blockMode, value); }
        public int SectorsPerBlock { get => _sectorsPerBlock; set => Set(ref _sectorsPerBlock, value); }
        /// <summary>Nº de bloques del disco (último bloque + 1) si lo da el enunciado.</summary>
        public long TotalBlocks { get => _totalBlocks; set => Set(ref _totalBlocks, value); }
    }

    public class FatParameters : ObservableObject
    {
        private string _fatType = "Auto";
        private int _copies = 2;
        private bool _dotEntries = true;
        private bool _fatInMemory = true;

        /// <summary>Auto, FAT12, FAT16 o FAT32.</summary>
        public string FatType { get => _fatType; set => Set(ref _fatType, value); }
        public Quantity BootSize { get; set; } = new(1, QUnit.Bloques);
        public int Copies { get => _copies; set => Set(ref _copies, value); }
        public bool DotEntries { get => _dotEntries; set => Set(ref _dotEntries, value); }
        public bool FatInMemory { get => _fatInMemory; set => Set(ref _fatInMemory, value); }
    }

    public enum AuxPlacement
    {
        Contiguos,      // los bloques de apuntadores/rutas se intercalan con los datos
        DesdeElFinal    // se toman desde el último bloque del disco hacia abajo
    }

    public class UnixParameters : ObservableObject
    {
        private bool _sbHasInodeBitmap = true, _sbHasBlockBitmap = true, _noBitmaps;
        private int _numInodes = 16;
        private double _inodeInfoBytes;
        private int _directPointers = 10;
        private bool _simple = true, _double = true, _triple = true;
        private int _pointerBits = 32;
        private int _firstInode = 1;
        private AuxPlacement _aux = AuxPlacement.Contiguos;
        private long _firstDataBlock;
        private bool _dotEntries = true;

        public Quantity BootSize { get; set; } = new(1, QUnit.Bloques);
        public Quantity SuperblockSize { get; set; } = new(1, QUnit.Bloques);
        public bool SuperblockHasInodeBitmap { get => _sbHasInodeBitmap; set => Set(ref _sbHasInodeBitmap, value); }
        public bool SuperblockHasBlockBitmap { get => _sbHasBlockBitmap; set => Set(ref _sbHasBlockBitmap, value); }
        public bool NoBitmaps { get => _noBitmaps; set => Set(ref _noBitmaps, value); }

        /// <summary>Nº de i-nodos (0 = se deduce del tamaño de la tabla).</summary>
        public int NumInodes { get => _numInodes; set => Set(ref _numInodes, value); }
        public Quantity InodeTableSize { get; set; } = new(0, QUnit.KB);
        /// <summary>Tamaño de un i-nodo (0 = info + apuntadores).</summary>
        public Quantity InodeSize { get; set; } = new(0, QUnit.Bytes);
        /// <summary>Bytes de la parte de información (sin apuntadores).</summary>
        public double InodeInfoBytes { get => _inodeInfoBytes; set => Set(ref _inodeInfoBytes, value); }

        public int DirectPointers { get => _directPointers; set => Set(ref _directPointers, value); }
        public bool HasSimple { get => _simple; set => Set(ref _simple, value); }
        public bool HasDouble { get => _double; set => Set(ref _double, value); }
        public bool HasTriple { get => _triple; set => Set(ref _triple, value); }
        public int PointerBits { get => _pointerBits; set => Set(ref _pointerBits, value); }
        public int FirstInode { get => _firstInode; set => Set(ref _firstInode, value); }
        public AuxPlacement AuxPlacement { get => _aux; set => Set(ref _aux, value); }
        /// <summary>Primer bloque de datos si lo fija el enunciado (0 = justo tras la tabla de i-nodos).</summary>
        public long FirstDataBlock { get => _firstDataBlock; set => Set(ref _firstDataBlock, value); }
        public bool DotEntries { get => _dotEntries; set => Set(ref _dotEntries, value); }
    }

    public class NtfsParameters : ObservableObject
    {
        private double _mftPercent = 12.5;
        private double _header = 32, _stdInfo = 6144, _fileName = 512, _security = 9696, _data;
        private int _reserved = 16;
        private int _rootEntry = 5;
        private int _extensionBits;

        public Quantity BootSize { get; set; } = new(0, QUnit.Bloques);
        /// <summary>Tamaño de la MFT (0 = se usa el porcentaje).</summary>
        public Quantity MftSize { get; set; } = new(0, QUnit.MB);
        public double MftPercent { get => _mftPercent; set => Set(ref _mftPercent, value); }
        /// <summary>Tamaño de una entrada (0 = suma de los campos).</summary>
        public Quantity EntrySize { get; set; } = new(0, QUnit.KB);

        public double HeaderBytes { get => _header; set => Set(ref _header, value); }
        public double StdInfoBytes { get => _stdInfo; set => Set(ref _stdInfo, value); }
        public double FileNameBytes { get => _fileName; set => Set(ref _fileName, value); }
        public double SecurityBytes { get => _security; set => Set(ref _security, value); }
        /// <summary>Bytes para datos dentro de la entrada (0 = lo que sobre de la entrada).</summary>
        public double DataBytes { get => _data; set => Set(ref _data, value); }

        public Quantity MaxExtensionSize { get; set; } = new(64, QUnit.MB);
        /// <summary>Bits de una extensión si el enunciado los da (0 = se calculan).</summary>
        public int ExtensionBits { get => _extensionBits; set => Set(ref _extensionBits, value); }
        public int ReservedEntries { get => _reserved; set => Set(ref _reserved, value); }
        public int RootEntry { get => _rootEntry; set => Set(ref _rootEntry, value); }
    }

    public enum Traversal
    {
        Anchura,
        Profundidad
    }

    public enum FsKind
    {
        FAT,
        Unix,
        NTFS
    }

    /// <summary>Un ejercicio completo: disco, árbol y parámetros de los tres sistemas.</summary>
    public class Exercise : ObservableObject
    {
        private string _title = "Nuevo ejercicio";
        private Traversal _traversal = Traversal.Anchura;
        private FsKind _system = FsKind.FAT;

        public string Title { get => _title; set => Set(ref _title, value); }
        public Traversal Traversal { get => _traversal; set => Set(ref _traversal, value); }
        public FsKind System { get => _system; set => Set(ref _system, value); }

        public DiskParameters Disk { get; set; } = new();
        public FatParameters Fat { get; set; } = new();
        public UnixParameters Unix { get; set; } = new();
        public NtfsParameters Ntfs { get; set; } = new();
        public FsNode Root { get; set; } = new() { Name = "/", Kind = NodeKind.Directory };

        public IEnumerable<FsNode> Ordered()
            => Traversal == Traversal.Anchura ? Root.BreadthFirst() : Root.DepthFirst();
    }
}
