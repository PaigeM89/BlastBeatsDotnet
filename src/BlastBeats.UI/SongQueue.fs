namespace BlastBeats.UI

open BlastBeats.Domain
open BlastBeats.Domain.Songs
open BlastBeats.Domain.SongPlayer
open BlastBeats.Domain.AppState
open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
open Avalonia.Controls.Primitives
open Avalonia.Controls.Shapes
open Avalonia.Controls.Templates
open Avalonia.Styling
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Input
open Avalonia.Layout
open Avalonia.Media
open BlastBeats.UI.Components.ProDataGrid

(*
Still need to decide if I want a song queue in the UI at all...
*)

module SongQueue =
    let thing = 0

    let view (appState: IWritable<AppState.AppState>) =
        Component.create("song-queue", fun ctx ->
            let appState = ctx.usePassed appState

            let optionalFieldTemplate field = 
                TextBlock.create [
                    TextBlock.foreground "White"
                    TextBlock.text (field |> Option.defaultValue "-")
                    TextBlock.verticalAlignment VerticalAlignment.Center
                ]
            let fieldTemplate field =
                optionalFieldTemplate (Some field)

            DataGrid.create [
                DataGrid.canUserReorderColumns false
                DataGrid.canUserResizeColumns true
                DataGrid.canUserSortColumns false
                DataGrid.useLogicalScrollable true
            ]
        )