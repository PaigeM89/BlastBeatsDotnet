namespace BlastBeats.Domain.Reactive

open System
open System.Threading.Tasks
open BlastBeats.Domain.Reactive.Types
open Ranvier

module AppState =
    type State = {
        Settings : AsyncMemo<AppSettings>
        SourceOverride : Signal<string option option>
        Songs : AsyncMemo<Song array>
    }

    let private directoryFrom sourceOverride settings =
        match sourceOverride with
        | Some chosen -> chosen
        | None -> settings

    let create () =
        let settings =
            createAsync (fun _ _ ->
                AppSettings.tryLoadAppSettingsTask ()
            )

        let sourceOverride : Signal<string option option> = createSignal None

        let songs =
            createAsync (fun _ _ ->
                let directory = directoryFrom sourceOverride.Value settings.Value.SourceDirectory
                match directory with
                | None -> Task.FromResult Array.empty<Song>
                | Some dir when String.IsNullOrWhiteSpace dir -> Task.FromResult Array.empty<Song>
                | Some dir -> SongLoading.loadSongsFromDirectory dir
            )

        { Settings = settings; SourceOverride = sourceOverride; Songs = songs }

    let currentSettings (state : State) (columns : SongGridColumnSetting array) =
        let loaded =
            match state.Settings.TryValue with
            | Ready value -> value
            | _ -> AppSettings.Default()
        let withSource =
            match state.SourceOverride.Value with
            | Some directory -> { loaded with SourceDirectory = directory }
            | None -> loaded
        { withSource with SongGridColumns = columns }

    let save (state : State) (columns : SongGridColumnSetting array) =
        AppSettings.saveAppSettings (currentSettings state columns) |> ignore

    let applySourceDirectory (state : State) (columns : SongGridColumnSetting array) (directory : string option) =
        state.SourceOverride.Value <- Some directory
        save state columns
