using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;
using CodeToClarity.SpanMemory.Benchmarks;

var config = ManualConfig.CreateEmpty()
    .WithOptions(ConfigOptions.DisableOptimizationsValidator)
    .AddLogger(NullLogger.Instance)
    .AddJob(Job.ShortRun)
    .AddDiagnoser(MemoryDiagnoser.Default)
    .AddColumnProvider(DefaultColumnProviders.Instance);

var summary = BenchmarkRunner.Run<WebhookParsingBenchmark>(config);

if (args.Contains("--summary"))
{
    Console.WriteLine();
}

MarkdownExporter.Console.ExportToLog(summary, ConsoleLogger.Default);
