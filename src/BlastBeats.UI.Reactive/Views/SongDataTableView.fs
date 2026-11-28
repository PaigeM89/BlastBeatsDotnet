namespace BlastBeats.UI.Reactive.Views

open System
open BlastBeats.UI.Reactive.Components
open BlastBeats.Domain.Reactive
open BlastBeats.Domain.Reactive.Types
open Avalonia.Controls
open Avalonia.Layout
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types

module SongDataTableView =
    open Avalonia.Styling
    open Avalonia.Media
    open Avalonia.FuncUI

    let private alternatingRowStyle =
        let style = Style(fun s -> s.OfType<DataGridRow>().NthChild(2, 0))
        style.Setters.Add(Setter(DataGridRow.BackgroundProperty, SolidColorBrush(Color.Parse("#15808080"))))
        style

    let songsDataTableView (songs : Song array) onPlay =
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
            DataGrid.background "DarkGray"
            DataGrid.styles [ (alternatingRowStyle :> IStyle) ]
            
            // DataGrid.onDoubleTapped (fun e -> onPlay e.)
            DataGrid.items songs
            DataGrid.columns [
                DataGridTemplateColumn.create [
                    DataGridColumn.header "Track"
                    DataGridTemplateColumn.cellTemplate (
                        DataTemplateView<Song>.create (fun song -> song.TrackNumber |> Option.map string |> Option.defaultValue "" |> fieldTemplate)
                    )
                ]
                DataGridTemplateColumn.create [
                    DataGridColumn.header "Song Title"
                    DataGridTemplateColumn.cellTemplate (
                        DataTemplateView<Song>.create (fun song -> fieldTemplate song.Title)
                    )
                ]
                DataGridTemplateColumn.create [
                    DataGridColumn.header "Artist"
                    DataGridTemplateColumn.cellTemplate (
                        DataTemplateView<Song>.create (fun song -> fieldTemplate song.Artist)
                    )
                ]
                DataGridTemplateColumn.create [
                    DataGridColumn.header "Album"
                    DataGridTemplateColumn.cellTemplate (
                        DataTemplateView<Song>.create (fun song -> fieldTemplate song.Album)
                    )
                ]
                DataGridTemplateColumn.create [
                    DataGridColumn.header "Genre(s)"
                    DataGridTemplateColumn.cellTemplate (
                        DataTemplateView<Song>.create (fun song -> genresToSting song |> fieldTemplate)
                    )
                ]
                DataGridTemplateColumn.create [
                    DataGridColumn.header "Duration"
                    DataGridTemplateColumn.cellTemplate (
                        DataTemplateView<Song>.create (fun song -> song |> durationToDisplayString |> fieldTemplate)
                    )
                ]
            ]
        ]
