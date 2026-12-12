namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// Sending to the recipients of a <see cref="Messenger"/>, and registering and unregistering them where the
/// messenger has no <see cref="SynchronizationContext"/>, as off the UI thread.
/// </summary>
[MemoryDiagnoser]
public class MessengerBenchmarks
{
    private readonly List<object> recipients = [];
    private Messenger messenger = null!;

    [Params(10, 1000)]
    public int RecipientCount { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        SynchronizationContext.SetSynchronizationContext(null);
        messenger = new Messenger();

        for (var i = 0; i < RecipientCount; i++)
        {
            var recipient = new object();
            recipients.Add(recipient);
            messenger.Register<int>(recipient, static _ => { }, keepTargetAlive: true);
        }
    }

    [Benchmark]
    public void Send()
        => messenger.Send(1);

    [Benchmark]
    public void RegisterAndUnRegisterEveryRecipient()
    {
        var other = new Messenger();

        foreach (var recipient in recipients)
        {
            other.Register<string>(recipient, static _ => { }, keepTargetAlive: true);
        }

        foreach (var recipient in recipients)
        {
            other.UnRegister<string>(recipient);
        }
    }
}