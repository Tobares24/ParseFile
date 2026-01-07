using ParseFile.Models;

namespace ParseFile.CsvProcessor
{
    public class CsvModelBuilderService(ILogger<CsvModelBuilderService> logger)
    {
        private readonly ILogger<CsvModelBuilderService> _logger = logger;

        public PolicyCsvParserModel BuildModel(string[] fields)
        {
            try
            {
                _logger.LogInformation("Building CSV model from fields.");

                var model = new PolicyCsvParserModel
                {

                };

                return model;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error building CSV model.");
                throw;
            }
        }
    }
}
