using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

namespace CodeToClarity.SpanMemory.Benchmarks;

[MemoryDiagnoser]
[ShortRunJob]
public class WebhookParsingBenchmark
{
    private const string Payload = "TXN_98418293,MERCHANT_8812,USD,1729420800,4892.50";
    private byte[] _utf8Payload = [];

    [GlobalSetup]
    public void Setup()
    {
        _utf8Payload = Encoding.UTF8.GetBytes(Payload);
    }

    [Benchmark(Baseline = true)]
    public PaymentRecord ParseWithStandardStringSplit()
    {
        return CodeToClarityLegacyParser.Parse(Payload);
    }

    [Benchmark]
    public bool ParseWithReadOnlySpanSplit()
    {
        return CodeToClarityZeroAllocParser.TryParsePayment(Payload.AsSpan(), out _);
    }

    [Benchmark]
    public bool ParseWithUtf8ParserZeroAlloc()
    {
        return Utf8WebhookParser.TryParsePayment(_utf8Payload, out _);
    }
}
