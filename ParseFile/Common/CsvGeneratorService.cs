using System.Collections.Concurrent;
using System.Reflection;

namespace ParseFile.Common
{
    public class CsvGeneratorService(ILogger<CsvGeneratorService> logger)
    {
        private readonly ILogger<CsvGeneratorService> _logger = logger;
        private static readonly Dictionary<string, bool> _filesWithHeaders = [];

        public async Task GenerateCsv<T>(
            string traceId,
            List<T> models,
            string pathFile,
            List<string>? headers = null,
            bool printHeader = true,
            string separator = ",",
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation("{TraceId} - Inicio de invocación del método {MethodName}",
                    traceId, $"{MethodBase.GetCurrentMethod()!.ReflectedType!.FullName}.{MethodBase.GetCurrentMethod()!.Name}");

                ConcurrentBag<string> lines = [];

                var propertiesNames = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Select(prop => prop.Name)
                    .ToList();

                if (printHeader && !_filesWithHeaders.ContainsKey(pathFile))
                {
                    var headerLine = headers is not null && headers.Any()
                        ? string.Join(separator, headers)
                        : string.Join(separator, propertiesNames);

                    await File.AppendAllTextAsync(pathFile, headerLine + Environment.NewLine, cancellationToken);

                    _filesWithHeaders[pathFile] = true;
                }

                IEnumerable<Task> tasks = models.Select(async model =>
                {
                    List<string?> values = propertiesNames.Select(propName =>
                    {
                        var propertyInfo = typeof(T).GetProperty(propName);
                        var value = propertyInfo?.GetValue(model, null);

                        return value?.ToString();
                    }).ToList();

                    string line = string.Join(separator, values);

                    lines.Add(line);

                    if (lines.Count >= models.Count)
                    {
                        await File.AppendAllLinesAsync(pathFile, lines, cancellationToken);
                        lines.Clear();
                    }
                });

                await Task.WhenAll(tasks);

                if (!lines.IsEmpty)
                {
                    await File.AppendAllLinesAsync(pathFile, lines, cancellationToken);
                }
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogError("{TraceId} - OperationCanceledException - Error: {Exception}", traceId, ex);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError("{TraceId} - Exception - Error: {Exception}", traceId, ex);
                throw;
            }
            finally
            {
                _logger.LogInformation("{TraceId} - Fin de invocación del método {MethodName}", 
                    traceId, $"{MethodBase.GetCurrentMethod()!.ReflectedType!.FullName}.{MethodBase.GetCurrentMethod()!.Name}");
            }
        }
    }
}
