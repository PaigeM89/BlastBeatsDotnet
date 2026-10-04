namespace BlastBeats.UI

open BlastBeats.Domain.Songs
open BlastBeats.Domain.SongPlayer
open BlastBeats.Domain.AppState
open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
open Avalonia.Controls.Primitives
open Avalonia.Controls.Shapes
open Avalonia.Controls.Templates
open Avalonia.Styling
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Input
open Avalonia.Layout
open Avalonia.Media

module SongPlayer =

    let private mediaIcon (geometry : string) =
        Path.create [
            Layoutable.width 20.0
            Layoutable.height 20.0
            Layoutable.margin (Thickness(4.0, 0.0, 0.0, 0.0))
            Shape.stretch Stretch.Uniform
            Shape.fill Brushes.Black
            Layoutable.horizontalAlignment HorizontalAlignment.Center
            Layoutable.verticalAlignment VerticalAlignment.Center
            Path.data (Geometry.Parse geometry)
        ]

    let private playIcon () = mediaIcon "M0,0 L0,12 L10,6 Z"
    let private pauseIcon () = mediaIcon "M1,0 H4 V12 H1 Z M7,0 H10 V12 H7 Z"

    let private buttonSize = 60.0

    // Padding keeps the shadow inside the layout slot so a parent cannot slice it off.
    let private shadowRoom = 18.0

    let private playPauseShadow = BoxShadow.Parse("0 6 12 0 #66000000")

    // The Fluent button theme repaints the presenter on hover and press.
    // Keep those fills transparent so the circle behind the button stays visible.
    let private playPauseResources () =
        let resources = ResourceDictionary()
        resources.Add("ButtonBackgroundPointerOver", Brushes.Transparent)
        resources.Add("ButtonBackgroundPressed", Brushes.Transparent)
        resources

    let createTextLine str =
        TextBlock.create [
            TextBlock.foreground Colors.Black
            TextBlock.textAlignment TextAlignment.Center
            TextBlock.text str
        ]

    let view (appState : IWritable<AppState>) (selectedSongPath : IReadable<string>) =
        Component.create ("songplayer", fun ctx ->
            let appState = ctx.usePassed appState
            // it is much harder to know when to reset or change the song when this property is wrapped by another object,
            // so tracking it directly lets us know when an action is intended vs. not intended
            let selectedSongPath = ctx.usePassedRead selectedSongPath

            let triggers = [ EffectTrigger.AfterChange selectedSongPath ]
            let f() =
                let newPlayer = playSong selectedSongPath.Current appState.Current.SongPlayer
                { appState.Current with SongPlayer = newPlayer } |> appState.Set
            ctx.useEffect(
                f, triggers
            )

            // Read player.Current when clicked. A handler captured from an earlier
            // render would otherwise keep pausing after the icon has switched to Play.
            let togglePlayback () =
                match appState.Current.SongPlayer.State with
                | Playing -> 
                    let newPlayer = BlastBeats.Domain.SongPlayer.pauseSong appState.Current.SongPlayer
                    { appState.Current with SongPlayer = newPlayer } |> appState.Set
                | Paused ->
                    let newPlayer = BlastBeats.Domain.SongPlayer.resumeSong appState.Current.SongPlayer
                    { appState.Current with SongPlayer = newPlayer } |> appState.Set

            let isPlayPauseHovered = ctx.useState false
            let playPauseFace =
                if isPlayPauseHovered.Current then Brushes.CadetBlue else Brushes.DarkGray

            let pausePlayButton (icon : Types.IView) (tip : string) =
                Border.create [
                    Decorator.padding shadowRoom
                    Visual.clipToBounds false
                    Border.background Brushes.Transparent
                    Border.child (
                        Border.create [
                            Border.width buttonSize
                            Border.height buttonSize
                            Border.cornerRadius (CornerRadius(buttonSize / 2.0))
                            Border.background playPauseFace
                            Border.boxShadow playPauseShadow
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
                                    InputElement.onPointerEntered (fun _ -> isPlayPauseHovered.Set true)
                                    InputElement.onPointerExited (fun _ -> isPlayPauseHovered.Set false)
                                    Button.content icon
                                    Control.tip tip
                                    Button.onClick (fun _ -> togglePlayback ())
                                ]
                            )
                        ]
                    )
                ]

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
                                    match appState.Current.SongPlayer.Song with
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
                                    if appState.Current.SongPlayer.Song.IsSome then
                                        match appState.Current.SongPlayer.State with
                                        | Playing -> pausePlayButton (pauseIcon ()) "Pause"
                                        | Paused -> pausePlayButton (playIcon ()) "Play"
                                ]
                            ]
                        ]
                        
                    ]
                )
            ]
        )
