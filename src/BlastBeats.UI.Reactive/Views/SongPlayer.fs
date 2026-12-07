namespace BlastBeats.UI.Reactive.Views

open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
open Avalonia.Controls.Primitives
open Avalonia.Controls.Templates
open Avalonia.Styling
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Input
open Avalonia.Layout
open Avalonia.Media
open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open BlastBeats.UI.Reactive.Components
open Optris.Icons.Avalonia

module SongPlayer =
    open Avalonia.FuncUI.Types

    let private playIcon () =
        Icon.create [
            Icon.value "fa7-solid fa7-play"
            Icon.fontSize 20.0
            Icon.foreground Brushes.Black
        ]

    let private pauseIcon () =
        Icon.create [
            Icon.value "fa7-solid fa7-pause"
            Icon.fontSize 20.0
            Icon.foreground Brushes.Black
        ]

    let previousSongIcon =
        Icon.create [
            Icon.value "fa7-solid fa7-backward"
            Icon.fontSize 10.0
            Icon.foreground Brushes.Black
        ]

    let private nextSongIcon =
        Icon.create [
            Icon.value "fa7-solid fa7-forward"
            Icon.fontSize 10.0
            Icon.foreground Brushes.Black
        ]

    let private buttonSize = 60.0

    // Padding keeps the shadow inside the layout slot so a parent cannot slice it off.
    let private shadowRoom = 18.0

    let private playPauseShadow() = BoxShadow.Parse("0 6 12 0 #66000000")

    // The Fluent button theme repaints the presenter on hover and press.
    // Keep those fills transparent so the circle behind the button stays visible.
    let private playPauseResources () =
        let resources = ResourceDictionary()
        resources.Add("ButtonBackgroundPointerOver", Brushes.Transparent)
        resources.Add("ButtonBackgroundPressed", Brushes.Transparent)
        resources

    // Hover stays on the control so the song grid is not rebuilt when the pointer moves.
    let private playPauseHoverStyle() =
        let style = Style(fun s -> s.OfType<Border>().Class("play-pause-face").Class(":pointerover"))
        style.Setters.Add(Setter(Border.BackgroundProperty, Brushes.CadetBlue))
        style

    let createTextLine str =
        TextBlock.create [
            TextBlock.foreground Colors.Black
            TextBlock.textAlignment TextAlignment.Center
            TextBlock.text str
        ]

    let private smallButton onClick (icon : IView<Icon>) =
        let buttonSize = buttonSize / 2.0
        Border.create [
            Decorator.padding (shadowRoom / 2.0)
            Visual.clipToBounds false
            Border.background Brushes.Transparent
            Border.styles [ (playPauseHoverStyle() :> IStyle) ]
            Border.child (
                Border.create [
                    Border.classes [ "play-pause-face" ]
                    Border.width buttonSize
                    Border.height buttonSize
                    Border.cornerRadius (CornerRadius(buttonSize / 2.0))
                    Border.background Brushes.DarkGray
                    Border.boxShadow (playPauseShadow())
                    Border.horizontalAlignment HorizontalAlignment.Center
                    Border.verticalAlignment VerticalAlignment.Center
                    Visual.clipToBounds false
                    Border.child (
                        Button.create [
                            Button.background Brushes.Transparent
                            StyledElement.resources (playPauseResources ())
                            TemplatedControl.borderThickness (Thickness 0.0)
                            TemplatedControl.padding 0.0
                            Layoutable.horizontalAlignment HorizontalAlignment.Stretch
                            Layoutable.verticalAlignment VerticalAlignment.Stretch
                            ContentControl.horizontalContentAlignment HorizontalAlignment.Center
                            ContentControl.verticalContentAlignment VerticalAlignment.Center
                            Button.content icon
                            Button.onClick (fun _ -> onClick ())
                        ]
                    )
                ]
            )
        ]

    let private previousSongButton onPreviousClick = smallButton onPreviousClick previousSongIcon

    let private nextSongButton onClick = smallButton onClick nextSongIcon
        // let buttonSize = buttonSize / 2.0
        // Border.create [
        //     Decorator.padding (shadowRoom / 2.0)
        //     Visual.clipToBounds false
        //     Border.background Brushes.Transparent
        //     Border.styles [ (playPauseHoverStyle() :> IStyle) ]
        //     Border.child (
        //         Border.create [
        //             Border.classes [ "play-pause-face" ]
        //             Border.width buttonSize
        //             Border.height buttonSize
        //             Border.cornerRadius (CornerRadius(buttonSize / 2.0))
        //             Border.background Brushes.DarkGray
        //             Border.boxShadow (playPauseShadow())
        //             Border.horizontalAlignment HorizontalAlignment.Center
        //             Border.verticalAlignment VerticalAlignment.Center
        //             Visual.clipToBounds false
        //             Border.child (
        //                 Button.create [
        //                     Button.background Brushes.Transparent
        //                     StyledElement.resources (playPauseResources ())
        //                     TemplatedControl.borderThickness (Thickness 0.0)
        //                     TemplatedControl.padding 0.0
        //                     Layoutable.horizontalAlignment HorizontalAlignment.Stretch
        //                     Layoutable.verticalAlignment VerticalAlignment.Stretch
        //                     ContentControl.horizontalContentAlignment HorizontalAlignment.Center
        //                     ContentControl.verticalContentAlignment VerticalAlignment.Center
        //                     Button.content nextSongIcon
        //                     Button.onClick (fun _ -> onClick ())
        //                 ]
        //             )
        //         ]
        //     )
        // ]

    let private pausePlayButton (icon : Types.IView) (tip : string) (onToggle : unit -> unit) =
        Border.create [
            Decorator.padding shadowRoom
            Visual.clipToBounds false
            Border.background Brushes.Transparent
            Border.styles [ (playPauseHoverStyle() :> IStyle) ]
            Border.child (
                Border.create [
                    Border.classes [ "play-pause-face" ]
                    Border.width buttonSize
                    Border.height buttonSize
                    Border.cornerRadius (CornerRadius(buttonSize / 2.0))
                    Border.background Brushes.DarkGray
                    Border.boxShadow (playPauseShadow())
                    Border.horizontalAlignment HorizontalAlignment.Center
                    Border.verticalAlignment VerticalAlignment.Center
                    Visual.clipToBounds false
                    Border.child (
                        Button.create [
                            Button.background Brushes.Transparent
                            StyledElement.resources (playPauseResources ())
                            TemplatedControl.borderThickness (Thickness 0.0)
                            TemplatedControl.padding 0.0
                            Layoutable.horizontalAlignment HorizontalAlignment.Stretch
                            Layoutable.verticalAlignment VerticalAlignment.Stretch
                            ContentControl.horizontalContentAlignment HorizontalAlignment.Center
                            ContentControl.verticalContentAlignment VerticalAlignment.Center
                            Button.content icon
                            Control.tip tip
                            Button.onClick (fun _ -> onToggle ())
                        ]
                    )
                ]
            )
        ]

    let songPlayerView (playback : Playback) (onToggle : unit -> unit) previousSong nextSong =
        Border.create [
            Border.background "LightGray"
            Border.horizontalAlignment HorizontalAlignment.Stretch
            Border.minHeight (buttonSize + shadowRoom * 2.0)
            Visual.clipToBounds false
            Border.child (
                StackPanel.create [
                    StackPanel.orientation Orientation.Horizontal
                    StackPanel.horizontalAlignment HorizontalAlignment.Center
                    StackPanel.verticalAlignment VerticalAlignment.Center
                    Visual.clipToBounds false
                    StackPanel.children [
                        Border.create [
                            Border.cornerRadius 12.0
                            Border.clipToBounds true
                            Border.minWidth 300.0
                            Border.minHeight 40.0
                            Border.background Colors.AliceBlue
                            Border.child (
                                match playback.Song with
                                | None ->
                                    TextBlock.create [
                                        TextBlock.foreground Colors.Black
                                        TextBlock.horizontalAlignment HorizontalAlignment.Center
                                        TextBlock.verticalAlignment VerticalAlignment.Center
                                        TextBlock.text "---\n---\n---"
                                    ]
                                | Some song ->
                                    TextBlock.create [
                                        TextBlock.foreground Colors.Black
                                        TextBlock.textAlignment TextAlignment.Center
                                        TextBlock.horizontalAlignment HorizontalAlignment.Center
                                        TextBlock.verticalAlignment VerticalAlignment.Center
                                        TextBlock.text $"%s{song.Title}\n%s{song.Artist}\n%s{song.Album}"
                                    ]
                            )
                        ]
                        StackPanel.create [
                            StackPanel.orientation Orientation.Horizontal
                            Visual.clipToBounds false
                            StackPanel.children [
                                if playback.Song.IsSome then previousSongButton previousSong
                                if playback.Song.IsSome then
                                    match playback.State with
                                    | Playing -> pausePlayButton (pauseIcon ()) "Pause" onToggle
                                    | Paused -> pausePlayButton (playIcon ()) "Play" onToggle
                                if playback.Song.IsSome then nextSongButton nextSong
                            ]
                        ]
                    ]

                ]
            )
        ]
