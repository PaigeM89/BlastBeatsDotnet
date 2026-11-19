namespace BlastBeats.UI

open System
open BlastBeats.Domain
open BlastBeats.Domain.AppState
open BlastBeats.Domain.Songs
open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
open Avalonia.Controls.Templates
open Avalonia.Styling
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Input
open Avalonia.Layout
open Avalonia.VisualTree
open BlastBeats.UI.Components.ProDataGrid

module PlaylistDatagrid =
    open System.IO
    open Avalonia.Threading

    let view (appState : IWritable<AppState>) = Component.create("playlists-datagrid", fun ctx ->
        let appState = ctx.usePassed appState
        let editPlaylistNameId = ctx.useState None

        let playlists = appState.Current.AllPlaylists

        let updatePlaylistName playlistId (newName : string) =
            let updatedName, finishEdit = 
                if newName.EndsWith '\n'
                then newName.Remove (newName.Length - 1), true
                else newName, false
            let playlists =
                appState.Current.FilteredPlaylists
                |> Array.map (fun fp ->
                    if fp.Id = playlistId then { fp with Name = updatedName } else fp
                )
            { appState.Current with FilteredPlaylists = playlists } |> appState.Set
            if finishEdit
            then None |> editPlaylistNameId.Set

        let nameFieldTemplate (playlist : FilteredPlaylist) =
            Border.create [
                Border.child(
                    TextBlock.create [
                        TextBlock.foreground "White"
                        TextBlock.text $"{playlist.Name} ({playlist.SongIds |> Array.length} songs)"
                        TextBlock.verticalAlignment VerticalAlignment.Center
                        TextBlock.onDoubleTapped (fun _ ->
                            editPlaylistNameId.Set (Some playlist.Id)
                        )
                    ]
                )
            ]

        let nameTemplate (playlist : FilteredPlaylist) =
            match editPlaylistNameId.Current with
            | None -> nameFieldTemplate playlist
            | Some editingPlaylistNameId when editingPlaylistNameId <> playlist.Id -> 
                nameFieldTemplate playlist
            | Some editingPlyalistNameId ->
                Border.create [
                    Border.child(
                        TextBox.create [
                            TextBox.text playlist.Name
                            TextBox.onTextChanged (fun s -> updatePlaylistName editingPlyalistNameId s)
                        ]
                    )
                ]

        DataGrid.create [
                DataGrid.canUserReorderColumns false
                DataGrid.canUserResizeColumns false
                DataGrid.canUserSortColumns true
                DataGrid.useLogicalScrollable true
                DataGrid.items playlists
                DataGrid.columns [
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Playlist"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<AppState.FilteredPlaylist>.create nameTemplate
                        )
                    ]
                ]
            ]
    )

module Playlists =
    
    let private playlistControls (appState : IWritable<AppState>) = Component.create("playlists-controls", fun ctx ->
        let appState = ctx.usePassed appState
        let addNewPlaylist() =
            appState.Set <| AppState.addNewPlaylist appState.Current
        
        Border.create [
            Border.background "LightGray"
            Border.horizontalAlignment HorizontalAlignment.Stretch
            Border.minHeight 20.0
            Visual.clipToBounds false
            Border.child (
                StackPanel.create [
                    StackPanel.orientation Orientation.Horizontal
                    StackPanel.horizontalAlignment HorizontalAlignment.Center
                    StackPanel.verticalAlignment VerticalAlignment.Center
                    StackPanel.children [
                        Border.create [
                            Border.cornerRadius 12.0
                            Border.background "Blue"
                            Border.child (
                                Button.create [
                                    Button.content "New Playlist"
                                    Button.onClick (fun _ -> addNewPlaylist())
                                ]
                            )
                        ]
                    ]
                ]
            )
        ]
    )

    let view (appState : IWritable<AppState>) = Component.create("playlists", fun ctx ->
        DockPanel.create [
            DockPanel.children [
                Border.create [
                    Border.dock Dock.Top
                    Border.child (
                        TextBlock.create [
                            TextBlock.text "Playlists"
                            TextBlock.fontSize 22.0
                            TextBlock.horizontalAlignment HorizontalAlignment.Center
                        ]
                    )
                ]
                Border.create [
                    Border.child (playlistControls appState)
                    Border.dock Dock.Bottom
                ]
                Border.create [
                    Border.child (PlaylistDatagrid.view appState)
                    Border.dock Dock.Top
                ]
            ]
        ]
    )