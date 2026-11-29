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

    let private column (header : string) (weight : float) cell =
        DataGridTemplateColumn.create [
            DataGridColumn.header header
            DataGridColumn.width (star weight)
            DataGridColumn.canUserSort false
            DataGridTemplateColumn.cellTemplate (
                DataTemplateView<Song>.create cell
            )
        ]

    let songsDataTableView
        (rows : Song array)
        (onPlay : Song -> unit)
        (getPlaylists : unit -> Playlist array)
        (onAddToPlaylist : Guid -> uint64 array -> unit)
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
            DataGrid.styles [ (alternatingRowStyle :> IStyle) ]
            AvaloniaObject.init (fun grid -> attachContextMenu grid getPlaylists onAddToPlaylist)
            DataGrid.onDoubleTapped (fun e ->
                match trySongFromDoubleTap e with
                | Some song -> onPlay song
                | None -> ()
            )
            DataGrid.items rows
            DataGrid.columns [
                column "Track" 0.6 (fun song -> song.TrackNumber |> Option.map string |> Option.defaultValue "" |> fieldTemplate)
                column "Song Title" 3.0 (fun song -> fieldTemplate song.Title)
                column "Artist" 2.2 (fun song -> fieldTemplate song.Artist)
                column "Album" 2.2 (fun song -> fieldTemplate song.Album)
                column "Genre(s)" 1.6 (fun song -> genresToSting song |> fieldTemplate)
                column "Duration" 0.8 (fun song -> song |> durationToDisplayString |> fieldTemplate)
                column "Year" 0.6 (fun song -> song.Year |> Option.map string |> Option.defaultValue "" |> fieldTemplate)
            ]
        ]
