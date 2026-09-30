namespace BlastBeats.UI

open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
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

            Grid.create [
                Grid.children [
                    yield TextBlock.create [
                        Grid.row 0
                        Grid.column 0
                        TextBlock.text "Title"
                        TextBlock.margin 2.0
                    ]

                    if isLoading.Current
                    then
                        yield TextBlock.create [
                            Grid.row 1
                            Grid.column 0
                            TextBlock.text "Loading..."
                            TextBlock.margin 2.0
                        ]
                    else
                        yield! 
                            songs.Current
                            |> List.mapi (fun i song ->
                                TextBlock.create [
                                    Grid.row (1 + i)
                                    Grid.column 0
                                    TextBlock.text song
                                    TextBlock.margin 2.0
                                ]
                            )
                            |> List.map (fun x -> x :> Types.IView)
                            |> Seq.ofList
                ]
            ]
        )