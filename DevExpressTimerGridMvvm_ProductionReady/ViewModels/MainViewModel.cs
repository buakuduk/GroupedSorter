using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using DevExpress.Data;
using DevExpress.Xpf.Grid;
using DevExpress.XtraGrid;
using DevExpressTimerGridMvvm.Infrastructure;
using DevExpressTimerGridMvvm.Models;
using DevExpressTimerGridMvvm.Services;

namespace DevExpressTimerGridMvvm.ViewModels;

public sealed class MainViewModel : NotifyBase
{
    private readonly ExternalTimerSimulator _timerSimulator;
    private RowGroupItem? _selectedRow;
    private bool _isGridUpdateLocked;
    private int _refreshToken;

    public MainViewModel()
    {
        GroupSortKeyEngine = new GroupSortKeyEngine(() => Rows);
        _timerSimulator = new ExternalTimerSimulator(() => Rows);

        PauseTimersCommand = new RelayCommand(() => _timerSimulator.Pause());
        ResumeTimersCommand = new RelayCommand(() => _timerSimulator.Resume());
        AddOneRowCommand = new RelayCommand(AddOneRow);
        AddOneHundredRowsCommand = new RelayCommand(AddOneHundredRows);
        RemoveSelectedRowCommand = new RelayCommand(RemoveSelectedRow);
        RefreshTimerSortSnapshotCommand = new RelayCommand(RefreshTimerSortSnapshot);

        BuildColumnDefinitions();
        LoadRows();
        _timerSimulator.Start();
    }

    public BulkObservableCollection<RowGroupItem> Rows { get; } = new();
    public ObservableCollection<ColumnViewModel2> Columns { get; } = new();
    public GroupSortKeyEngine GroupSortKeyEngine { get; }

    public ICommand PauseTimersCommand { get; }
    public ICommand ResumeTimersCommand { get; }
    public ICommand AddOneRowCommand { get; }
    public ICommand AddOneHundredRowsCommand { get; }
    public ICommand RemoveSelectedRowCommand { get; }
    public ICommand RefreshTimerSortSnapshotCommand { get; }

    public RowGroupItem? SelectedRow
    {
        get => _selectedRow;
        set
        {
            if (ReferenceEquals(_selectedRow, value)) return;
            _selectedRow = value;
            OnPropertyChanged();
        }
    }

    public bool IsGridUpdateLocked
    {
        get => _isGridUpdateLocked;
        private set
        {
            if (_isGridUpdateLocked == value) return;
            _isGridUpdateLocked = value;
            OnPropertyChanged();
        }
    }

    public int RefreshToken
    {
        get => _refreshToken;
        private set
        {
            if (_refreshToken == value) return;
            _refreshToken = value;
            OnPropertyChanged();
        }
    }

    private void BuildColumnDefinitions()
    {
        Columns.Add(new ColumnViewModel2 { FieldName = nameof(RowGroupItem.Timestamp), Header = "Timestamp", SortRole = SortRole.Timestamp });
        Columns.Add(new ColumnViewModel2 { FieldName = nameof(RowGroupItem.ListIdInternal), Header = "List ID / Group ID", SortRole = SortRole.ListIdInternal, GroupIndex = 0 });
        Columns.Add(new ColumnViewModel2 { FieldName = nameof(RowGroupItem.TicketId), Header = "Ticket ID", SortRole = SortRole.TicketId });
        Columns.Add(new ColumnViewModel2 { FieldName = nameof(RowGroupItem.TimeLeft), Header = "Time To Expire", SortRole = SortRole.TimerDisplay, SortMode = ColumnSortMode.Custom });
        Columns.Add(new ColumnViewModel2 { FieldName = nameof(RowGroupItem.GroupAwareTimerSortKey), Header = "Hidden Group Timer Sort Key", SortRole = SortRole.GroupAwareTimer, SortMode = ColumnSortMode.Custom, IsVisible = false, IsGroupAwareTimerSummaryColumn = true });
    }

    private void LoadRows()
    {
        using (BeginGridBatch())
        {
            var rows = new[]
            {
                new RowGroupItem(new DateTime(2026, 5, 12, 9, 0, 0), "LIST-A", "TCK-1001", 620),
                new RowGroupItem(new DateTime(2026, 5, 12, 9, 2, 0), "LIST-B", "TCK-1002", 220),
                new RowGroupItem(new DateTime(2026, 5, 12, 9, 4, 0), "LIST-C", "TCK-1003", 760),
                new RowGroupItem(new DateTime(2026, 5, 12, 9, 6, 0), "LIST-B", "TCK-1004", 940),
                new RowGroupItem(new DateTime(2026, 5, 12, 9, 8, 0), "LIST-D", "TCK-1005", 460),
                new RowGroupItem(new DateTime(2026, 5, 12, 9, 10, 0), "LIST-D", "TCK-1006", 120)
            };

            Rows.AddRange(rows);
            GroupSortKeyEngine.SetTimerSortOrder(ColumnSortOrder.Ascending);
            RefreshToken++;
        }

        SelectedRow = Rows.FirstOrDefault();
    }

    private void AddOneRow()
    {
        using (BeginGridBatch())
        {
            var row = CreateRow(Rows.Count, SelectedRow?.ListIdInternal ?? "LIST-A");
            Rows.Add(row);
            GroupSortKeyEngine.MarkListDirty(row.ListIdInternal);
            GroupSortKeyEngine.FlushDirtyGroups();
            SelectedRow = row;
            RefreshToken++;
        }
    }

    private void AddOneHundredRows()
    {
        using (BeginGridBatch())
        {
            var targetListId = SelectedRow?.ListIdInternal ?? "LIST-A";
            var start = Rows.Count;

            var newRows = Enumerable.Range(0, 100)
                .Select(i => CreateRow(start + i, targetListId))
                .ToList();

            Rows.AddRange(newRows);
            GroupSortKeyEngine.MarkListDirty(targetListId);
            GroupSortKeyEngine.FlushDirtyGroups();

            SelectedRow = newRows.LastOrDefault();
            RefreshToken++;
        }
    }

    private void RemoveSelectedRow()
    {
        if (SelectedRow is null) return;

        using (BeginGridBatch())
        {
            var oldListId = SelectedRow.ListIdInternal;
            var oldIndex = Rows.IndexOf(SelectedRow);

            Rows.Remove(SelectedRow);
            GroupSortKeyEngine.MarkListDirty(oldListId);
            GroupSortKeyEngine.FlushDirtyGroups();

            SelectedRow = Rows.Count == 0 ? null : Rows[Math.Clamp(oldIndex, 0, Rows.Count - 1)];
            RefreshToken++;
        }
    }

    private void RefreshTimerSortSnapshot()
    {
        using (BeginGridBatch())
        {
            GroupSortKeyEngine.MarkAllDirty();
            GroupSortKeyEngine.FlushDirtyGroups();
            RefreshToken++;
        }
    }

    private static RowGroupItem CreateRow(int seed, string listId)
    {
        var seconds = 60 + (seed * 137 % 941);
        return new RowGroupItem(
            new DateTime(2026, 5, 12, 10, 0, 0).AddSeconds(seed),
            listId,
            $"TCK-{seed + 1001}",
            seconds);
    }

    private IDisposable BeginGridBatch() => new GridBatchScope(this);

    private sealed class GridBatchScope : IDisposable
    {
        private readonly MainViewModel _owner;
        public GridBatchScope(MainViewModel owner)
        {
            _owner = owner;
            _owner.IsGridUpdateLocked = true;
        }

        public void Dispose()
        {
            _owner.IsGridUpdateLocked = false;
        }
    }
}
