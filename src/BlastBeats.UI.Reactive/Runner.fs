namespace BlastBeats.UI.Reactive

open System
open Avalonia.Threading
open Avalonia.FuncUI.Hosts
open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open BlastBeats.UI.Reactive.Views
open Ranvier

type Runner = {
    Host : HostControl
    Dispose : unit -> unit
}

module Runner =
    let start () =
        Dispatcher.UIThread.VerifyAccess ()
        let host = HostControl ()
        let ui = SynchronizationContextDispatcher (AvaloniaSynchronizationContext ())
        let graph = new Graph (GraphOptions.Default.WithDispatcher ui)

        graph.Run (fun () ->
            let library = AppState.create ()
            let playback = createSignal <| Playback.Default()
            let sort = createSignal None
            let order = createSignal Array.empty<Song>
            let masterPlaylist = createSignal (Playlists.createMasterPlaylist [||])
            let playlists = createSignal Array.empty<Playlist>
            let editingPlaylistId = createSignal (None : Guid option)
            onCleanup (fun () -> Playback.release playback.Peek)

            let setOrder next =
                if not (SongDataTableView.sameOrder order.Peek next) then
                    order.Value <- next

            let tryNext (song : Song) =
                let queue = order.Peek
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

            let rec nextSong() = 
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

            createEffect (fun () ->
                let currentSort = sort.Value
                let currentMaster = masterPlaylist.Value
                let userPlaylists = playlists.Value
                let editingId = editingPlaylistId.Value
                let reading = library.Songs.TryValue
                let shownMaster, rows =
                    match reading with
                    | Ready songs ->
                        let nextMaster =
                            { Playlists.createMasterPlaylist songs with
                                Id = currentMaster.Id }
                        if currentMaster.SongIds <> nextMaster.SongIds || currentMaster.Name <> nextMaster.Name then
                            masterPlaylist.Value <- nextMaster
                        setOrder songs
                        nextMaster, songs
                    | _ ->
                        setOrder Array.empty
                        currentMaster, Array.empty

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

                let onVisibleOrder nextSort visible =
                    if sort.Peek <> nextSort then
                        sort.Value <- nextSort
                    if not (Array.isEmpty visible) then
                        setOrder visible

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

                let view =
                    RootViews.appView
                        reading
                        rows
                        playback.Value
                        currentSort
                        onPlay
                        onToggle
                        nextSong
                        onVisibleOrder
                        shownMaster
                        userPlaylists
                        editingId
                        onStartRename
                        onCommitRename
                        onCreatePlaylist

                (host :> IViewHost).Update (Some view)
            )
        )

        {
            Host = host
            Dispose = fun () -> graph.Dispose ()
        }
