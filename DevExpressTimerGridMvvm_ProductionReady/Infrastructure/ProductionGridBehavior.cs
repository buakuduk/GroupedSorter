using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using DevExpress.Data;
using DevExpress.Xpf.Grid;
using DevExpressTimerGridMvvm.Grid;
using DevExpressTimerGridMvvm.Models;
using DevExpressTimerGridMvvm.ViewModels;

namespace DevExpressTimerGridMvvm.Infrastructure;

public static class ProductionGridBehavior
{
    public static readonly DependencyProperty ColumnsSourceProperty =
        DependencyProperty.RegisterAttached("ColumnsSource", typeof(INotifyCollectionChanged), typeof(ProductionGridBehavior), new PropertyMetadata(null, OnColumnsSourceChanged));

    public static void SetColumnsSource(DependencyObject element, INotifyCollectionChanged? value) => element.SetValue(ColumnsSourceProperty, value);
    public static INotifyCollectionChanged? GetColumnsSource(DependencyObject element) => (INotifyCollectionChanged?)element.GetValue(ColumnsSourceProperty);

    public static readonly DependencyProperty IsDataUpdateLockedProperty =
        DependencyProperty.RegisterAttached("IsDataUpdateLocked", typeof(bool), typeof(ProductionGridBehavior), new PropertyMetadata(false, OnIsDataUpdateLockedChanged));

    public static void SetIsDataUpdateLocked(DependencyObject element, bool value) => element.SetValue(IsDataUpdateLockedProperty, value);
    public static bool GetIsDataUpdateLocked(DependencyObject element) => (bool)element.GetValue(IsDataUpdateLockedProperty);

    public static readonly DependencyProperty RefreshTokenProperty =
        DependencyProperty.RegisterAttached("RefreshToken", typeof(int), typeof(ProductionGridBehavior), new PropertyMetadata(0, OnRefreshTokenChanged));

    public static void SetRefreshToken(DependencyObject element, int value) => element.SetValue(RefreshTokenProperty, value);
    public static int GetRefreshToken(DependencyObject element) => (int)element.GetValue(RefreshTokenProperty);

