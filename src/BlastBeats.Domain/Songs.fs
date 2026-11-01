namespace BlastBeats.Domain

open System
open System.IO
open TagLib

module Songs =
    open System.Text
    open System.IO.Hashing    

    type SongLoadError =
    | EmptySong of songPath : string
    | CorruptFile of songPath : string

    let getSongIdForPath (path : string) =
        Encoding.UTF8.GetBytes path
        |> XxHash64.HashToUInt64

    type Song = {
        Path : string
        Id : uint64
        Title : string
        Artist : string
        Album : string
        TrackNumber : int option
        Duration : TimeSpan
        Genres : string list
    } with
        static member Empty path = {
            Path = path
            Id = getSongIdForPath path
            Title = ""
            Artist = ""
            Album = ""
            TrackNumber = None
            Duration = TimeSpan.FromSeconds 0.0
            Genres = []
        }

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

            { Song.Empty songPath with
                Title = title
                Artist = artist
                Album = album
                TrackNumber = tracknumber
                Duration = duration
                Genres = genres
            }
            |> trimStrings

    let private tryLoadSong songPath =
        try
            let song = loadSong songPath
            if isEmpty song
            then EmptySong songPath |> Error
            else Ok song
        with
        | :? TagLib.CorruptFileException as ex ->
            SongLoadError.CorruptFile songPath |> Error
        | ex -> reraise()

    let loadSongsFromDirectory rootDir = async {
        do! Async.SwitchToThreadPool()
        let allFiles = Directory.GetFiles(rootDir, "*.mp3", SearchOption.AllDirectories)
        let songs = allFiles |> Array.map tryLoadSong
        return songs
    }
