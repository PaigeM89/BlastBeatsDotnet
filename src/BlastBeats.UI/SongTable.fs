namespace BlastBeats.UI

open BlastBeats.Domain.Songs
open BlastBeats.Domain.Playlists
open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
open Avalonia.Controls.Templates
open Avalonia.Styling
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Input
open Avalonia.Layout
open Avalonia.VisualTree
open BlastBeats.UI.Components.ProDataGrid


module SongTable =
    open BlastBeats.Domain
    open BlastBeats.Domain.AppState
    open System.IO
    open Avalonia.Threading
    open Avalonia.Media

    let private alternatingRowStyle =
        let style = Style(fun s -> s.OfType<DataGridRow>().NthChild(2, 0))
        style.Setters.Add(Setter(DataGridRow.BackgroundProperty, SolidColorBrush(Color.Parse("#15808080"))))
        style

    let private trySongFromDoubleTap (e: TappedEventArgs) =
        match e.Source with
        | :? Visual as visual ->
            match visual.FindAncestorOfType<DataGridRow>(true) with
            | null -> None
            | row ->
                match row.DataContext with
                | :? Song as song -> Some song
                | _ -> None
        | _ -> None

    let view (appState: IWritable<AppState.AppState>) =
         Component.create("song-table", fun ctx ->
            let appState = ctx.usePassed appState
            // todo: this needs to update if the master song list changes
            let songs = appState.Current.MasterSongList

            let optionalFieldTemplate field = 
                TextBlock.create [
                    TextBlock.foreground "White"
                    TextBlock.text (field |> Option.defaultValue "-")
                    TextBlock.verticalAlignment VerticalAlignment.Center
                ]
            let fieldTemplate field =
                optionalFieldTemplate (Some field)

            DataGrid.create [
                DataGrid.canUserReorderColumns true
                DataGrid.canUserResizeColumns true
                DataGrid.canUserSortColumns true
                DataGrid.useLogicalScrollable true
                DataGrid.background "DarkGray"
                DataGrid.styles [ (alternatingRowStyle :> IStyle) ]
                
                DataGrid.onDoubleTapped (fun e ->
                    match trySongFromDoubleTap e with
                    | Some song ->
                        let newAppState = AppState.setCurrentPlayingSong song 0 appState.Current
                        appState.Set newAppState
                    | None -> ()
                )
                DataGrid.items songs
                DataGrid.columns [
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Track"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song -> song.TrackNumber |> Option.map string |> Option.defaultValue "" |> fieldTemplate)
                        )
                    ]
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Song Title"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song -> fieldTemplate song.Title)
                        )
                    ]
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Artist"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song -> fieldTemplate song.Artist)
                        )
                    ]
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Album"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song -> fieldTemplate song.Album)
                        )
                    ]
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Genre(s)"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song -> genresToSting song |> fieldTemplate)
                        )
                    ]
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Duration"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song -> song |> durationToDisplayString |> fieldTemplate)
                        )
                    ]
                ]
            ]
        )