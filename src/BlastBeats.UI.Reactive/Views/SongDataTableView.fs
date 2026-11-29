namespace BlastBeats.UI.Reactive.Views

open BlastBeats.UI.Reactive.Components
open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open Avalonia
open Avalonia.Controls
open Avalonia.Input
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

    let private column (header : string) cell =
        DataGridTemplateColumn.create [
            DataGridColumn.header header
            DataGridColumn.canUserSort false
            DataGridTemplateColumn.cellTemplate (
                DataTemplateView<Song>.create cell
            )
        ]

    let songsDataTableView
        (rows : Song array)
        (onPlay : Song -> unit)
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
            DataGrid.onDoubleTapped (fun e ->
                match trySongFromDoubleTap e with
                | Some song -> onPlay song
                | None -> ()
            )
            DataGrid.items rows
            DataGrid.columns [
                column "Track" (fun song -> song.TrackNumber |> Option.map string |> Option.defaultValue "" |> fieldTemplate)
                column "Song Title" (fun song -> fieldTemplate song.Title)
                column "Artist" (fun song -> fieldTemplate song.Artist)
                column "Album" (fun song -> fieldTemplate song.Album)
                column "Genre(s)" (fun song -> genresToSting song |> fieldTemplate)
                column "Duration" (fun song -> song |> durationToDisplayString |> fieldTemplate)
            ]
        ]
