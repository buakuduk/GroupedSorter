using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace DevExpressTimerGridMvvm.Infrastructure;

public sealed class BulkObservableCollection<T> : ObservableCollection<T>
{
    private bool _suppress;

    public void AddRange(IEnumerable<T> items)
    {
        var list = items.ToList();
        if (list.Count == 0) return;

        CheckReentrancy();
        _suppress = true;
        foreach (var item in list) Items.Add(item);
        _suppress = false;
        RaiseReset();
    }

    public void RemoveRange(IEnumerable<T> items)
    {
        var list = items.ToList();
        if (list.Count == 0) return;

        CheckReentrancy();
        _suppress = true;
        foreach (var item in list) Items.Remove(item);
        _suppress = false;
        RaiseReset();
    }

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        if (!_suppress) base.OnCollectionChanged(e);
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (!_suppress) base.OnPropertyChanged(e);
    }

    private void RaiseReset()
    {
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
