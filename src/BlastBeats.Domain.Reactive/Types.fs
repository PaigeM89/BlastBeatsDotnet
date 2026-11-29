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

    type AppSettings = {
        LocalAppDataPath : string
        SourceDirectory : string option
        Volume: byte
    } with
        static member Default() = {
            LocalAppDataPath = getLocalAppDataPath()
            SourceDirectory = None
            Volume = byte 100
        }

    type SongLoadError =
    | EmptySong of songPath : string
    | CorruptFile of songPath : string

    let getSongIdForPath (path : string) =
        Encoding.UTF8.GetBytes path
        |> XxHash64.HashToUInt64

    type Song = {
        Path : string
        mutable RawLoadOrderIndex : int
        mutable CurrentGridOrderIndex : int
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
            RawLoadOrderIndex = 0
            CurrentGridOrderIndex = 0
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

    type SongPlayingState = 
    | Playing
    | Paused

    type Playlist = {
        Id : Guid
        Name : string
        SongIds : uint64 array
    } with
        static member Empty() = {
            Id = Guid.NewGuid()
            Name = ""
            SongIds = [||]
        }

        static member Create (songs : Song array) = 
            { Playlist.Empty() with
                SongIds = songs |> Array.map (fun s -> s.Id)
            }
