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

    let applySourceDirectory (state : State) (directory : string option) =
        state.SourceOverride.Value <- Some directory
        let baseSettings =
            match state.Settings.TryValue with
            | Ready loaded -> loaded
            | _ -> AppSettings.Default()
        let next = { baseSettings with SourceDirectory = directory }
        AppSettings.saveAppSettings next |> ignore
