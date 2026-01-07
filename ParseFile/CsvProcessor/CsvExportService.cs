using ParseFile.Common;
using ParseFile.Models;

namespace ParseFile.CsvProcessor
{
    public sealed class CsvExportService(
        ILogger<CsvExportService> logger,
        CsvGeneratorService csvGeneratorService,
        TextFileReaderService textFileReaderService,
        CsvModelBuilderService csvModelBuilderService)
    {
        private readonly ILogger<CsvExportService> _logger = logger;
        private readonly CsvGeneratorService _csvGeneratorService = csvGeneratorService;
        private readonly TextFileReaderService _textFileReaderService = textFileReaderService;
        private readonly CsvModelBuilderService _csvModelBuilderService = csvModelBuilderService;

        // Configuration
        private static readonly List<string> _headers = [];
        private static readonly string _separatorTextFile = "|";
        private static readonly string _separatorCsv = ";";
        private static readonly int BatchSize = 100;

        public async Task CsvExport(string traceId, string file, CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("{TraceId} - Starting invocation of method {Method}",
                    traceId, $"{System.Reflection.MethodBase.GetCurrentMethod()!.ReflectedType!.FullName}.{System.Reflection.MethodBase.GetCurrentMethod()!.Name}");

                string pathFile = Environment.GetEnvironmentVariable("PATH_CSV_EXPORT_FILE")
                      ?? throw new NullReferenceException("The environment variable 'PATH_CSV_EXPORT_FILE' is not configured.");

                if (!Directory.Exists(pathFile))
                {
                    Directory.CreateDirectory(pathFile);
                }

                // Create linked cancellation token source
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

                List<PolicyCsvParserModel> batchModels = [];

                await _textFileReaderService.ReadFile(traceId, async line =>
                {
                    // Build model from line
                    var model = _csvModelBuilderService.BuildModel(line.Split(_separatorTextFile));

                    // Add model to batch
                    batchModels.Add(model);

                    // If batch size reached, generate CSV and clear batch
                    if (batchModels.Count >= BatchSize)
                    {
                        await _csvGeneratorService.GenerateCsv(
                            traceId,
                            batchModels,
                            pathFile,
                            _headers,
                            separator: _separatorCsv,
                            cancellationToken: cancellationToken);

                        batchModels.Clear();
                    }
                }, filePath: file, cancellationToken: cts.Token);

                // Generate CSV for any remaining models in batch
                if (batchModels.Count >= BatchSize)
                {
                    await _csvGeneratorService.GenerateCsv(
                        traceId,
                        batchModels,
                        pathFile,
                        _headers,
                        separator: _separatorCsv,
                        cancellationToken: cancellationToken);

                    batchModels.Clear();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{TraceId} - Error during CSV export. Exception: {Ex}", traceId, ex);
                throw;
            }
        }
    }
}
