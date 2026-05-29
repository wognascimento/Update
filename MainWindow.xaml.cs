using BibliotecasSIG;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace Update
{
    public partial class MainWindow : Window
    {
        public string UpdateInfoJson { get; set; } = string.Empty;
        public string AplicacaoPrincipal { get; set; } = string.Empty;

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var updateInfo = JsonSerializer.Deserialize<UpdateInfo>(UpdateInfoJson)
                ?? throw new InvalidOperationException("Informações de atualização inválidas.");

            if (string.IsNullOrWhiteSpace(updateInfo.updateVersion) || string.IsNullOrWhiteSpace(updateInfo.updateUrl))
                throw new InvalidOperationException("Versão ou URL de atualização não informada.");

            var updateChecker = new UpdateChecker();

            try
            {
                string downloadPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Update", $"application-{updateInfo.updateVersion}.zip");
                Directory.CreateDirectory(Path.GetDirectoryName(downloadPath)!);

                statusText.Text = "Baixando atualização...";
                var progressHandler = new Progress<double>(value =>
                {
                    progressDownload.Value = value;
                });

                bool sucesso = await updateChecker.DownloadUpdateAsync(updateInfo.updateUrl, downloadPath, progressHandler);

                if (sucesso)
                {
                    await CloseApplicationInstancesAsync(AplicacaoPrincipal);

                    var progressHandlerExtraction = new Progress<double>(valor =>
                    {
                        progressExtraction.Value = valor;
                    });

                    bool sucessoExtraction = await updateChecker.ExtrairZipComProgressoAsync(downloadPath, progressHandlerExtraction);

                    if (sucessoExtraction)
                    {
                        Process.Start(new ProcessStartInfo(GetApplicationPath(AplicacaoPrincipal))
                        {
                            UseShellExecute = true,
                            WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory
                        });

                        Close();
                    }
                    else
                    {
                        MessageBox.Show("Falha ao extrair o arquivo.");
                    }
                }
                else
                {
                    MessageBox.Show("Falha ao realizar o download.");
                }
            }
            catch (JsonException ex)
            {
                MessageBox.Show(
                    $"Erro ao converter JSON para MODEL: {ex.Message}",
                    "Erro",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Erro ao atualizar: {ex.Message}",
                    "Erro",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private async Task CloseApplicationInstancesAsync(string applicationName)
        {
            string applicationPath = GetApplicationPath(applicationName);
            string processName = Path.GetFileNameWithoutExtension(applicationName);
            var processes = Process.GetProcessesByName(processName)
                .Where(process => IsTargetProcess(process, applicationPath))
                .ToArray();

            if (processes.Length == 0)
            {
                statusText.Text = "Aplicativo fechado. Iniciando extração...";
                return;
            }

            statusText.Text = $"Fechando {processes.Length} instância(s) de {applicationName}...";

            foreach (var process in processes)
            {
                using (process)
                {
                    try
                    {
                        if (process.HasExited)
                            continue;

                        if (process.CloseMainWindow())
                            await WaitForExitAsync(process, TimeSpan.FromSeconds(10));

                        if (!process.HasExited)
                        {
                            process.Kill(entireProcessTree: true);
                            await WaitForExitAsync(process, TimeSpan.FromSeconds(10));
                        }
                    }
                    catch (InvalidOperationException)
                    {
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException($"Não foi possível finalizar {applicationName}. Processo: {process.Id}.", ex);
                    }
                }
            }

            await WaitUntilExecutableIsUnlockedAsync(applicationPath, TimeSpan.FromSeconds(20));
            statusText.Text = "Aplicativo fechado. Iniciando extração...";
        }

        private static string GetApplicationPath(string applicationName)
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, applicationName);
        }

        private static bool IsTargetProcess(Process process, string applicationPath)
        {
            try
            {
                string? processPath = process.MainModule?.FileName;

                if (string.IsNullOrWhiteSpace(processPath))
                    return true;

                return string.Equals(
                    Path.GetFullPath(processPath),
                    Path.GetFullPath(applicationPath),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return true;
            }
        }

        private static async Task WaitForExitAsync(Process process, TimeSpan timeout)
        {
            try
            {
                using var cancellationTokenSource = new CancellationTokenSource(timeout);
                await process.WaitForExitAsync(cancellationTokenSource.Token);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private static async Task WaitUntilExecutableIsUnlockedAsync(string applicationPath, TimeSpan timeout)
        {
            if (!File.Exists(applicationPath))
                return;

            var deadline = DateTime.UtcNow.Add(timeout);

            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    using var stream = new FileStream(applicationPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                    return;
                }
                catch (IOException)
                {
                    await Task.Delay(500);
                }
                catch (UnauthorizedAccessException)
                {
                    await Task.Delay(500);
                }
            }

            throw new IOException($"O arquivo continua em uso e não pode ser atualizado: {applicationPath}");
        }
    }
}
