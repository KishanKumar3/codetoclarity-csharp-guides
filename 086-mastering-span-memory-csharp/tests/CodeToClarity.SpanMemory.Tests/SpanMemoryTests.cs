using System.Buffers.Binary;
using System.Text;
using Xunit;

namespace CodeToClarity.SpanMemory.Tests;

public sealed class SpanMemoryTests
{
    private const string SamplePayload = "TXN_98418293,MERCHANT_8812,USD,1729420800,4892.50";

    [Fact]
    public void SliceMutation_UpdatesOriginalBuffer_WithoutCopying()
    {
        byte[] rawBuffer = new byte[1024];

        byte observed = SpanTargetsDemo.MutateSliceInPlace(rawBuffer, 128, 64, 0xFF);

        Assert.Equal(0xFF, observed);
        Assert.Equal(0xFF, rawBuffer[128]);
    }

    [Fact]
    public void ThreeMemoryTargets_StackHeapNative_ExecuteSafely()
    {
        TargetVerificationResult result = SpanTargetsDemo.ExerciseAllThreeMemoryTargets();

        Assert.Equal(42, result.StackFirstByte);
        Assert.Equal(90, result.HeapSliceSum); // 20 + 30 + 40
        Assert.Equal(0xAA, result.NativeLastByte);
    }

    [Fact]
    public async Task AsyncPayloadPipeline_BridgesMemoryToSpanAcrossAwait()
    {
        byte[] frame = new byte[9];
        frame[0] = 1;
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(1, 4), 4);
        frame[5] = 0xDE;
        frame[6] = 0xAD;
        frame[7] = 0xBE;
        frame[8] = 0xEF;

        await using var stream = new MemoryStream(frame);
        byte[] scratch = new byte[64];
        var pipeline = new AsyncPayloadPipeline();

        PipelineFrameResult result = await pipeline.ProcessTransactionStreamAsync(
            stream,
            scratch.AsMemory(),
            CancellationToken.None);

        Assert.True(result.IsValid);
        Assert.Equal(1, result.Version);
        Assert.Equal(4, result.DeclaredBodyLength);
        Assert.Equal(4, result.ActualBodyLength);
    }

    [Fact]
    public void LegacyAndZeroAllocParsers_ProduceIdenticalValues_WithZeroHeapAllocationForSpan()
    {
        PaymentRecord legacy = CodeToClarityLegacyParser.Parse(SamplePayload);

        // Warm up JIT/culture cache before measuring exact per-call allocation
        _ = CodeToClarityZeroAllocParser.TryParsePayment(SamplePayload.AsSpan(), out _);

        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
        bool parsed = CodeToClarityZeroAllocParser.TryParsePayment(SamplePayload.AsSpan(), out FastPaymentRecord fast);
        long allocDelta = GC.GetAllocatedBytesForCurrentThread() - allocBefore;

        Assert.True(parsed);
        Assert.Equal(0, allocDelta);
        Assert.Equal(legacy.TransactionId, fast.TransactionId.ToString());
        Assert.Equal(legacy.MerchantId, fast.MerchantId.ToString());
        Assert.Equal(legacy.Currency, fast.Currency.ToString());
        Assert.Equal(legacy.Timestamp, fast.Timestamp);
        Assert.Equal(legacy.Amount, fast.Amount);
    }

    [Fact]
    public void Utf8WebhookParser_ParsesRawBytes_WithZeroHeapAllocation()
    {
        byte[] utf8 = Encoding.UTF8.GetBytes(SamplePayload);
        _ = Utf8WebhookParser.TryParsePayment(utf8, out _);

        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
        bool parsed = Utf8WebhookParser.TryParsePayment(utf8, out Utf8PaymentRecord record);
        long allocDelta = GC.GetAllocatedBytesForCurrentThread() - allocBefore;

        Assert.True(parsed);
        Assert.Equal(0, allocDelta);
        Assert.Equal("TXN_98418293", Encoding.UTF8.GetString(record.TransactionId));
        Assert.Equal("MERCHANT_8812", Encoding.UTF8.GetString(record.MerchantId));
        Assert.Equal("USD", Encoding.UTF8.GetString(record.Currency));
        Assert.Equal(1729420800L, record.Timestamp);
        Assert.Equal(4892.50m, record.Amount);
    }

    [Fact]
    public void ZeroAllocParsers_RejectMalformedOrOverlongPayloads()
    {
        Assert.False(CodeToClarityZeroAllocParser.TryParsePayment("A,B,C,123".AsSpan(), out _));
        Assert.False(CodeToClarityZeroAllocParser.TryParsePayment("A,B,C,123,45.5,EXTRA".AsSpan(), out _));
        Assert.False(Utf8WebhookParser.TryParsePayment("A,B,C,bad,45.5"u8, out _));
        Assert.False(Utf8WebhookParser.TryParsePayment("A,B,C,123,45.5,EXTRA"u8, out _));
    }

    [Fact]
    public async Task PooledStreamReceiver_And_MemoryPoolOwner_RecycleBuffersSafely()
    {
        byte[] data = [1, 2, 3, 4, 10];
        await using var stream = new MemoryStream(data);
        var receiver = new PooledStreamReceiver();

        int checksum = await receiver.ReceiveAndComputeChecksumAsync(
            stream,
            clearSensitiveBuffer: true,
            CancellationToken.None);

        Assert.Equal(20, checksum);

        using var owner = new OwnedMemoryBufferManager();
        owner.AllocateBuffer(512);
        Assert.False(owner.IsDisposed);
        Assert.True(owner.Buffer.Length >= 512);

        owner.Dispose();
        owner.Dispose();
        Assert.True(owner.IsDisposed);
        Assert.Equal(0, owner.Buffer.Length);
    }

    [Fact]
    public void SafeStackallocProcessor_SwitchesBetweenStackallocAndArrayPoolAtThreshold()
    {
        SafeEncodeResult small = SafeStackallocProcessor.ProcessInputSafely("hello-span".AsSpan());
        string largeInput = new('A', 300);
        SafeEncodeResult large = SafeStackallocProcessor.ProcessInputSafely(largeInput.AsSpan());

        Assert.True(small.UsedStackAlloc);
        Assert.Equal(10, small.ByteCount);
        Assert.Equal((byte)'h', small.FirstByte);

        Assert.False(large.UsedStackAlloc);
        Assert.Equal(300, large.ByteCount);
        Assert.Equal((byte)'A', large.FirstByte);
    }

    [Fact]
    public void ImmutablePayloadView_PreventsExternalMutationOfSourceSpan()
    {
        byte[] source = [10, 20, 30];
        var view = new ImmutablePayloadView(source);

        source[0] = 99;

        Assert.Equal(10, view.AsReadOnlySpan()[0]);
        Assert.Equal(3, view.AsReadOnlyMemory().Length);
    }
}
