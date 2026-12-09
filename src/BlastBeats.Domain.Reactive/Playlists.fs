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

    let replace newPlaylist playlists =
        playlists
        |> Array.map (fun playlist ->
            if playlist.Id = newPlaylist.Id then newPlaylist else playlist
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

    // Empty text shows the whole playlist. Otherwise any of the four fields may contain the text.
    let matchesSearch (query : string) (song : Song) =
        let query = if isNull query then "" else query.Trim()
        if query.Length = 0 then
            true
        else
            let contains (value : string) =
                not (isNull value)
                && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
            contains song.Title
            || contains song.Artist
            || contains song.Album
            || song.Genres |> List.exists contains

    let songsInAddedOrder playlist (librarySongs : Song array) =
        let byId =
            librarySongs
            |> Array.map (fun s -> s.Id, s)
            |> Map.ofArray
        playlist.SongIds
        |> Array.choose (fun id -> Map.tryFind id byId)

    // SongIds stays in addition order; sorting is only applied on read so clearing the rules restores it.
    let sortedSongs playlist (librarySongs : Song array) =
        songsInAddedOrder playlist librarySongs
        |> Sorting.sortSongs playlist.Sorting

    let tryGetFirstSong (isEnabled : Song -> bool)  songs = songs |> Seq.tryFind isEnabled

    // Disabled songs stay in the queue but are passed over when advancing.
    let tryGetNextSong (isEnabled : Song -> bool) (songs : Song array) (song : Song) =
        match songs |> Array.tryFindIndex (fun queued -> queued.Id = song.Id) with
        | None -> None
        | Some start ->
            seq { start + 1 .. songs.Length - 1 }
            |> Seq.map (fun index -> songs[index])
            |> Seq.tryFind isEnabled

    let tryGetPreviousSong (isEnabled : Song -> bool) (songs : Song array) (song : Song) =
        match songs |> Array.tryFindIndex (fun queued -> queued.Id = song.Id) with
        | None -> None
        | Some start ->
            let seqEnd = start - 1 |> max 0
            seq { 0 .. seqEnd }
            |> Seq.map (fun index -> songs[index])
            |> Seq.tryFindBack isEnabled

    let createMasterPlaylist songs =
        { Playlist.Create songs with
            Name = "All Songs"
        }