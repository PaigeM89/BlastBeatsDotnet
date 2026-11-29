namespace BlastBeats.Domain.Reactive

open System
open System.IO
open BlastBeats.Domain.Reactive.Types

module Playlists =
    let thing = 0

    let nameWithSongCount playlist = sprintf $"{playlist.Name} (%d{playlist.SongIds |> Array.length} songs)"

    let tryGetNextSongId playlist songId =
        match Array.tryFindIndex songId playlist with
        | Some i when i + 1 < Array.length playlist -> Some (i + 1)
        | _ -> None
    
    let tryGetPreviousSongId playlist songId = 
        match Array.tryFindIndex songId playlist with
        | Some i when i > 0 -> i - 1 |> Some
        | _ -> None

    let createMasterPlaylist songs =
        { Playlist.Create songs with
            Name = "All Songs"
        }