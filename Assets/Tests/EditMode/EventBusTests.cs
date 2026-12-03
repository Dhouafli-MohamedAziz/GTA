using NUnit.Framework;
using Tunisia.Core;

public class EventBusTests
{
    struct Ping : IGameEvent { public int Value; }

    [SetUp]
    public void Setup() { EventBus.Clear(); }

    [Test]
    public void Publish_CallsSubscriberOnce()
    {
        int calls = 0, last = 0;
        System.Action<Ping> h = e => { calls++; last = e.Value; };
        EventBus.Subscribe(h);
        EventBus.Publish(new Ping { Value = 7 });
        Assert.AreEqual(1, calls);
        Assert.AreEqual(7, last);
    }

    [Test]
    public void Unsubscribe_StopsCalls()
    {
        int calls = 0;
        System.Action<Ping> h = e => calls++;
        EventBus.Subscribe(h);
        EventBus.Unsubscribe(h);
        EventBus.Publish(new Ping());
        Assert.AreEqual(0, calls);
    }

    [Test]
    public void Publish_WithNoSubscribers_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => EventBus.Publish(new Ping()));
    }

    [Test]
    public void Unsubscribe_InsideHandler_IsSafe()
    {
        int calls = 0;
        System.Action<Ping> h = null;
        h = e => { calls++; EventBus.Unsubscribe(h); };
        EventBus.Subscribe(h);
        EventBus.Publish(new Ping());
        EventBus.Publish(new Ping());
        Assert.AreEqual(1, calls);
    }
}
