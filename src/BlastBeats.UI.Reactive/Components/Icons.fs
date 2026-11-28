namespace BlastBeats.UI.Reactive.Components

[<AutoOpen>]
module Icons =
    open Avalonia.Controls
    open Avalonia.Controls.Primitives
    open Avalonia.FuncUI.Builder
    open Avalonia.FuncUI.DSL
    open Avalonia.FuncUI.Types
    open Avalonia.Media
    open Avalonia.Media.Immutable

    [<AutoOpen>]
    module Icon =

        let create (attrs: IAttr<Optris.Icons.Avalonia.Icon> list) : IView<Optris.Icons.Avalonia.Icon> =
            ViewBuilder.Create<Optris.Icons.Avalonia.Icon>(attrs)

        type Optris.Icons.Avalonia.Icon with

            static member value<'t when 't :> Optris.Icons.Avalonia.Icon>(value: string) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<string>(Optris.Icons.Avalonia.Icon.ValueProperty, value, ValueNone)

            static member animation<'t when 't :> Optris.Icons.Avalonia.Icon>
                (value: Optris.Icons.Avalonia.IconAnimation)
                : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<Optris.Icons.Avalonia.IconAnimation>(
                    Optris.Icons.Avalonia.Icon.AnimationProperty,
                    value,
                    ValueNone)

            static member fontSize<'t when 't :> Optris.Icons.Avalonia.Icon>(value: float) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<float>(TemplatedControl.FontSizeProperty, value, ValueNone)

            static member foreground<'t when 't :> Optris.Icons.Avalonia.Icon>(value: IBrush) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<IBrush>(TemplatedControl.ForegroundProperty, value, ValueNone)

            static member foreground<'t when 't :> Optris.Icons.Avalonia.Icon>(color: string) : IAttr<'t> =
                color |> Color.Parse |> ImmutableSolidColorBrush |> Optris.Icons.Avalonia.Icon.foreground

            static member foreground<'t when 't :> Optris.Icons.Avalonia.Icon>(color: Color) : IAttr<'t> =
                color |> ImmutableSolidColorBrush |> Optris.Icons.Avalonia.Icon.foreground

    [<AutoOpen>]
    module IconAttached =

        type Button with

            static member icon<'t when 't :> Button>(value: string) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<string>(Optris.Icons.Avalonia.Attached.IconProperty, value, ValueNone)

        type MenuItem with

            static member icon<'t when 't :> MenuItem>(value: string) : IAttr<'t> =
                AttrBuilder<'t>.CreateProperty<string>(
                    Optris.Icons.Avalonia.MenuItem.IconProperty,
                    value,
                    ValueNone)
