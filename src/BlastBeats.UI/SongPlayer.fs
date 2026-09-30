namespace BlastBeats.UI

open BlastBeats.Domain.Songs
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
            TextBlock.create [
                TextBlock.text $"Song: {selectedSongPath.Current}"
            ]
        )
