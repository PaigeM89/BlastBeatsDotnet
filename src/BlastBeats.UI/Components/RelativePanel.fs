namespace BlastBeats.UI.Components

module RelativePanel =
    open Avalonia.Controls
    open Avalonia.FuncUI.DSL
    open Avalonia.FuncUI.Builder
    open Avalonia.FuncUI.Types

    // 1. Create the base IView builder for RelativePanel
    let create (attrs: IAttr<RelativePanel> list): IView<RelativePanel> =
        ViewBuilder.Create<RelativePanel>(attrs)

    // // 2. Map children using the standard multiple content builder for panels
    // // Use Panel.ChildrenProperty from Avalonia.Controls rather than RelativePanel
    // let children (views: IView list) : IAttr<RelativePanel> =
    //     AttrBuilder<RelativePanel>.CreateContentMultiple(Panel.ChildrenProperty, views)


    // // 3. Expose the RelativePanel attached properties for its children
    // let alignTopWithPanel (value: bool) : IAttr<'t> =
    //     AttrBuilder<'t>.CreateProperty(RelativePanel.AlignTopWithPanelProperty, value, ValueNone)

    // let alignLeftWithPanel (value: bool) : IAttr<'t> =
    //     AttrBuilder<'t>.CreateProperty(RelativePanel.AlignLeftWithPanelProperty, value, ValueNone)

    // let alignRightWithPanel (value: bool) : IAttr<'t> =
    //     AttrBuilder<'t>.CreateProperty(RelativePanel.AlignRightWithPanelProperty, value, ValueNone)

    // let below (targetName: string) : IAttr<'t> =
    //     AttrBuilder<'t>.CreateProperty(RelativePanel.BelowProperty, targetName, ValueNone)

    // let alignLeftWith (targetName: string) : IAttr<'t> =
    //     AttrBuilder<'t>.CreateProperty(RelativePanel.AlignLeftWithProperty, targetName, ValueNone)
