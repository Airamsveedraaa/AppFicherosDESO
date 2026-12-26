using System.Windows;
using FileSystemVisualizer.Models.Core;
using FileSystemVisualizer.Services;
using FileSystemVisualizer.ViewModels;
using FileSystemVisualizer.Views;

namespace FileSystemVisualizer
{
    public partial class MainWindow : Window
    {
        private readonly NavigationService _navigationService;

        public MainWindow()
        {
            InitializeComponent();

            _navigationService = new NavigationService();
            _navigationService.SetFrame(MainFrame);
            _navigationService.NavigateTo(new SelectionView(_navigationService));

            // Arranque directo en un ejemplo:  FileSystemVisualizer.exe --ejemplo "El de siempre" --sistema Unix
            var args = Environment.GetCommandLineArgs();
            string? example = Arg(args, "--ejemplo");
            string? system = Arg(args, "--sistema");
            if (example != null || system != null)
            {
                FsKind? kind = Enum.TryParse<FsKind>(system, true, out var k) ? k : null;
                var page = new ExerciseView(_navigationService, kind ?? FsKind.FAT);
                _navigationService.NavigateTo(page);
                if (example != null && page.DataContext is ExerciseViewModel vm)
                    vm.LoadExampleByName(example, kind);
            }
        }

        private static string? Arg(string[] args, string name)
        {
            int i = Array.FindIndex(args, a => a.Equals(name, StringComparison.OrdinalIgnoreCase));
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
