# Buform

![GitHub](https://img.shields.io/github/license/fedandburk/buform.svg)
![Nuget](https://img.shields.io/nuget/v/Fedandburk.Buform.svg)
[![CI](https://github.com/fedandburk/buform/actions/workflows/ci.yml/badge.svg)](https://github.com/fedandburk/buform/actions/workflows/ci.yml)
[![CodeFactor](https://www.codefactor.io/repository/github/fedandburk/buform/badge)](https://www.codefactor.io/repository/github/fedandburk/buform)

Buform builds native forms and lists for .NET iOS, Android and MAUI.

| iOS | | Android | |
|---|---|---|---|
| ![Form on iOS](https://raw.githubusercontent.com/fedandburk/buform/develop/docs/images/form-ios-light.png) | ![Form on iOS in dark mode](https://raw.githubusercontent.com/fedandburk/buform/develop/docs/images/form-ios-dark.png) | ![Form on Android](https://raw.githubusercontent.com/fedandburk/buform/develop/docs/images/form-android-light.png) | ![Form on Android in dark mode](https://raw.githubusercontent.com/fedandburk/buform/develop/docs/images/form-android-dark.png) |

## Installation

```bash
dotnet add package Fedandburk.Buform
```

Requirements: .NET 11, iOS 15 or later, Android 8.0 (API level 26) or later.

## Usage

In a view model:

```csharp
Form = new Form(this)
{
    new LabeledFormGroup("Server")
    {
        new TextInputFormItem(() => Server) { Placeholder = "Server" },
        new SegmentsFormItem<ConnectionType>(() => Type) { Source = ConnectionTypes },
    },
    new LabeledFormGroup("Authorization")
    {
        new SwitchFormItem(() => IsAnonymousLogin) { Label = "Anonymous login" },
        new TextInputFormItem(() => Username) { Label = "Username" },
        new TextInputFormItem(() => Password) { Label = "Password", IsSecure = true },
    },
    new LabeledFormGroup
    {
        new ButtonFormItem(ConnectCommand) { Label = "Connect" },
    },
};
```

On iOS:

```csharp
var source = new FormTableViewSource(TableView) { Form = viewModel.Form };
```

On Android:

```csharp
recyclerView.Form = viewModel.Form;
```

In .NET MAUI:

```xml
<buform:FormView Form="{Binding Form}" />
```

[Getting started](https://github.com/fedandburk/buform/wiki/Getting-started) has the full setup for each platform.

## Features

- [form items](https://github.com/fedandburk/buform/wiki/Items) for text, text input, switch, slider, stepper, segments, date and time, and buttons
- [pickers](https://github.com/fedandburk/buform/wiki/Pickers) for one value, many values or values that load later
- two-way binding to any view model that implements `INotifyPropertyChanged`
- animated updates and selection, and on iOS also swipe to delete and reorder
- [validation](https://github.com/fedandburk/buform/wiki/Validation), with [FluentValidation](https://github.com/FluentValidation/FluentValidation) or custom rules
- [custom form items, headers and footers](https://github.com/fedandburk/buform/wiki/Customisation)
- [plugins](https://github.com/fedandburk/buform/wiki/Plugins) that add more form items, such as a colour picker
- Liquid Glass on iOS and Material 3 on Android, in the colours of the app
- full trimming and Native AOT

## Packages

| Package | Contents |
|---|---|
| [Fedandburk.Buform](https://www.nuget.org/packages/Fedandburk.Buform) | the form model, and the iOS and Android views |
| [Fedandburk.Buform.Maui](https://www.nuget.org/packages/Fedandburk.Buform.Maui) | the .NET MAUI views |
| [Fedandburk.Buform.FluentValidation](https://www.nuget.org/packages/Fedandburk.Buform.FluentValidation) | validation with FluentValidation |
| [Fedandburk.Buform.ColorPicker](https://www.nuget.org/packages/Fedandburk.Buform.ColorPicker) | a plugin with a colour picker item |

## Documentation

- [Wiki](https://github.com/fedandburk/buform/wiki)
- Example apps: [iOS](https://github.com/fedandburk/buform/tree/develop/Buform.Example.iOS), [Android](https://github.com/fedandburk/buform/tree/develop/Buform.Example.Droid) and [.NET MAUI](https://github.com/fedandburk/buform/tree/develop/Buform.Example.Maui)

## Licence

[MIT](https://github.com/fedandburk/buform/blob/develop/LICENSE)
