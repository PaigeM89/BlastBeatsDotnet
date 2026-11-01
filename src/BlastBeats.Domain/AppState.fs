namespace BlastBeats.Domain

open System

module AppState =
    open BlastBeats.Domain
    open BlastBeats.Domain.SongPlayer

    type FilteredPlaylist = {
        Name : string
        Id : Guid
        SongIds : uint64 array
    }

    type Playlist =
    | AllSongs
    // | SearchResultPlaylist
    | FilteredPlaylist of FilteredPlaylist

    type AppState = {
        SongPlayer : SongPlayerState
        MasterSongList : Songs.Song array
        Playlists : Playlist array
        CurrentlyPlayingPlaylistId : Guid option
        CurrentlyViewingPlaylistId : Guid option
    } with
        static member Init() = {
            SongPlayer = SongPlayerState.Init()
            MasterSongList = [||]
            Playlists = [||]
            CurrentlyPlayingPlaylistId = None
            CurrentlyViewingPlaylistId = None
        }

    let filterAndSetMasterSongList songResults (appState : AppState) =
        let filteredSongList =
            songResults
            |> Array.choose (fun songResult ->
                match songResult with
                | Ok s -> Some s
                | Error e ->
                    printfn "%A" e
                    None
            )
        { appState with MasterSongList = filteredSongList }

    let initAppState sourceDir = async {
        let! masterSongList = Songs.loadSongsFromDirectory sourceDir
        let appState =
            {
                SongPlayer = SongPlayerState.Init()
                MasterSongList = [||]
                Playlists = [||]
                CurrentlyPlayingPlaylistId = None
                CurrentlyViewingPlaylistId = None
            }
            |> filterAndSetMasterSongList masterSongList
        
        return appState
    }

    let setMasterSongList masterSongList appState =
        { appState with MasterSongList = masterSongList }