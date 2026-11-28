namespace BlastBeats.Domain.Reactive

open System
open System.Threading.Tasks
open BlastBeats.Domain.Reactive.Types
open Ranvier

module AppState =
    type State = {
        Settings : AsyncMemo<AppSettings>
        Songs : AsyncMemo<Song array>
    }

    let create () =
        let settings =
            createAsync (fun _ _ ->
                AppSettings.tryLoadAppSettingsTask ()
            )

        let songs =
            createAsync (fun _ _ ->
                match settings.Value.SourceDirectory with
                | None -> Task.FromResult Array.empty<Song>
                | Some dir when String.IsNullOrWhiteSpace dir -> Task.FromResult Array.empty<Song>
                | Some dir -> SongLoading.loadSongsFromDirectory dir
            )

        { Settings = settings; Songs = songs }
