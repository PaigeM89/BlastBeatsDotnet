namespace BlastBeats.Domain.Reactive

open System
open System.IO
open System.Text.Json
open System.Text.Json.Nodes
open BlastBeats.Domain.Reactive.Types

module AppSettings = 
    let private settingsFilePath appSettings = Path.Combine(appSettings.LocalAppDataPath, APP_SETTINGS_FILENAME)

    // Older settings files have no SongGridColumns property. Fill it before
    // deserialize so the record constructor still succeeds.
    let private ensureSongGridColumns (jsonString : string) =
        let root = JsonNode.Parse jsonString
        let obj = root.AsObject()
        match obj["SongGridColumns"] with
        | null ->
            obj["SongGridColumns"] <- JsonSerializer.SerializeToNode SongGridColumns.defaults
        | node when node.GetValueKind() = JsonValueKind.Null ->
            obj["SongGridColumns"] <- JsonSerializer.SerializeToNode SongGridColumns.defaults
        | _ -> ()
        obj.ToJsonString()

    let private readSettings jsonString =
        let settings = JsonSerializer.Deserialize<AppSettings>(ensureSongGridColumns jsonString)
        // Older settings files have no DisabledSongIds property, which deserializes to null.
        let disabled =
            if isNull (box settings.DisabledSongIds) then Set.empty else settings.DisabledSongIds
        // Older settings files have no Playlists property, which deserializes to null.
        let playlists =
            if isNull settings.Playlists then [||] else settings.Playlists
        { settings with
            SongGridColumns = SongGridColumns.normalize settings.SongGridColumns
            DisabledSongIds = disabled
            Playlists = playlists }

    let private tryLoadAppSettings defaultPrefs =
        let settingsFilePath = settingsFilePath defaultPrefs
        if Directory.Exists defaultPrefs.LocalAppDataPath && File.Exists settingsFilePath
        then
            async {
                let! jsonString = File.ReadAllTextAsync settingsFilePath |> Async.AwaitTask
                return readSettings jsonString
            }
        else async { return defaultPrefs }

    let initAppSettings() =
        let defaultPrefs = AppSettings.Default()
        tryLoadAppSettings defaultPrefs

    let tryLoadAppSettingsTask () =
        let defaultPrefs = AppSettings.Default()
        let settingsFilePath = settingsFilePath defaultPrefs
        if Directory.Exists defaultPrefs.LocalAppDataPath && File.Exists settingsFilePath
        then
            task {
                let! jsonString = File.ReadAllTextAsync settingsFilePath
                return readSettings jsonString
            }
        else System.Threading.Tasks.Task.FromResult defaultPrefs

    let private tryCreateDirectory appSettings =
        if Directory.Exists appSettings.LocalAppDataPath
        then DirectoryInfo appSettings.LocalAppDataPath
        else Directory.CreateDirectory appSettings.LocalAppDataPath

    let saveAppSettings appSettings =
        let _ = tryCreateDirectory appSettings
        let settingsFilePath = settingsFilePath appSettings
        let jsonString = JsonSerializer.Serialize<AppSettings> appSettings
        File.WriteAllTextAsync(settingsFilePath, jsonString)