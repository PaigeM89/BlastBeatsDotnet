namespace BlastBeats.UI.Reactive.Views

open System
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.Primitives
open Avalonia.FuncUI.DSL
open Avalonia.Input
open Avalonia.Layout
open Avalonia.Threading
open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types

module PlaylistPanel =

    let private rowLabel text =
        TextBlock.create [
            TextBlock.foreground "White"
            TextBlock.margin (8.0, 6.0)
            TextBlock.verticalAlignment VerticalAlignment.Center
            TextBlock.text text
        ]

    let private selectedBackground = "#40808080"
    let private idleBackground = "Transparent"

    let private rowBackground selected =
        if selected then selectedBackground else idleBackground

    let private masterRow playlist selected onSelect =
        Border.create [
            Border.minHeight 32.0
            Border.background (rowBackground selected)
            Border.child (rowLabel (Playlists.nameWithSongCount playlist))
            Border.onTapped (fun _ -> onSelect playlist.Id)
        ]

    let private userRow playlist selected onSelect onStartRename =
        Border.create [
            Border.minHeight 32.0
            Border.background (rowBackground selected)
            Border.child (rowLabel (Playlists.nameWithSongCount playlist))
            Border.onTapped (fun _ -> onSelect playlist.Id)
            Control.contextMenu (
                ContextMenu.create [
                    ContextMenu.viewItems [
                        MenuItem.create [
                            MenuItem.header "Change playlist name"
                            MenuItem.onClick (fun _ -> onStartRename playlist.Id)
                        ]
                    ]
                ]
            )
        ]

    let private textOf (box : TextBox) =
        if isNull box.Text then "" else box.Text

    let private editingRow playlist selected onCommit =
        let boxRef : TextBox option ref = ref None
        let focused = ref false
        let committed = ref false

        let commit () =
            match boxRef.Value with
            | Some box when not committed.Value ->
                committed.Value <- true
                onCommit playlist.Id (textOf box)
            | _ -> ()

        Border.create [
            Border.minHeight 32.0
            Border.margin (4.0, 2.0)
            Border.background (rowBackground selected)
            Border.child (
                TextBox.create [
                    TextBox.text playlist.Name
                    TextBox.acceptsReturn false
                    AvaloniaObject.init<TextBox> (fun box ->
                        boxRef.Value <- Some box
                        box.AttachedToVisualTree.Add (fun _ ->
                            box.Focus() |> ignore
                            box.SelectAll()
                        )
                    )
                    TextBox.onGotFocus (fun _ -> focused.Value <- true)
                    TextBox.onLostFocus (fun _ ->
                        // Let the click that moved focus run before the list rebuilds.
                        if focused.Value then Dispatcher.UIThread.Post commit
                    )
                    TextBox.onKeyDown (fun e ->
                        if e.Key = Key.Enter then
                            e.Handled <- true
                            commit ()
                    )
                ]
            )
        ]

    let private newPlaylistButton onCreate =
        Border.create [
            Border.horizontalAlignment HorizontalAlignment.Center
            Border.verticalAlignment VerticalAlignment.Center
            Border.margin 8.0
            Border.cornerRadius 12.0
            Border.background "Blue"
            Border.child (
                Button.create [
                    Button.content "New Playlist"
                    Button.onClick (fun _ -> onCreate ())
                ]
            )
        ]

    let view
        (masterPlaylist : Playlist)
        (playlists : Playlist array)
        (selectedPlaylistId : Guid)
        (editingPlaylistId : Guid option)
        (onSelect : Guid -> unit)
        (onStartRename : Guid -> unit)
        (onCommit : Guid -> string -> unit)
        (onCreate : unit -> unit) =
            DockPanel.create [
                DockPanel.background "DarkGray"
                DockPanel.children [
                    Border.create [
                        Border.dock Dock.Top
                        Border.child (
                            TextBlock.create [
                                TextBlock.foreground "White"
                                TextBlock.margin (8.0, 6.0)
                                TextBlock.fontSize 24.0
                                TextBlock.text "Playlists"
                            ]
                        )
                    ]
                    Border.create [
                        Border.dock Dock.Bottom
                        Border.minHeight 40.0
                        Border.child (newPlaylistButton onCreate)
                    ]
                    ScrollViewer.create [
                        ScrollViewer.horizontalScrollBarVisibility ScrollBarVisibility.Disabled
                        ScrollViewer.verticalScrollBarVisibility ScrollBarVisibility.Auto
                        ScrollViewer.content (
                            StackPanel.create [
                                StackPanel.children [
                                    yield masterRow masterPlaylist (selectedPlaylistId = masterPlaylist.Id) onSelect
                                    for playlist in playlists do
                                        let selected = selectedPlaylistId = playlist.Id
                                        if editingPlaylistId = Some playlist.Id then
                                            yield editingRow playlist selected onCommit
                                        else
                                            yield userRow playlist selected onSelect onStartRename
                                ]
                            ]
                        )
                    ]
                ]
            ]
