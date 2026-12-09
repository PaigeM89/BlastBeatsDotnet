namespace BlastBeats.UI.Reactive.Views

open Avalonia
open Avalonia.Controls
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Input
open Avalonia.Layout
open Avalonia.Media
open BlastBeats.Domain.Reactive.Types

module EditPlaylistModal =

    let private nameField (playlist : Playlist) onNameChanged onSave onCancel =
        StackPanel.create [
            StackPanel.spacing 6.0
            StackPanel.children [
                TextBlock.create [
                    TextBlock.text "Name"
                    TextBlock.foreground "White"
                ]
                TextBox.create [
                    TextBox.text playlist.Name
                    TextBox.acceptsReturn false
                    AvaloniaObject.init<TextBox> (fun box ->
                        box.AttachedToVisualTree.Add (fun _ ->
                            box.Focus() |> ignore
                            box.SelectAll()
                        )
                    )
                    TextBox.onTextChanged (fun text -> onNameChanged (if isNull text then "" else text))
                    TextBox.onKeyDown (fun e ->
                        match e.Key with
                        | Key.Enter ->
                            e.Handled <- true
                            onSave ()
                        | Key.Escape ->
                            e.Handled <- true
                            onCancel ()
                        | _ -> ()
                    )
                ]
            ]
        ]

    let private buttonRow onSave onCancel =
        StackPanel.create [
            StackPanel.dock Dock.Bottom
            StackPanel.orientation Orientation.Horizontal
            StackPanel.horizontalAlignment HorizontalAlignment.Right
            StackPanel.spacing 8.0
            StackPanel.margin (0.0, 16.0, 0.0, 0.0)
            StackPanel.children [
                Button.create [
                    Button.content "Cancel"
                    Button.onClick (fun _ -> onCancel ())
                ]
                Button.create [
                    Button.content "Save"
                    Button.onClick (fun _ -> onSave ())
                ]
            ]
        ]

    let private dialog (playlist : Playlist) onNameChanged onSave onCancel =
        Border.create [
            Border.horizontalAlignment HorizontalAlignment.Center
            Border.verticalAlignment VerticalAlignment.Center
            Border.minWidth 420.0
            Border.maxWidth 520.0
            Border.padding 24.0
            Border.cornerRadius 8.0
            Border.background "#2d2d30"
            Border.borderBrush "#6a6a6a"
            Border.borderThickness 1.0
            Border.child (
                DockPanel.create [
                    DockPanel.children [
                        TextBlock.create [
                            TextBlock.dock Dock.Top
                            TextBlock.text "Edit Playlist"
                            TextBlock.fontSize 18.0
                            TextBlock.fontWeight FontWeight.SemiBold
                            TextBlock.foreground "White"
                            TextBlock.margin (0.0, 0.0, 0.0, 12.0)
                        ]
                        buttonRow onSave onCancel
                        nameField playlist onNameChanged onSave onCancel
                    ]
                ]
            )
        ]

    let view
        (playlist : Playlist option)
        (onNameChanged : string -> unit)
        (onSave : unit -> unit)
        (onCancel : unit -> unit)
        : IView =
        let isOpen = playlist.IsSome
        Border.create [
            Border.isVisible isOpen
            Border.horizontalAlignment HorizontalAlignment.Stretch
            Border.verticalAlignment VerticalAlignment.Stretch
            Border.background "#80000000"
            Border.isHitTestVisible isOpen
            // Rebuilding the dialog on each open gives the TextBox fresh text and focus.
            match playlist with
            | Some playlist -> Border.child (dialog playlist onNameChanged onSave onCancel)
            | None -> ()
        ]
        :> IView
