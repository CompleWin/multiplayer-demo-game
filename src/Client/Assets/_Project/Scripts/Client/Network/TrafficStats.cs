public sealed class TrafficStats
{
    public int LastMoveBytes { get; private set; }
    public int LastStateBytes { get; private set; }
    public long TotalSentBytes { get; private set; }
    public long TotalReceivedBytes { get; private set; }

    internal void RecordSent(string type, int bytes)
    {
        TotalSentBytes += bytes;
        if (type == "move")
        {
            LastMoveBytes = bytes;
        }
    }

    internal void RecordReceived(string type, int bytes)
    {
        TotalReceivedBytes += bytes;
        if (type == "state")
        {
            LastStateBytes = bytes;
        }
    }
}
