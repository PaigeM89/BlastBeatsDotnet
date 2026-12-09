namespace BlastBeats.Domain.Reactive

open System
open System.IO
open System.Text.Json
open System.Text.Json.Nodes
open System.Text.Json.Serialization
open BlastBeats.Domain.Reactive.Types

module AppSettings = 
    // Unions only: records keep the built-in handling, which tolerates fields missing from older files.
    let private jsonOptions =
        let options = JsonSerializerOptions()
        options.Converters.Add(JsonFSharpConverter(JsonFSharpOptions.Default().WithTypes(JsonFSharpTypes.Unions)))
        options

    let private settingsFilePath appSettings = Path.Combine(appSettings.LocalAppDataPath, APP_SETTINGS_FILENAME)

    let private ensureProperty (obj : JsonObject) (name : string) (fallback : unit -> JsonNode) =
        match obj[name] with
        | null -> obj[name] <- fallback ()
        | node when node.GetValueKind() = JsonValueKind.Null -> obj[name] <- fallback ()
        | _ -> ()

    // Older settings files lack some properties. Fill them before deserialize so the
    // record constructor still succeeds and a missing Volume does not load as 0 (muted).
    let private ensureDefaults (jsonString : string) =
        let root = JsonNode.Parse jsonString
        let obj = root.AsObject()
        ensureProperty obj "SongGridColumns" (fun () -> JsonSerializer.SerializeToNode SongGridColumns.defaults)
        ensureProperty obj "Volume" (fun () -> JsonValue.Create (AppSettings.Default().Volume) :> JsonNode)
        obj.ToJsonString()

    let private readSettings jsonString =
        let settings = JsonSerializer.Deserialize<AppSettings>(ensureDefaults jsonString, jsonOptions)
        // Older settings files have no DisabledSongIds property, which deserializes to null.
        let disabled =
            if isNull (box settings.DisabledSongIds) then Set.empty else settings.DisabledSongIds
        // Older settings files have no Playlists property, which deserializes to null.
        let playlists =
            if isNull settings.Playlists then [||] else settings.Playlists
            // Older playlists have no Sorting property, which deserializes to null.
            |> Array.map (fun playlist ->
                if isNull playlist.Sorting then { playlist with Sorting = [||] } else playlist)
        { settings with
            Volume = min 100uy settings.Volume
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
        let jsonString = JsonSerializer.Serialize<AppSettings>(appSettings, jsonOptions)
        File.WriteAllTextAsync(settingsFilePath, jsonString)