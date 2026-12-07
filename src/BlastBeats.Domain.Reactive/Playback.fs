namespace BlastBeats.Domain.Reactive

open System
open System.IO
open BlastBeats.Domain.Reactive.Types
open NAudio.SoundFile
open NAudio.Wave

type Playback = {
    Player : WasapiPlayer option
    /// The stream and reader for the current song, wrapped in a single disposable for convenience.
    CurrentSongDataStreams : IDisposable option
    /// PlaybackStopped subscription. Disposed before Stop so a skip does not
    /// advance the queue. Pause and resume copy this reference.
    Ended : IDisposable option
    State : SongPlayingState
    Song : Song option
} with
    static member Default() = {
        Player = None
        CurrentSongDataStreams = None
        Ended = None
        State = SongPlayingState.Paused
        Song = None
    }

    static member Start player source ended song = {
        Player = Some player
        CurrentSongDataStreams = Some source
        Ended = Some ended
        State = SongPlayingState.Playing
        Song = Some song
    }

    static member Failed song = {
        Player = None
        CurrentSongDataStreams = None
        Ended = None
        State = SongPlayingState.Paused
        Song = Some song
    }

    member this.Pause() = { this with State = SongPlayingState.Paused }
    member this.Play() = { this with State = SongPlayingState.Playing }

module Playback =
  
    let private openSong (path : string) =
        // sf_open decodes the path as the ANSI code page, so a UTF-8 path with
        // characters like á is reported as file-not-found. The stream constructor
        // never passes the filename to libsndfile.
        let stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)
        try
            let reader = new SoundFileReader(stream)
            let mutable disposed = false
            let source =
                { new IDisposable with
                    member _.Dispose() =
                        if not disposed then
                            disposed <- true
                            reader.Dispose()
                            stream.Dispose() }
            source, reader
        with
        | _ ->
            stream.Dispose()
            reraise()

    let private stopDevice (playback: Playback) =
        // Drop the handler before Stop(). Stop() raises PlaybackStopped, and
        // that event is also how a finished song advances the queue.
        match playback.Ended with
        | None -> ()
        | Some ended -> ended.Dispose()
        match playback.Player with
        | None -> ()
        | Some player ->
            if player.PlaybackState = PlaybackState.Playing then
                player.Pause()
            if player.PlaybackState <> PlaybackState.Stopped then
                player.Stop()
            player.Dispose()
        match playback.CurrentSongDataStreams with
        | None -> ()
        | Some source -> source.Dispose()

    let private toScalar (volume : byte) = float32 volume / 100.0f

    let private start (song: Song) (volume: byte) (onEnded: unit -> unit) =
        try
            let source, reader = openSong song.Path
            let outputDevice = (new WasapiPlayerBuilder()).Build()
            let ended = outputDevice.PlaybackStopped.Subscribe(fun _ -> onEnded ())
            let started = Playback.Start outputDevice source ended song
            try
                outputDevice.Init reader
                // Session volume is only guaranteed to exist after Init.
                outputDevice.Volume <- toScalar volume
                outputDevice.Play()
                started
            with
            | _ ->
                ended.Dispose()
                outputDevice.Dispose()
                source.Dispose()
                reraise()
        with
        | ex ->
            printfn "Error starting song %A" song
            printfn "%s" ex.Message
            Playback.Failed song

    // A second request for the song already loaded leaves pause and position alone.
    // The same song with no device starts again, so Play works after the queue stops.
    let play (song: Song) (volume: byte) (onEnded: unit -> unit) (playback: Playback) =
        match playback.Song, playback.Player with
        | Some current, Some _ when current.Id = song.Id -> playback
        | _ ->
            stopDevice playback
            start song volume onEnded

    let setVolume (volume: byte) (playback: Playback) =
        match playback.Player with
        | None -> ()
        | Some player ->
            try player.Volume <- toScalar volume
            with ex -> printfn "Error setting volume: %s" ex.Message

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

    