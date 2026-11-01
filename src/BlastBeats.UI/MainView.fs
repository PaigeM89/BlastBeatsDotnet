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
    open BlastBeats.Domain.AppSettings
    open BlastBeats.Domain.AppState
    open BlastBeats.Domain.Playlists

    let view (appSettings : IReadable<AppSettings>) =
        Component.create("body", fun ctx ->
            let appSettings = ctx.usePassedRead appSettings
            let appState = ctx.useState (AppState.Init())
            let currentlyPlayingSongPath = ctx.useState ""

            let isLoading = ctx.useState false

            let loadSongDataAsync() = async {
                match appSettings.Current.SourceDirectory with
                | None -> ()
                | Some sourceDir ->
                    isLoading.Set true
                    let sw = System.Diagnostics.Stopwatch.StartNew()
                    let! masterSongList = Songs.loadSongsFromDirectory sourceDir
                    Dispatcher.UIThread.Post(fun () ->
                        AppState.filterAndSetMasterSongList masterSongList appState.Current |> appState.Set
                        sw.Stop()
                        printfn "Loading songs took %i ms" sw.ElapsedMilliseconds
                        isLoading.Set false
                    )
            }

            let triggers = [ EffectTrigger.AfterChange appSettings ]
            ctx.useEffect(
                (fun () -> loadSongDataAsync() |> Async.StartImmediate), 
                triggers
            )

            DockPanel.create [
                DockPanel.children [
                    Border.create [
                        Border.dock Dock.Top
                        Border.child (SongPlayer.view appState currentlyPlayingSongPath)
                    ]
                    Border.create [
                        Border.dock Dock.Bottom
                        Border.child (BlastBeats.UI.SongTable.view appState currentlyPlayingSongPath)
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


    let view () =
        Component(fun ctx ->
            let appSettings = ctx.useState (AppSettings.Default())
            let appSettingsIsOpen = ctx.useState false

            let initTriggers = [ EffectTrigger.AfterInit ]
            let initAsync = 
                async {
                    let sw = System.Diagnostics.Stopwatch.StartNew()
                    let! loadedPrefs = AppSettings.initAppSettings()
                    Dispatcher.UIThread.Post(fun () ->
                        appSettings.Set loadedPrefs
                        sw.Stop()
                        printfn "Loading app settings took %i ms" sw.ElapsedMilliseconds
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
