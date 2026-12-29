using System.Buffers.Binary;

namespace CodeToClarity.SpanMemory;

public readonly record struct PipelineFrameResult(
    bool IsValid,
    byte Version,
    int DeclaredBodyLength,
    int ActualBodyLength);

public sealed class AsyncPayloadPipeline
{
    public async Task<PipelineFrameResult> ProcessTransactionStreamAsync(
        Stream networkStream,
        Memory<byte> memoryBuffer,
        CancellationToken cancellationToken)
    {
        // Memory<byte> survives suspension across await whereas Span<byte> raises CS4013
        int bytesRead = await networkStream.ReadAsync(memoryBuffer, cancellationToken);
        if (bytesRead == 0)
        {
            return new PipelineFrameResult(false, 0, 0, 0);
        }

        Memory<byte> validMemory = memoryBuffer.Slice(0, bytesRead);
        PipelineFrameResult parsed = ParsePayloadSynchronously(validMemory.Span);

        await RecordCompletionAsync(validMemory, cancellationToken);
        return parsed;
    }

    private static PipelineFrameResult ParsePayloadSynchronously(ReadOnlySpan<byte> payloadSpan)
    {
        if (payloadSpan.Length < 5)
        {
            return new PipelineFrameResult(false, 0, 0, 0);
        }

        byte version = payloadSpan[0];
        int declaredLength = BinaryPrimitives.ReadInt32LittleEndian(payloadSpan.Slice(1, 4));
        ReadOnlySpan<byte> body = payloadSpan.Slice(5);

        bool isValid = version == 1 && body.Length == declaredLength;
        return new PipelineFrameResult(isValid, version, declaredLength, body.Length);
    }

    private static Task RecordCompletionAsync(ReadOnlyMemory<byte> memory, CancellationToken ct)
    {
        _ = memory.Length;
        return ct.IsCancellationRequested ? Task.FromCanceled(ct) : Task.CompletedTask;
    }
}
