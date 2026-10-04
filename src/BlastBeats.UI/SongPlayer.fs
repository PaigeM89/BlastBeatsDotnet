namespace BlastBeats.UI

open BlastBeats.Domain.Songs
open BlastBeats.Domain.SongPlayer
open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
open Avalonia.Controls.Templates
open Avalonia.Styling
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Layout

module SongPlayer =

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
                | Some { Title = title } ->
                    TextBlock.create [ TextBlock.text $"Song: %s{title}" ]
                | None -> TextBlock.create []
            let songArtist =
                match player.Current.Song with
                | Some { Artist = artist } ->
                    TextBlock.create [ TextBlock.text $"Artist: %s{artist}" ]
                | None -> TextBlock.create []
            let album =
                match player.Current.Song with
                | Some { Album = album } ->
                    TextBlock.create [ TextBlock.text $"Album: %s{album}" ]
                | None -> TextBlock.create []

            let pausePlayButton =
                match player.Current.State with
                | Playing ->
                    Button.create [
                        Button.content "Pause"
                        Button.onClick (fun _ -> pauseSong())
                    ]
                | Paused ->
                    Button.create [
                        Button.content "Play"
                        Button.onClick (fun _ -> resumeSong())
                    ]

            Border.create [
                Border.background "DarkGray"
                Border.horizontalAlignment HorizontalAlignment.Center
                Border.minHeight 40.0
                Border.child (
                    StackPanel.create [
                        StackPanel.orientation Orientation.Horizontal
                        StackPanel.children [
                            StackPanel.create [
                                StackPanel.orientation Orientation.Vertical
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
