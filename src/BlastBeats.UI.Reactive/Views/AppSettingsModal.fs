namespace BlastBeats.UI.Reactive.Views

open Avalonia.Controls
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Media
open BlastBeats.Domain.Reactive.Types

module AppSettingsModal =

    let view (settings : AppSettings) (isOpen : bool) (onBrowse : unit -> unit) (onClose : unit -> unit) : IView =
        Border.create [
            Border.isVisible isOpen
            Border.horizontalAlignment HorizontalAlignment.Stretch
            Border.verticalAlignment VerticalAlignment.Stretch
            Border.background "#80000000"
            Border.isHitTestVisible isOpen
            Border.child (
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
                        StackPanel.create [
                            StackPanel.spacing 12.0
                            StackPanel.children [
                                TextBlock.create [
                                    TextBlock.text "Preferences"
                                    TextBlock.fontSize 18.0
                                    TextBlock.fontWeight FontWeight.SemiBold
                                    TextBlock.foreground "White"
                                ]
                                TextBlock.create [
                                    TextBlock.foreground "White"
                                    TextBlock.textWrapping TextWrapping.Wrap
                                    TextBlock.text (
                                        match settings.SourceDirectory with
                                        | None -> "No music directory set"
                                        | Some directory -> $"Current directory:\n%s{directory}"
                                    )
                                ]
                                Button.create [
                                    Button.content "Set music directory..."
                                    Button.horizontalAlignment HorizontalAlignment.Left
                                    Button.onClick (fun _ -> onBrowse ())
                                ]
                                Button.create [
                                    Button.content "Save and close"
                                    Button.horizontalAlignment HorizontalAlignment.Left
                                    Button.onClick (fun _ -> onClose ())
                                ]
                            ]
                        ]
                    )
                ]
            )
        ]
        :> IView
