using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace FileSystemVisualizer.Models.Core
{
    public enum NodeKind
    {
        Directory,
        File,
        HardLink,
        SoftLink
    }

    public enum SizeUnit
    {
        Registros,
        Bytes,
        KB,
        MB,
        Bloques
    }

    /// <summary>
    /// Nodo del árbol de directorios del ejercicio. Es común a FAT, Unix y NTFS:
    /// cada motor decide cómo lo coloca en el disco.
    /// </summary>
    public class FsNode : INotifyPropertyChanged
    {
        private string _name = "";
        private NodeKind _kind = NodeKind.File;
        private double _size;
        private SizeUnit _sizeUnit = SizeUnit.Registros;
        private string _blocks = "";
        private string _linkTarget = "";

        public string Name
        {
            get => _name;
            set { _name = value ?? ""; OnPropertyChanged(); OnPropertyChanged(nameof(Display)); }
        }

        public NodeKind Kind
        {
            get => _kind;
            set
            {
                _kind = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Display));
                OnPropertyChanged(nameof(IsDirectory));
                OnPropertyChanged(nameof(IsLink));
                OnPropertyChanged(nameof(HasSize));
                OnPropertyChanged(nameof(Icon));
            }
        }

        /// <summary>Tamaño (0 = por defecto: directorios y enlaces simbólicos ocupan 1 bloque).</summary>
        public double Size
        {
            get => _size;
            set { _size = value; OnPropertyChanged(); OnPropertyChanged(nameof(Display)); }
        }

        public SizeUnit SizeUnit
        {
            get => _sizeUnit;
            set { _sizeUnit = value; OnPropertyChanged(); OnPropertyChanged(nameof(Display)); }
        }

        /// <summary>
        /// Bloques fijados por el enunciado. Vacío = asignación automática.
        /// "60" = empieza en el 60 y sigue contiguo. "32768-32771, 33000-33100" = lista explícita.
        /// </summary>
        public string Blocks
        {
            get => _blocks;
            set { _blocks = value ?? ""; OnPropertyChanged(); OnPropertyChanged(nameof(Display)); }
        }

        /// <summary>Destino del enlace: ruta absoluta (/B/E) o nombre del fichero.</summary>
        public string LinkTarget
        {
            get => _linkTarget;
            set { _linkTarget = value ?? ""; OnPropertyChanged(); OnPropertyChanged(nameof(Display)); }
        }

        public ObservableCollection<FsNode> Children { get; set; } = new();

        [JsonIgnore] public FsNode? Parent { get; set; }

        [JsonIgnore] public bool IsDirectory => Kind == NodeKind.Directory;
        [JsonIgnore] public bool IsLink => Kind == NodeKind.HardLink || Kind == NodeKind.SoftLink;
        [JsonIgnore] public bool HasSize => Kind == NodeKind.File || Kind == NodeKind.Directory;
        [JsonIgnore] public bool IsRoot => Parent == null;

        [JsonIgnore]
        public string Icon => Kind switch
        {
            NodeKind.Directory => "📁",
            NodeKind.File => "📄",
            NodeKind.HardLink => "🔗",
            _ => "↪"
        };

        [JsonIgnore]
        public string Display
        {
            get
            {
                if (IsRoot) return "/";
                string extra = Kind switch
                {
                    NodeKind.HardLink => $"  (H.L. con {LinkTarget})",
                    NodeKind.SoftLink => $"  (S.L. hacia {LinkTarget})",
                    _ => Size > 0 ? $"  ({Size:0.##} {UnitShort(SizeUnit)})" : ""
                };
                if (!string.IsNullOrWhiteSpace(Blocks)) extra += $"  [bloq. {Blocks}]";
                return Name + extra;
            }
        }

        public static string UnitShort(SizeUnit u) => u switch
        {
            SizeUnit.Registros => "RRLL",
            SizeUnit.Bytes => "B",
            SizeUnit.KB => "KB",
            SizeUnit.MB => "MB",
            _ => "bloq."
        };

        /// <summary>Ruta absoluta del nodo ("/" para la raíz).</summary>
        [JsonIgnore]
        public string Path
        {
            get
            {
                if (IsRoot) return "/";
                var parentPath = Parent!.Path;
                return parentPath == "/" ? "/" + Name : parentPath + "/" + Name;
            }
        }

        public FsNode AddChild(FsNode child)
        {
            child.Parent = this;
            Children.Add(child);
            return child;
        }

        /// <summary>Restaura los punteros a Parent después de deserializar.</summary>
        public void FixParents()
        {
            foreach (var c in Children)
            {
                c.Parent = this;
                c.FixParents();
            }
        }

        public IEnumerable<FsNode> DescendantsAndSelf()
        {
            yield return this;
            foreach (var c in Children)
                foreach (var d in c.DescendantsAndSelf())
                    yield return d;
        }

        /// <summary>Recorrido en anchura (por niveles) empezando por este nodo.</summary>
        public IEnumerable<FsNode> BreadthFirst()
        {
            var q = new Queue<FsNode>();
            q.Enqueue(this);
            while (q.Count > 0)
            {
                var n = q.Dequeue();
                yield return n;
                foreach (var c in n.Children) q.Enqueue(c);
            }
        }

        /// <summary>Recorrido en profundidad (preorden).</summary>
        public IEnumerable<FsNode> DepthFirst() => DescendantsAndSelf();

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
