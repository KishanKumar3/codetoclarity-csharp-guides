using System.Buffers;

namespace CodeToClarity.SpanMemory;

public sealed class PooledStreamReceiver
{
    private const int DefaultBufferSize = 16_384;

    public async Task<int> ReceiveAndComputeChecksumAsync(
        Stream networkStream,
        bool clearSensitiveBuffer,
        CancellationToken cancellationToken)
    {
        byte[]? rentedArray = ArrayPool<byte>.Shared.Rent(DefaultBufferSize);

        try
        {
            Memory<byte> memory = rentedArray.AsMemory(0, DefaultBufferSize);
            int bytesRead = await networkStream.ReadAsync(memory, cancellationToken);
            if (bytesRead == 0)
            {
                return 0;
            }

            Memory<byte> payloadMemory = memory.Slice(0, bytesRead);
            return ComputeChecksum(payloadMemory.Span);
        }
        finally
        {
            if (rentedArray is not null)
            {
                ArrayPool<byte>.Shared.Return(rentedArray, clearArray: clearSensitiveBuffer);
                rentedArray = null;
            }
        }
    }

    private static int ComputeChecksum(ReadOnlySpan<byte> data)
    {
        int sum = 0;
        foreach (byte b in data)
        {
            sum += b;
        }

        return sum;
    }
}

public sealed class OwnedMemoryBufferManager : IDisposable
{
    private IMemoryOwner<byte>? _owner;

    public Memory<byte> Buffer { get; private set; }

    public bool IsDisposed => _owner is null;

    public void AllocateBuffer(int minimumSize)
    {
        _owner?.Dispose();
        _owner = MemoryPool<byte>.Shared.Rent(minimumSize);
        Buffer = _owner.Memory;
    }

    public void Dispose()
    {
        // Null the owner immediately so repeat Dispose calls cannot double-return pooled memory
        _owner?.Dispose();
        _owner = null;
        Buffer = default;
    }
}
