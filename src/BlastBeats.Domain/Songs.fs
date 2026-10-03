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
        Title : string option
        Artist : string option
        Album : string option
        TrackNumber : int option
        Duration : TimeSpan
    } with
        static member Empty path = {
            Path = path
            Id = getSongIdForPath path
            Title = None
            Artist = None
            Album = None
            TrackNumber = None
            Duration = TimeSpan.FromSeconds 0.0
        }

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
        | [| a |] -> Some a
        | [| |] ->
            match stringToOption tfile.Tag.FirstAlbumArtist with
            | Some x -> Some x
            | None -> 
                match stringToOption tfile.Tag.JoinedAlbumArtists with
                | Some x -> Some x
                | None -> tfile.Tag.FirstPerformer |> stringToOption
        | _ ->
            Array.tryHead tfile.Tag.AlbumArtists

    let durationToString (song : Song) =
        let duration = song.Duration
        $"{int duration.TotalMinutes}:{duration.Seconds:D2}"

    let loadSong (songPath : string) =
        let tfile = TagLib.File.Create songPath
        { Song.Empty songPath with
            Title = stringToOption tfile.Tag.Title
            Artist = tryReadArtist tfile
            Album = tfile.Tag.Album |> stringToOption
            TrackNumber = parseTrackNumber tfile.Tag.Track
            Duration = tfile.Properties.Duration
        }

    let loadSongsFromDirectory rootDir = async {
        let allFiles = Directory.GetFiles(rootDir, "*.mp3", SearchOption.AllDirectories)
        let songs = allFiles |> Array.map loadSong
            
        return songs
    }
