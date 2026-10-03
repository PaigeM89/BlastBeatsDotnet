namespace BlastBeats.UI

open BlastBeats.Domain.Songs
open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
open Avalonia.Controls.Templates
open Avalonia.Styling
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Layout



module SongList =
    open System.IO
    open Avalonia.Threading

    let private durationToString (duration : System.TimeSpan) =
        $"{int duration.TotalMinutes}:{duration.Seconds:D2}"

    let view (sourceDir : IReadable<string>) (selectedSongPath : IWritable<string>) =
        Component.create("songList", fun ctx ->
            let isLoading = ctx.useState false
            let songs = ctx.useState [||]
            let sourceDir = ctx.usePassedRead sourceDir
            let setSelectedSongPath = ctx.usePassed selectedSongPath

            let loadSongDataAsync() = async {
                isLoading.Set true
                let! loadedSongs = loadSongsFromDirectory sourceDir.Current
                Dispatcher.UIThread.Post(fun () ->
                    songs.Set loadedSongs
                    isLoading.Set false
                )
            }

            let triggers = [ EffectTrigger.AfterChange sourceDir]
            let f() = loadSongDataAsync() |> Async.StartImmediate
            ctx.useEffect(f, triggers)

            TableView.create [
                TableView.dataItems songs.Current
                TableView.columns [
                    TableViewColumn.create [
                        TableViewColumn.header "Title"
                        TableViewColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song ->
                                TextBlock.create [
                                    TextBlock.text (song.Title |> Option.defaultValue "-")
                                    TextBlock.verticalAlignment VerticalAlignment.Center
                                ]
                            )
                        )
                    ]
                    TableViewColumn.create [
                        TableViewColumn.header "Artist"
                        TableViewColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song ->
                                TextBlock.create [
                                    TextBlock.text (song.Artist |> Option.defaultValue "-")
                                    TextBlock.verticalAlignment VerticalAlignment.Center
                                ]
                            )
                        )
                    ]

                    TableViewColumn.create [
                        TableViewColumn.header "Duration"
                        TableViewColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song ->
                                TextBlock.create [
                                    TextBlock.text <| durationToString song.Duration
                                    TextBlock.verticalAlignment VerticalAlignment.Center
                                ]
                            )
                        )
                    ]

                    TableViewColumn.create [
                        TableViewColumn.cellTemplate (
                            DataTemplateView<Song>.create (fun song ->
                                Button.create [
                                    Button.content "Play"
                                    Button.onClick (fun _ -> setSelectedSongPath.Set song.Path)
                                ]
                            )
                        )
                    ]
                ]
            ]
        )