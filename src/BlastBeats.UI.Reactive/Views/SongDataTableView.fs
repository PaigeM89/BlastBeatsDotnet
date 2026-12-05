namespace BlastBeats.UI.Reactive.Views

open System
open BlastBeats.UI.Reactive.Components
open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open Avalonia
open Avalonia.Collections
open Avalonia.Controls
open Avalonia.Input
open Avalonia.Interactivity
open Avalonia.Layout
open Avalonia.FuncUI.Builder
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.VisualTree

module SongDataTableView =
    open Avalonia.Styling
    open Avalonia.Media
    open Avalonia.FuncUI

    let private alternatingRowStyle =
        let style = Style(fun s -> s.OfType<DataGridRow>().NthChild(2, 0))
        style.Setters.Add(Setter(DataGridRow.BackgroundProperty, SolidColorBrush(Color.Parse("#15808080"))))
        style

    let private disabledRowClass = "songDisabled"

    // Only the text dims, so the checkbox stays readable for re-enabling the song.
    let private disabledRowStyle =
        let style = Style(fun s -> s.OfType<DataGridRow>().Class(disabledRowClass).Descendant().OfType<TextBlock>())
        style.Setters.Add(Setter(Visual.OpacityProperty, 0.4))
        style

    let private applyRowState (row : DataGridRow) (enabled : bool) =
        row.Classes.Set(disabledRowClass, not enabled)

    let private trySongFromSource (source : obj) =
        match source with
        | :? Visual as visual ->
            match visual.FindAncestorOfType<DataGridRow>(true) with
            | null -> None
            | row ->
                match row.DataContext with
                | :? Song as song -> Some song
                | _ -> None
        | _ -> None

    let private trySongFromDoubleTap (e : TappedEventArgs) =
        trySongFromSource e.Source

    let private isInCheckBox (source : obj) =
        match source with
        | :? Visual as visual -> not (isNull (visual.FindAncestorOfType<CheckBox>(true)))
        | _ -> false

    let private selectedSongs (grid : DataGrid) =
        match grid.SelectedItems with
        | null -> []
        | items ->
            items
            |> Seq.cast<obj>
            |> Seq.choose (function
                | :? Song as song -> Some song
                | _ -> None)
            |> List.ofSeq

    let private visibleSongs (grid : DataGrid) =
        match grid.CollectionView with
        | :? DataGridCollectionView as view ->
            [|
                for index in 0 .. view.Count - 1 do
                    match view.GetItemAt index with
                    | :? Song as song -> yield song
                    | _ -> ()
            |]
        | _ ->
            match grid.ItemsSource with
            | null -> [||]
            | items ->
                [|
                    for item in items do
                        match item with
                        | :? Song as song -> yield song
                        | _ -> ()
                |]

    let private selectedIdsInVisibleOrder (grid : DataGrid) =
        let selected =
            selectedSongs grid
            |> List.map (fun song -> song.Id)
            |> Set.ofList
        visibleSongs grid
        |> Array.choose (fun song ->
            if Set.contains song.Id selected then Some song.Id else None)

    let private replaceSelection (grid : DataGrid) (songs : Song list) =
        match grid.SelectedItems with
        | null -> ()
        | items ->
            items.Clear()
            for song in songs do
                items.Add(song :> obj) |> ignore

    let private sameSelection (left : Song list) (right : Song list) =
        let ids (songs : Song list) =
            songs |> List.map (fun (song : Song) -> song.Id) |> Set.ofList
        ids left = ids right

    let private isRightPress (e : PointerPressedEventArgs) =
        match e.Source with
        | :? Visual as visual -> e.GetCurrentPoint(visual).Properties.IsRightButtonPressed
        | _ -> false

    // Right-click selects the row under the pointer. When that row is already
    // part of a multi-selection, put the previous selection back.
    let private keepSelectionOnRightClick (grid : DataGrid) =
        let restore : Song list option ref = ref None
        grid.AddHandler(
            InputElement.PointerPressedEvent,
            EventHandler<PointerPressedEventArgs>(fun _ e ->
                if isRightPress e then
                    match trySongFromSource e.Source with
                    | Some song ->
                        let selected = selectedSongs grid
                        let alreadySelected = selected |> List.exists (fun item -> item.Id = song.Id)
                        restore.Value <- if alreadySelected then Some selected else None
                    | None ->
                        restore.Value <- None
            ),
            RoutingStrategies.Tunnel)
        grid.AddHandler(
            InputElement.PointerPressedEvent,
            EventHandler<PointerPressedEventArgs>(fun _ e ->
                if isRightPress e then
                    match restore.Value with
                    | Some songs when not (sameSelection songs (selectedSongs grid)) ->
                        restore.Value <- None
                        replaceSelection grid songs
                    | _ ->
                        restore.Value <- None
            ),
            RoutingStrategies.Bubble,
            true)

    let private selectClickedSong (grid : DataGrid) (song : Song) =
        let selected = selectedSongs grid
        if not (selected |> List.exists (fun item -> item.Id = song.Id)) then
            replaceSelection grid [ song ]

    let private menuHeader (name : string) =
        name.Replace("_", "__")

    let private songContextMenu
        (grid : DataGrid)
        (getPlaylists : unit -> Playlist array)
        (onAddToPlaylist : Guid -> uint64 array -> unit)
        =
        let menu = ContextMenu()
        menu.Opening.Add(fun _ ->
            menu.Items.Clear()
            let addTo = MenuItem(Header = "Add to Playlist")
            let playlists = getPlaylists ()
            if playlists.Length = 0 then
                addTo.IsEnabled <- false
            else
                for playlist in playlists do
                    let playlistId = playlist.Id
                    let item = MenuItem(Header = menuHeader playlist.Name)
                    item.Click.Add(fun _ ->
                        onAddToPlaylist playlistId (selectedIdsInVisibleOrder grid)
                    )
                    addTo.Items.Add(item) |> ignore
            menu.Items.Add(addTo) |> ignore
        )
        menu

    let private attachContextMenu
        (grid : DataGrid)
        (getPlaylists : unit -> Playlist array)
        (onAddToPlaylist : Guid -> uint64 array -> unit)
        =
        keepSelectionOnRightClick grid
        grid.ContextRequested.Add(fun e ->
            match trySongFromSource e.Source with
            | None ->
                e.Handled <- true
            | Some song ->
                selectClickedSong grid song
        )
        grid.ContextMenu <- songContextMenu grid getPlaylists onAddToPlaylist

    let private star (weight : float) =
        DataGridLength(weight, DataGridLengthUnitType.Star)

    let private column (key : string) (header : string) (weight : float) cell =
        DataGridTemplateColumn.create [
            DataGridColumn.columnKey key
            DataGridColumn.header header
            DataGridColumn.width (star weight)
            DataGridColumn.canUserSort false
            DataGridTemplateColumn.cellTemplate (
                DataTemplateView<Song>.create cell
            )
        ]

    let private sameLayout (left : SongGridColumnSetting array) (right : SongGridColumnSetting array) =
        left.Length = right.Length && Array.forall2 (=) left right

    let private columnKeyString (column : DataGridColumn) =
        match column.ColumnKey with
        | :? string as key -> Some key
        | _ -> None

    let private unitName (width : DataGridLength) =
        if width.IsStar then SongGridColumns.starUnit
        elif width.IsAbsolute then SongGridColumns.pixelUnit
        else SongGridColumns.starUnit

    let private readLayout (grid : DataGrid) =
        grid.Columns
        |> Seq.choose (fun column ->
            match columnKeyString column with
            | None -> None
            | Some key ->
                let width = column.Width
                Some {
                    Key = key
                    DisplayIndex = column.DisplayIndex
                    Width = width.Value
                    Unit = unitName width
                })
        |> Seq.sortBy (fun column -> column.DisplayIndex)
        |> Array.ofSeq

    let private lengthOf (setting : SongGridColumnSetting) =
        let unit =
            if setting.Unit = SongGridColumns.pixelUnit then DataGridLengthUnitType.Pixel
            else DataGridLengthUnitType.Star
        DataGridLength(setting.Width, unit)

    type private GridHook = {
        Applying : bool ref
        Last : SongGridColumnSetting array option ref
        Listening : bool ref
        Notify : (SongGridColumnSetting array -> unit) ref
        RowsListening : bool ref
        IsSongEnabled : (uint64 -> bool) ref
    }

    let private gridHook (grid : DataGrid) =
        match grid.Tag with
        | :? GridHook as hook -> hook
        | _ ->
            let hook = {
                Applying = ref false
                Last = ref None
                Listening = ref false
                Notify = ref ignore
                RowsListening = ref false
                IsSongEnabled = ref (fun _ -> true)
            }
            grid.Tag <- hook
            hook

    let private applyLayout (grid : DataGrid) (layout : SongGridColumnSetting array) =
        if grid.Columns.Count = 0 || layout.Length = 0 then ()
        else
            let live = readLayout grid
            if sameLayout live layout then ()
            else
                let hook = gridHook grid
                hook.Applying.Value <- true
                try
                    let byKey = layout |> Array.map (fun column -> column.Key, column) |> Map.ofArray
                    for column in grid.Columns do
                        match columnKeyString column with
                        | None -> ()
                        | Some key ->
                            match Map.tryFind key byKey with
                            | None -> ()
                            | Some setting ->
                                let width = lengthOf setting
                                if column.Width.UnitType <> width.UnitType || column.Width.Value <> width.Value then
                                    column.Width <- width
                    layout
                    |> Array.sortBy (fun column -> column.DisplayIndex)
                    |> Array.iter (fun setting ->
                        match grid.Columns |> Seq.tryFind (fun column -> columnKeyString column = Some setting.Key) with
                        | Some column when column.DisplayIndex <> setting.DisplayIndex ->
                            column.DisplayIndex <- setting.DisplayIndex
                        | _ -> ())
                    hook.Last.Value <- Some (layout |> Array.sortBy (fun column -> column.DisplayIndex))
                finally
                    hook.Applying.Value <- false

    let private columnLayoutAttr (layout : SongGridColumnSetting array) =
        // A fresh array each view makes FuncUI reapply after the columns are patched.
        let layout = Array.copy layout
        let getter (grid : DataGrid) = readLayout grid
        let setter (grid : DataGrid, layout : SongGridColumnSetting array) = applyLayout grid layout
        AttrBuilder<DataGrid>.CreateProperty<SongGridColumnSetting array>(
            "SongGridColumnLayout",
            layout,
            ValueSome getter,
            ValueSome setter,
            ValueNone,
            fun () -> SongGridColumns.defaults)

    let private attachLayoutTracking (grid : DataGrid) (onLayoutChanged : SongGridColumnSetting array -> unit) =
        let hook = gridHook grid
        hook.Notify.Value <- onLayoutChanged
        if not hook.Listening.Value then
            hook.Listening.Value <- true
            let publish () =
                if not hook.Applying.Value then
                    let layout = readLayout grid
                    if layout.Length > 0 then
                        match hook.Last.Value with
                        | Some previous when sameLayout previous layout -> ()
                        | _ ->
                            hook.Last.Value <- Some layout
                            hook.Notify.Value layout
            grid.ColumnReordered.Add(fun _ -> publish ())
            DataGridColumn.WidthProperty.Changed.Add(fun change ->
                if not hook.Applying.Value then
                    match change.Sender with
                    | :? DataGridColumn as column when grid.Columns.Contains column ->
                        publish ()
                    | _ -> ())

    // Rows are recycled across songs, so each load restyles from the set.
    let private attachRowState (grid : DataGrid) (isSongEnabled : uint64 -> bool) =
        let hook = gridHook grid
        hook.IsSongEnabled.Value <- isSongEnabled
        if not hook.RowsListening.Value then
            hook.RowsListening.Value <- true
            grid.LoadingRow.Add(fun e ->
                match e.Row.DataContext with
                | :? Song as song -> applyRowState e.Row (hook.IsSongEnabled.Value song.Id)
                | _ -> ())

    let private enabledCell
        (isSongEnabled : uint64 -> bool)
        (onSongEnabledChanged : Song -> bool -> unit)
        (song : Song)
        =
        CheckBox.create [
            CheckBox.isChecked (isSongEnabled song.Id)
            CheckBox.horizontalAlignment HorizontalAlignment.Center
            CheckBox.verticalAlignment VerticalAlignment.Center
            Button.onClick (fun e ->
                match e.Source with
                | :? CheckBox as box ->
                    onSongEnabledChanged song (box.IsChecked = Nullable true)
                    let enabled = isSongEnabled song.Id
                    box.IsChecked <- Nullable enabled
                    match box.FindAncestorOfType<DataGridRow>() with
                    | null -> ()
                    | row -> applyRowState row enabled
                | _ -> ())
        ]
        // A recycled cell showing another song gets a fresh box instead of a stale IsChecked.
        |> View.withKey (string song.Id)

    let songsDataTableView
        (rows : Song array)
        (onPlay : Song -> unit)
        (isSongEnabled : uint64 -> bool)
        (onSongEnabledChanged : Song -> bool -> unit)
        (getPlaylists : unit -> Playlist array)
        (onAddToPlaylist : Guid -> uint64 array -> unit)
        (onLayoutChanged : SongGridColumnSetting array -> unit)
        (layout : SongGridColumnSetting array)
        (enabled : bool)
        =
        let optionalFieldTemplate field = 
            TextBlock.create [
                TextBlock.foreground "White"
                TextBlock.text (field |> Option.defaultValue "-")
                TextBlock.textTrimming TextTrimming.CharacterEllipsis
                TextBlock.textWrapping TextWrapping.NoWrap
                TextBlock.verticalAlignment VerticalAlignment.Center
            ]
        let fieldTemplate field =
            optionalFieldTemplate (Some field)

        DataGrid.create [
            Control.isEnabled enabled
            DataGrid.selection DataGridSelectionMode.Extended
            DataGrid.canUserReorderColumns true
            DataGrid.canUserResizeColumns true
            DataGrid.canUserSortColumns false
            DataGrid.useLogicalScrollable true
            DataGrid.background "DarkBlue"
            DataGrid.styles [ (alternatingRowStyle :> IStyle); (disabledRowStyle :> IStyle) ]
            DataGrid.onDoubleTapped (fun e ->
                if not (isInCheckBox e.Source) then
                    match trySongFromDoubleTap e with
                    | Some song -> onPlay song
                    | None -> ()
            )
            DataGrid.items rows
            DataGrid.columns [
                DataGridTemplateColumn.create [
                    DataGridColumn.columnKey SongGridColumns.enabled
                    DataGridColumn.header ""
                    DataGridColumn.width (DataGridLength(44.0, DataGridLengthUnitType.Pixel))
                    DataGridColumn.canUserSort false
                    DataGridColumn.canUserResize false
                    DataGridTemplateColumn.cellTemplate (
                        DataTemplateView<Song>.create (enabledCell isSongEnabled onSongEnabledChanged)
                    )
                ]
                column SongGridColumns.track "Track" 0.6 (fun song -> song.TrackNumber |> Option.map string |> Option.defaultValue "" |> fieldTemplate)
                column SongGridColumns.title "Song Title" 3.0 (fun song -> fieldTemplate song.Title)
                column SongGridColumns.artist "Artist" 2.2 (fun song -> fieldTemplate song.Artist)
                column SongGridColumns.album "Album" 2.2 (fun song -> fieldTemplate song.Album)
                column SongGridColumns.genres "Genre(s)" 1.6 (fun song -> genresToSting song |> fieldTemplate)
                column SongGridColumns.duration "Duration" 0.8 (fun song -> song |> durationToDisplayString |> fieldTemplate)
                column SongGridColumns.year "Year" 0.6 (fun song -> song.Year |> Option.map string |> Option.defaultValue "" |> fieldTemplate)
            ]
            columnLayoutAttr layout
            AvaloniaObject.init (fun grid ->
                attachContextMenu grid getPlaylists onAddToPlaylist
                attachLayoutTracking grid onLayoutChanged
                attachRowState grid isSongEnabled
            )
        ]
