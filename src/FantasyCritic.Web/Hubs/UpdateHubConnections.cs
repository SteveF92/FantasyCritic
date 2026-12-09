namespace FantasyCritic.Web.Hubs;

/// <summary>
/// How many browsers are connected to <see cref="UpdateHub"/> right now, for the admin monitor. The league page connects
/// when it has a draft under way or still to start, so this is how many are watching a draft or could be waiting for one. In this process only.
/// </summary>
public class UpdateHubConnections
{
    private int _count;

    public int Count => Volatile.Read(ref _count);

    public void Connected() => Interlocked.Increment(ref _count);
    public void Disconnected() => Interlocked.Decrement(ref _count);
}
