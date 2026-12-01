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
    let start () =
        Dispatcher.UIThread.VerifyAccess ()
        let shell = RootViews.shell ()
        let ui = SynchronizationContextDispatcher (AvaloniaSynchronizationContext ())
        let graph = new Graph (GraphOptions.Default.WithDispatcher ui)

        let update (host : HostControl) view =
            (host :> IViewHost).Update (Some view)

        graph.Run (fun () ->
            let library = AppState.create ()
            let playback = createSignal <| Playback.Default()
            let masterPlaylist = createSignal (Playlists.createMasterPlaylist [||])
            let playlists = createSignal Array.empty<Playlist>
            let searchQuery = createSignal ""
            let viewingPlaylistId = createSignal masterPlaylist.Peek.Id
            let playingPlaylistId = createSignal (None : Guid option)
            let editingPlaylistId = createSignal (None : Guid option)
            let settingsOpen = createSignal false
            let columnLayout = ref SongGridColumns.defaults
            let layoutSeeded = ref false
            let layoutFromUser = ref false
            // Width drags report every pixel. Write the file once the drag settles.
            let dataGridSaveTimer = DispatcherTimer(Interval = TimeSpan.FromMilliseconds 300.0)
            let queueSettingsSave () =
                dataGridSaveTimer.Stop()
                dataGridSaveTimer.Start()
            let onLayoutChanged layout =
                layoutFromUser.Value <- true
                columnLayout.Value <- layout
                queueSettingsSave ()
            // Filter after typing pauses, so each keystroke does not rebuild the song grid.
            let searchTimer = DispatcherTimer(Interval = TimeSpan.FromMilliseconds 300.0)
            let pendingSearch = ref ""
            searchTimer.Tick.Add(fun _ ->
                searchTimer.Stop()
                searchQuery.Value <- pendingSearch.Value)
            let onSearchChanged text =
                pendingSearch.Value <- if isNull text then "" else text
                searchTimer.Stop()
                searchTimer.Start()
            onCleanup (fun () ->
                dataGridSaveTimer.Stop()
                searchTimer.Stop()
                Playback.release playback.Peek)

            let librarySongs () =
                let songs = library.Songs.Peek
                if isNull songs then [||] else songs

            let rowsFor playlistId =
                match Playlists.tryFind playlistId masterPlaylist.Peek playlists.Peek with
                | None -> [||]
                | Some playlist -> Playlists.songsInOrder playlist (librarySongs ())

            let pinPlayingFromViewing () =
                playingPlaylistId.Value <- Some viewingPlaylistId.Peek

            let tryNext (song : Song) =
                match playingPlaylistId.Peek with
                | None -> None
                | Some playlistId -> Playlists.tryGetNextSong (rowsFor playlistId) song

            let rec onEnded () =
                let advance () =
                    let current = playback.Peek
                    match current.State, current.Song with
                    | Playing, Some song ->
                        match tryNext song with
                        | Some next ->
                            playback.Value <- Playback.play next onEnded playback.Peek
                        | None ->
                            playback.Value <- Playback.complete playback.Peek
                    | _ -> ()

                if Dispatcher.UIThread.CheckAccess() then advance ()
                else Dispatcher.UIThread.Post advance

            let nextSong () =
                let advance () =
                    let current = playback.Peek
                    match current.Song with
                    | Some song ->
                        match tryNext song with
                        | Some next ->
                            playback.Value <- Playback.play next onEnded current
                        | None ->
                            playback.Value <- Playback.complete current
                    | _ -> ()

                if Dispatcher.UIThread.CheckAccess() then advance ()
                else Dispatcher.UIThread.Post advance

            let onPlay (song : Song) =
                let current = playback.Peek
                match current.Song, current.Player with
                | Some playing, Some _ when playing.Id = song.Id ->
                    playback.Value <- Playback.play song onEnded current
                | _ ->
                    pinPlayingFromViewing ()
                    playback.Value <- Playback.play song onEnded current

            let onToggle () =
                playback.Value <-
                    match playback.Peek with
                    | current when current.State = Playing -> Playback.pause current
                    | current ->
                        match current.Player, current.Song with
                        | None, Some song ->
                            pinPlayingFromViewing ()
                            Playback.play song onEnded current
                        | _ -> Playback.resume current

            let onSelectPlaylist playlistId =
                viewingPlaylistId.Value <- playlistId

            let onCreatePlaylist () =
                let playlist = Playlists.createNew ()
                playlists.Value <- Playlists.add playlist playlists.Peek
                viewingPlaylistId.Value <- playlist.Id
                editingPlaylistId.Value <- Some playlist.Id

            let onStartRename playlistId =
                editingPlaylistId.Value <- Some playlistId

            let onCommitRename playlistId name =
                playlists.Value <- Playlists.rename playlistId name playlists.Peek
                if editingPlaylistId.Peek = Some playlistId then
                    editingPlaylistId.Value <- None

            let getPlaylists () =
                playlists.Peek

            let onAddToPlaylist playlistId songIds =
                playlists.Value <- Playlists.addSongs playlistId songIds playlists.Peek

            let displayedSettings () =
                let loaded =
                    match library.Settings.TryValue with
                    | Ready value -> value
                    | _ -> AppSettings.Default()
                match library.SourceOverride.Value with
                | Some directory -> { loaded with SourceDirectory = directory }
                | None -> loaded

            dataGridSaveTimer.Tick.Add(fun _ ->
                dataGridSaveTimer.Stop()
                AppState.save library columnLayout.Value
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
                            AppState.applySourceDirectory library columnLayout.Value (Some folder.Path.LocalPath)
                }
                pick |> Async.StartImmediate

            createEffect (fun () ->
                match library.Songs.TryValue with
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
                update shell.Player (SongPlayer.songPlayerView playback.Value onToggle nextSong)
            )

            createEffect (fun () ->
                update shell.Search (Search.searchView onSearchChanged)
            )

            createEffect (fun () ->
                update
                    shell.Playlists
                    (PlaylistPanel.view
                        masterPlaylist.Value
                        playlists.Value
                        viewingPlaylistId.Value
                        editingPlaylistId.Value
                        onSelectPlaylist
                        onStartRename
                        onCommitRename
                        onCreatePlaylist)
            )

            createEffect (fun () ->
                if not layoutSeeded.Value then
                    match library.Settings.TryValue with
                    | Ready settings ->
                        layoutSeeded.Value <- true
                        if not layoutFromUser.Value then
                            columnLayout.Value <- settings.SongGridColumns
                    | Failed _ ->
                        layoutSeeded.Value <- true
                    | Pending -> ()
                let reading = library.Songs.TryValue
                let viewingId = viewingPlaylistId.Value
                let master = masterPlaylist.Value
                let userPlaylists = playlists.Value
                let query = searchQuery.Value
                let rows =
                    match reading with
                    | Ready songs ->
                        match Playlists.tryFind viewingId master userPlaylists with
                        | Some playlist ->
                            Playlists.songsInOrder playlist songs
                            |> Array.filter (Playlists.matchesSearch query)
                        | None -> [||]
                    | _ -> Array.empty
                update
                    shell.Songs
                    (RootViews.songsTableView reading rows onPlay getPlaylists onAddToPlaylist onLayoutChanged columnLayout.Value)
            )

            createEffect (fun () ->
                let isOpen = settingsOpen.Value
                shell.Dock.IsEnabled <- not isOpen
                shell.Settings.IsHitTestVisible <- isOpen
                update
                    shell.Settings
                    (AppSettingsModal.view
                        (displayedSettings ())
                        isOpen
                        onBrowseSettings
                        (fun () -> settingsOpen.Value <- false))
            )
        )

        {
            Host = shell.Root
            Dispose = fun () -> graph.Dispose ()
        }
