namespace BlastBeats.UI.Reactive.Views

open System
open BlastBeats.UI.Reactive.Components
open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open Avalonia
open Avalonia.Collections
open Avalonia.Controls
open Avalonia.Input
open Avalonia.Interactivity
open Avalonia.Layout
open Avalonia.Media
open Avalonia.FuncUI.Builder
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.VisualTree

module Search =

    // Fluent paints the inner border from theme brushes on hover and focus.
    // Those brushes are dark in the dark theme, so pin them (and the caret) to the light field.
    let private searchBoxResources () =
        let resources = ResourceDictionary()
        resources.Add("TextControlBackground", Brushes.White)
        resources.Add("TextControlBackgroundPointerOver", Brushes.White)
        resources.Add("TextControlBackgroundFocused", Brushes.White)
        resources.Add("TextControlForeground", Brushes.Black)
        resources.Add("TextControlForegroundPointerOver", Brushes.Black)
        resources.Add("TextControlForegroundFocused", Brushes.Black)
        resources

    let searchView onChange =
        Border.create [
            Border.background "LightGray"
            Border.horizontalAlignment HorizontalAlignment.Stretch
            Visual.clipToBounds false
            Border.child (
                StackPanel.create [
                    StackPanel.orientation Orientation.Vertical
                    StackPanel.children [
                        TextBlock.create [
                            TextBlock.text "Search"
                            TextBlock.foreground "Black"
                        ]
                        TextBox.create [
                            TextBox.minWidth 300.0
                            TextBox.background Brushes.White
                            TextBox.foreground Brushes.Black
                            StyledElement.resources (searchBoxResources ())
                            TextBox.onTextChanged onChange
                        ]
                    ]
                ]
            )
        ]