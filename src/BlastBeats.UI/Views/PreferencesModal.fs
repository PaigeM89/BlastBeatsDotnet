namespace BlastBeats.UI.Views

open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Platform.Storage
open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.Layout
open Avalonia.Media
open Avalonia.Threading

module PreferencesModal =

    open BlastBeats.Domain
    open BlastBeats.Domain.Preferences

    let view (modalIsOpen: IWritable<bool>) (preferences: IWritable<Preferences>) =
        Component.create("preferences-modal", fun ctx ->
            let modalIsOpen = ctx.usePassed modalIsOpen
            let preferences = ctx.usePassed preferences

            // Stay mounted so sibling views keep their state. The host is the
            // full-window scrim; hit testing is off while the dialog is closed.
            let host = ctx.control
            host.HorizontalAlignment <- HorizontalAlignment.Stretch
            host.VerticalAlignment <- VerticalAlignment.Stretch
            host.IsHitTestVisible <- modalIsOpen.Current
            host.Background <-
                if modalIsOpen.Current then
                    SolidColorBrush(Color.Parse "#80000000")
                else
                    null

            let topLevel = TopLevel.GetTopLevel host

            let pickSourceFolder() = async {
                let options = FolderPickerOpenOptions(
                    Title = "Select your music directory",
                    AllowMultiple = false
                )
                let! folders = topLevel.StorageProvider.OpenFolderPickerAsync options |> Async.AwaitTask

                if not (Seq.isEmpty folders)
                then
                    let folder = Seq.head folders
                    preferences.Set { preferences.Current with SourceDirectory = Some folder.Path.LocalPath }
            }

            let onButtonClick _ = pickSourceFolder() |> Async.StartImmediate

            let updatePreferencesTriggers = [ EffectTrigger.AfterChange preferences ]
            let updatePreferencesAsync = 
                async {
                    do! Preferences.savePreferences preferences.Current |> Async.AwaitTask
                    return ()
                }
            ctx.useEffect(
                (fun () -> updatePreferencesAsync |> Async.StartImmediate), updatePreferencesTriggers
            )

            Border.create [
                Border.isVisible modalIsOpen.Current
                Border.horizontalAlignment HorizontalAlignment.Center
                Border.verticalAlignment VerticalAlignment.Center
                Border.minWidth 420.0
                Border.maxWidth 520.0
                Border.padding 24.0
                Border.cornerRadius 8.0
                Border.background "#2d2d30"
                Border.borderBrush "#6a6a6a"
                Border.borderThickness 1.0
                Border.child (
                    StackPanel.create [
                        StackPanel.spacing 12.0
                        StackPanel.children [
                            TextBlock.create [
                                TextBlock.text "Preferences"
                                TextBlock.fontSize 18.0
                                TextBlock.fontWeight FontWeight.SemiBold
                            ]
                            TextBlock.create [
                                TextBlock.text (
                                    match preferences.Current.SourceDirectory with
                                    | None -> "No music directory set"
                                    | Some d -> $"Current directory:\n%s{d}"
                                )

                                TextBlock.textWrapping TextWrapping.Wrap
                            ]

                            Button.create [
                                Button.content "Set music directory..."
                                Button.horizontalAlignment HorizontalAlignment.Left
                                Button.onClick onButtonClick
                            ]

                            Button.create [
                                Button.content "Save and close"
                                Button.horizontalAlignment HorizontalAlignment.Left
                                Button.onClick (fun _ -> modalIsOpen.Set false)
                            ]
                        ]
                    ]
                )
            ]
        )