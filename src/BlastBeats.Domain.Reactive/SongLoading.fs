namespace BlastBeats.Domain.Reactive

open System
open System.IO
open System.Threading.Tasks
open BlastBeats.Domain.Reactive.Types
open TagLib

module SongLoading =
    let isEmpty song =
        String.IsNullOrWhiteSpace song.Path
        ||
        (
            String.IsNullOrWhiteSpace song.Title
            &&
            String.IsNullOrWhiteSpace song.Artist
            &&
            String.IsNullOrWhiteSpace song.Album
        )

    let durationToDisplayString song = 
        if song.Duration.Hours > 0
        then song.Duration.ToString @"hh\:mm\:ss"
        else song.Duration.ToString @"mm\:ss"

    let areSongsSameId s1 s2 = s1.Id = s2.Id

    let private stringToOption (str : string) =
        if String.IsNullOrWhiteSpace str
        then None
        else Some str

    let private parseTrackNumber (track : uint32) =
        if track > 0u
        then int track |> Some
        else None

    let private tryReadArtist (tfile : File) =
        if isNull tfile.Tag.AlbumArtists
        then ""
        else
            match tfile.Tag.AlbumArtists with
            | [| a |] -> a
            | [| |] ->
                match stringToOption tfile.Tag.FirstAlbumArtist with
                | Some x -> x
                | None -> 
                    match stringToOption tfile.Tag.JoinedAlbumArtists with
                    | Some x -> x
                    | None -> tfile.Tag.FirstPerformer
            | _ ->
                Array.tryHead tfile.Tag.AlbumArtists
                |> Option.defaultValue ""

    let private getGenres (tfile : File) = tfile.Tag.Genres |> List.ofArray
         
    let genresToSting (song : Song) =
        String.Join(", ", song.Genres)

    let private trimStrings (song : Song) =
        { song with
            Title = song.Title.Trim()
            Artist = song.Artist.Trim()
            Album = song.Album.Trim()
            Genres = song.Genres |> List.map _.Trim()
        }

    let forceString (x : obj) =
        if isNull x then ""
        else string x

    let loadSong (songPath : string) =
        let tfile = TagLib.File.Create songPath
        if isNull tfile || isNull tfile.Tag
        then Song.Empty songPath
        else
            let title = tfile.Tag.Title |> forceString
            let artist = tryReadArtist tfile |> forceString
            let album = tfile.Tag.Album |> forceString
            let tracknumber = parseTrackNumber tfile.Tag.Track
            let duration = tfile.Properties.Duration
            let genres = getGenres tfile
            let year = tfile.Tag.Year |> fun y -> if y > 0u then Some y else None

            { Song.Empty songPath with
                Title = title
                Artist = artist
                Album = album
                TrackNumber = tracknumber
                Duration = duration
                Genres = genres
                Year = year
            }
            |> trimStrings

    let tryLoadSong songPath =
        try
            let song = loadSong songPath
            if isEmpty song
            then EmptySong songPath |> Error
            else Ok song
        with
        | :? TagLib.CorruptFileException ->
            SongLoadError.CorruptFile songPath |> Error
        | ex -> reraise()

    let private defaultSorting (songArr : Song array) =
        songArr
        |> Array.groupBy (fun s -> s.Artist)
        |> Array.map (fun (artist, songs) ->
            let groupedSongs = songs |> Array.groupBy (fun s -> s.Album)
            let sortedSongsForArtist = 
                groupedSongs
                |> Array.map (fun (album, songs) -> album, songs |> Array.sortBy (fun s -> s.TrackNumber))
                |> Array.sortBy fst
                |> Array.collect snd
            artist, sortedSongsForArtist
        )
        |> Array.sortBy fst
        |> Array.collect snd
        |> Array.mapi (fun index song -> { song with RawLoadOrderIndex = index; CurrentGridOrderIndex = index } )

    let loadSongsFromDirectory (rootDir : string) : Task<Song array> =
        Task.Run (fun () ->
            let allFiles = Directory.GetFiles (rootDir, "*.mp3", SearchOption.AllDirectories)
            allFiles
            |> Array.choose (fun path ->
                match tryLoadSong path with
                | Ok song -> Some song
                | Error error ->
                    printfn "%A" error
                    None
            )
            |> defaultSorting
        )