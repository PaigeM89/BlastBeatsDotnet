namespace BlastBeats.Domain

open System
open System.IO
open System.Text.Json

module AppSettings =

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

    let private settingsFilePath appSettings = Path.Combine(appSettings.LocalAppDataPath, APP_SETTINGS_FILENAME)

    let private tryLoadAppSettings defaultPrefs =
        let settingsFilePath = settingsFilePath defaultPrefs
        if Directory.Exists defaultPrefs.LocalAppDataPath && File.Exists settingsFilePath
        then
            async {
                let! jsonString = File.ReadAllTextAsync settingsFilePath |> Async.AwaitTask
                let newPrefs = JsonSerializer.Deserialize<AppSettings>(jsonString)

                return newPrefs
            }
        else async { return defaultPrefs }

    let initAppSettings() =
        let defaultPrefs = AppSettings.Default()
        tryLoadAppSettings defaultPrefs

    let private tryCreateDirectory appSettings =
        if Directory.Exists appSettings.LocalAppDataPath
        then DirectoryInfo appSettings.LocalAppDataPath
        else Directory.CreateDirectory appSettings.LocalAppDataPath

    let saveAppSettings appSettings =
        let _ = tryCreateDirectory appSettings
        let settingsFilePath = settingsFilePath appSettings
        let jsonString = JsonSerializer.Serialize<AppSettings> appSettings
        File.WriteAllTextAsync(settingsFilePath, jsonString)