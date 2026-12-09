namespace BlastBeats.UI.Reactive

open System
open Avalonia.Controls
open Avalonia.Platform.Storage
open Avalonia.Threading
open Avalonia.FuncUI.Hosts
open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open BlastBeats.UI.Reactive.Views
open Ranvier

type Runner = {
    Host : Control
    Dispose : unit -> unit
}

module Runner =

    let update (host : HostControl) view = (host :> IViewHost).Update (Some view)

    let start () =
        Dispatcher.UIThread.VerifyAccess ()
        let shell = RootViews.shell ()
        let ui = SynchronizationContextDispatcher (AvaloniaSynchronizationContext ())
        let graph = new Graph (GraphOptions.Default.WithDispatcher ui)
        let _ = graph.Activate()

        let appState = AppState.create ()
        let playback = createSignal <| Playback.Default()
        let masterPlaylist = createSignal (Playlists.createMasterPlaylist [||])
        let searchQuery = createSignal ""
        let viewingPlaylistId = createSignal masterPlaylist.Peek.Id
        let playingPlaylistId = createSignal (None : Guid option)
        let editingPlaylistNameId = createSignal (None : Guid option)
        let editingPlaylistId = createSignal (None : Guid option)
        let settingsOpen = createSignal false
        // Plain mutable so typing in the edit modal does not re-render it.
        let mutable playlistNameDraft = ""
        // A signal, unlike the name draft, because adding or removing rules re-renders the modal.
        let sortingDraft = createSignal ([||] : SortValue array)
        let mutable columnLayout = SongGridColumns.defaults
        let mutable layoutSeeded = false
        let mutable layoutFromUser = false
        // Width drags report every pixel. Write the file once the drag settles.
        let dataGridSaveTimer = DispatcherTimer(Interval = TimeSpan.FromMilliseconds 300.0)
        let queueSettingsSave () =
            dataGridSaveTimer.Stop()
            dataGridSaveTimer.Start()
        let onLayoutChanged layout =
            layoutFromUser <- true
            columnLayout <- layout
            queueSettingsSave ()
        // Filter after typing pauses, so each keystroke does not rebuild the song grid.
        let searchTimer = DispatcherTimer(Interval = TimeSpan.FromMilliseconds 300.0)
        let mutable pendingSearch = ""
        searchTimer.Tick.Add(fun _ ->
            searchTimer.Stop()
            searchQuery.Value <- pendingSearch)
        let onSearchChanged text =
            pendingSearch <- if isNull text then "" else text
            searchTimer.Stop()
            searchTimer.Start()
        onCleanup (fun () ->
            if dataGridSaveTimer.IsEnabled then
                AppState.save appState columnLayout
            dataGridSaveTimer.Stop()
            searchTimer.Stop()
            Playback.release playback.Peek)

        let librarySongs () =
            let songs = appState.Songs.Peek
            if isNull songs then [||] else songs

        let rowsFor playlistId =
            match Playlists.tryFind playlistId masterPlaylist.Peek (AppState.peekPlaylists appState) with
            | None -> [||]
            | Some playlist -> Playlists.sortedSongs playlist (librarySongs ())

        let pinPlayingFromViewing () =
            playingPlaylistId.Value <- Some viewingPlaylistId.Peek

        let tryGetFirstSong() =
            match playingPlaylistId.Peek with
            | None -> None
            | Some playlistId ->
                Playlists.tryGetFirstSong
                    (fun candidate -> AppState.isSongEnabled appState candidate.Id)
                    (rowsFor playlistId)

        let tryPrevious (song : Song) =
            match playingPlaylistId.Peek with
            | None -> None
            | Some playlistId ->
                Playlists.tryGetPreviousSong
                    (fun candidate -> AppState.isSongEnabled appState candidate.Id)
                    (rowsFor playlistId)
                    song

        let tryNext (song : Song) =
            match playingPlaylistId.Peek with
            | None -> None
            | Some playlistId ->
                Playlists.tryGetNextSong
                    (fun candidate -> AppState.isSongEnabled appState candidate.Id)
                    (rowsFor playlistId)
                    song

        let rec onEnded () =
            let advance () =
                let current = playback.Peek
                match current.State, current.Song with
                | Playing, Some song ->
                    match tryNext song with
                    | Some next ->
                        playback.Value <- play next playback.Peek
                    | None ->
                        playback.Value <- Playback.complete playback.Peek
                | _ -> ()

            if Dispatcher.UIThread.CheckAccess() then advance ()
            else Dispatcher.UIThread.Post advance

        and play song current =
            Playback.play song (AppState.peekVolume appState) onEnded current

        let nextSong () =
            let advance () =
                let current = playback.Peek
                match current.Song with
                | Some song ->
                    match tryNext song with
                    | Some next ->
                        playback.Value <- play next current
                    | None ->
                        playback.Value <- Playback.complete current
                | _ -> ()

            if Dispatcher.UIThread.CheckAccess() then advance ()
            else Dispatcher.UIThread.Post advance

        let previousSong() =
            let backtrack() =
                let current = playback.Peek
                match current.Song with
                | None -> ()
                | Some song ->
                    match tryPrevious song with
                    | Some next ->
                        playback.Value <- play next current
                    | None ->
                        playback.Value <- Playback.complete current

            if Dispatcher.UIThread.CheckAccess() then backtrack ()
            else Dispatcher.UIThread.Post backtrack

        let isSongEnabled songId = AppState.isSongEnabled appState songId

        let onSongEnabledChanged (song : Song) (enabled : bool) =
            if AppState.setSongEnabled appState song.Id enabled then
                queueSettingsSave ()

        let onPlay (song : Song) =
            let current = playback.Peek
            match current.Song, current.Player with
            | Some playing, Some _ when playing.Id = song.Id ->
                playback.Value <- play song current
            | _ ->
                pinPlayingFromViewing ()
                playback.Value <- play song current

        let onPlayPauseClick () =
            playback.Value <-
                match playback.Peek with
                | current when current.State = Playing -> Playback.pause current
                | current ->
                    match current.Player, current.Song with
                    | None, None ->
                        // start from start of playlist
                        pinPlayingFromViewing()
                        match tryGetFirstSong() with
                        | None -> current
                        | Some song -> play song current
                    | None, Some song ->
                        pinPlayingFromViewing ()
                        play song current
                    | _ -> Playback.resume current

        let onVolumeChanged (value : float) =
            let volume = byte (Math.Clamp(Math.Round value, 0.0, 100.0))
            if AppState.setVolume appState volume then
                Playback.setVolume volume playback.Peek
                queueSettingsSave ()

        let onSelectPlaylist playlistId =
            viewingPlaylistId.Value <- playlistId

        let onCreatePlaylist () =
            let playlist = Playlists.createNew ()
            AppState.setPlaylists appState (Playlists.add playlist (AppState.peekPlaylists appState))
            queueSettingsSave ()
            viewingPlaylistId.Value <- playlist.Id
            editingPlaylistNameId.Value <- Some playlist.Id

        let onStartRename playlistId =
            editingPlaylistNameId.Value <- Some playlistId

        let onCommitRename playlistId name =
            AppState.setPlaylists appState (Playlists.rename playlistId name (AppState.peekPlaylists appState))
            queueSettingsSave ()
            if editingPlaylistNameId.Peek = Some playlistId then
                editingPlaylistNameId.Value <- None

        let tryFindUserPlaylist playlistId =
            AppState.peekPlaylists appState |> Array.tryFind (fun playlist -> playlist.Id = playlistId)

        let onBeginPlaylistEdit playlistId =
            match tryFindUserPlaylist playlistId with
            | Some playlist ->
                playlistNameDraft <- playlist.Name
                sortingDraft.Value <- playlist.Sorting
                editingPlaylistId.Value <- Some playlistId
            | None -> ()

        let onCommitPlaylistChanges playlist =
            AppState.setPlaylists appState <| Playlists.replace playlist (AppState.peekPlaylists appState)
            queueSettingsSave ()
            if editingPlaylistId.Peek = Some playlist.Id
            then editingPlaylistId.Value <- None

        let onSavePlaylistEdit () =
            editingPlaylistId.Peek
            |> Option.bind tryFindUserPlaylist
            |> Option.iter (fun playlist ->
                onCommitPlaylistChanges { playlist with Name = playlistNameDraft; Sorting = sortingDraft.Peek })

        let onSortingDraftChanged (change : SortValue array -> SortValue array) =
            let current = sortingDraft.Peek
            let next = change current
            if next <> current then
                sortingDraft.Value <- next

        let onCancelPlaylistEdit () =
            editingPlaylistId.Value <- None

        let getPlaylists () =
            AppState.peekPlaylists appState

        let onAddToPlaylist playlistId songIds =
            AppState.setPlaylists appState (Playlists.addSongs playlistId songIds (AppState.peekPlaylists appState))
            queueSettingsSave ()

        let displayedSettings () =
            let loaded =
                match appState.Settings.TryValue with
                | Ready value -> value
                | _ -> AppSettings.Default()
            match appState.SourceOverride.Value with
            | Some directory -> { loaded with SourceDirectory = directory }
            | None -> loaded

        dataGridSaveTimer.Tick.Add(fun _ ->
            dataGridSaveTimer.Stop()
            AppState.save appState columnLayout
        )

        let onBrowseSettings () =
            let pick = async {
                let topLevel = TopLevel.GetTopLevel shell.Root
                if not (isNull topLevel) then
                    let options = FolderPickerOpenOptions(
                        Title = "Select your music directory",
                        AllowMultiple = false
                    )
                    let! folders = topLevel.StorageProvider.OpenFolderPickerAsync options |> Async.AwaitTask
                    if not (Seq.isEmpty folders) then
                        let folder = Seq.head folders
                        dataGridSaveTimer.Stop()
                        AppState.applySourceDirectory appState columnLayout (Some folder.Path.LocalPath)
            }
            pick |> Async.StartImmediate

        createEffect (fun () ->
            match appState.Songs.TryValue with
            | Ready songs ->
                let current = masterPlaylist.Peek
                let nextMaster =
                    { Playlists.createMasterPlaylist songs with
                        Id = current.Id }
                if current.SongIds <> nextMaster.SongIds || current.Name <> nextMaster.Name then
                    masterPlaylist.Value <- nextMaster
            | _ -> ()
        )

        createEffect (fun () ->
            update shell.Menu (RootViews.fileMenu (fun () -> settingsOpen.Value <- true))
        )

        createEffect (fun () ->
            update shell.Player (SongPlayer.songPlayerView playback.Value onPlayPauseClick previousSong nextSong (AppState.volume appState) onVolumeChanged)
        )

        createEffect (fun () ->
            update shell.Search (Search.searchView onSearchChanged)
        )

        createEffect (fun () ->
            update
                shell.Playlists
                (PlaylistPanel.view
                    masterPlaylist.Value
                    (AppState.playlists appState)
                    viewingPlaylistId.Value
                    editingPlaylistNameId.Value
                    onSelectPlaylist
                    onStartRename
                    onCommitRename
                    onBeginPlaylistEdit
                    onCreatePlaylist)
        )

        createEffect (fun () ->
            if not layoutSeeded then
                match appState.Settings.TryValue with
                | Ready settings ->
                    layoutSeeded <- true
                    if not layoutFromUser then
                        columnLayout <- settings.SongGridColumns
                | Failed _ ->
                    layoutSeeded <- true
                | Pending -> ()
            let reading = appState.Songs.TryValue
            let viewingId = viewingPlaylistId.Value
            let master = masterPlaylist.Value
            let userPlaylists = AppState.playlists appState
            let query = searchQuery.Value
            let rows =
                match reading with
                | Ready songs ->
                    match Playlists.tryFind viewingId master userPlaylists with
                    | Some playlist ->
                        Playlists.sortedSongs playlist songs
                        |> Array.filter (Playlists.matchesSearch query)
                    | None -> [||]
                | _ -> Array.empty
            update
                shell.Songs
                (RootViews.songsTableView reading rows onPlay isSongEnabled onSongEnabledChanged getPlaylists onAddToPlaylist onLayoutChanged columnLayout)
        )

        createEffect (fun () ->
            shell.Dock.IsEnabled <- not (settingsOpen.Value || editingPlaylistId.Value.IsSome)
        )

        createEffect (fun () ->
            let editing = editingPlaylistId.Value |> Option.bind tryFindUserPlaylist
            shell.EditPlaylist.IsHitTestVisible <- editing.IsSome
            update
                shell.EditPlaylist
                (EditPlaylistModal.view
                    editing
                    sortingDraft.Value
                    (fun name -> playlistNameDraft <- name)
                    onSortingDraftChanged
                    onSavePlaylistEdit
                    onCancelPlaylistEdit)
        )

        createEffect (fun () ->
            let isOpen = settingsOpen.Value
            shell.Settings.IsHitTestVisible <- isOpen
            update
                shell.Settings
                (AppSettingsModal.view
                    (displayedSettings ())
                    isOpen
                    onBrowseSettings
                    (fun () -> settingsOpen.Value <- false))
        )

        {
            Host = shell.Root
            Dispose = fun () -> graph.Dispose ()
        }
