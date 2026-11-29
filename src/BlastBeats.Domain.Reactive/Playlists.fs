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

    let tryFind playlistId masterPlaylist playlists =
        if masterPlaylist.Id = playlistId then
            Some masterPlaylist
        else
            playlists |> Array.tryFind (fun playlist -> playlist.Id = playlistId)

    let songsInOrder playlist (librarySongs : Song array) =
        let byId =
            librarySongs
            |> Array.map (fun s -> s.Id, s)
            |> Map.ofArray
        playlist.SongIds
        |> Array.choose (fun id -> Map.tryFind id byId)

    let tryGetNextSong (songs : Song array) (song : Song) =
        match songs |> Array.tryFindIndex (fun queued -> queued.Id = song.Id) with
        | Some i when i + 1 < songs.Length -> Some songs[i + 1]
        | _ -> None

    let tryGetPreviousSong (songs : Song array) (song : Song) =
        match songs |> Array.tryFindIndex (fun queued -> queued.Id = song.Id) with
        | Some i when i > 0 -> Some songs[i - 1]
        | _ -> None

    let createMasterPlaylist songs =
        { Playlist.Create songs with
            Name = "All Songs"
        }