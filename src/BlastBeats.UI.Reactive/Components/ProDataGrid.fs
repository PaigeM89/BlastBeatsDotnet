namespace BlastBeats.UI.Reactive.Components

[<AutoOpen>]
module ProDataGrid =
    open Avalonia.Controls
    open Avalonia.Controls.Templates
    open Avalonia.Data
    open Avalonia.Input
    open Avalonia.FuncUI.Builder
    open Avalonia.FuncUI.DSL
    open Avalonia.FuncUI.Types
    open Avalonia.Media
    open Avalonia.Media.Immutable
    open Avalonia.Styling

    [<AutoOpen>]
    module DataGrid =

        let create (attrs: IAttr<DataGrid> list) : IView<DataGrid> =
            ViewBuilder.Create<DataGrid>(attrs)

        type DataGrid with

            static member items<'t, 'items when 't :> DataGrid and 'items :> System.Collections.IEnumerable>
                (data: 'items)
                : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<System.Collections.IEnumerable>(
                    DataGrid.ItemsSourceProperty,
                    data :> System.Collections.IEnumerable,
                    ValueNone)

            static member autoGenerateColumns<'t when 't :> DataGrid>(value: bool) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<bool>(DataGrid.AutoGenerateColumnsProperty, value, ValueNone)

            static member isReadOnly<'t when 't :> DataGrid>(value: bool) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<bool>(DataGrid.IsReadOnlyProperty, value, ValueNone)

            static member canUserReorderColumns<'t when 't :> DataGrid>(value: bool) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<bool>(DataGrid.CanUserReorderColumnsProperty, value, ValueNone)

            static member canUserResizeColumns<'t when 't :> DataGrid>(value: bool) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<bool>(DataGrid.CanUserResizeColumnsProperty, value, ValueNone)

            static member canUserSortColumns<'t when 't :> DataGrid>(value: bool) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<bool>(DataGrid.CanUserSortColumnsProperty, value, ValueNone)

            static member isMultiSortEnabled<'t when 't :> DataGrid>(value: bool) : IAttr<'t> =
                let getter : 't -> bool = fun grid -> grid.IsMultiSortEnabled
                let setter : 't * bool -> unit = fun (grid, value) -> grid.IsMultiSortEnabled <- value

                AttrBuilder<'t>.CreateProperty<bool>(
                    "IsMultiSortEnabled",
                    value,
                    ValueSome getter,
                    ValueSome setter,
                    ValueNone,
                    fun () -> false)

            static member onSorting<'t when 't :> DataGrid>
                (func: DataGridColumnEventArgs -> unit, ?subPatchOptions) =
                AttrBuilder<'t>.CreateSubscription<DataGridColumnEventArgs>(
                    DataGrid.SortingEvent,
                    func,
                    ?subPatchOptions = subPatchOptions)

            static member selectedIndex<'t when 't :> DataGrid>(index: int) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<int>(DataGrid.SelectedIndexProperty, index, ValueNone)

            static member selectedItem<'t when 't :> DataGrid>(item: obj) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<obj>(DataGrid.SelectedItemProperty, item, ValueNone)

            static member selection<'t when 't :> DataGrid>(mode: DataGridSelectionMode) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<DataGridSelectionMode>(DataGrid.SelectionModeProperty, mode, ValueNone)

            static member onSelectedItemChanged<'t when 't :> DataGrid>(func: obj -> unit, ?subPatchOptions) =
                AttrBuilder<'t>.CreateSubscription<obj>(
                    DataGrid.SelectedItemProperty,
                    func,
                    ?subPatchOptions = subPatchOptions)

            static member onSelectionChanged<'t when 't :> DataGrid>
                (func: SelectionChangedEventArgs -> unit, ?subPatchOptions) =
                AttrBuilder<'t>.CreateSubscription<SelectionChangedEventArgs>(
                    DataGrid.SelectionChangedEvent,
                    func,
                    ?subPatchOptions = subPatchOptions)

            static member onDoubleTapped<'t when 't :> DataGrid>
                (func: TappedEventArgs -> unit, ?subPatchOptions) =
                AttrBuilder<'t>.CreateSubscription<TappedEventArgs>(
                    InputElement.DoubleTappedEvent,
                    func,
                    ?subPatchOptions = subPatchOptions)

            static member frozenColumnCount<'t when 't :> DataGrid>(value: int) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<int>(DataGrid.FrozenColumnCountProperty, value, ValueNone)

            static member gridLinesVisibility<'t when 't :> DataGrid>(value: DataGridGridLinesVisibility) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<DataGridGridLinesVisibility>(
                    DataGrid.GridLinesVisibilityProperty,
                    value,
                    ValueNone)

            static member headersVisibility<'t when 't :> DataGrid>(value: DataGridHeadersVisibility) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<DataGridHeadersVisibility>(
                    DataGrid.HeadersVisibilityProperty,
                    value,
                    ValueNone)

            static member rowHeight<'t when 't :> DataGrid>(value: float) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<float>(DataGrid.RowHeightProperty, value, ValueNone)

            static member useLogicalScrollable<'t when 't :> DataGrid>(value: bool) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<bool>(DataGrid.UseLogicalScrollableProperty, value, ValueNone)

            static member columns<'t when 't :> DataGrid>(columns: IView list) : IAttr<'t> =
                AttrBuilder<'t>.CreateContentMultiple(
                    "Columns",
                    ValueSome (fun (grid: 't) -> grid.Columns :> obj),
                    ValueNone,
                    columns)

    [<AutoOpen>]
    module DataGridColumn =

        type DataGridColumn with

            static member header<'t when 't :> DataGridColumn>(text: string) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<obj>(DataGridColumn.HeaderProperty, text :> obj, ValueNone)

            static member header<'t when 't :> DataGridColumn>(view: IView option) : IAttr<'t> =
                AttrBuilder<'t>.CreateContentSingle(DataGridColumn.HeaderProperty, view)

            static member header<'t when 't :> DataGridColumn>(view: IView) : IAttr<'t> =
                DataGridColumn.header (Some view)

            static member width<'t when 't :> DataGridColumn>(value: DataGridLength) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<DataGridLength>(DataGridColumn.WidthProperty, value, ValueNone)

            static member isVisible<'t when 't :> DataGridColumn>(value: bool) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<bool>(DataGridColumn.IsVisibleProperty, value, ValueNone)

            static member canUserSort<'t when 't :> DataGridColumn>(value: bool) : IAttr<'t> =
                let getter : 't -> bool = fun column -> column.CanUserSort
                let setter : 't * bool -> unit = fun (column, value) -> column.CanUserSort <- value

                AttrBuilder<'t>.CreateProperty<bool>(
                    "CanUserSort",
                    value,
                    ValueSome getter,
                    ValueSome setter,
                    ValueNone,
                    fun () -> true)

            static member canUserResize<'t when 't :> DataGridColumn>(value: bool) : IAttr<'t> =
                let getter : 't -> bool = fun column -> column.CanUserResize
                let setter : 't * bool -> unit = fun (column, value) -> column.CanUserResize <- value

                AttrBuilder<'t>.CreateProperty<bool>(
                    "CanUserResize",
                    value,
                    ValueSome getter,
                    ValueSome setter,
                    ValueNone,
                    fun () -> true)

            static member columnKey<'t when 't :> DataGridColumn>(value: obj) : IAttr<'t> =
                let getter : 't -> obj = fun column -> column.ColumnKey
                let setter : 't * obj -> unit = fun (column, value) -> column.ColumnKey <- value

                AttrBuilder<'t>.CreateProperty<obj>(
                    "ColumnKey",
                    value,
                    ValueSome getter,
                    ValueSome setter,
                    ValueNone,
                    fun () -> null)

            static member customSortComparer<'t when 't :> DataGridColumn>(value: System.Collections.IComparer) : IAttr<'t> =
                let getter : 't -> System.Collections.IComparer = fun column -> column.CustomSortComparer
                let setter : 't * System.Collections.IComparer -> unit =
                    fun (column, value) -> column.CustomSortComparer <- value

                AttrBuilder<'t>.CreateProperty<System.Collections.IComparer>(
                    "CustomSortComparer",
                    value,
                    ValueSome getter,
                    ValueSome setter,
                    ValueNone,
                    fun () -> null)

            static member sortDirection<'t when 't :> DataGridColumn>
                (value: System.Nullable<System.ComponentModel.ListSortDirection>)
                : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<System.Nullable<System.ComponentModel.ListSortDirection>>(
                    DataGridColumn.SortDirectionProperty,
                    value,
                    ValueNone)

            static member isReadOnly<'t when 't :> DataGridColumn>(value: bool) : IAttr<'t> =
                let getter : 't -> bool = fun column -> column.IsReadOnly
                let setter : 't * bool -> unit = fun (column, value) -> column.IsReadOnly <- value

                AttrBuilder<'t>.CreateProperty<bool>(
                    "IsReadOnly",
                    value,
                    ValueSome getter,
                    ValueSome setter,
                    ValueNone,
                    fun () -> false)

            static member cellTheme<'t when 't :> DataGridColumn>(value: ControlTheme) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<ControlTheme>(DataGridColumn.CellThemeProperty, value, ValueNone)

    [<AutoOpen>]
    module DataGridBoundColumn =

        type DataGridBoundColumn with

            static member binding<'t when 't :> DataGridBoundColumn>(value: BindingBase) : IAttr<'t> =
                let getter : 't -> BindingBase = fun column -> column.Binding
                let setter : 't * BindingBase -> unit = fun (column, value) -> column.Binding <- value

                AttrBuilder<'t>.CreateProperty<BindingBase>(
                    "Binding",
                    value,
                    ValueSome getter,
                    ValueSome setter,
                    ValueNone,
                    fun () -> Unchecked.defaultof<BindingBase>)

            static member clipboardContentBinding<'t when 't :> DataGridBoundColumn>(value: BindingBase) : IAttr<'t> =
                let getter : 't -> BindingBase = fun column -> column.ClipboardContentBinding
                let setter : 't * BindingBase -> unit = fun (column, value) -> column.ClipboardContentBinding <- value

                AttrBuilder<'t>.CreateProperty<BindingBase>(
                    "ClipboardContentBinding",
                    value,
                    ValueSome getter,
                    ValueSome setter,
                    ValueNone,
                    fun () -> Unchecked.defaultof<BindingBase>)

    [<AutoOpen>]
    module DataGridTextColumn =

        let create (attrs: IAttr<DataGridTextColumn> list) : IView<DataGridTextColumn> =
            ViewBuilder.Create<DataGridTextColumn>(attrs)

        type DataGridTextColumn with

            static member fontFamily<'t when 't :> DataGridTextColumn>(value: FontFamily) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<FontFamily>(DataGridTextColumn.FontFamilyProperty, value, ValueNone)

            static member fontSize<'t when 't :> DataGridTextColumn>(value: float) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<float>(DataGridTextColumn.FontSizeProperty, value, ValueNone)

            static member fontStyle<'t when 't :> DataGridTextColumn>(value: FontStyle) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<FontStyle>(DataGridTextColumn.FontStyleProperty, value, ValueNone)

            static member fontWeight<'t when 't :> DataGridTextColumn>(value: FontWeight) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<FontWeight>(DataGridTextColumn.FontWeightProperty, value, ValueNone)

            static member fontStretch<'t when 't :> DataGridTextColumn>(value: FontStretch) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<FontStretch>(DataGridTextColumn.FontStretchProperty, value, ValueNone)

            static member foreground<'t when 't :> DataGridTextColumn>(value: IBrush) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<IBrush>(DataGridTextColumn.ForegroundProperty, value, ValueNone)

            static member foreground<'t when 't :> DataGridTextColumn>(color: string) : IAttr<'t> =
                color |> Color.Parse |> ImmutableSolidColorBrush |> DataGridTextColumn.foreground

            static member foreground<'t when 't :> DataGridTextColumn>(color: Color) : IAttr<'t> =
                color |> ImmutableSolidColorBrush |> DataGridTextColumn.foreground

            static member watermark<'t when 't :> DataGridTextColumn>(value: string) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<string>(DataGridTextColumn.WatermarkProperty, value, ValueNone)

    [<AutoOpen>]
    module DataGridCheckBoxColumn =

        let create (attrs: IAttr<DataGridCheckBoxColumn> list) : IView<DataGridCheckBoxColumn> =
            ViewBuilder.Create<DataGridCheckBoxColumn>(attrs)

        type DataGridCheckBoxColumn with

            static member isThreeState<'t when 't :> DataGridCheckBoxColumn>(value: bool) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<bool>(DataGridCheckBoxColumn.IsThreeStateProperty, value, ValueNone)

    [<AutoOpen>]
    module DataGridTemplateColumn =

        let create (attrs: IAttr<DataGridTemplateColumn> list) : IView<DataGridTemplateColumn> =
            ViewBuilder.Create<DataGridTemplateColumn>(attrs)

        type DataGridTemplateColumn with

            static member cellTemplate<'t when 't :> DataGridTemplateColumn>(template: IDataTemplate) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<IDataTemplate>(
                    DataGridTemplateColumn.CellTemplateProperty,
                    template,
                    ValueNone)

            static member cellEditingTemplate<'t when 't :> DataGridTemplateColumn>(template: IDataTemplate) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<IDataTemplate>(
                    DataGridTemplateColumn.CellEditingTemplateProperty,
                    template,
                    ValueNone)
