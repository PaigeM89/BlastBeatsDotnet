namespace BlastBeats.Domain

open System

module AppState =
    open BlastBeats.Domain
    open BlastBeats.Domain.SongPlayer

    type FilteredPlaylist = {
        Name : string
        Id : Guid
        SongIds : uint64 array
    } with
        static member New() = {
            Name = "New Playlist"
            Id = Guid.NewGuid()
            SongIds = [||]
        }

    type AppState = {
        SongPlayer : SongPlayerState
        MasterSongList : Songs.Song array
        FilteredPlaylists : FilteredPlaylist array
        CurrentlyPlayingPlaylistId : Guid option
        CurrentlyViewingPlaylistId : Guid option
    } with
        static member Init() = {
            SongPlayer = SongPlayerState.Init()
            MasterSongList = [||]
            FilteredPlaylists = [||]
            CurrentlyPlayingPlaylistId = None
            CurrentlyViewingPlaylistId = None
        }

        member this.GetMasterSongPlaylist() = 
            {
                Name = "All Songs"
                Id = Guid.Empty
                SongIds = this.MasterSongList |> Array.map (fun s -> s.Id)
            }

        member this.AllPlaylists = 
            Array.append [|this.GetMasterSongPlaylist() |] this.FilteredPlaylists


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
                FilteredPlaylists = [||]
                CurrentlyPlayingPlaylistId = None
                CurrentlyViewingPlaylistId = None
            }
            |> filterAndSetMasterSongList masterSongList
        
        return appState
    }

    let setMasterSongList masterSongList appState =
        { appState with MasterSongList = masterSongList }

    let addNewPlaylist appState = 
        let playlists = Array.append appState.FilteredPlaylists [| (FilteredPlaylist.New()) |]
        { appState with FilteredPlaylists = playlists }

    let setCurrentPlayingSong (song : Songs.Song) songIndex appState =
        let newPlayer = 
            { playSong song.Path appState.SongPlayer with
                CurrentSongIndex = Some songIndex
            }
        { appState with SongPlayer = newPlayer }
