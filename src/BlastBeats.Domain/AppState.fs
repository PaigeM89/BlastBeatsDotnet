namespace BlastBeats.Domain

open System

module AppState =
    open BlastBeats.Domain
    open BlastBeats.Domain.SongPlayer

    type AppState = {
        SongPlayer : SongPlayerState
        CurrentlyPlayingPlaylistId : Guid option
        CurrentlyViewingPlaylistId : Guid option
    } with
        static member Init() = {
            SongPlayer = SongPlayerState.Init()
            CurrentlyPlayingPlaylistId = None
            CurrentlyViewingPlaylistId = None
        }