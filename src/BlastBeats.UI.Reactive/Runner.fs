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
            let editingPlaylistId = createSignal (None : Guid option)
            let settingsOpen = createSignal false
            onCleanup (fun () -> Playback.release playback.Peek)

            let tryNext (song : Song) =
                let queue = library.Songs.Peek
                if isNull queue then
                    None
                else
                    match queue |> Array.tryFindIndex (fun queued -> queued.Id = song.Id) with
                    | Some index when index + 1 < queue.Length -> Some queue[index + 1]
                    | _ -> None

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

            let onPlay song =
                playback.Value <- Playback.play song onEnded playback.Peek

            let onToggle () =
                playback.Value <-
                    match playback.Peek with
                    | current when current.State = Playing -> Playback.pause current
                    | current ->
                        match current.Player, current.Song with
                        | None, Some song -> Playback.play song onEnded current
                        | _ -> Playback.resume current

            let onCreatePlaylist () =
                let playlist = Playlists.createNew ()
                playlists.Value <- Playlists.add playlist playlists.Peek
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
                            AppState.applySourceDirectory library (Some folder.Path.LocalPath)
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
                update
                    shell.Playlists
                    (PlaylistPanel.view
                        masterPlaylist.Value
                        playlists.Value
                        editingPlaylistId.Value
                        onStartRename
                        onCommitRename
                        onCreatePlaylist)
            )

            createEffect (fun () ->
                let reading = library.Songs.TryValue
                let rows =
                    match reading with
                    | Ready songs -> songs
                    | _ -> Array.empty
                update
                    shell.Songs
                    (RootViews.songsTableView reading rows onPlay getPlaylists onAddToPlaylist)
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
