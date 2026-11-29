namespace BlastBeats.UI.Reactive

open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open BlastBeats.UI.Reactive.Views
open Ranvier

module RootViews =
    open Avalonia
    open Avalonia.Controls
    open Avalonia.Controls.ApplicationLifetimes
    open Avalonia.Layout
    open Avalonia.Media
    open Avalonia.FuncUI.DSL
    open Avalonia.FuncUI.Types

    let private fileMenu (onOpenSettings : unit -> unit) =
        let exitApp _ =
            match Application.Current.ApplicationLifetime with
            | :? IClassicDesktopStyleApplicationLifetime as desktop -> desktop.Shutdown()
            | _ -> ()

        Menu.create [
            Menu.viewItems [
                MenuItem.create [
                    MenuItem.header "_File"
                    MenuItem.viewItems [
                        MenuItem.create [
                            MenuItem.header "_Settings"
                            MenuItem.onClick (fun _ -> onOpenSettings ())
                        ]
                        MenuItem.create [
                            MenuItem.header "_Exit"
                            MenuItem.onClick exitApp
                        ]
                    ]
                ]
            ]
        ]

    let private loadingModal text =
        Border.create [
            Border.horizontalAlignment HorizontalAlignment.Stretch
            Border.verticalAlignment VerticalAlignment.Stretch
            Border.background "#80000000"
            Border.isHitTestVisible true
            Border.child (
                Border.create [
                    Border.horizontalAlignment HorizontalAlignment.Center
                    Border.verticalAlignment VerticalAlignment.Center
                    Border.minWidth 240.0
                    Border.maxWidth 520.0
                    Border.padding 24.0
                    Border.cornerRadius 8.0
                    Border.background "#2d2d30"
                    Border.borderBrush "#6a6a6a"
                    Border.borderThickness 1.0
                    Border.child (
                        TextBlock.create [
                            TextBlock.foreground "White"
                            TextBlock.text text
                            TextBlock.textWrapping TextWrapping.Wrap
                            TextBlock.horizontalAlignment HorizontalAlignment.Center
                        ]
                    )
                ]
            )
        ]

    // make sure to use a single grid and add the overlay; trying to create multiple grids
    // causes issues due to shared resources.
    let private songsGrid rows sort onPlay onVisibleOrder enabled overlayText =
        Grid.create [
            Grid.children [
                yield SongDataTableView.songsDataTableView rows sort onPlay onVisibleOrder enabled
                match overlayText with
                | Some text -> yield loadingModal text
                | None -> ()
            ]
        ]
        :> IView

    let songRow song (onPlay : uint64 -> unit) =
        StackPanel.create [
            StackPanel.orientation Orientation.Horizontal
            StackPanel.spacing 10.0
            StackPanel.margin 2.0
            StackPanel.children [
                TextBlock.create [ TextBlock.text song.Title ]
                TextBlock.create [ TextBlock.text song.Artist ]
                TextBlock.create [ TextBlock.text song.Album ]
                TextBlock.create [ TextBlock.text (SongLoading.durationToDisplayString song) ]
            ]
            StackPanel.onDoubleTapped (fun _ -> onPlay song.Id)
        ]

    let songsTableView
        (reading : Reading<Song array>)
        (rows : Song array)
        (sort : SongDataTableView.SongSort option)
        (onPlay : Song -> unit)
        (onVisibleOrder : SongDataTableView.SongSort option -> Song array -> unit)
        : IView =
        match reading with
        | Pending ->
            songsGrid rows sort onPlay onVisibleOrder false (Some "Loading")
        | Failed error ->
            songsGrid rows sort onPlay onVisibleOrder false (Some error.Message)
        | Ready _ ->
            songsGrid rows sort onPlay onVisibleOrder true None

    let appView
        (reading : Reading<Song array>)
        (rows : Song array)
        (playback : Playback)
        (sort : SongDataTableView.SongSort option)
        (onPlay : Song -> unit)
        (onToggle : unit -> unit)
        nextSong
        (onVisibleOrder : SongDataTableView.SongSort option -> Song array -> unit)
        masterPlaylist
        playlists
        editingPlaylistId
        onStartRename
        onCommitRename
        onCreatePlaylist
        (settings : AppSettings)
        (settingsOpen : bool)
        (onOpenSettings : unit -> unit)
        (onBrowseSettings : unit -> unit)
        (onCloseSettings : unit -> unit)
        : IView =
            Grid.create [
                Grid.children [
                    DockPanel.create [
                        DockPanel.isEnabled (not settingsOpen)
                        DockPanel.children [
                            Border.create [
                                Border.dock Dock.Top
                                Border.child (fileMenu onOpenSettings)
                            ]
                            Border.create [
                                Border.dock Dock.Top
                                Visual.clipToBounds false
                                Border.child (SongPlayer.songPlayerView playback onToggle nextSong)
                            ]
                            Border.create [
                                Border.dock Dock.Left
                                Border.minWidth 200.0
                                Border.cornerRadius (CornerRadius 12.0)
                                Border.clipToBounds true
                                Border.margin (10.0, 0.0, 0.0, 0.0)
                                Border.child (
                                    PlaylistPanel.view
                                        masterPlaylist
                                        playlists
                                        editingPlaylistId
                                        onStartRename
                                        onCommitRename
                                        onCreatePlaylist
                                )
                            ]
                            songsTableView reading rows sort onPlay onVisibleOrder
                        ]
                    ]
                    AppSettingsModal.view settings settingsOpen onBrowseSettings onCloseSettings
                ]
            ]
            :> IView