using System.Buffers;
using System.Text;

namespace CodeToClarity.SpanMemory;

public delegate TResult ReadOnlySpanFunc<out TResult>(ReadOnlySpan<byte> utf8Bytes);

public readonly record struct SafeEncodeResult(int ByteCount, bool UsedStackAlloc, byte FirstByte);

public static class SafeStackallocProcessor
{
    public const int MaxStackLimit = 256;

    public static SafeEncodeResult ProcessInputSafely(
        ReadOnlySpan<char> input,
        ReadOnlySpanFunc<byte>? transform = null)
    {
        byte[]? rentedFromPool = null;
        int maxByteCount = Encoding.UTF8.GetMaxByteCount(input.Length);
        bool usedStackAlloc = maxByteCount <= MaxStackLimit;

        Span<byte> destinationBuffer = usedStackAlloc
            ? stackalloc byte[maxByteCount]
            : (rentedFromPool = ArrayPool<byte>.Shared.Rent(maxByteCount));

        try
        {
            int written = Encoding.UTF8.GetBytes(input, destinationBuffer);
            ReadOnlySpan<byte> actualBytes = destinationBuffer.Slice(0, written);
            byte firstByte = actualBytes.Length > 0
                ? (transform is not null ? transform(actualBytes) : actualBytes[0])
                : (byte)0;

            return new SafeEncodeResult(written, usedStackAlloc, firstByte);
        }
        finally
        {
            if (rentedFromPool is not null)
            {
                ArrayPool<byte>.Shared.Return(rentedFromPool);
                rentedFromPool = null;
            }
        }
    }
}

public sealed class ImmutablePayloadView
{
    private readonly byte[] _backingBuffer;

    public ImmutablePayloadView(ReadOnlySpan<byte> source)
    {
        _backingBuffer = source.ToArray();
    }

    public ReadOnlyMemory<byte> AsReadOnlyMemory() => _backingBuffer;

    public ReadOnlySpan<byte> AsReadOnlySpan() => _backingBuffer;
}
