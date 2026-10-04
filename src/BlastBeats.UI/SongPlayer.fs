namespace BlastBeats.UI

open BlastBeats.Domain.Songs
open BlastBeats.Domain.SongPlayer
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
open Avalonia.Layout
open Avalonia.Media

module SongPlayer =

    let private mediaIcon (geometry : string) =
        Path.create [
            Layoutable.width 12.0
            Layoutable.height 12.0
            Shape.stretch Stretch.Uniform
            Shape.fill Brushes.Black
            Path.data (Geometry.Parse geometry)
        ]

    let private playIcon () = mediaIcon "M0,0 L0,12 L10,6 Z"
    let private pauseIcon () = mediaIcon "M1,0 H4 V12 H1 Z M7,0 H10 V12 H7 Z"

    // The Fluent button theme paints :pointerover on the inner presenter from this
    // resource, which overrides Button.Background for the hover state.
    let private playPauseResources () =
        let resources = ResourceDictionary()
        resources.Add("ButtonBackgroundPointerOver", Brushes.CadetBlue)
        resources

    let createTextLine str =
        TextBlock.create [
            TextBlock.foreground Colors.Black
            TextBlock.textAlignment TextAlignment.Center
            TextBlock.text str
        ]

    let view (selectedSongPath : IReadable<string>) =
        Component.create ("songplayer", fun ctx ->
            let selectedSongPath = ctx.usePassedRead selectedSongPath
            let player = ctx.useState <| SongPlayerState.Init()

            let triggers = [ EffectTrigger.AfterChange selectedSongPath ]
            let f() =
                let newPlayer = playSong selectedSongPath.Current player.Current
                player.Set newPlayer
            ctx.useEffect(
                f, triggers
            )

            let pauseSong() = pauseSong player.Current |> player.Set
            let resumeSong() = resumeSong player.Current |> player.Set

            let songTitle =
                match player.Current.Song with
                | Some { Title = title } -> title |> createTextLine
                | None -> "---" |> createTextLine
            let songArtist =
                match player.Current.Song with
                | Some { Artist = artist } -> artist |> createTextLine
                | None -> "---" |> createTextLine
            let album =
                match player.Current.Song with
                | Some { Album = album } -> album |> createTextLine
                | None -> "---" |> createTextLine

            let pausePlayButton =
                match player.Current.State with
                | Playing ->
                    Button.create [
                        Button.background Brushes.DarkGray
                        StyledElement.resources (playPauseResources ())
                        Layoutable.width 36.0
                        TemplatedControl.padding 4.0
                        Button.content (pauseIcon ())
                        Control.tip "Pause"
                        Button.onClick (fun _ -> pauseSong())
                    ]
                | Paused ->
                    Button.create [
                        Button.background Brushes.DarkGray
                        StyledElement.resources (playPauseResources ())
                        Layoutable.width 36.0
                        TemplatedControl.padding 4.0
                        Button.content (playIcon ())
                        Control.tip "Play"
                        Button.onClick (fun _ -> resumeSong())
                    ]

            Border.create [
                Border.background "LightGray"
                Border.horizontalAlignment HorizontalAlignment.Stretch
                Border.minHeight 40.0
                Border.child (
                    StackPanel.create [
                        StackPanel.orientation Orientation.Horizontal
                        StackPanel.horizontalAlignment HorizontalAlignment.Center
                        StackPanel.verticalAlignment VerticalAlignment.Center
                        StackPanel.children [
                            StackPanel.create [
                                StackPanel.minWidth 200.0
                                StackPanel.orientation Orientation.Vertical
                                StackPanel.background Colors.AliceBlue
                                StackPanel.children [
                                    songTitle
                                    songArtist
                                    album
                                ]
                            ]
                            StackPanel.create [
                                StackPanel.orientation Orientation.Horizontal
                                StackPanel.children [
                                    if player.Current.Song.IsSome then pausePlayButton
                                ]
                            ]
                        ]
                        
                    ]
                )
            ]
        )
