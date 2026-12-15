using System;
using System.Collections.Concurrent;

namespace AutoUpdaterDotNET.IntegrationTests.Helpers;

/// <summary>
///     Keeps every progress report of a download. Unlike Progress&lt;T&gt;, it records each report as it's made.
/// </summary>
internal sealed class ProgressRecorder : IProgress<(long BytesReceived, long TotalBytes)>
{
    public ConcurrentQueue<(long BytesReceived, long TotalBytes)> Reports { get; } = new();

    public void Report((long BytesReceived, long TotalBytes) value)
    {
        Reports.Enqueue(value);
    }
}