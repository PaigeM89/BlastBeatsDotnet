namespace BlastBeats.UI

open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Layout
open Avalonia.Threading

module Body =
    open BlastBeats.Domain
    open BlastBeats.Domain.Playlists

    let view sourceDir =
        Component.create("body", fun ctx ->
            let sourceDir = ctx.usePassedRead sourceDir
            let songList = ctx.useState None
            let currentlyPlayingSongPath = ctx.useState ""

            let isLoading = ctx.useState false
            //let songs = ctx.useState [||]
            let sourceDir = ctx.usePassedRead sourceDir

            let loadSongDataAsync() = async {
                isLoading.Set true
                //let! loadedSongs = loadSongsFromDirectory sourceDir.Current
                let! masterSongList = createMasterSongList sourceDir.Current
                Dispatcher.UIThread.Post(fun () ->
                    //songs.Set loadedSongs
                    printfn "Loaded master song list with %i songs" masterSongList.Songs.Length
                    songList.Set (Some masterSongList)
                    isLoading.Set false
                )
            }

            let triggers = [ EffectTrigger.AfterChange sourceDir]
            let f() = loadSongDataAsync() |> Async.StartImmediate
            ctx.useEffect(f, triggers)

            DockPanel.create [
                DockPanel.children [
                    Border.create [
                        Border.dock Dock.Top
                        Border.child (SongPlayer.view currentlyPlayingSongPath)
                    ]
                    Border.create [
                        Border.dock Dock.Bottom
                        Border.child (BlastBeats.UI.SongTable.view2 songList)
                    ]
                    // Border.create [
                    //     Border.dock Dock.Bottom
                    //     Border.child (SongList.view sourceDir currentlyPlayingSongPath)
                    // ]
                ]
            ]
        )

module MainView =
    let private fileHeader (sourceDir: IWritable<string>) =
        Component.create("fileHeader", fun ctx ->
            let sourceDir = ctx.usePassed sourceDir

            let topLevel = TopLevel.GetTopLevel ctx.control

            let pickSourceFolder() = async {
                let options = FolderPickerOpenOptions(
                    Title = "Select your music directory",
                    AllowMultiple = false
                )
                let! folders = topLevel.StorageProvider.OpenFolderPickerAsync options |> Async.AwaitTask

                if not (Seq.isEmpty folders)
                then
                    let folder = Seq.head folders
                    sourceDir.Set folder.Path.LocalPath
            }

            let onButtonClick _ =
                pickSourceFolder() |> Async.StartImmediate

            let exitApp _ =
                match Application.Current.ApplicationLifetime with
                | :? IClassicDesktopStyleApplicationLifetime as desktop -> desktop.Shutdown()
                | _ -> ()

            let fileItems : Types.IView list = [
                MenuItem.create [
                    MenuItem.header "Set _music folder..."
                    MenuItem.onClick onButtonClick
                ]

                MenuItem.create [
                    MenuItem.header "_Exit"
                    MenuItem.onClick exitApp
                ]
            ]

            let menuItems : Types.IView list = [
                MenuItem.create [
                    MenuItem.header "_File"
                    MenuItem.viewItems fileItems
                ]
                // MenuItem.create [
                //     MenuItem.header "Preferences"
                // ]
            ]

            Border.create [
                Border.background "SlateGray"
                Border.height 20.0
                Border.child (
                    Menu.create [
                        Menu.viewItems menuItems
                    ]
                )
            ]
        )

    let footer (sourceDir : IReadable<string>) =
        Component.create("footer", fun ctx ->
            let sd = ctx.usePassedRead sourceDir

            Border.create [
                Border.background "SlateGray"
                Border.height 20.0
                Border.child (
                    TextBlock.create [
                        TextBlock.horizontalAlignment HorizontalAlignment.Center
                        TextBlock.text $"Source Directory: %s{sd.Current}"
                    ]
                )
            ]
        )


    let view () =
        Component(fun ctx ->
            let sourceDir = ctx.useState ""

            DockPanel.create [
                DockPanel.children [
                    Border.create [
                        Border.dock Dock.Top
                        Border.minWidth 50
                        Border.child (fileHeader sourceDir)
                    ]
                    Border.create [
                        Border.dock Dock.Bottom
                        Border.child (footer sourceDir)
                    ]
                    Border.create [
                        Border.dock Dock.Top
                        Border.child (Body.view sourceDir)
                    ]
                    // Border.create [
                    //     Border.dock Dock.Top
                    //     Border.child (SongPlayer.view currentlyPlayingSongPath)
                    // ]
                    // Border.create [
                    //     Border.dock Dock.Bottom
                    //     Border.child (SongList.view sourceDir currentlyPlayingSongPath)
                    // ]
                ]
            ]
        )
