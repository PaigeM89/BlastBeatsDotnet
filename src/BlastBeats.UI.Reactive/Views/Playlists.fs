namespace BlastBeats.UI.Reactive.Views

open System
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.Primitives
open Avalonia.FuncUI.DSL
open Avalonia.Input
open Avalonia.Layout
open Avalonia.Threading
open Avalonia.VisualTree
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

    let private userRow playlist selected onSelect onStartRename beginPlaylistEdit =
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
                        MenuItem.create [
                            MenuItem.header "Edit Playlist"
                            MenuItem.onClick (fun _ -> beginPlaylistEdit playlist.Id)
                        ]
                    ]
                ]
            )
        ]

    let private textOf (box : TextBox) =
        if isNull box.Text then "" else box.Text

    let private tryTextBox (source : obj) =
        match source with
        | :? Visual as visual -> Option.ofObj (visual.FindAncestorOfType<TextBox>(true))
        | _ -> None

    let private editingRow playlist selected onCommit =
        let mutable focused = false
        let mutable committed = false

        let commit (box : TextBox) =
            if not committed then
                committed <- true
                onCommit playlist.Id (textOf box)

        Border.create [
            Border.minHeight 32.0
            Border.margin (4.0, 2.0)
            Border.background (rowBackground selected)
            Border.child (
                TextBox.create [
                    TextBox.text playlist.Name
                    TextBox.acceptsReturn false
                    AvaloniaObject.init<TextBox> (fun box ->
                        box.AttachedToVisualTree.Add (fun _ ->
                            box.Focus() |> ignore
                            box.SelectAll()
                        )
                    )
                    TextBox.onGotFocus (fun _ -> focused <- true)
                    TextBox.onLostFocus (fun e ->
                        // Let the click that moved focus run before the list rebuilds.
                        if focused then
                            tryTextBox e.Source
                            |> Option.iter (fun box -> Dispatcher.UIThread.Post(fun () -> commit box))
                    )
                    TextBox.onKeyDown (fun e ->
                        if e.Key = Key.Enter then
                            e.Handled <- true
                            tryTextBox e.Source |> Option.iter commit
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
        (onCommitNameChange : Guid -> string -> unit)
        (beginPlaylistEdit : Guid -> unit)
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
                                            yield editingRow playlist selected onCommitNameChange
                                        else
                                            yield userRow playlist selected onSelect onStartRename beginPlaylistEdit
                                ]
                            ]
                        )
                    ]
                ]
            ]
