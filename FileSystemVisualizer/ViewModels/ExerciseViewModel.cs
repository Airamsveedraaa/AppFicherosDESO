using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using FileSystemVisualizer.Helpers;
using FileSystemVisualizer.Models.Core;
using FileSystemVisualizer.Services;
using FileSystemVisualizer.Services.Engines;
using Microsoft.Win32;

namespace FileSystemVisualizer.ViewModels
{
    /// <summary>
    /// Pantalla principal de trabajo: parámetros del disco y del sistema, árbol de ficheros,
    /// y el resultado (dibujo, cálculos y accesos) que se recalcula al cambiar cualquier dato.
    /// </summary>
    public class ExerciseViewModel : INotifyPropertyChanged
    {
        private readonly NavigationService _nav;
        private readonly DispatcherTimer _debounce;
        private readonly List<INotifyPropertyChanged> _hooked = new();
        private readonly List<INotifyCollectionChanged> _hookedCollections = new();
        private Exercise _exercise = null!;
        private FsResult? _result;
        private FsNode? _selectedNode;
        private string _accessPath = "";
        private AccessMode _accessMode = AccessMode.Registro;
        private long _accessNumber = 1;
        private string _status = "";
        private ExampleLibrary.Example? _selectedExample;
        private string? _currentFile;

        public ExerciseViewModel(NavigationService nav, FsKind system)
        {
            _nav = nav;
            _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _debounce.Tick += (_, _) => { _debounce.Stop(); Recompute(); };

            BackCommand = new RelayCommand(_ => _nav.GoBack());
            NewCommand = new RelayCommand(_ => SetExercise(NewDefault(SelectedSystem)));
            LoadExampleCommand = new RelayCommand(_ => LoadExample(), _ => SelectedExample != null);
            SaveCommand = new RelayCommand(_ => Save());
            OpenCommand = new RelayCommand(_ => Open());
            AddDirCommand = new RelayCommand(_ => AddNode(NodeKind.Directory));
            AddFileCommand = new RelayCommand(_ => AddNode(NodeKind.File));
            AddHardLinkCommand = new RelayCommand(_ => AddNode(NodeKind.HardLink));
            AddSoftLinkCommand = new RelayCommand(_ => AddNode(NodeKind.SoftLink));
            DeleteNodeCommand = new RelayCommand(_ => DeleteNode(), _ => SelectedNode != null && !SelectedNode.IsRoot);
            MoveUpCommand = new RelayCommand(_ => Move(-1), _ => SelectedNode != null && !SelectedNode.IsRoot);
            MoveDownCommand = new RelayCommand(_ => Move(1), _ => SelectedNode != null && !SelectedNode.IsRoot);
            RunAccessCommand = new RelayCommand(_ => RunAccess());

            SetExercise(NewDefault(system));
        }

        // ---------------- listas para los desplegables ----------------
        public IReadOnlyList<ExampleLibrary.Example> Examples => ExampleLibrary.All;
        public Array SizeUnits { get; } = Enum.GetValues(typeof(SizeUnit));
        public Array QUnits { get; } = Enum.GetValues(typeof(QUnit));
        public Array NodeKinds { get; } = Enum.GetValues(typeof(NodeKind));
        public Array BlockModes { get; } = Enum.GetValues(typeof(BlockSizeMode));
        public Array Traversals { get; } = Enum.GetValues(typeof(Traversal));
        public Array AuxPlacements { get; } = Enum.GetValues(typeof(AuxPlacement));
        public Array AccessModes { get; } = Enum.GetValues(typeof(AccessMode));
        public string[] FatTypes { get; } = { "Auto", "FAT12", "FAT16", "FAT32" };

        // ---------------- comandos ----------------
        public ICommand BackCommand { get; }
        public ICommand NewCommand { get; }
        public ICommand LoadExampleCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand OpenCommand { get; }
        public ICommand AddDirCommand { get; }
        public ICommand AddFileCommand { get; }
        public ICommand AddHardLinkCommand { get; }
        public ICommand AddSoftLinkCommand { get; }
        public ICommand DeleteNodeCommand { get; }
        public ICommand MoveUpCommand { get; }
        public ICommand MoveDownCommand { get; }
        public ICommand RunAccessCommand { get; }

