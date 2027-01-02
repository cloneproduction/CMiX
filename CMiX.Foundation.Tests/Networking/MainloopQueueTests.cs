using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Peers;
using Xunit;

namespace CMiX.Foundation.Tests.Networking;

public class MainloopQueueTests
{
    [Fact]
    public async Task Post_ThenDrain_RunsTheActionsInOrderOnTheDrainingThread()
    {
        var queue = new MainloopQueue();
        var order = new List<int>();
        var threads = new List<int>();

        await Task.Run(() =>
        {
            for (var i = 1; i <= 3; i++)
            {
                var index = i;
                queue.Post(() =>
                {
                    order.Add(index);
                    threads.Add(Environment.CurrentManagedThreadId);
                });
            }
        });

        Assert.Empty(order);

        var ran = queue.Drain();

        Assert.Equal(3, ran);
        Assert.Equal(new[] { 1, 2, 3 }, order);
        Assert.All(threads, id => Assert.Equal(Environment.CurrentManagedThreadId, id));
    }

    [Fact]
    public void Drain_WhileActionsAreQueued_RunsOnlyTheEarlierOnes()
    {
        var queue = new MainloopQueue();
        var secondRan = false;
        queue.Post(() => queue.Post(() => secondRan = true));

        Assert.Equal(1, queue.Drain());
        Assert.False(secondRan);
        Assert.Equal(1, queue.Count);

        Assert.Equal(1, queue.Drain());
        Assert.True(secondRan);
    }

    [Fact]
    public void Drain_OfAnActionThatThrows_RunsTheNextOne()
    {
        var queue = new MainloopQueue();
        var thirdRan = false;
        queue.Post(() => { });
        queue.Post(() => throw new InvalidOperationException("test"));
        queue.Post(() => thirdRan = true);

        Assert.Equal(3, queue.Drain());
        Assert.True(thirdRan);
    }

    [Fact]
    public void Drain_EachTime_CountsOneFrame()
    {
        var time = new FakeTimeProvider();
        var frames = new FrameTimes(time);
        var queue = new MainloopQueue(frames);
        queue.Drain();

        // An empty queue, an action that throws, and two actions.
        queue.Drain();
        queue.Post(() => throw new InvalidOperationException("test"));
        queue.Drain();
        queue.Post(() => { });
        queue.Post(() => { });
        queue.Drain();

        time.Now += time.TimestampFrequency;
        Assert.Equal(3, frames.Read().FramesPerSecond);
    }

    [Fact]
    public void Drain_OfASlowAction_CountsTheFrameFirst()
    {
        var time = new FakeTimeProvider();
        var frames = new FrameTimes(time);
        var queue = new MainloopQueue(frames);
        queue.Drain();
        queue.Post(() => time.Now += time.TimestampFrequency);

        queue.Drain();

        // The frame ended before the action moved the clock.
        Assert.Equal(new FrameNumbers(1, 0), frames.Read());
    }

    [Fact]
    public void Post_AfterClose_RunsAtOnce()
    {
        var queue = new MainloopQueue();
        var firstRan = false;
        var secondRan = false;
        queue.Post(() => firstRan = true);

        queue.Close();

        Assert.True(firstRan);

        queue.Post(() => secondRan = true);

        Assert.True(secondRan);
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void Post_WithNull_DoesNothing()
    {
        var queue = new MainloopQueue();

        queue.Post(null);

        Assert.Equal(0, queue.Count);
        Assert.Equal(0, queue.Drain());
    }
}
