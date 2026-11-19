namespace BlastBeats.Domain

open System
open System.Threading.Tasks
open System.IO
open TagLib
open NAudio
open NAudio.Wave

module SongPlayer =
    open NAudio.SoundFile

    type CurrentPlayerState = 
    | Playing
    | Paused

    type SongPlayerState = {
        Player : WasapiPlayer option
        State : CurrentPlayerState
        Song : Songs.Song option
        CurrentSongIndex : int option
        // PreviousSong : Songs.Song option
        // NextSong : Songs.Song option
    } with
        static member Init() = {
            Player = None
            State = Paused
            Song = None
            CurrentSongIndex = None
            // PreviousSong = None
            // NextSong = None
        }

    let loadAndSetSongData songPath state =
        let song = Songs.loadSong songPath
        { state with Song = Some song }

    let private initPlayer (songPath : string) state =
        let reader = new SoundFileReader(songPath)
        let outputDevice = (new WasapiPlayerBuilder()).Build()
        outputDevice.Init reader
        outputDevice.Play()
        { state with Player = Some outputDevice; State = Playing }
            |> loadAndSetSongData songPath

    let playSong (songPath : string) state =        
        let updatePlayer() =
            match state.Player with
            | Some player ->
                match state.State with
                | Playing ->
                    player.Pause()
                    player.Stop()
                    player.Dispose()
                    initPlayer songPath state
                | Paused ->
                    player.Stop()
                    player.Dispose()
                    initPlayer songPath state
            | None -> initPlayer songPath state

        match state.Song with
        | None -> updatePlayer()
        | Some song ->
            if song.Path = songPath
            then state // idempotent if the song is the same
            else updatePlayer()
        
    let pauseSong state =
        state.Player
        |> Option.map (fun player ->
            player.Pause()
            { state with State = Paused }
        )
        |> Option.defaultValue state

    let resumeSong state =
        match state.Player, state.State with
        | Some player, CurrentPlayerState.Paused ->
            player.Play()
            { state with State = Playing }
        | _ -> state

    // let playNextSong state =
    //     match state.Player, state.NextSong with
    //     | Some player, Some nextSong ->
    //         if state.State = CurrentPlayerState.Playing
    //         then
    //             player.Pause()
    //             player.Stop()
    //             player.Dispose()
    //             initPlayer nextSong.Path state
    //         else 
    //             player.Stop()
    //             player.Dispose()
    //             initPlayer nextSong.Path state
    //     | None, Some nextSong ->
    //         initPlayer nextSong.Path state
    //     | _ -> state

    

