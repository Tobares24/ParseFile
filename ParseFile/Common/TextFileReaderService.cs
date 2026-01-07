using System.Text;

namespace ParseFile.Common
{
    public class TextFileReaderService(ILogger<TextFileReaderService> logger)
    {
        private readonly ILogger<TextFileReaderService> _logger = logger;

        public async Task ReadFile(
            string traceId,
            Func<string, Task> processLineFunc,
            string? fileBase64 = null,
            string? filePath = null,
            Encoding? codificationType = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                _logger.LogInformation("{TraceId} - Inicio de invocación del método {Method}",
                    traceId, $"{System.Reflection.MethodBase.GetCurrentMethod()!.ReflectedType!.FullName}.{System.Reflection.MethodBase.GetCurrentMethod()!.Name}");

                const string CodificationDefault = "iso-8859-1";

                var encoding = codificationType ?? Encoding.GetEncoding(CodificationDefault);

                if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
                {
                    using (var reader = new StreamReader(filePath))
                    {
                        _logger.LogInformation("{TraceId} - Reading file from path: {FilePath}", traceId, filePath);

                        await ProgressiveTextReader(reader, processLineFunc, encoding, cancellationToken);

                        _logger.LogInformation("{TraceId} - Finished reading file from path: {FilePath}", traceId, filePath);
                    }
                }

                if (!string.IsNullOrWhiteSpace(fileBase64))
                {
                    byte[] fileBytes = Convert.FromBase64String(fileBase64);
                    using (var memoryStream = new MemoryStream(fileBytes))
                    {
                        using (var reader = new StreamReader(memoryStream, encoding))
                        {
                            _logger.LogInformation("{TraceId} - Reading file from Base64 string", traceId);

                            await ProgressiveTextReader(reader, processLineFunc, encoding, cancellationToken);

                            _logger.LogInformation("{TraceId} - Finished reading file from Base64 string", traceId);
                        }
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogWarning("{TraceId} - Operation was canceled: {Ex}", traceId, ex);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError("{TraceId} - Error during file reading: {Ex}", traceId, ex);
                throw;
            }
            finally
            {
                _logger.LogInformation("{TraceId} - Fin de invocación del método {Method}",
                    traceId, $"{System.Reflection.MethodBase.GetCurrentMethod()!.ReflectedType!.FullName}.{System.Reflection.MethodBase.GetCurrentMethod()!.Name}");
            }
        }

        private static async Task ProgressiveTextReader(StreamReader streamReader, Func<string, Task> processLineFunc, Encoding encoding, CancellationToken cancellationToken)
        {
            while (!streamReader.EndOfStream && !cancellationToken.IsCancellationRequested)
            {
                string? line = await streamReader.ReadLineAsync(cancellationToken);

                if (!string.IsNullOrWhiteSpace(line))
                {
                    await processLineFunc(line);
                }
            }
        }
    }
}
