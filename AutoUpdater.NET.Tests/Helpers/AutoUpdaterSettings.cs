using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using Xunit.Sdk;
using Xunit.v3;

// AutoUpdater keeps its settings in static fields, so tests that change them can't run at the same time.
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace AutoUpdaterDotNET.Tests;

/// <summary>
///     Saves AutoUpdater's static settings and puts them back when disposed. Until then, AutoUpdater checks
///     synchronously and reports to this object instead of opening a dialog.
/// </summary>
internal sealed class AutoUpdaterSettings : IDisposable
{
    // Constants and readonly fields can't be set, and no test changes them.
    private static readonly FieldInfo[] Fields =
    [
        .. typeof(AutoUpdater)
            .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(field => !field.IsLiteral && !field.IsInitOnly)
    ];

    private readonly ManualResetEventSlim _reported = new();
    private readonly object[] _savedValues;
    private UpdateInfoEventArgs _report;

    public AutoUpdaterSettings()
    {
        _savedValues = Fields.Select(field => field.GetValue(null)).ToArray();

        AutoUpdater.Synchronous = true;
        AutoUpdater.PersistenceProvider = PersistenceProvider;
        AutoUpdater.CheckForUpdateEvent += args =>
        {
            _report = args;
            _reported.Set();
        };
    }

    public FakePersistenceProvider PersistenceProvider { get; } = new();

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
        AutoUpdater.Start(appCastUrl, typeof(AutoUpdaterSettings).Assembly);
        return _report;
    }

    /// <summary>
    ///     Checks update information that a ParseUpdateInfoEvent handler gives, so nothing is downloaded.
    /// </summary>
    public UpdateInfoEventArgs Check(UpdateInfoEventArgs updateInfo)
    {
        AutoUpdater.ParseUpdateInfoEvent += args => args.UpdateInfo = updateInfo;
        return Check((string) null);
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