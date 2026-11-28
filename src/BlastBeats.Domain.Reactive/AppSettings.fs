namespace BlastBeats.Domain.Reactive

open System
open System.IO
open System.Text.Json
open BlastBeats.Domain.Reactive.Types

module AppSettings = 
    let private settingsFilePath appSettings = Path.Combine(appSettings.LocalAppDataPath, APP_SETTINGS_FILENAME)

    let private tryLoadAppSettings defaultPrefs =
        let settingsFilePath = settingsFilePath defaultPrefs
        if Directory.Exists defaultPrefs.LocalAppDataPath && File.Exists settingsFilePath
        then
            async {
                let! jsonString = File.ReadAllTextAsync settingsFilePath |> Async.AwaitTask
                let newPrefs = JsonSerializer.Deserialize<AppSettings> jsonString

                return newPrefs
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
                let newPrefs = JsonSerializer.Deserialize<AppSettings> jsonString

                return newPrefs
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