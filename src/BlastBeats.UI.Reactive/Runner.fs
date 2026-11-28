namespace BlastBeats.UI.Reactive

open Avalonia.Threading
open Avalonia.FuncUI.Hosts
open BlastBeats.Domain.Reactive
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
            createEffect (fun () ->
                let view = RootViews.songsTableView library.Songs.TryValue ignore
                (host :> IViewHost).Update (Some view)
            )
        )

        {
            Host = host
            Dispose = fun () -> graph.Dispose ()
        }
