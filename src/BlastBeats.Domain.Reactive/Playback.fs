namespace BlastBeats.Domain.Reactive

open BlastBeats.Domain.Reactive.Types
open NAudio.SoundFile
open NAudio.Wave

type Playback = {
    Player : WasapiPlayer option
    State : SongPlayingState
    Song : Song option
    /// A flag to determine if the OnEnded action should be invoked.
    mutable SuppressEnded : bool
} with
    static member Default() = {
        Player = None
        State = SongPlayingState.Paused
        Song = None
        SuppressEnded = false
    }

    static member Start player song suppressEnded = {
        Player = Some player
        State = SongPlayingState.Playing
        Song = Some song
        SuppressEnded = suppressEnded
    }

    member this.Pause() = { this with State = SongPlayingState.Paused }
    member this.Play() = { this with State = SongPlayingState.Playing }

module Playback =

    let private stopDevice (playback: Playback) =
        match playback.Player with
        | None -> ()
        | Some player ->
            // Stop() also raises PlaybackStopped. Suppress that so a song change
            // or shutdown does not advance the queue.
            playback.SuppressEnded <- true
            if player.PlaybackState = PlaybackState.Playing then
                player.Pause()
            if player.PlaybackState <> PlaybackState.Stopped then
                player.Stop()
            player.Dispose()

    let private start (playback : Playback) (song: Song) (onEnded: unit -> unit) =
        let reader = new SoundFileReader(song.Path)
        let outputDevice = (new WasapiPlayerBuilder()).Build()
        // Raised on the audio thread when the reader ends, and also after Stop().
        outputDevice.PlaybackStopped.Add(fun args ->
            if not playback.SuppressEnded || isNull args.Exception then
                onEnded ()
            )
        outputDevice.Init reader
        outputDevice.Play()
        Playback.Start outputDevice song false

    // A second request for the song already loaded leaves pause and position alone.
    // The same song with no device starts again, so Play works after the queue stops.
    let play (song: Song) (onEnded: unit -> unit) (playback: Playback) =
        match playback.Song, playback.Player with
        | Some current, Some _ when current.Id = song.Id -> playback
        | _ ->
            stopDevice playback
            start playback song onEnded

    let pause (playback: Playback) =
        match playback.Player with
        | None -> playback
        | Some player ->
            player.Pause()
            playback.Pause()
            

    let resume (playback: Playback) =
        match playback.Player, playback.State with
        | Some player, SongPlayingState.Paused ->
            player.Play()
            playback.Play()
        | _ -> playback

    // The device has already stopped at the end of the last row.
    let complete (playback: Playback) =
        stopDevice playback
        { playback with
            Player = None
            State = SongPlayingState.Paused }

    let release (playback: Playback) =
        stopDevice playback
