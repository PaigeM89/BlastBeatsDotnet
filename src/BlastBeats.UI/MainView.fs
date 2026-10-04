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
    open BlastBeats.Domain.AppSettings
    open BlastBeats.Domain.Playlists

    let view (appSettings : IReadable<AppSettings>) =
        Component.create("body", fun ctx ->
            let appSettings = ctx.usePassedRead appSettings
            let songList = ctx.useState None
            let currentlyPlayingSongPath = ctx.useState ""

            let isLoading = ctx.useState false

            let loadSongDataAsync() = async {
                match appSettings.Current.SourceDirectory with
                | None -> ()
                | Some sourceDir ->
                    isLoading.Set true
                    let! masterSongList = createMasterSongList sourceDir
                    Dispatcher.UIThread.Post(fun () ->
                        printfn "Loaded master song list with %i songs" masterSongList.Songs.Length
                        songList.Set (Some masterSongList)
                        isLoading.Set false
                    )
            }

            let triggers = [ EffectTrigger.AfterChange appSettings ]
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
                        Border.child (BlastBeats.UI.SongTable.view songList currentlyPlayingSongPath)
                    ]
                ]
            ]
        )

module MainView =
    open BlastBeats.Domain
    open BlastBeats.Domain.AppSettings

    let private fileHeader (appSettingsIsOpen : IWritable<bool>) =
        Component.create("fileHeader", fun ctx ->
            let appSettingsIsOpen = ctx.usePassed appSettingsIsOpen

            let exitApp _ =
                match Application.Current.ApplicationLifetime with
                | :? IClassicDesktopStyleApplicationLifetime as desktop -> desktop.Shutdown()
                | _ -> ()

            let fileItems : Types.IView list = [
                MenuItem.create [
                    MenuItem.header "_Settings"
                    MenuItem.onClick (fun _ -> appSettingsIsOpen.Set true)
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
            let appSettings = ctx.useState (AppSettings.Default())
            let appSettingsIsOpen = ctx.useState false

            let initTriggers = [ EffectTrigger.AfterInit ]
            let initAsync = 
                async {
                    let! loadedPrefs = AppSettings.initAppSettings()
                    Dispatcher.UIThread.Post(fun () ->
                        appSettings.Set loadedPrefs
                    )
                }
            ctx.useEffect(
                (fun () -> initAsync |> Async.StartImmediate),
                triggers = initTriggers
            )

            Grid.create [
                Grid.children [
                    DockPanel.create [
                        DockPanel.isEnabled (not appSettingsIsOpen.Current)
                        DockPanel.children [
                            Border.create [
                                Border.dock Dock.Top
                                Border.minWidth 50
                                Border.child (fileHeader appSettingsIsOpen)
                            ]
                            Border.create [
                                Border.dock Dock.Top
                                Border.child (Body.view appSettings)
                            ]
                        ]
                    ]
                    Views.AppSettingsModal.view appSettingsIsOpen appSettings
                ]
            ]
        )
