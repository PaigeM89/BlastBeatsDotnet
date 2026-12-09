namespace BlastBeats.UI.Reactive.Views

open Avalonia
open Avalonia.Controls
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Input
open Avalonia.Layout
open Avalonia.Media
open BlastBeats.Domain.Reactive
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

    let private fieldNames = Sorting.allFields |> Array.map fst |> List.ofArray
    let private directionNames = [ "Ascending"; "Descending" ]

    // Rows are reused by position, so a handler may fire against a newer rule list.
    // Updaters read the current list and leave it alone when nothing would change.
    let private updateRuleAt index (change : SortValue -> SortValue) (rules : SortValue array) =
        if index < rules.Length then
            let changed = change rules[index]
            if changed = rules[index] then rules else Array.updateAt index changed rules
        else
            rules

    let private ruleRow index (rule : SortValue) onSortingChanged =
        Grid.create [
            Grid.columnDefinitions "*,8,*,8,Auto"
            Grid.children [
                ComboBox.create [
                    Grid.column 0
                    ComboBox.horizontalAlignment HorizontalAlignment.Stretch
                    ComboBox.dataItems fieldNames
                    ComboBox.selectedIndex (Sorting.fieldIndex rule)
                    ComboBox.onSelectedIndexChanged (fun selected ->
                        if selected >= 0 then
                            onSortingChanged (updateRuleAt index (Sorting.withField selected)))
                ]
                ComboBox.create [
                    Grid.column 2
                    ComboBox.horizontalAlignment HorizontalAlignment.Stretch
                    ComboBox.dataItems directionNames
                    ComboBox.selectedIndex (match Sorting.direction rule with Ascending -> 0 | Descending -> 1)
                    ComboBox.onSelectedIndexChanged (fun selected ->
                        if selected >= 0 then
                            let direction = if selected = 0 then Ascending else Descending
                            onSortingChanged (updateRuleAt index (Sorting.withDirection direction)))
                ]
                Button.create [
                    Grid.column 4
                    Button.content "Remove"
                    Button.onClick (fun _ ->
                        onSortingChanged (fun rules ->
                            if index < rules.Length then Array.removeAt index rules else rules))
                ]
            ]
        ]

    let private sortingSection (sorting : SortValue array) onSortingChanged =
        StackPanel.create [
            StackPanel.spacing 6.0
            StackPanel.margin (0.0, 16.0, 0.0, 0.0)
            StackPanel.children [
                yield TextBlock.create [
                    TextBlock.text "Sorting"
                    TextBlock.foreground "White"
                ]
                yield TextBlock.create [
                    TextBlock.text "The first rule is the main sort; each following rule orders songs within it."
                    TextBlock.foreground "#a0a0a0"
                    TextBlock.textWrapping TextWrapping.Wrap
                ]
                if Array.isEmpty sorting then
                    yield TextBlock.create [
                        TextBlock.text "No sorting (songs stay in the order they were added)"
                        TextBlock.foreground "#a0a0a0"
                        TextBlock.fontStyle FontStyle.Italic
                    ]
                for index, rule in Array.indexed sorting do
                    yield ruleRow index rule onSortingChanged
                yield Button.create [
                    Button.content "Add sort rule"
                    Button.onClick (fun _ ->
                        onSortingChanged (fun rules -> Array.append rules [| Sorting.defaultRule |]))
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

    let private dialog (playlist : Playlist) sorting onNameChanged onSortingChanged onSave onCancel =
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
                        StackPanel.create [
                            StackPanel.children [
                                nameField playlist onNameChanged onSave onCancel
                                sortingSection sorting onSortingChanged
                            ]
                        ]
                    ]
                ]
            )
        ]

    let view
        (playlist : Playlist option)
        (sorting : SortValue array)
        (onNameChanged : string -> unit)
        (onSortingChanged : (SortValue array -> SortValue array) -> unit)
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
            | Some playlist -> Border.child (dialog playlist sorting onNameChanged onSortingChanged onSave onCancel)
            | None -> ()
        ]
        :> IView
