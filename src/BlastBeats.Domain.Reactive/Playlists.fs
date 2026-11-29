namespace BlastBeats.Domain.Reactive

open System
open System.IO
open BlastBeats.Domain.Reactive.Types

module Playlists =

    let nameWithSongCount playlist = sprintf $"{playlist.Name} (%d{playlist.SongIds |> Array.length} songs)"

    let createNew () =
        { Playlist.Empty() with
            Name = "New Playlist"
        }

    let add playlist playlists =
        Array.append playlists [| playlist |]

    let rename playlistId name playlists =
        playlists
        |> Array.map (fun playlist ->
            if playlist.Id = playlistId then { playlist with Name = name } else playlist
        )

    // Append ids that are not already present, keeping the caller's order.
    let addSongs playlistId songIds playlists =
        playlists
        |> Array.map (fun playlist ->
            if playlist.Id <> playlistId then
                playlist
            else
                let added =
                    songIds
                    |> Array.fold
                        (fun (seen, acc) id ->
                            if Set.contains id seen then
                                seen, acc
                            else
                                Set.add id seen, id :: acc)
                        (Set.ofArray playlist.SongIds, [])
                    |> snd
                    |> List.rev
                    |> Array.ofList
                { playlist with SongIds = Array.append playlist.SongIds added }
        )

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