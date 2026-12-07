namespace BlastBeats.Domain.Reactive

open System
open System.Threading.Tasks
open BlastBeats.Domain.Reactive.Types
open Ranvier

module AppState =
    type State = {
        Settings : AsyncMemo<AppSettings>
        SourceOverride : Signal<string option option>
        /// None until the user toggles a song; the loaded settings apply until then.
        DisabledEdits : Signal<Set<uint64> option>
        /// None until the user changes a playlist; the loaded settings apply until then.
        PlaylistEdits : Signal<Playlist array option>
        /// None until the user moves the volume slider; the loaded settings apply until then.
        VolumeEdits : Signal<byte option>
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
        let disabledEdits : Signal<Set<uint64> option> = createSignal None
        let playlistEdits : Signal<Playlist array option> = createSignal None
        let volumeEdits : Signal<byte option> = createSignal None

        let songs =
            createAsync (fun _ _ ->
                let directory = directoryFrom sourceOverride.Value settings.Value.SourceDirectory
                match directory with
                | None -> Task.FromResult Array.empty<Song>
                | Some dir when String.IsNullOrWhiteSpace dir -> Task.FromResult Array.empty<Song>
                | Some dir -> SongLoading.loadSongsFromDirectory dir
            )

        {
            Settings = settings
            SourceOverride = sourceOverride
            DisabledEdits = disabledEdits
            PlaylistEdits = playlistEdits
            VolumeEdits = volumeEdits
            Songs = songs
        }

    // Untracked so the grid's cell templates do not subscribe the render effect.
    let disabledSongIds (state : State) =
        untrack (fun () ->
            match state.DisabledEdits.Value with
            | Some ids -> ids
            | None ->
                match state.Settings.TryValue with
                | Ready settings -> settings.DisabledSongIds
                | _ -> Set.empty)

    let isSongEnabled (state : State) (songId : uint64) =
        not (Set.contains songId (disabledSongIds state))

    /// Returns true when the set changed.
    let setSongEnabled (state : State) (songId : uint64) (enabled : bool) =
        let current = disabledSongIds state
        let next = if enabled then Set.remove songId current else Set.add songId current
        let changed = next <> current
        if changed then state.DisabledEdits.Value <- Some next
        changed

    let playlists (state : State) =
        match state.PlaylistEdits.Value with
        | Some edited -> edited
        | None ->
            match state.Settings.TryValue with
            | Ready settings -> settings.Playlists
            | _ -> [||]

    let peekPlaylists (state : State) =
        untrack (fun () -> playlists state)

    let setPlaylists (state : State) (next : Playlist array) =
        state.PlaylistEdits.Value <- Some next

    let volume (state : State) =
        match state.VolumeEdits.Value with
        | Some edited -> edited
        | None ->
            match state.Settings.TryValue with
            | Ready settings -> settings.Volume
            | _ -> AppSettings.Default().Volume

    let peekVolume (state : State) =
        untrack (fun () -> volume state)

    /// Returns true when the volume changed.
    let setVolume (state : State) (next : byte) =
        let changed = next <> peekVolume state
        if changed then state.VolumeEdits.Value <- Some next
        changed

    let currentSettings (state : State) (columns : SongGridColumnSetting array) =
        let loaded =
            match state.Settings.TryValue with
            | Ready value -> value
            | _ -> AppSettings.Default()
        let withSource =
            match state.SourceOverride.Value with
            | Some directory -> { loaded with SourceDirectory = directory }
            | None -> loaded
        { withSource with
            SongGridColumns = columns
            DisabledSongIds = disabledSongIds state
            Playlists = peekPlaylists state
            Volume = peekVolume state }

    let save (state : State) (columns : SongGridColumnSetting array) =
        AppSettings.saveAppSettings (currentSettings state columns) |> ignore

    let applySourceDirectory (state : State) (columns : SongGridColumnSetting array) (directory : string option) =
        state.SourceOverride.Value <- Some directory
        save state columns
