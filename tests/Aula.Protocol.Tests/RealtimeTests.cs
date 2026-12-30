using Aula.Protocol;

namespace Aula.Protocol.Tests;

public class RealtimeTests
{
    [Fact]
    public void Realtime_frame_packs_entries_sequentially()
    {
        var f = Commands.RealtimeFrame(new Dictionary<int, (byte, byte, byte)> { [50] = (1, 2, 3), [7] = (4, 5, 6) });
        Assert.Equal(512, f.Length);
        Assert.Equal("07040506" + "32010203" + "00000000", FakeTransport.Hex(f, 12));
    }

    [Fact]
    public void Realtime_sequence_is_0420_eight_slices_then_0402()
    {
        var t = new FakeTransport();
        new AulaKeyboard(t, sleep: _ => { }).SendRealtimeFrame(new Dictionary<int, (byte, byte, byte)> { [1] = (9, 9, 9) });
        var summary = string.Join(" ", t.Log.Select(e => $"{e.Kind}:{FakeTransport.Hex(e.Data, 2)}"));
        Assert.Equal("set:0420 get:0420 set:0109 " + string.Join(" ", Enumerable.Repeat("set:0000", 7)) + " set:0402 get:0402", summary);
        Assert.Equal(8, t.Log[0].Data[8]);
    }

    [Theory]
    [InlineData(0)] // 04 20
    [InlineData(1)] // first slice
    [InlineData(5)] // a later slice
    [InlineData(9)] // 04 02
    public void Realtime_resends_a_rejected_report(int report)
    {
        var colors = new Dictionary<int, (byte, byte, byte)> { [1] = (9, 9, 9) };
        var clean = new FakeTransport();
        new AulaKeyboard(clean, sleep: _ => { }).SendRealtimeFrame(colors);
        var flaky = new FakeTransport { RejectFrom = report, Rejections = 2 };
        new AulaKeyboard(flaky, sleep: _ => { }).SendRealtimeFrame(colors);
        Assert.Equal(clean.Log.Select(e => e.Kind + FakeTransport.Hex(e.Data, 64)), flaky.Log.Select(e => e.Kind + FakeTransport.Hex(e.Data, 64)));
    }

    [Fact]
    public void Realtime_gives_up_when_the_keyboard_keeps_rejecting()
    {
        var t = new FakeTransport { Rejections = int.MaxValue };
        Assert.Throws<AulaException>(() => new AulaKeyboard(t, sleep: _ => { }).SendRealtimeFrame(new Dictionary<int, (byte, byte, byte)> { [1] = (9, 9, 9) }));
        Assert.Equal(int.MaxValue - 3, t.Rejections);
    }
}
