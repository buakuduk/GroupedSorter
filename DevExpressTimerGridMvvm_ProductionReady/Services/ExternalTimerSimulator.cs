using System;
using System.Collections.Generic;
using System.Windows.Threading;
using DevExpressTimerGridMvvm.Models;

namespace DevExpressTimerGridMvvm.Services;

public sealed class ExternalTimerSimulator
{
    private readonly DispatcherTimer _timer;
    private readonly Func<IEnumerable<RowGroupItem>> _rowsProvider;

    public ExternalTimerSimulator(Func<IEnumerable<RowGroupItem>> rowsProvider)
    {
        _rowsProvider = rowsProvider;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            foreach (var row in _rowsProvider())
            {
                if (row.TimeLeft is null or <= 0) continue;
                row.TimeLeft -= 1;
            }
        };
    }

    public void Start() => _timer.Start();
    public void Pause() => _timer.Stop();
    public void Resume() => _timer.Start();
}
