namespace BlastBeats.UI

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

        let playlists = appState.Current.AllPlaylists

        let optionalFieldTemplate field = 
            TextBlock.create [
                TextBlock.foreground "White"
                TextBlock.text (field |> Option.defaultValue "-")
                TextBlock.verticalAlignment VerticalAlignment.Center
            ]
        let fieldTemplate field =
            optionalFieldTemplate (Some field)

        DataGrid.create [
                DataGrid.canUserReorderColumns true
                DataGrid.canUserResizeColumns true
                DataGrid.canUserSortColumns true
                DataGrid.useLogicalScrollable true
                DataGrid.items playlists
                DataGrid.columns [
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Name"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<AppState.FilteredPlaylist>.create (fun pl -> pl.Name |> fieldTemplate)
                        )
                    ]
                    DataGridTemplateColumn.create [
                        DataGridColumn.header "Songs"
                        DataGridTemplateColumn.cellTemplate (
                            DataTemplateView<AppState.FilteredPlaylist>.create (fun pl -> pl.SongIds |> Array.length |> string |> fieldTemplate)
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