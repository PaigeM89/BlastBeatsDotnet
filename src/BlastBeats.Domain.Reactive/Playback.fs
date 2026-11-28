namespace BlastBeats.Domain.Reactive

open BlastBeats.Domain.Reactive.Types
open NAudio.SoundFile
open NAudio.Wave

[<Sealed>]
type Playback internal (player: WasapiPlayer option, state: SongPlayingState, song: Song option) =
    member _.State = state
    member _.Song = song
    member internal _.Player = player

module Playback =

    let none = Playback(None, SongPlayingState.Paused, None)

    let private stopDevice (playback: Playback) =
        match playback.Player with
        | None -> ()
        | Some player ->
            match playback.State with
            | SongPlayingState.Playing ->
                player.Pause()
                player.Stop()
                player.Dispose()
            | SongPlayingState.Paused ->
                player.Stop()
                player.Dispose()

    let private start (song: Song) =
        let reader = new SoundFileReader(song.Path)
        let outputDevice = (new WasapiPlayerBuilder()).Build()
        outputDevice.Init reader
        outputDevice.Play()
        Playback(Some outputDevice, SongPlayingState.Playing, Some song)

    // A second request for the song already loaded leaves pause and position alone.
    let play (song: Song) (playback: Playback) =
        match playback.Song with
        | Some current when current.Id = song.Id -> playback
        | _ ->
            stopDevice playback
            start song

    let pause (playback: Playback) =
        match playback.Player with
        | None -> playback
        | Some player ->
            player.Pause()
            Playback(Some player, SongPlayingState.Paused, playback.Song)

    let resume (playback: Playback) =
        match playback.Player, playback.State with
        | Some player, SongPlayingState.Paused ->
            player.Play()
            Playback(Some player, SongPlayingState.Playing, playback.Song)
        | _ -> playback

    let release (playback: Playback) =
        stopDevice playback
