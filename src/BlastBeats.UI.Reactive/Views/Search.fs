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
open Avalonia.FuncUI.Builder
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.VisualTree

module Search =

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
                            TextBox.background "White"
                            TextBox.onTextChanged onChange
                        ]
                    ]
                ]
            )
        ]