using System.Windows;

namespace AsrielLauncher.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Captura errores no controlados en el hilo de la interfaz gráfica
        DispatcherUnhandledException += (s, args) =>
        {
            MessageBox.Show($"Error en la aplicación:\n\n{args.Exception.Message}\n\n{args.Exception.StackTrace}", 
                            "Error Fatal", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }
}