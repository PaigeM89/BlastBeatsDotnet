namespace BlastBeats.UI.Reactive

open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open BlastBeats.UI.Reactive.Views
open Ranvier

module RootViews =
    open Avalonia
    open Avalonia.Controls
    open Avalonia.Layout
    open Avalonia.FuncUI.DSL
    open Avalonia.FuncUI.Types

    let private message text =
        TextBlock.create [
            TextBlock.margin 8.0
            TextBlock.text text
        ]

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

    let songsView (reading : Reading<Song array>) (onPlay : uint64 -> unit) : IView =
        match reading with
        | Pending ->
            message "Loading songs…" :> IView
        | Failed error ->
            message error.Message :> IView
        | Ready songs when Array.isEmpty songs ->
            message "No songs" :> IView
        | Ready songs ->
            ScrollViewer.create [
                ScrollViewer.content (
                    StackPanel.create [
                        StackPanel.margin 8.0
                        StackPanel.children (
                            songs
                            |> Array.map (fun song -> songRow song onPlay :> IView)
                            |> List.ofArray
                        )
                    ]
                )
            ]
            :> IView

    let songsTableView (reading : Reading<Song array>) (onPlay : Song -> unit) : IView =
        match reading with
        | Pending ->
            message "Loading songs…" :> IView
        | Failed error ->
            message error.Message :> IView
        | Ready songs when Array.isEmpty songs ->
            message "No songs" :> IView
        | Ready songs ->
            SongDataTableView.songsDataTableView songs onPlay
            :> IView

    let appView
        (reading : Reading<Song array>)
        (playback : Playback)
        (onPlay : Song -> unit)
        (onToggle : unit -> unit)
        : IView =
        DockPanel.create [
            DockPanel.children [
                Border.create [
                    Border.dock Dock.Top
                    Visual.clipToBounds false
                    Border.child (SongPlayer.songPlayerView playback onToggle)
                ]
                songsTableView reading onPlay
            ]
        ]
        :> IView