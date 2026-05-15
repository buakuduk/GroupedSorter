using System;
using DevExpressTimerGridMvvm.Infrastructure;

namespace DevExpressTimerGridMvvm.Models;

public sealed class RowGroupItem : NotifyBase
{
    private long? _timeLeft;
    private long? _groupAwareTimerSortKey;

    public RowGroupItem(DateTime timestamp, string listId, string ticketId, long? timeLeft)
    {
        Timestamp = timestamp;
        ListIdInternal = listId;
        TicketId = ticketId;
        _timeLeft = timeLeft;
    }

    public DateTime Timestamp { get; }
    public string ListIdInternal { get; }
    public string TicketId { get; }

    public long? TimeLeft
    {
        get => _timeLeft;
        set
        {
            if (_timeLeft == value) return;
            _timeLeft = value;
            OnPropertyChanged();
        }
    }

    public long? GroupAwareTimerSortKey
    {
        get => _groupAwareTimerSortKey;
        set
        {
            if (_groupAwareTimerSortKey == value) return;
            _groupAwareTimerSortKey = value;
            OnPropertyChanged();
        }
    }
}
