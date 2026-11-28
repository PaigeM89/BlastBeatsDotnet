namespace BlastBeats.UI.Reactive

open Avalonia
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Themes.Fluent
open Avalonia.FuncUI.Hosts
open Avalonia.Markup.Xaml.Styling
open System


type MainWindow() =
    inherit HostWindow()
    let runner = Runner.start ()
    do
        base.Title <- "BlastBeats"
        base.Content <- runner.Host
    override this.OnClosed(e) =
        runner.Dispose ()
        base.OnClosed e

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
