namespace BlastBeats.UI.Reactive

open Avalonia.Threading
open Avalonia.FuncUI.Hosts
open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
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
            let library = Library.create ()
            let playback = createSignal <| Playback.Default()
            onCleanup (fun () -> Playback.release playback.Peek)

            createEffect (fun () ->
                let onPlay song =
                    playback.Value <- Playback.play song playback.Value

                let onToggle () =
                    playback.Value <-
                        match playback.Value.State with
                        | Playing -> Playback.pause playback.Value
                        | Paused -> Playback.resume playback.Value

                let view =
                    RootViews.appView library.Songs.TryValue playback.Value onPlay onToggle

                (host :> IViewHost).Update (Some view)
            )
        )

        {
            Host = host
            Dispose = fun () -> graph.Dispose ()
        }
