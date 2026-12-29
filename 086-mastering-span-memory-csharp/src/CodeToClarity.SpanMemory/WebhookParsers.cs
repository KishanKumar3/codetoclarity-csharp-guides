using System.Buffers.Text;
using System.Globalization;

namespace CodeToClarity.SpanMemory;

public sealed record PaymentRecord(
    string TransactionId,
    string MerchantId,
    string Currency,
    long Timestamp,
    decimal Amount);

public readonly ref struct FastPaymentRecord
{
    public readonly ReadOnlySpan<char> TransactionId;
    public readonly ReadOnlySpan<char> MerchantId;
    public readonly ReadOnlySpan<char> Currency;
    public readonly long Timestamp;
    public readonly decimal Amount;

    public FastPaymentRecord(
        ReadOnlySpan<char> transactionId,
        ReadOnlySpan<char> merchantId,
        ReadOnlySpan<char> currency,
        long timestamp,
        decimal amount)
    {
        TransactionId = transactionId;
        MerchantId = merchantId;
        Currency = currency;
        Timestamp = timestamp;
        Amount = amount;
    }
}

public readonly ref struct Utf8PaymentRecord
{
    public readonly ReadOnlySpan<byte> TransactionId;
    public readonly ReadOnlySpan<byte> MerchantId;
    public readonly ReadOnlySpan<byte> Currency;
    public readonly long Timestamp;
    public readonly decimal Amount;

    public Utf8PaymentRecord(
        ReadOnlySpan<byte> transactionId,
        ReadOnlySpan<byte> merchantId,
        ReadOnlySpan<byte> currency,
        long timestamp,
        decimal amount)
    {
        TransactionId = transactionId;
        MerchantId = merchantId;
        Currency = currency;
        Timestamp = timestamp;
        Amount = amount;
    }
}

public static class CodeToClarityLegacyParser
{
    public static PaymentRecord Parse(string payload)
    {
        string[] parts = payload.Split(',');
        if (parts.Length != 5)
        {
            throw new FormatException("Invalid payment payload format.");
        }

        string transactionId = parts[0];
        string merchantId = parts[1];
        string currency = parts[2];
        long timestamp = long.Parse(parts[3], CultureInfo.InvariantCulture);
        decimal amount = decimal.Parse(parts[4], CultureInfo.InvariantCulture);

        return new PaymentRecord(transactionId, merchantId, currency, timestamp, amount);
    }
}

public static class CodeToClarityZeroAllocParser
{
    public static bool TryParsePayment(ReadOnlySpan<char> payload, out FastPaymentRecord record)
    {
        record = default;
        MemoryExtensions.SpanSplitEnumerator<char> enumerator = payload.EnumerateSplits(',');

        if (!enumerator.MoveNext()) return false;
        ReadOnlySpan<char> txnId = payload[enumerator.Current];

        if (!enumerator.MoveNext()) return false;
        ReadOnlySpan<char> merchantId = payload[enumerator.Current];

        if (!enumerator.MoveNext()) return false;
        ReadOnlySpan<char> currency = payload[enumerator.Current];

        if (!enumerator.MoveNext()) return false;
        ReadOnlySpan<char> timestampSpan = payload[enumerator.Current];
        if (!long.TryParse(timestampSpan, NumberStyles.Integer, CultureInfo.InvariantCulture, out long timestamp))
        {
            return false;
        }

        if (!enumerator.MoveNext()) return false;
        ReadOnlySpan<char> amountSpan = payload[enumerator.Current];
        if (!decimal.TryParse(amountSpan, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
        {
            return false;
        }

        if (enumerator.MoveNext()) return false;

        record = new FastPaymentRecord(txnId, merchantId, currency, timestamp, amount);
        return true;
    }
}

public static class Utf8WebhookParser
{
    public static bool TryParsePayment(ReadOnlySpan<byte> utf8Payload, out Utf8PaymentRecord record)
    {
        record = default;

        if (!TryNextToken(ref utf8Payload, out ReadOnlySpan<byte> txnId)) return false;
        if (!TryNextToken(ref utf8Payload, out ReadOnlySpan<byte> merchantId)) return false;
        if (!TryNextToken(ref utf8Payload, out ReadOnlySpan<byte> currency)) return false;
        if (!TryNextToken(ref utf8Payload, out ReadOnlySpan<byte> timestampBytes)) return false;

        if (utf8Payload.Contains((byte)',')) return false;

        if (!Utf8Parser.TryParse(timestampBytes, out long timestamp, out int tsConsumed) ||
            tsConsumed != timestampBytes.Length)
        {
            return false;
        }

        if (!Utf8Parser.TryParse(utf8Payload, out decimal amount, out int amtConsumed) ||
            amtConsumed != utf8Payload.Length)
        {
            return false;
        }

        record = new Utf8PaymentRecord(txnId, merchantId, currency, timestamp, amount);
        return true;
    }

    private static bool TryNextToken(ref ReadOnlySpan<byte> remaining, out ReadOnlySpan<byte> token)
    {
        int commaIndex = remaining.IndexOf((byte)',');
        if (commaIndex <= 0)
        {
            token = default;
            return false;
        }

        token = remaining.Slice(0, commaIndex);
        remaining = remaining.Slice(commaIndex + 1);
        return true;
    }
}
