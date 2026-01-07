using ParseFile.Common;
using ParseFile.PlainTextFileProcessor.Enum;
using System.Reflection;
using System.Text.RegularExpressions;

namespace ParseFile.PlainTextFileProcessor.Validators
{
    public sealed class ValidatorFileService(
        ILogger<ValidatorFileService> logger,
        TextFileReaderService textFileReaderService)
    {
        // Dependencies injected via constructor
        private readonly ILogger<ValidatorFileService> _logger = logger;
        private readonly TextFileReaderService _textFileReaderService = textFileReaderService;

        // Should be parameterized or loaded from configuration or a database
        private static readonly string[] _expectedColumns =
        [
            "id",
            "first_name",
            "last_name",
            "phone",
            "addr1",
            "addr2",
            "city",
            "zipcode",
            "account",
            "details1",
            "amount1",
            "details2",
            "amount2",
            "details3",
            "amount3"
        ];
        private static readonly char[] _separators = [',', ';', '|'];

        // Regex for phone number validation (digits and hyphens)
        private static readonly Regex PhoneNumberRegex = new(@"^[0-9]+(-[0-9]+)*$", RegexOptions.Compiled);

        // Expected number of fields in each line
        private const int ExpectedFieldCount = 16;

        // Validates the file line by line
        public async Task Validate(string traceId, string file, CancellationToken ct)
        {
            try
            {
                _logger.LogInformation("{TraceId} - Starting invocation of method {Method}",
                    traceId, $"{MethodBase.GetCurrentMethod()!.ReflectedType!.FullName}.{MethodBase.GetCurrentMethod()!.Name}");

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

                bool isFirstLine = true;
                bool isValidHeader = true;
                bool isValidLine = true;

                await _textFileReaderService.ReadFile(traceId, async line =>
                {
                    // Check for cancellation
                    cts.Token.ThrowIfCancellationRequested();

                    // Validate header or line
                    if (isFirstLine)
                    {
                        isValidHeader = ValidateHeader(line);
                        isFirstLine = false;
                    }
                    else
                    {
                        isValidLine = ValidateLine(line);
                    }

                    // If invalid, log and cancel further processing
                    if (!isFirstLine && (!isValidLine || !isValidHeader))
                    {
                        _logger.LogWarning("{TraceId} - Invalid header or line detected: {Line}", traceId, line);
                        cts.Cancel();
                        return;
                    }

                    await Task.CompletedTask;
                }, filePath: file, cancellationToken: cts.Token);
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogWarning("{TraceId} - Operation was canceled: {Ex}", traceId, ex);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError("{TraceId} - Error during validation: {Ex}", traceId, ex);
                throw;
            }
        }

        private static bool ValidateLine(string line)
        {
            // Check for empty line
            if (string.IsNullOrWhiteSpace(line))
            {
                return false;
            }

            string[] fields = line.Split(_separators, StringSplitOptions.None);

            // Validate number of fields
            if (fields.Length != ExpectedFieldCount)
            {
                return false;
            }

            // Validate ID
            if (!IsInteger(fields, FileColumnIndex.Id))
            {
                return false;
            }

            // Validate that at least one of the names is present
            if (string.IsNullOrWhiteSpace(fields[(int)FileColumnIndex.FirstName]) &&
                string.IsNullOrWhiteSpace(fields[(int)FileColumnIndex.LastName]))
            {
                return false;
            }

            // Validate phone number
            if (!PhoneNumberRegex.IsMatch(fields[(int)FileColumnIndex.PhoneNumber]))
            {
                return false;
            }

            // Validate ZipCode and AccountNumber
            if (!IsInteger(fields, FileColumnIndex.ZipCode) ||
                !IsInteger(fields, FileColumnIndex.AccountNumber))
            {
                return false;
            }

            // Validate amounts (Amount1, Amount2, Amount3)
            foreach (var column in new[] { FileColumnIndex.Amount1, FileColumnIndex.Amount2, FileColumnIndex.Amount3 })
            {
                if (!IsDecimal(fields, column))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsInteger(string[] fields, FileColumnIndex column) =>
            int.TryParse(fields[(int)column], out _);

        private static bool IsDecimal(string[] fields, FileColumnIndex column) =>
            decimal.TryParse(fields[(int)column], out _);


        // Validates the header line against expected columns
        private static bool ValidateHeader(string header)
        {
            var columns = header.Split(_separators, StringSplitOptions.RemoveEmptyEntries);
            return columns.Length == _expectedColumns.Length &&
                   columns.All(c => _expectedColumns.Any(col => string.Equals(col, c, StringComparison.OrdinalIgnoreCase))) &&
                   !columns.Any(c => string.IsNullOrWhiteSpace(c));
        }
    }
}
