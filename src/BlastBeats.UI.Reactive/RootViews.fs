namespace BlastBeats.UI.Reactive

open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open BlastBeats.UI.Reactive.Views
open Ranvier

module RootViews =
    open System
    open Avalonia
    open Avalonia.Controls
    open Avalonia.Controls.ApplicationLifetimes
    open Avalonia.Layout
    open Avalonia.Media
    open Avalonia.FuncUI.DSL
    open Avalonia.FuncUI.Hosts
    open Avalonia.FuncUI.Types

    let fileMenu (onOpenSettings : unit -> unit) =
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
    let private songsGrid rows onPlay isSongEnabled onSongEnabledChanged getPlaylists onAddToPlaylist onLayoutChanged layout enabled overlayText =
        Border.create [
            Border.margin (10.0, 0.0, 10.0, 10.0)
            Border.child (
                Grid.create [
                    Grid.children [
                        yield SongDataTableView.songsDataTableView rows onPlay isSongEnabled onSongEnabledChanged getPlaylists onAddToPlaylist onLayoutChanged layout enabled
                        match overlayText with
                        | Some text -> yield loadingModal text
                        | None -> ()
                    ]
                ]
            )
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
        (onPlay : Song -> unit)
        (isSongEnabled : uint64 -> bool)
        (onSongEnabledChanged : Song -> bool -> unit)
        (getPlaylists : unit -> Playlist array)
        (onAddToPlaylist : Guid -> uint64 array -> unit)
        (onLayoutChanged : SongGridColumnSetting array -> unit)
        (layout : SongGridColumnSetting array)
        : IView =
        match reading with
        | Pending ->
            songsGrid rows onPlay isSongEnabled onSongEnabledChanged getPlaylists onAddToPlaylist onLayoutChanged layout false (Some "Loading")
        | Failed error ->
            songsGrid rows onPlay isSongEnabled onSongEnabledChanged getPlaylists onAddToPlaylist onLayoutChanged layout false (Some error.Message)
        | Ready _ ->
            songsGrid rows onPlay isSongEnabled onSongEnabledChanged getPlaylists onAddToPlaylist onLayoutChanged layout true None

    type Shell = {
        Root : Control
        Dock : DockPanel
        Menu : HostControl
        Player : HostControl
        Search : HostControl
        Playlists : HostControl
        Songs : HostControl
        Settings : HostControl
        EditPlaylist : HostControl
    }

    let shell () =
        let menuHost = HostControl()
        let searchHost = HostControl()
        let playerHost = HostControl()
        let playlistHost = HostControl()
        let songsHost = HostControl()
        let settingsHost = HostControl()
        let editPlaylistHost = HostControl()

        let menuBorder = Border(Child = menuHost)
        DockPanel.SetDock(menuBorder, Dock.Top)

        // Equal star columns on either side keep the player in the center of the
        // header. Search lives in the right column, aligned to the edge.
        let headerGrid = Grid(Background = Brushes.LightGray)
        headerGrid.ColumnDefinitions.Add(ColumnDefinition(Width = GridLength(1.0, GridUnitType.Star)))
        headerGrid.ColumnDefinitions.Add(ColumnDefinition(Width = GridLength.Auto))
        headerGrid.ColumnDefinitions.Add(ColumnDefinition(Width = GridLength(1.0, GridUnitType.Star)))

        let playerBorder = Border(Child = playerHost, ClipToBounds = false)
        playerBorder.HorizontalAlignment <- HorizontalAlignment.Center
        playerBorder.VerticalAlignment <- VerticalAlignment.Center
        Grid.SetColumn(playerBorder, 1)

        let searchBorder = Border(Child = searchHost, ClipToBounds = false)
        searchBorder.HorizontalAlignment <- HorizontalAlignment.Right
        searchBorder.VerticalAlignment <- VerticalAlignment.Center
        searchBorder.Margin <- Thickness(0.0, 0.0, 10.0, 0.0)
        Grid.SetColumn(searchBorder, 2)

        headerGrid.Children.Add(playerBorder) |> ignore
        headerGrid.Children.Add(searchBorder) |> ignore

        let headerBorder = Border(Child = headerGrid, ClipToBounds = false)
        DockPanel.SetDock(headerBorder, Dock.Top)

        let playlistBorder =
            Border(
                Child = playlistHost,
                MinWidth = 200.0,
                CornerRadius = CornerRadius(12.0),
                ClipToBounds = true,
                Margin = Thickness(10.0, 10.0, 10.0, 10.0)
            )
        DockPanel.SetDock(playlistBorder, Dock.Left)

        let dock = DockPanel()
        dock.Children.Add menuBorder |> ignore
        dock.Children.Add headerBorder |> ignore
        dock.Children.Add playlistBorder |> ignore
        dock.Children.Add songsHost |> ignore

        settingsHost.IsHitTestVisible <- false
        editPlaylistHost.IsHitTestVisible <- false

        let root = Grid()
        root.Children.Add dock |> ignore
        root.Children.Add settingsHost |> ignore
        root.Children.Add editPlaylistHost |> ignore

        {
            Root = root
            Dock = dock
            Menu = menuHost
            Player = playerHost
            Search = searchHost
            Playlists = playlistHost
            Songs = songsHost
            Settings = settingsHost
            EditPlaylist = editPlaylistHost
        }