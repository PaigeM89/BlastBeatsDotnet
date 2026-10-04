namespace BlastBeats.Domain

open System

module AppState =

    type State = {
        CurrentlyPlayingSongPath : string option
        CurrentlyPlayingPlaylistId : Guid option
        CurrentlyViewingPlaylistId : Guid option
    } with
        static member Init() = {
            CurrentlyPlayingSongPath = None
            CurrentlyPlayingPlaylistId = None
            CurrentlyViewingPlaylistId = None
        }