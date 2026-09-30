namespace BlastBeats.UI

open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Layout

module MainView =

    let private fileHeader (sourceDir: IWritable<string>) =
        Component.create("fileHeader", fun ctx ->
            let sourceDir = ctx.usePassed sourceDir

            let topLevel = TopLevel.GetTopLevel ctx.control

            let pickSourceFolder() = async {
                let options = FolderPickerOpenOptions(
                    Title = "Select your music directory",
                    AllowMultiple = false
                )
                let! folders = topLevel.StorageProvider.OpenFolderPickerAsync options |> Async.AwaitTask

                if not (Seq.isEmpty folders)
                then
                    let folder = Seq.head folders
                    sourceDir.Set folder.Path.LocalPath
            }

            let onButtonClick _ =
                pickSourceFolder() |> Async.StartImmediate

            let exitApp _ =
                match Application.Current.ApplicationLifetime with
                | :? IClassicDesktopStyleApplicationLifetime as desktop -> desktop.Shutdown()
                | _ -> ()

            let fileItems : Types.IView list = [
                MenuItem.create [
                    MenuItem.header "Set _music folder..."
                    MenuItem.onClick onButtonClick
                ]

                MenuItem.create [
                    MenuItem.header "_Exit"
                    MenuItem.onClick exitApp
                ]
            ]

            let menuItems : Types.IView list = [
                MenuItem.create [
                    MenuItem.header "_File"
                    MenuItem.viewItems fileItems
                ]
                // MenuItem.create [
                //     MenuItem.header "Preferences"
                // ]
            ]

            Menu.create [
                Menu.viewItems menuItems
            ]
            
        )

    let incrementButton() =
        Component.create("increment-button", fun ctx ->
            let state = ctx.useState 0

            DockPanel.create [
                DockPanel.children [
                    Button.create [
                        Button.dock Dock.Bottom
                        Button.onClick (fun _ -> state.Set(state.Current - 1))
                        Button.content "-"
                        Button.horizontalAlignment HorizontalAlignment.Stretch
                        Button.horizontalContentAlignment HorizontalAlignment.Center
                    ]
                    Button.create [
                        Button.dock Dock.Bottom
                        Button.onClick (fun _ -> state.Set(state.Current + 1))
                        Button.content "+"
                        Button.horizontalAlignment HorizontalAlignment.Stretch
                        Button.horizontalContentAlignment HorizontalAlignment.Center
                    ]
                    TextBlock.create [
                        TextBlock.dock Dock.Top
                        TextBlock.fontSize 48.0
                        TextBlock.verticalAlignment VerticalAlignment.Center
                        TextBlock.horizontalAlignment HorizontalAlignment.Center
                        TextBlock.text (string state.Current)
                    ]
                ]
            ]
        )

    let footer (sourceDir : IReadable<string>) =
        Component.create("footer", fun ctx ->
            let sd = ctx.usePassedRead sourceDir

            Border.create [
                Border.background "SlateGray"
                Border.height 40.0
                Border.child (
                    TextBlock.create [
                        TextBlock.horizontalAlignment HorizontalAlignment.Center
                        TextBlock.text $"Source Directory: %s{sd.Current}"
                    ]
                )
            ]
        )


    let view () =
        Component(fun ctx ->
            let sourceDir = ctx.useState ""
            let currentlyPlayingSongPath = ctx.useState ""

            DockPanel.create [
                DockPanel.children [
                    Border.create [
                        Border.dock Dock.Top
                        Border.minWidth 50
                        Border.child (fileHeader sourceDir)
                    ]
                    Border.create [
                        Border.dock Dock.Bottom
                        Border.child (footer sourceDir)
                    ]
                    Border.create [
                        Border.dock Dock.Top
                        Border.child (SongPlayer.view currentlyPlayingSongPath)
                    ]
                    Border.create [
                        Border.dock Dock.Bottom
                        Border.child (SongList.view sourceDir currentlyPlayingSongPath)
                    ]
                ]
            ]
        )
