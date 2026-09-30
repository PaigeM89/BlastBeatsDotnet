namespace BlastBeats.UI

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

    let view (sourceDir : IReadable<string>) =
        Component.create("songList", fun ctx ->
            let isLoading = ctx.useState false
            let songs = ctx.useState []
            let sourceDir = ctx.usePassedRead sourceDir

            let loadSongsAsync() = async {
                isLoading.Set true
                //let loadedData = Directory.EnumerateFiles(sourceDir.Current, "*.mp3") |> Seq.toList
                let loadedData = 
                    Directory.GetFiles(sourceDir.Current, "*.mp3", SearchOption.AllDirectories)
                    |> Array.toList
                Dispatcher.UIThread.Post(fun () ->
                    songs.Set loadedData
                    isLoading.Set false
                    printfn "Loaded %i songs" loadedData.Length
                )
            }

            let triggers = [ EffectTrigger.AfterChange sourceDir]
            let f() = loadSongsAsync() |> Async.StartImmediate
            ctx.useEffect(f, triggers)

            TableView.create [
                TableView.dataItems songs.Current
                TableView.columns [
                    TableViewColumn.create [
                        TableViewColumn.header "Path"
                    ]
                ]
            ]
        )