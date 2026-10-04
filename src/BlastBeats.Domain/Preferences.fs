namespace BlastBeats.Domain

open System
open System.IO
open System.Text.Json

module Preferences =

    let PREFERENCES_FILENAME = "settings.json"

    let private getLocalAppDataPath() =
        let localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        Path.Combine(localAppData, "BlastBeats")

    type Preferences = {
        LocalAppDataPath : string
        SourceDirectory : string option
    } with
        static member Default() = {
            LocalAppDataPath = getLocalAppDataPath()
            SourceDirectory = None
        }

    let private settingsFilePath defaultPrefs = Path.Combine(defaultPrefs.LocalAppDataPath, PREFERENCES_FILENAME)

    let private tryLoadPreferences defaultPrefs =
        let settingsFilePath = settingsFilePath defaultPrefs
        if Directory.Exists defaultPrefs.LocalAppDataPath && File.Exists settingsFilePath
        then
            async {
                let! jsonString = File.ReadAllTextAsync settingsFilePath |> Async.AwaitTask
                let newPrefs = JsonSerializer.Deserialize<Preferences>(jsonString)

                return newPrefs
            }
        else async { return defaultPrefs }

    let initPreferences() =
        let defaultPrefs = Preferences.Default()
        tryLoadPreferences defaultPrefs

