using ParseFile.CsvProcessor;
using ParseFile.PlainTextFileProcessor.Validators;

namespace ParseFile
{
    public sealed class FileWatcherBackgroundService(
        ILogger<FileWatcherBackgroundService> logger,
        ValidatorFileService validatorFileService,
        CsvExportService csvExportService) : BackgroundService
    {
        private readonly ILogger<FileWatcherBackgroundService> _logger = logger;
        private readonly ValidatorFileService _validatorFileService = validatorFileService;
        private readonly CsvExportService _csvExportService = csvExportService;
        private readonly HashSet<string> _extensions =
        [
            ".txt",
        ];

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            string traceId = Guid.NewGuid().ToString();
            try
            {
                _logger.LogInformation("{TraceId} - Inicio de invocación del método {Method}",
                    traceId, $"{System.Reflection.MethodBase.GetCurrentMethod()!.ReflectedType!.FullName}.{System.Reflection.MethodBase.GetCurrentMethod()!.Name}");

                const int MaxDegreeOfParallelism = 4;

                string pathToWatch = Environment.GetEnvironmentVariable("PATH_INCOMING_FILES")
                    ?? throw new NullReferenceException("La variable de entorno 'PATH_INCOMING_FILES' no ha sido configurada.");

                if (!Directory.Exists(pathToWatch))
                {
                    throw new DirectoryNotFoundException($"El directorio especificado no existe: {pathToWatch}");
                }

                ParallelOptions parallelOptions = new()
                {
                    CancellationToken = stoppingToken,
                    MaxDegreeOfParallelism = MaxDegreeOfParallelism,
                };

                _ = Task.Run(async () =>
                {
                    while (!stoppingToken.IsCancellationRequested)
                    {
                        // Enumerate and process files in parallel
                        await Parallel.ForEachAsync(
                            Directory.EnumerateFiles(pathToWatch),
                            parallelOptions,
                            async (file, ct) =>
                            {
                                ct.ThrowIfCancellationRequested();

                                bool isValidExtension = IsValidExtension(file);
                                bool fileExists = Exists(file);

                                if (!isValidExtension || !fileExists)
                                {
                                    return;
                                }

                                _logger.LogInformation("{TraceId} - Processing file: {File}", traceId, file);

                                // Validate the file
                                await _validatorFileService.Validate(traceId, file, ct);

                            });

                        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                    }
                }, stoppingToken);

                await Task.CompletedTask;
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogError("{TraceId} - FileWatcherBackgroundService operation was canceled. Ex: {Ex}", traceId, ex);
            }
            catch (Exception ex)
            {
                _logger.LogError("{TraceId} - An error occurred while starting the FileWatcherBackgroundService. Ex: {Ex}", traceId, ex);
            }
        }

        // Check if the file has a valid extension
        private bool IsValidExtension(string filePath)
        {
            return _extensions.Contains(Path.GetExtension(filePath).ToLower());
        }

        // Check if the file exists
        private static bool Exists(string filePath)
        {
            return File.Exists(filePath);
        }
    }
}
