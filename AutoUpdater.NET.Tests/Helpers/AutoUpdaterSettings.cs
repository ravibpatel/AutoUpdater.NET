using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Xunit.Sdk;
using Xunit.v3;

// AutoUpdater runs one check at a time and keeps its obsolete settings in static fields, so tests that start a check
// can't run at the same time.
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace AutoUpdaterDotNET.Tests;

/// <summary>
///     Saves the static fields of AutoUpdater and AutoUpdaterBuilder and puts them back when disposed. Its Builder
///     reports to this object instead of opening a dialog.
/// </summary>
internal sealed class AutoUpdaterSettings : IDisposable
{
    // Constants and readonly fields can't be set, and no test changes them.
    private static readonly FieldInfo[] Fields =
    [
        .. typeof(AutoUpdater)
            .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Concat(typeof(AutoUpdaterBuilder)
                .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(field => !field.IsLiteral && !field.IsInitOnly)
    ];

    private readonly ManualResetEventSlim _reported = new();
    private readonly object[] _savedValues;
    private UpdateInfoEventArgs _report;

    public AutoUpdaterSettings()
    {
        _savedValues = Fields.Select(field => field.GetValue(null)).ToArray();

        Builder = AutoUpdater.Create(null)
            .WithStorage(Storage)
            .OnCheckForUpdate(Report);
    }

    public AutoUpdaterBuilder Builder { get; }

    public FakeStorage Storage { get; } = new();

    public void Dispose()
    {
        for (var index = 0; index < Fields.Length; index++)
        {
            Fields[index].SetValue(null, _savedValues[index]);
        }
    }

    /// <summary>
    ///     Checks the AppCast file at the URL, and returns what AutoUpdater reported, or null if it reported nothing.
    /// </summary>
    public UpdateInfoEventArgs Check(string appCastUrl)
    {
        Builder.AppCastUrl = appCastUrl;
        Builder.Start(typeof(AutoUpdaterSettings).Assembly);
        return _report;
    }

    /// <summary>
    ///     Checks update information that an OnParseUpdateInfo handler gives, so nothing is downloaded.
    /// </summary>
    public UpdateInfoEventArgs Check(UpdateInfoEventArgs updateInfo)
    {
        Builder.OnParseUpdateInfo(args => args.UpdateInfo = updateInfo);
        return Check((string) null);
    }

    /// <summary>
    ///     Checks update information like Check, but on a background thread through StartAsync, and returns what
    ///     AutoUpdater reported by the time the task completes.
    /// </summary>
    public async Task<UpdateInfoEventArgs> CheckAsync(UpdateInfoEventArgs updateInfo)
    {
        Builder.OnParseUpdateInfo(args => args.UpdateInfo = updateInfo);
        await Builder.StartAsync(typeof(AutoUpdaterSettings).Assembly);
        return _report;
    }

    /// <summary>
    ///     Keeps a report for Check and WaitForReport. Builder reports here, and a test of the obsolete API can add this
    ///     to AutoUpdater.CheckForUpdateEvent.
    /// </summary>
    public void Report(UpdateInfoEventArgs args)
    {
        _report = args;
        _reported.Set();
    }

    /// <summary>
    ///     Waits for a report from another thread, such as an asynchronous check or a reminder, and returns null if
    ///     none arrives within 10 seconds.
    /// </summary>
    public UpdateInfoEventArgs WaitForReport()
    {
        return _reported.Wait(TimeSpan.FromSeconds(10)) ? _report : null;
    }
}