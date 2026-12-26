using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FileSystemVisualizer.Models.Core;
using FileSystemVisualizer.Services;
using FileSystemVisualizer.ViewModels;
using Microsoft.Win32;

namespace FileSystemVisualizer.Views
{
    public partial class ExerciseView : Page
    {
        private readonly ExerciseViewModel _vm;

        public ExerciseView(NavigationService navigationService, FsKind system)
        {
            InitializeComponent();
            _vm = new ExerciseViewModel(navigationService, system);
            DataContext = _vm;
        }

        private void Tree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is FsNode n) _vm.SelectedNode = n;
        }

        /// <summary>Guarda el dibujo completo (disco + tablas) como PNG.</summary>
        private void ExportImage_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Imagen PNG (*.png)|*.png",
                FileName = (string.IsNullOrWhiteSpace(_vm.Exercise.Title) ? "ejercicio" : _vm.Exercise.Title) + " - " + _vm.SystemTitle.Replace("/", "-")
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                var element = DrawingPanel;
                element.UpdateLayout();
                double w = Math.Max(element.ActualWidth, 400), h = Math.Max(element.ActualHeight, 200);
                const double dpi = 144;
                var bmp = new RenderTargetBitmap((int)(w * dpi / 96), (int)(h * dpi / 96), dpi, dpi, PixelFormats.Pbgra32);
                var dv = new DrawingVisual();
                using (var ctx = dv.RenderOpen())
                {
                    ctx.DrawRectangle(Brushes.White, null, new Rect(0, 0, w, h));
                    ctx.DrawRectangle(new VisualBrush(element), null, new Rect(0, 0, w, h));
                }
                bmp.Render(dv);
                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(bmp));
                using var fs = File.Create(dlg.FileName);
                enc.Save(fs);
                _vm.Status = $"Imagen guardada en {dlg.FileName}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "No se pudo exportar", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
