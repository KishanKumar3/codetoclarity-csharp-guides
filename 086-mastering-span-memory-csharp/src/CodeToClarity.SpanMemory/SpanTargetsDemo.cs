using System.Runtime.InteropServices;

namespace CodeToClarity.SpanMemory;

public readonly record struct TargetVerificationResult(
    byte StackFirstByte,
    int HeapSliceSum,
    byte NativeLastByte);

public static class SpanTargetsDemo
{
    public static byte MutateSliceInPlace(byte[] rawBuffer, int offset, int length, byte marker)
    {
        Span<byte> fullSpan = rawBuffer.AsSpan();
        Span<byte> slice = fullSpan.Slice(offset, length);
        slice[0] = marker;
        return rawBuffer[offset];
    }

    public static TargetVerificationResult ExerciseAllThreeMemoryTargets()
    {
        // 1. Execution stack frame
        Span<byte> stackBuffer = stackalloc byte[64];
        stackBuffer[0] = 42;

        // 2. Managed GC heap array interior slice
        int[] heapArray = [10, 20, 30, 40, 50];
        Span<int> heapSpan = heapArray.AsSpan(1, 3);
        int sliceSum = 0;
        foreach (int value in heapSpan)
        {
            sliceSum += value;
        }

        // 3. Native unmanaged heap allocation via safe Span<T> view
        const int nativeByteCount = 128;
        IntPtr nativeMemory = Marshal.AllocHGlobal(nativeByteCount);
        byte nativeLastByte;
        try
        {
            unsafe
            {
                Span<byte> nativeSpan = new(nativeMemory.ToPointer(), nativeByteCount);
                nativeSpan.Fill(0xAA);
                nativeLastByte = nativeSpan[^1];
            }
        }
        finally
        {
            Marshal.FreeHGlobal(nativeMemory);
        }

        return new TargetVerificationResult(stackBuffer[0], sliceSum, nativeLastByte);
    }
}
