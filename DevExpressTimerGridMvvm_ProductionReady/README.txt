ProductionReady Version

Names match your app:
- ColumnViewModel2 = column definition
- AdvancedGridColumn2 = real DevExpress GridColumn subclass

Important:
- Columns are built once only.
- Header click sorting does not rebuild all columns.
- It only mutates the real important columns:
  - ListIdInternal group column
  - visible TimeLeft column glyph
  - hidden GroupAwareTimerSortKey column
  - GroupSummarySortInfo
- ListIdInternal grouped column never has SortOrder set to None.
- BulkObservableCollection.AddRange is used for batch inserts.
- BeginDataUpdate/EndDataUpdate wrap batch changes.
