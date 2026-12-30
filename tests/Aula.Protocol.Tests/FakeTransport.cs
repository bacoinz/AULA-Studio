using Aula.Protocol;

namespace Aula.Protocol.Tests;

/// <summary>Records every report and page; acknowledges pages unless told to stop.</summary>
internal sealed class FakeTransport : IAulaTransport
{
    public List<(string Kind, byte[] Data)> Log { get; } = [];
    public int? StopAckingAtPage { get; init; }
    private int _pages;

    /// <summary>Rejects this many reports in a row, starting with report number <see cref="RejectFrom"/> (0-based).</summary>
    public int Rejections { get; set; }
    public int RejectFrom { get; init; }
    private int _sets;

    public void SetFeature(ReadOnlySpan<byte> report)
    {
        if (_sets >= RejectFrom && Rejections > 0)
        {
            Rejections--;
            throw new AulaException("Feature report rejected.");
        }
        _sets++;
        Log.Add(("set", report.ToArray()));
    }

    public byte[] GetFeature(ReadOnlySpan<byte> request)
    {
        Log.Add(("get", request.ToArray()));
        var reply = request.ToArray();
        reply[3] = 0x01;
        return reply;
    }

    public byte[]? WriteLcdPage(ReadOnlySpan<byte> page, TimeSpan ackTimeout)
    {
        Log.Add(("page", page.ToArray()));
        return _pages++ == StopAckingAtPage ? null : [0x01, 0x5A, 0x02, 0x00];
    }

    public void Dispose() { }

    public static string Hex(byte[] data, int count) => Convert.ToHexString(data, 0, count);
}
