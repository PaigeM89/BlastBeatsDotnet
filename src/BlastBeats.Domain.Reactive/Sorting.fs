namespace BlastBeats.Domain.Reactive

open System
open BlastBeats.Domain.Reactive.Types

module Sorting =

    let direction rule =
        match rule with
        | TrackNumber d
        | Title d
        | Artist d
        | Album d
        | Duration d
        | Genre d
        | Year d -> d

    let private compareText (a : string) (b : string) =
        String.Compare(a, b, StringComparison.OrdinalIgnoreCase)

    let compareBy (rule : SortValue) : Song -> Song -> int =
        let ascending : Song -> Song -> int =
            match rule with
            | TrackNumber _ -> fun a b -> compare a.TrackNumber b.TrackNumber
            | Title _ -> fun a b -> compareText a.Title b.Title
            | Artist _ -> fun a b -> compareText a.Artist b.Artist
            | Album _ -> fun a b -> compareText a.Album b.Album
            | Duration _ -> fun a b -> compare a.Duration b.Duration
            | Genre _ -> fun a b -> compareText (genresToSting a) (genresToSting b)
            | Year _ -> fun a b -> compare a.Year b.Year
        match direction rule with
        | Ascending -> ascending
        | Descending -> fun a b -> ascending b a

    // Ties fall back to the incoming position, so equal songs keep their relative order.
    let sortSongs (rules : SortValue array) (songs : Song array) =
        if Array.isEmpty rules then
            songs
        else
            let comparers = rules |> Array.map compareBy
            songs
            |> Array.mapi (fun index song -> index, song)
            |> Array.sortWith (fun (ia, a) (ib, b) ->
                let byRules =
                    comparers
                    |> Array.tryPick (fun comparer ->
                        match comparer a b with
                        | 0 -> None
                        | result -> Some result)
                match byRules with
                | Some result -> result
                | None -> compare ia ib)
            |> Array.map snd

    let allFields : (string * (SortDirection -> SortValue)) array = [|
        "Track", TrackNumber
        "Title", Title
        "Artist", Artist
        "Album", Album
        "Duration", Duration
        "Genre", Genre
        "Year", Year
    |]

    let fieldIndex rule =
        match rule with
        | TrackNumber _ -> 0
        | Title _ -> 1
        | Artist _ -> 2
        | Album _ -> 3
        | Duration _ -> 4
        | Genre _ -> 5
        | Year _ -> 6

    let withField index rule =
        let _, create = allFields[index]
        create (direction rule)

    let withDirection newDirection rule =
        let _, create = allFields[fieldIndex rule]
        create newDirection

    let defaultRule = Artist Ascending
