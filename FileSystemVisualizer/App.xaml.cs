using System.Windows;

namespace FileSystemVisualizer;

public partial class App : Application
{
    public App()
    {
        // Que el TextBox no reescriba lo que se está tecleando (p. ej. "9," o "0.") cada vez
        // que el valor numérico se actualiza mientras se escribe.
        FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty = false;
    }
}
