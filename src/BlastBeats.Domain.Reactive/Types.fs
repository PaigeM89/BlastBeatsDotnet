namespace BlastBeats.Domain.Reactive

open System
open System.Text
open System.IO
open System.IO.Hashing
open NAudio.Wave

module Types =

    let APP_SETTINGS_FILENAME = "settings.json"

    let private getLocalAppDataPath() =
        let localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        Path.Combine(localAppData, "BlastBeats")

    type SongGridColumnSetting = {
        Key : string
        DisplayIndex : int
        Width : float
        Unit : string
    }

    module SongGridColumns =
        let starUnit = "Star"
        let pixelUnit = "Pixel"

        let enabled = "enabled"
        let track = "track"
        let title = "title"
        let artist = "artist"
        let album = "album"
        let genres = "genres"
        let duration = "duration"
        let year = "year"

        let defaults = [|
            { Key = enabled; DisplayIndex = 0; Width = 44.0; Unit = pixelUnit }
            { Key = track; DisplayIndex = 1; Width = 0.6; Unit = starUnit }
            { Key = title; DisplayIndex = 2; Width = 3.0; Unit = starUnit }
            { Key = artist; DisplayIndex = 3; Width = 2.2; Unit = starUnit }
            { Key = album; DisplayIndex = 4; Width = 2.2; Unit = starUnit }
            { Key = genres; DisplayIndex = 5; Width = 1.6; Unit = starUnit }
            { Key = duration; DisplayIndex = 6; Width = 0.8; Unit = starUnit }
            { Key = year; DisplayIndex = 7; Width = 0.6; Unit = starUnit }
        |]

        let private knownUnit unit =
            unit = starUnit || unit = pixelUnit

        // Drop unknown keys, repair bad widths, append columns added since the file was saved,
        // and rewrite display indexes to a dense 0..n-1 in saved visual order.
        let normalize (saved : SongGridColumnSetting array) =
            let saved = if isNull saved then [||] else saved
            let known =
                defaults
                |> Array.map (fun column -> column.Key, column)
                |> Map.ofArray
            let recognized = ResizeArray<SongGridColumnSetting>()
            let seen = System.Collections.Generic.HashSet<string>()
            for column in saved do
                match Map.tryFind column.Key known with
                | Some fallback when seen.Add column.Key ->
                    let width, unit =
                        if column.Width > 0.0 && knownUnit column.Unit then
                            column.Width, column.Unit
                        else
                            fallback.Width, fallback.Unit
                    recognized.Add {
                        Key = column.Key
                        DisplayIndex = column.DisplayIndex
                        Width = width
                        Unit = unit
                    }
                | _ -> ()
            let present = recognized |> Seq.map (fun column -> column.Key) |> Set.ofSeq
            let missing =
                defaults |> Array.filter (fun column -> not (Set.contains column.Key present))
            let ordered = recognized |> Seq.sortBy (fun column -> column.DisplayIndex)
            // The enabled checkbox is new. Put it first when a saved layout does not have it yet.
            let introduced, appended =
                missing |> Array.partition (fun column -> column.Key = enabled)
            [|
                yield! introduced
                yield! ordered
                yield! appended
            |]
            |> Array.mapi (fun index column -> { column with DisplayIndex = index })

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
        Year : uint option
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
            Year = None
        }

    let genresToSting (song : Song) = String.Join(", ", song.Genres)

    let durationToDisplayString song = 
        if song.Duration.Hours > 0
        then song.Duration.ToString @"hh\:mm\:ss"
        else song.Duration.ToString @"mm\:ss"

    type SortDirection =
    | Ascending
    | Descending

    type SortValue = 
    | TrackNumber of SortDirection
    | Title of SortDirection
    | Artist of SortDirection
    | Album of SortDirection
    | Duration of SortDirection
    | Genre of SortDirection
    | Year of SortDirection

    type Playlist = {
        Id : Guid
        Name : string
        Sorting : SortValue array
        SongIds : uint64 array
    } with
        static member Empty() = {
            Id = Guid.NewGuid()
            Name = ""
            Sorting = [||]
            SongIds = [||]
        }

        static member Create (songs : Song array) = 
            { Playlist.Empty() with
                SongIds = songs |> Array.map (fun s -> s.Id)
            }

    type SongPlayingState = 
    | Playing
    | Paused

    type AppSettings = {
        LocalAppDataPath : string
        SourceDirectory : string option
        Volume: byte
        SongGridColumns : SongGridColumnSetting array
        /// Song ids excluded from auto-play.
        DisabledSongIds : Set<uint64>
        /// User-created playlists. The "All Songs" playlist is derived from the library and not stored.
        Playlists : Playlist array
    } with
        static member Default() = {
            LocalAppDataPath = getLocalAppDataPath()
            SourceDirectory = None
            Volume = byte 100
            SongGridColumns = SongGridColumns.defaults
            DisabledSongIds = Set.empty
            Playlists = [||]
        }
