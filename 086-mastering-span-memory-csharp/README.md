# Companion Code: Mastering Span<T> and Memory<T> in C#

Runnable .NET 9 implementation and benchmarks for [Mastering Span&lt;T&gt; and Memory&lt;T&gt; in C#: Zero-Allocation Architecture](https://www.codetoclarity.in/read/mastering-span-memory-csharp-zero-allocation-architecture).

## Concept-to-File Map

| Article Section | Implementation | Tests |
| :--- | :--- | :--- |
| Anatomy of `Span<T>` & 3 Memory Targets (Stack, Heap, Native) | [`SpanTargetsDemo.cs`](src/CodeToClarity.SpanMemory/SpanTargetsDemo.cs) | `SpanMemoryTests.cs` |
| Async Boundary & `Memory<T>` Lifetime Bridge | [`AsyncPayloadPipeline.cs`](src/CodeToClarity.SpanMemory/AsyncPayloadPipeline.cs) | `SpanMemoryTests.cs` |
| Legacy `string.Split` vs Zero-Alloc `ReadOnlySpan<char>` & `Utf8Parser` | [`WebhookParsers.cs`](src/CodeToClarity.SpanMemory/WebhookParsers.cs) | `SpanMemoryTests.cs` |
| `ArrayPool<T>` & `IMemoryOwner<T>` / `MemoryPool<T>` Recycling | [`BufferPooling.cs`](src/CodeToClarity.SpanMemory/BufferPooling.cs) | `SpanMemoryTests.cs` |
| Bounded `stackalloc` (`<= 256` B) Guard & Read-Only Views | [`SafeStackallocProcessor.cs`](src/CodeToClarity.SpanMemory/SafeStackallocProcessor.cs) | `SpanMemoryTests.cs` |
| BenchmarkDotNet Throughput & Allocation Proof | [`WebhookParsingBenchmark.cs`](src/CodeToClarity.SpanMemory.Benchmarks/WebhookParsingBenchmark.cs) | N/A |

## Prerequisites

- .NET 9.0 SDK or later

## Verify & Run

```bash
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/CodeToClarity.SpanMemory.Benchmarks -c Release -- --summary
```
