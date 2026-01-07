using ParseFile;
using ParseFile.Common;
using ParseFile.CsvProcessor;
using ParseFile.PlainTextFileProcessor.Validators;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<ValidatorFileService>();
builder.Services.AddSingleton<CsvGeneratorService>();
builder.Services.AddSingleton<TextFileReaderService>();
builder.Services.AddSingleton<CsvModelBuilderService>();

builder.Services.AddHostedService<FileWatcherBackgroundService>();

var host = builder.Build();
host.Run();
