namespace BlastBeats.UI

open System
open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Markup.Xaml.Styling
open Avalonia.Themes.Fluent
open Avalonia.FuncUI.Hosts


type MainWindow() =
    inherit HostWindow()
    do
        base.Title <- "BlastBeats"
        base.Content <- MainView.view ()

type App() =
    inherit Application()

    override this.Initialize() =
        this.Styles.Add (FluentTheme())
        let dataGridTheme = StyleInclude(baseUri = null)
        dataGridTheme.Source <- Uri("avares://Avalonia.Controls.DataGrid/Themes/Fluent.v2.xaml")
        this.Styles.Add dataGridTheme
        this.RequestedThemeVariant <- Styling.ThemeVariant.Dark

    override this.OnFrameworkInitializationCompleted() =
        match this.ApplicationLifetime with
        | :? IClassicDesktopStyleApplicationLifetime as desktopLifetime ->
            desktopLifetime.MainWindow <- MainWindow()
        | _ -> ()

module Program =
    open Optris.Icons.Avalonia
    open Optris.Icons.Avalonia.FontAwesome7

    [<EntryPoint>]
    let main(args: string[]) =
        IconProvider.Current
            .Register<FontAwesome7IconProvider>()
            |> ignore

        AppBuilder
            .Configure<App>()
            .UsePlatformDetect()
            .UseSkia()
            .StartWithClassicDesktopLifetime(args)
