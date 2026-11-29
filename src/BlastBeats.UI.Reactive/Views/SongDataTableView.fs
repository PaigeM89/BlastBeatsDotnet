namespace BlastBeats.UI.Reactive.Views

open System
open System.Collections
open System.ComponentModel
open BlastBeats.UI.Reactive.Components
open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open Avalonia
open Avalonia.Collections
open Avalonia.Controls
open Avalonia.Input
open Avalonia.Layout
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Threading
open Avalonia.VisualTree

module SongDataTableView =
    open Avalonia.Styling
    open Avalonia.Media
    open Avalonia.FuncUI

    type SongColumn =
        | Title
        | Artist
        | Album
        | Genre
        | Duration

    type SongSort = {
        Column : SongColumn
        Direction : ListSortDirection
    }

    let private columnKey column =
        match column with
        | Title -> "title"
        | Artist -> "artist"
        | Album -> "album"
        | Genre -> "genre"
        | Duration -> "duration"

    let private tryColumn (key : obj) =
        match key with
        | :? string as key ->
            match key with
            | "title" -> Some Title
            | "artist" -> Some Artist
            | "album" -> Some Album
            | "genre" -> Some Genre
            | "duration" -> Some Duration
            | _ -> None
        | _ -> None

    let private compareText left right =
        String.Compare(left, right, StringComparison.CurrentCultureIgnoreCase)

    let private compareValue column (left : Song) (right : Song) =
        match column with
        | Title -> compareText left.Title right.Title
        | Artist -> compareText left.Artist right.Artist
        | Album -> compareText left.Album right.Album
        | Genre -> compareText (genresToSting left) (genresToSting right)
        | Duration -> left.Duration.CompareTo right.Duration

    let private libraryIndex (songs : Song array) =
        songs
        |> Array.mapi (fun index song -> song.Id, index)
        |> Array.fold (fun indexes (id, index) -> Map.add id index indexes) Map.empty

    // Equal values keep their loaded position. Direction does not reverse that tie.
    let private compareSongs column direction indexes left right =
        let compared = compareValue column left right
        let directed =
            match direction with
            | ListSortDirection.Descending -> -compared
            | _ -> compared
        if directed <> 0 then directed
        else
            let leftIndex = Map.tryFind left.Id indexes |> Option.defaultValue 0
            let rightIndex = Map.tryFind right.Id indexes |> Option.defaultValue 0
            compare leftIndex rightIndex

    let arrange (songs : Song array) (sort : SongSort option) =
        match sort with
        | None -> songs
        | Some sort ->
            let indexes = libraryIndex songs
            songs
            |> Array.sortWith (fun left right -> compareSongs sort.Column sort.Direction indexes left right)

    let sameOrder (left : Song array) (right : Song array) =
        left.Length = right.Length
        && Array.forall2 (fun (leftSong : Song) (rightSong : Song) -> leftSong.Id = rightSong.Id) left right

    let sameSongs (left : Song array) (right : Song array) =
        left.Length = right.Length
        &&
        let ids = right |> Array.map (fun song -> song.Id) |> Set.ofArray
        left |> Array.forall (fun song -> Set.contains song.Id ids)

    let private songComparer compare =
        { new IComparer with
            member _.Compare(left, right) =
                match left, right with
                | (:? Song as leftSong), (:? Song as rightSong) -> compare leftSong rightSong
                | _ -> 0 }

    // The grid applies SortDirection itself. Ties stay 0 so a descending flip
    // does not reverse the loaded order of equal values.
    let private columnComparer column =
        songComparer (fun left right -> compareValue column left right)

    let private alternatingRowStyle =
        let style = Style(fun s -> s.OfType<DataGridRow>().NthChild(2, 0))
        style.Setters.Add(Setter(DataGridRow.BackgroundProperty, SolidColorBrush(Color.Parse("#15808080"))))
        style

    let private trySongFromDoubleTap (e : TappedEventArgs) =
        match e.Source with
        | :? Visual as visual ->
            match visual.FindAncestorOfType<DataGridRow>(true) with
            | null -> None
            | row ->
                match row.DataContext with
                | :? Song as song -> Some song
                | _ -> None
        | _ -> None

    let private readVisible (grid : DataGrid) =
        match grid.CollectionView with
        | :? DataGridCollectionView as view ->
            [|
                for index in 0 .. view.Count - 1 do
                    match view.GetItemAt index with
                    | :? Song as song -> yield song
                    | _ -> ()
            |]
        | _ -> Array.empty

    let private readSort (grid : DataGrid) =
        grid.Columns
        |> Seq.tryPick (fun column ->
            if column.SortDirection.HasValue then
                tryColumn column.ColumnKey
                |> Option.map (fun songColumn ->
                    { Column = songColumn
                      Direction = column.SortDirection.Value }
                )
            else
                None)

    let private postToUi action =
        if Dispatcher.UIThread.CheckAccess() then action ()
        else Dispatcher.UIThread.Post action

    let private sortableColumn (header : string) column sort cell =
        DataGridTemplateColumn.create [
            yield DataGridColumn.header header
            yield DataGridColumn.columnKey (columnKey column)
            yield DataGridColumn.canUserSort true
            yield DataGridColumn.customSortComparer (columnComparer column)
            match sort with
            | Some active when active.Column = column ->
                yield DataGridColumn.sortDirection (Nullable active.Direction)
            | _ -> ()
            yield DataGridTemplateColumn.cellTemplate (
                DataTemplateView<Song>.create cell
            )
        ]

    let songsDataTableView
        (rows : Song array)
        (sort : SongSort option)
        (onPlay : Song -> unit)
        (onVisibleOrder : SongSort option -> Song array -> unit)
        (enabled : bool)
        =
        let optionalFieldTemplate field = 
            TextBlock.create [
                TextBlock.foreground "White"
                TextBlock.text (field |> Option.defaultValue "-")
                TextBlock.verticalAlignment VerticalAlignment.Center
            ]
        let fieldTemplate field =
            optionalFieldTemplate (Some field)

        DataGrid.create [
            Control.isEnabled enabled
            DataGrid.canUserReorderColumns true
            DataGrid.canUserResizeColumns true
            DataGrid.canUserSortColumns false
            DataGrid.useLogicalScrollable true
            DataGrid.background "DarkGray"
            DataGrid.styles [ (alternatingRowStyle :> IStyle) ]
            
            DataGrid.isMultiSortEnabled false
            DataGrid.onDoubleTapped (fun e ->
                match trySongFromDoubleTap e with
                | Some song -> onPlay song
                | None -> ()
            )
            DataGrid.onSorting (fun e ->
                match e.Source with
                | :? Visual as visual ->
                    match visual.FindAncestorOfType<DataGrid>(true) with
                    | null -> ()
                    | grid ->
                        postToUi (fun () -> onVisibleOrder (readSort grid) (readVisible grid))
                | _ -> ()
            )
            // Copy so a grid sort cannot reorder the library array.
            DataGrid.items (Array.copy rows)
            DataGrid.columns [
                DataGridTemplateColumn.create [
                    DataGridColumn.header "Track"
                    DataGridColumn.canUserSort false
                    DataGridTemplateColumn.cellTemplate (
                        DataTemplateView<Song>.create (fun song -> song.TrackNumber |> Option.map string |> Option.defaultValue "" |> fieldTemplate)
                    )
                ]
                sortableColumn "Song Title" Title sort (fun song -> fieldTemplate song.Title)
                sortableColumn "Artist" Artist sort (fun song -> fieldTemplate song.Artist)
                sortableColumn "Album" Album sort (fun song -> fieldTemplate song.Album)
                sortableColumn "Genre(s)" Genre sort (fun song -> genresToSting song |> fieldTemplate)
                sortableColumn "Duration" Duration sort (fun song -> song |> durationToDisplayString |> fieldTemplate)
            ]
        ]