        // ---------------- estado ----------------
        public Exercise Exercise
        {
            get => _exercise;
            private set { _exercise = value; OnPropertyChanged(); OnPropertyChanged(nameof(TreeRoots)); }
        }

        public IEnumerable<FsNode> TreeRoots => new[] { Exercise.Root };

        public FsKind SelectedSystem
        {
            get => Exercise.System;
            set
            {
                if (Exercise.System == value) return;
                Exercise.System = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsFat)); OnPropertyChanged(nameof(IsUnix)); OnPropertyChanged(nameof(IsNtfs));
                OnPropertyChanged(nameof(SystemTitle));
                Recompute();
            }
        }

        public bool IsFat { get => SelectedSystem == FsKind.FAT; set { if (value) SelectedSystem = FsKind.FAT; } }
        public bool IsUnix { get => SelectedSystem == FsKind.Unix; set { if (value) SelectedSystem = FsKind.Unix; } }
        public bool IsNtfs { get => SelectedSystem == FsKind.NTFS; set { if (value) SelectedSystem = FsKind.NTFS; } }

        public string SystemTitle => SelectedSystem switch
        {
            FsKind.FAT => "FAT",
            FsKind.Unix => "Unix / EXT",
            _ => "NTFS"
        };

        public ExampleLibrary.Example? SelectedExample
        {
            get => _selectedExample;
            set { _selectedExample = value; OnPropertyChanged(); }
        }

        public FsNode? SelectedNode
        {
            get => _selectedNode;
            set { _selectedNode = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasSelection)); OnPropertyChanged(nameof(SelectedIsEditable)); }
        }

        public bool HasSelection => SelectedNode != null;
        public bool SelectedIsEditable => SelectedNode != null && !SelectedNode.IsRoot;

        public FsResult? Result
        {
            get => _result;
            private set
            {
                _result = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Cells)); OnPropertyChanged(nameof(FatCells)); OnPropertyChanged(nameof(Inodes));
                OnPropertyChanged(nameof(Mft)); OnPropertyChanged(nameof(Calcs)); OnPropertyChanged(nameof(Problems));
                OnPropertyChanged(nameof(HasProblems)); OnPropertyChanged(nameof(Summary));
            }
        }

        public List<DiskCell> Cells => Result?.Cells ?? new();
        public List<FatCell> FatCells => Result?.FatCells ?? new();
        public List<InodeColumn> Inodes => Result?.Inodes ?? new();
        public List<MftRow> Mft => Result?.Mft ?? new();
        public List<CalcSection> Calcs => Result?.Calcs ?? new();
        public string Problems => Result == null ? "" :
            string.Join("\n", Result.Errors.Select(e => "✖ " + e).Concat(Result.Warnings.Select(w => "⚠ " + w)));
        public bool HasProblems => Problems.Length > 0;

        public string Summary
        {
            get
            {
                if (Result?.Disk == null || Result.Disk.BlockSize <= 0) return "";
                var d = Result.Disk;
                var s = $"Disco {Fmt.Bytes(d.CapacityBytes)} · bloque {Fmt.Bytes(d.BlockSize)} · {Fmt.N(d.TotalBlocks)} bloques (0..{Fmt.N(d.TotalBlocks - 1)})";
                if (d.RecordSize > 0) s += $" · RL {Fmt.Bytes(d.RecordSize)}";
                return s;
            }
        }

        public string Status { get => _status; set { _status = value; OnPropertyChanged(); } }

        // ---------------- accesos ----------------
        public ObservableCollection<string> AccessPaths { get; } = new();
        public ObservableCollection<AccessStep> AccessSteps { get; } = new();
        private string _accessSummary = "";
        public string AccessSummary { get => _accessSummary; set { _accessSummary = value; OnPropertyChanged(); } }

        public string AccessPath { get => _accessPath; set { _accessPath = value; OnPropertyChanged(); } }
        public AccessMode AccessMode { get => _accessMode; set { _accessMode = value; OnPropertyChanged(); OnPropertyChanged(nameof(AccessNeedsNumber)); } }
        public bool AccessNeedsNumber => AccessMode != AccessMode.Completo;
        public long AccessNumber { get => _accessNumber; set { _accessNumber = value; OnPropertyChanged(); } }

        // ---------------- lógica ----------------
        public static Exercise NewDefault(FsKind system)
        {
            var ex = new Exercise { System = system, Title = "Nuevo ejercicio" };
            ex.Disk.Capacity.Value = 1; ex.Disk.Capacity.Unit = QUnit.MB;
            ex.Disk.BlockSize.Value = 1; ex.Disk.BlockSize.Unit = QUnit.KB;
            ex.Disk.RecordSize.Value = 512; ex.Disk.RecordSize.Unit = QUnit.Bytes;
            var a = new FsNode { Name = "A", Kind = NodeKind.File, Size = 6, SizeUnit = SizeUnit.Registros };
            var b = new FsNode { Name = "B", Kind = NodeKind.Directory };
            ex.Root.AddChild(a);
            ex.Root.AddChild(b);
            b.AddChild(new FsNode { Name = "C", Kind = NodeKind.File, Size = 3, SizeUnit = SizeUnit.KB });
            return ex;
        }

        private void SetExercise(Exercise ex)
        {
            ex.Root.FixParents();
            Unhook();
            Exercise = ex;
            Hook(ex);
            SelectedNode = ex.Root;
            OnPropertyChanged(nameof(SelectedSystem));
            OnPropertyChanged(nameof(IsFat)); OnPropertyChanged(nameof(IsUnix)); OnPropertyChanged(nameof(IsNtfs));
            OnPropertyChanged(nameof(SystemTitle));
            AccessSteps.Clear();
            AccessSummary = "";
            Recompute();
        }

        private void LoadExample()
        {
            if (SelectedExample == null) return;
            var system = SelectedSystem;
            var ex = SelectedExample.Build();
            SetExercise(ex);
            _currentFile = null;
            Status = $"Cargado el ejercicio «{SelectedExample.Name}».";
        }

        /// <summary>Carga un ejemplo por su nombre (lo usa el arranque con --ejemplo).</summary>
        public void LoadExampleByName(string name, FsKind? system)
        {
            var e = ExampleLibrary.All.FirstOrDefault(x => x.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase));
            if (e == null) { Status = $"No existe el ejemplo «{name}»."; return; }
            SelectedExample = e;
            LoadExample();
            if (system.HasValue) SelectedSystem = system.Value;
        }

        private void Save()
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Ejercicio de ficheros (*.fsx)|*.fsx|JSON (*.json)|*.json",
                FileName = string.IsNullOrWhiteSpace(Exercise.Title) ? "ejercicio" : Exercise.Title
            };
            if (dlg.ShowDialog() != true) return;
            try
            {
                ExerciseStorage.Save(Exercise, dlg.FileName);
                _currentFile = dlg.FileName;
                Status = $"Guardado en {dlg.FileName}";
            }
            catch (Exception e) { MessageBox.Show(e.Message, "No se pudo guardar", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void Open()
        {
            var dlg = new OpenFileDialog { Filter = "Ejercicio de ficheros (*.fsx;*.json)|*.fsx;*.json|Todos (*.*)|*.*" };
            if (dlg.ShowDialog() != true) return;
            try
            {
                SetExercise(ExerciseStorage.Load(dlg.FileName));
                _currentFile = dlg.FileName;
                Status = $"Abierto {dlg.FileName}";
            }
            catch (Exception e) { MessageBox.Show(e.Message, "No se pudo abrir", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void AddNode(NodeKind kind)
        {
            var parent = SelectedNode == null ? Exercise.Root : SelectedNode.IsDirectory ? SelectedNode : SelectedNode.Parent ?? Exercise.Root;
            var node = new FsNode { Kind = kind, Name = NextName(kind == NodeKind.Directory ? "D" : "") };
            if (kind == NodeKind.File) { node.Size = 1; node.SizeUnit = SizeUnit.KB; }
            if (kind == NodeKind.HardLink || kind == NodeKind.SoftLink)
            {
                var target = Exercise.Root.BreadthFirst().FirstOrDefault(n => n.Kind == NodeKind.File);
                node.LinkTarget = target?.Path ?? "";
            }
            parent.AddChild(node);
            SelectedNode = node;
        }

        private string NextName(string prefix)
        {
            var used = Exercise.Root.DescendantsAndSelf().Select(n => n.Name).ToHashSet();
            if (prefix.Length == 0)
            {
                for (char c = 'A'; c <= 'Z'; c++) if (!used.Contains(c.ToString())) return c.ToString();
                prefix = "F";
            }
            for (int i = 1; ; i++) if (!used.Contains(prefix + i)) return prefix + i;
        }

        private void DeleteNode()
        {
            var n = SelectedNode;
            if (n == null || n.Parent == null) return;
            var parent = n.Parent;
            parent.Children.Remove(n);
            SelectedNode = parent;
        }

        private void Move(int delta)
        {
            var n = SelectedNode;
            if (n?.Parent == null) return;
            var list = n.Parent.Children;
            int i = list.IndexOf(n), j = i + delta;
            if (j < 0 || j >= list.Count) return;
            list.Move(i, j);
            SelectedNode = n;
        }

        private void RunAccess()
        {
            AccessSteps.Clear();
            if (Result?.Access == null) { AccessSummary = "Corrige primero los errores del ejercicio."; return; }
            if (string.IsNullOrWhiteSpace(AccessPath)) { AccessSummary = "Elige un fichero."; return; }
            var steps = Result.Access(AccessPath, AccessMode, AccessNumber);
            foreach (var s in steps) AccessSteps.Add(s);
            int n = steps.Count(s => s.IsDiskAccess);
            AccessSummary = $"Total: {n} acceso{(n == 1 ? "" : "s")} a disco.";
        }

        public void ScheduleRecompute()
        {
            _debounce.Stop();
            _debounce.Start();
        }

        private void Recompute()
        {
            FsResult r;
            try
            {
                r = SelectedSystem switch
                {
                    FsKind.FAT => FatEngine.Run(Exercise),
                    FsKind.Unix => UnixEngine.Run(Exercise),
                    _ => NtfsEngine.Run(Exercise)
                };
            }
            catch (Exception e)
            {
                r = new FsResult { Kind = SelectedSystem, Disk = DiskInfo.Resolve(Exercise.Disk) };
                r.Errors.Add("Error interno: " + e.Message);
            }
            Result = r;

            var current = AccessPath;
            AccessPaths.Clear();
            foreach (var n in Exercise.Root.BreadthFirst().Where(n => !n.IsRoot && !n.IsDirectory))
                AccessPaths.Add(n.Path);
            if (AccessPaths.Contains(current)) AccessPath = current;
            else AccessPath = AccessPaths.FirstOrDefault() ?? "";
            if (AccessSteps.Count > 0) RunAccess();
        }

        // ---------------- escucha de cambios en todo el ejercicio ----------------
        private void Hook(object obj)
        {
            if (obj is FsNode node)
            {
                node.PropertyChanged += OnChanged;
                _hooked.Add(node);
                node.Children.CollectionChanged += OnTreeChanged;
                _hookedCollections.Add(node.Children);
                foreach (var c in node.Children) Hook(c);
                return;
            }
            if (obj is INotifyPropertyChanged npc)
            {
                npc.PropertyChanged += OnChanged;
                _hooked.Add(npc);
            }
            foreach (var prop in obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.GetIndexParameters().Length > 0) continue;
                if (!typeof(INotifyPropertyChanged).IsAssignableFrom(prop.PropertyType)) continue;
                if (prop.GetValue(obj) is { } child) Hook(child);
            }
        }

        private void Unhook()
        {
            foreach (var h in _hooked) h.PropertyChanged -= OnChanged;
            foreach (var c in _hookedCollections) c.CollectionChanged -= OnTreeChanged;
            _hooked.Clear();
            _hookedCollections.Clear();
        }

        private void OnChanged(object? sender, PropertyChangedEventArgs e) => ScheduleRecompute();

        private void OnTreeChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            Exercise.Root.FixParents();
            Unhook();
            Hook(Exercise);
            ScheduleRecompute();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
