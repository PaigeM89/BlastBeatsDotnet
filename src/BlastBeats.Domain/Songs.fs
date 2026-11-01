namespace BlastBeats.Domain

open System
open System.IO
open TagLib

module Songs =
    open System.Text
    open System.IO.Hashing    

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

    let durationToString (song : Song) =
        let duration = song.Duration
        $"{int duration.TotalMinutes}:{duration.Seconds:D2}"

    let loadSong (songPath : string) =
        let tfile = TagLib.File.Create songPath
        { Song.Empty songPath with
            Title = tfile.Tag.Title.Trim()
            Artist = tryReadArtist tfile |> _.Trim()
            Album = tfile.Tag.Album.Trim()
            TrackNumber = parseTrackNumber tfile.Tag.Track
            Duration = tfile.Properties.Duration
            Genres = getGenres tfile
        }

    let loadSongsFromDirectory rootDir = async {
        let allFiles = Directory.GetFiles(rootDir, "*.mp3", SearchOption.AllDirectories)
        let songs = allFiles |> Array.map loadSong
            
        return songs
    }