    private static void OnColumnsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not GridControl grid)
            return;

        BuildColumnsOnce(grid, e.NewValue);

        grid.CustomColumnSort -= GridOnCustomColumnSort;
        grid.CustomColumnSort += GridOnCustomColumnSort;

        if (grid.View is TableView tableView)
        {
            tableView.ColumnHeaderClick -= TableViewOnColumnHeaderClick;
            tableView.ColumnHeaderClick += TableViewOnColumnHeaderClick;
        }

        grid.Dispatcher.BeginInvoke(new Action(() => grid.ExpandAllGroups()));
    }

    private static void BuildColumnsOnce(GridControl grid, object? source)
    {
        grid.Columns.Clear();
        grid.GroupSummary.Clear();
        grid.GroupSummarySortInfo.Clear();

        if (source is not System.Collections.IEnumerable definitions)
            return;

        foreach (var item in definitions)
        {
            if (item is not ColumnViewModel2 definition)
                continue;

            var column = new AdvancedGridColumn2
            {
                FieldName = definition.FieldName,
                Header = definition.Header,
                SortMode = definition.SortMode,
                Visible = definition.IsVisible,
                SortRole = definition.SortRole,
                AllowSorting = DevExpress.Utils.DefaultBoolean.True,
                AllowGrouping = DevExpress.Utils.DefaultBoolean.True
            };

            if (definition.GroupIndex.HasValue)
            {
                column.GroupIndex = definition.GroupIndex.Value;
                column.SortOrder = ColumnSortOrder.Ascending;
            }

            grid.Columns.Add(column);

            if (definition.IsGroupAwareTimerSummaryColumn)
            {
                var summary = new GridSummaryItem
                {
                    FieldName = definition.FieldName,
                    SummaryType = SummaryItemType.Min
                };

                grid.GroupSummary.Add(summary);
                SetTimerSummary(grid, summary);
            }
        }

        ApplyTimerSort(grid, ColumnSortOrder.Ascending);
    }

    private static void TableViewOnColumnHeaderClick(object sender, ColumnHeaderClickEventArgs e)
    {
        var clickedColumn = GetClickedColumn(e);
        if (clickedColumn is not AdvancedGridColumn2 advancedColumn)
            return;

        if (advancedColumn.SortRole is not SortRole.TimerDisplay and not SortRole.ListIdInternal)
            return;

        if (sender is not TableView tableView || tableView.DataControl is not GridControl grid)
            return;

        e.Handled = true;

        var nextOrder = GetNextSortOrder(grid, advancedColumn.SortRole);

        if (advancedColumn.SortRole == SortRole.TimerDisplay)
            ApplyTimerSort(grid, nextOrder);
        else
            ApplyListIdSort(grid, nextOrder);
    }

    private static ColumnSortOrder GetNextSortOrder(GridControl grid, SortRole role)
    {
        var actualRole = role == SortRole.TimerDisplay ? SortRole.GroupAwareTimer : role;
        var column = GetColumnByRole(grid, actualRole);

        return column?.SortOrder switch
        {
            ColumnSortOrder.None => ColumnSortOrder.Ascending,
            ColumnSortOrder.Ascending => ColumnSortOrder.Descending,
            _ => ColumnSortOrder.None
        };
    }

    private static void ApplyTimerSort(GridControl grid, ColumnSortOrder order)
    {
        grid.BeginDataUpdate();

        try
        {
            ClearNonGroupedSorting(grid);

            var listColumn = GetColumnByRole(grid, SortRole.ListIdInternal);
            var visibleTimerColumn = GetColumnByRole(grid, SortRole.TimerDisplay);
            var hiddenTimerColumn = GetColumnByRole(grid, SortRole.GroupAwareTimer);

            if (listColumn is not null)
            {
                listColumn.GroupIndex = 0;
                listColumn.SortOrder = ColumnSortOrder.Ascending;
            }

            if (visibleTimerColumn is not null)
                visibleTimerColumn.SortOrder = order;

            if (grid.DataContext is MainViewModel vm)
                vm.GroupSortKeyEngine.SetTimerSortOrder(order);

            grid.GroupSummarySortInfo.Clear();

            if (order != ColumnSortOrder.None && hiddenTimerColumn is not null)
            {
                hiddenTimerColumn.SortIndex = 0;
                hiddenTimerColumn.SortOrder = order;

                var summary = GetTimerSummary(grid);
                if (summary is not null)
                {
                    summary.SummaryType = order == ColumnSortOrder.Descending
                        ? SummaryItemType.Max
                        : SummaryItemType.Min;

                    grid.GroupSummarySortInfo.Add(
                        new GridGroupSummarySortInfo(
                            summary,
                            nameof(RowGroupItem.ListIdInternal),
                            order == ColumnSortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending));
                }
            }

            RequestRefresh(grid);
        }
        finally
        {
            grid.EndDataUpdate();
        }
    }

    private static void ApplyListIdSort(GridControl grid, ColumnSortOrder order)
    {
        grid.BeginDataUpdate();

        try
        {
            ClearNonGroupedSorting(grid);

            var listColumn = GetColumnByRole(grid, SortRole.ListIdInternal);
            if (listColumn is not null)
            {
                listColumn.GroupIndex = 0;
                listColumn.SortOrder = order == ColumnSortOrder.Descending ? ColumnSortOrder.Descending : ColumnSortOrder.Ascending;
            }

            grid.GroupSummarySortInfo.Clear();

            if (grid.DataContext is MainViewModel vm)
                vm.GroupSortKeyEngine.SetTimerSortOrder(ColumnSortOrder.None);

            RequestRefresh(grid);
        }
        finally
        {
            grid.EndDataUpdate();
        }
    }

    private static void ClearNonGroupedSorting(GridControl grid)
    {
        foreach (var column in grid.Columns.OfType<GridColumn>())
        {
            if (column is AdvancedGridColumn2 { SortRole: SortRole.ListIdInternal })
                continue;

            column.SortIndex = -1;
            column.SortOrder = ColumnSortOrder.None;
        }

        var listColumn = GetColumnByRole(grid, SortRole.ListIdInternal);
        if (listColumn is not null)
        {
            listColumn.GroupIndex = 0;
            listColumn.SortOrder = ColumnSortOrder.Ascending;
        }
    }

    private static AdvancedGridColumn2? GetColumnByRole(GridControl grid, SortRole role)
        => grid.Columns.OfType<AdvancedGridColumn2>().FirstOrDefault(x => x.SortRole == role);

    private static GridColumn? GetClickedColumn(ColumnHeaderClickEventArgs e)
    {
        var prop = e.GetType().GetProperty("Column", BindingFlags.Public | BindingFlags.Instance)
                   ?? e.GetType().GetProperty("ColumnBase", BindingFlags.Public | BindingFlags.Instance);

        return prop?.GetValue(e) as GridColumn;
    }

    private static void GridOnCustomColumnSort(object sender, CustomColumnSortEventArgs e)
    {
        if (e.Column.FieldName != nameof(RowGroupItem.TimeLeft) && e.Column.FieldName != nameof(RowGroupItem.GroupAwareTimerSortKey))
            return;

        var left = NormalizeNullableLong(e.Value1, e.Column.SortOrder);
        var right = NormalizeNullableLong(e.Value2, e.Column.SortOrder);

        e.Result = left.CompareTo(right);
        e.Handled = true;
    }

    private static long NormalizeNullableLong(object? value, ColumnSortOrder order)
    {
        if (value is null)
            return order == ColumnSortOrder.Descending ? long.MinValue : long.MaxValue;

        if (value is long longValue)
            return longValue;

        return Convert.ToInt64(value);
    }

    private static void OnIsDataUpdateLockedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not GridControl grid)
            return;

        if (e.NewValue is true)
            grid.BeginDataUpdate();
        else
        {
            grid.EndDataUpdate();
            RequestRefresh(grid);
        }
    }

    private static void OnRefreshTokenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is GridControl grid && !GetIsDataUpdateLocked(grid))
            RequestRefresh(grid);
    }

    private static readonly DependencyProperty RefreshTimerProperty =
        DependencyProperty.RegisterAttached("RefreshTimer", typeof(DispatcherTimer), typeof(ProductionGridBehavior), new PropertyMetadata(null));

    private static void RequestRefresh(GridControl grid)
    {
        var timer = (DispatcherTimer?)grid.GetValue(RefreshTimerProperty);

        if (timer is null)
        {
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                grid.RefreshData();
                grid.Dispatcher.BeginInvoke(new Action(() => grid.ExpandAllGroups()), DispatcherPriority.Background);
            };

            grid.SetValue(RefreshTimerProperty, timer);
        }

        timer.Stop();
        timer.Start();
    }

    private static readonly DependencyProperty TimerSummaryProperty =
        DependencyProperty.RegisterAttached("TimerSummary", typeof(GridSummaryItem), typeof(ProductionGridBehavior), new PropertyMetadata(null));

    private static void SetTimerSummary(GridControl grid, GridSummaryItem? summary) => grid.SetValue(TimerSummaryProperty, summary);
    private static GridSummaryItem? GetTimerSummary(GridControl grid) => (GridSummaryItem?)grid.GetValue(TimerSummaryProperty);
}
