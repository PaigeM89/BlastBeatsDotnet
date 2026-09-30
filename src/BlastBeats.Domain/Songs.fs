namespace BlastBeats.Domain

open System
open System.IO
open TagLib

module Songs =

    type Song = {
        Path : string
        Title : string option
        Artist : string option
        Album : string option
        TrackNumber : int option
        Duration : TimeSpan
    } with
        static member Empty path = {
            Path = path
            Title = None
            Artist = None
            Album = None
            TrackNumber = None
            Duration = TimeSpan.FromSeconds 0.0
        }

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

    let loadSongsFromDirectory rootDir = async {
        let allFiles = Directory.GetFiles(rootDir, "*.mp3", SearchOption.AllDirectories)
        let songs = 
            allFiles
            |> Array.map (fun songPath ->
                let tfile = TagLib.File.Create songPath
                { Song.Empty songPath with
                    Title = stringToOption tfile.Tag.Title
                    Artist = tryReadArtist tfile
                    Album = tfile.Tag.Album |> stringToOption
                    TrackNumber = parseTrackNumber tfile.Tag.Track
                    Duration = tfile.Properties.Duration
                }
            )
        return songs
    }