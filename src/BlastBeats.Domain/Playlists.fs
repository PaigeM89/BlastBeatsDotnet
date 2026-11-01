namespace BlastBeats.Domain

open System
open System.IO
open TagLib

(*
I don't think I need this file any more
*)

module Playlists =
    open Songs

    type FilteredPlaylist = {
        Name : string
        SongIds : uint64 array
    }

    type Playlist =
    | AllSongs
    | FilteredPlaylist of FilteredPlaylist

    type MasterSongList = {
        Songs : Song array
        Playlist : Playlist
    } with
        static member Empty() =
            {
                Songs = [||]
                Playlist = AllSongs
            }

    let getSongs masterSongList =
        match masterSongList.Playlist with
        | AllSongs -> masterSongList.Songs
        | FilteredPlaylist filter ->
            masterSongList.Songs
            |> Array.filter (fun song ->
                Array.contains song.Id filter.SongIds
            )

