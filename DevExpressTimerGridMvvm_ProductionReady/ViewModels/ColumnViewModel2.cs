using DevExpress.Xpf.Grid;
using DevExpress.XtraGrid;

namespace DevExpressTimerGridMvvm.ViewModels;

public enum SortRole
{
    None,
    Timestamp,
    ListIdInternal,
    TicketId,
    TimerDisplay,
    GroupAwareTimer
}

public sealed class ColumnViewModel2
{
    public required string FieldName { get; init; }
    public required string Header { get; init; }
    public SortRole SortRole { get; init; } = SortRole.None;
    public bool IsVisible { get; init; } = true;
    public int? GroupIndex { get; init; }
    public ColumnSortMode SortMode { get; init; } = ColumnSortMode.Default;
    public bool IsGroupAwareTimerSummaryColumn { get; init; }
}
