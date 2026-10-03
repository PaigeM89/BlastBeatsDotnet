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
open Avalonia.Layout
open BlastBeats.UI.Components.ProDataGrid


module SongTable =
    open System.IO
    open Avalonia.Threading

    let private songTable (songList : Song seq) =
        Component.create("song-table", fun ctx ->
            DataGrid.create [
                DataGrid.canUserReorderColumns true
                DataGrid.canUserResizeColumns true
                DataGrid.canUserSortColumns true
                DataGrid.useLogicalScrollable true
                DataGrid.items songList
                DataGrid.columns [
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Song Title"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song ->
                                TextBlock.create [
                                    TextBlock.foreground "White"
                                    TextBlock.text (song.Title |> Option.defaultValue "-")
                                    TextBlock.verticalAlignment VerticalAlignment.Center
                                ]
                            )
                        )
                    ]
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Artist"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song ->
                                TextBlock.create [
                                    TextBlock.text (song.Artist |> Option.defaultValue "-")
                                    TextBlock.verticalAlignment VerticalAlignment.Center
                                ]
                            )
                        )
                    ]
                ]
            ]
        )

    let view (songList : IReadable<MasterSongList option>) =
        Component.create("song-table", fun ctx ->
            let songList = ctx.usePassedRead songList

            match songList.Current with
            | None -> songTable [||]
            | Some masterSongList ->
                let songs = getSongs masterSongList
                songTable songs
        )

    let view2 (songList : IReadable<MasterSongList option>) =
         Component.create("song-table", fun ctx ->
            let songList = ctx.usePassedRead songList
            let songs =
                match songList.Current with
                | Some masterSongList -> getSongs masterSongList
                | None -> [||]
            DataGrid.create [
                DataGrid.canUserReorderColumns true
                DataGrid.canUserResizeColumns true
                DataGrid.canUserSortColumns true
                DataGrid.useLogicalScrollable true
                DataGrid.items songs
                DataGrid.columns [
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Song Title"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song ->
                                TextBlock.create [
                                    TextBlock.foreground "White"
                                    TextBlock.text (song.Title |> Option.defaultValue "-")
                                    TextBlock.verticalAlignment VerticalAlignment.Center
                                ]
                            )
                        )
                    ]
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Artist"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song ->
                                TextBlock.create [
                                    TextBlock.text (song.Artist |> Option.defaultValue "-")
                                    TextBlock.verticalAlignment VerticalAlignment.Center
                                ]
                            )
                        )
                    ]
                ]
            ]
        )