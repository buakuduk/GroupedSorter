using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.Data;
using DevExpress.Xpf.Grid;
using DevExpressTimerGridMvvm.Models;

namespace DevExpressTimerGridMvvm.Services;

public sealed class GroupSortKeyEngine
{
    private readonly Func<IEnumerable<RowGroupItem>> _rowsProvider;
    private readonly HashSet<string> _dirtyListIds = new();

    public GroupSortKeyEngine(Func<IEnumerable<RowGroupItem>> rowsProvider) => _rowsProvider = rowsProvider;

    public ColumnSortOrder TimerSortOrder { get; private set; } = ColumnSortOrder.None;

    public void SetTimerSortOrder(ColumnSortOrder order)
    {
        TimerSortOrder = order;
        MarkAllDirty();
        FlushDirtyGroups();
    }

    public void MarkListDirty(string listId) => _dirtyListIds.Add(listId);

    public void MarkAllDirty()
    {
        foreach (var listId in _rowsProvider().Select(x => x.ListIdInternal).Distinct())
            _dirtyListIds.Add(listId);
    }

    public void FlushDirtyGroups()
    {
        if (_dirtyListIds.Count == 0) return;

        var dirty = _dirtyListIds.ToHashSet();
        _dirtyListIds.Clear();

        foreach (var group in _rowsProvider().Where(x => dirty.Contains(x.ListIdInternal)).GroupBy(x => x.ListIdInternal))
        {
            var rows = group.ToList();
            if (rows.Count == 0) continue;

            var key = rows.Count == 1 ? rows[0].TimeLeft : PickGroupEdge(rows);
            foreach (var row in rows)
                row.GroupAwareTimerSortKey = key;
        }
    }

    private long? PickGroupEdge(IReadOnlyCollection<RowGroupItem> rows)
    {
        var values = rows.Select(x => x.TimeLeft).Where(x => x.HasValue).Select(x => x!.Value).ToList();
        if (values.Count == 0) return null;

        return TimerSortOrder == ColumnSortOrder.Descending ? values.Max() : values.Min();
    }
}
