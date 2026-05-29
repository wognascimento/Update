using System.Windows;

namespace Update
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            string[] args = e.Args;

#if DEBUG
            if (args.Length == 0)
            {
                args =
                [
                    "{\"currentVersion\":\"1.1.0.0\",\"updateVersion\":\"1.1.0.1\",\"updateUrl\":\"http://localhost/downloads/application-1.1.0.1.zip\",\"changelog\":[\"Correcao de bugs\",\"Melhorias de desempenho\"],\"releaseDate\":\"2025-03-26\",\"minimumCompatibleVersion\":\"1.0.0\"}",
                    "CentralSIG.exe"
                ];
            }
#endif

            if (args.Length < 2)
            {
                MessageBox.Show(
                    "Atualizador iniciado sem os argumentos necessarios.",
                    "Erro",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown();
                return;
            }

            MainWindow mainWindow = new()
            {
                UpdateInfoJson = args[0],
                AplicacaoPrincipal = args[1]
            };

            mainWindow.Show();
        }
    }
}
