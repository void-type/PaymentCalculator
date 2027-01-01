# Payment Calculator

[![License](https://img.shields.io/github/license/void-type/PaymentCalculator.svg)](https://github.com/void-type/PaymentCalculator/blob/main/LICENSE.txt)
[![ReleaseVersion](https://img.shields.io/github/release/void-type/PaymentCalculator.svg)](https://github.com/void-type/PaymentCalculator/releases)
[![Build Status](https://github.com/void-type/PaymentCalculator/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/void-type/PaymentCalculator/actions/workflows/build.yml)

Payment Calculator is a loan amortization calculator made with .NET.

Payment Calculator runs on Windows or WebAssembly. You can try the WebAssembly version [here](https://void-type.net/payment_calculator).

Releases 3.0+ moved to .NET 5+ and will require the runtime for the framework version. This release also builds for WebAssembly.

Releases 2.2 have a portable version that is larger, but only requires the single exe file run. The framework version requires the [.NET Core 3.1 runtime](https://dotnet.microsoft.com/download/dotnet-core/3.1) to be installed.

Releases 2.0 and 2.1 require the [.NET Core 3.0 runtime](https://dotnet.microsoft.com/download/dotnet-core/3.0) to be installed.

Releases prior to 2.0 were built with .NET Framework 4.6.1 and should run on Windows 7 and later without any extra installs.

## Features

* Build an amortization schedule for loans and mortgages.
* See loan metrics like total interest paid and total paid over the lifetime of the loan.
* Add to or reduce any payment. A payment that doesn't cover the interest due adds the unpaid interest to the balance (capitalized interest), and any balance still owed at the end is shown.
* Repeat a payment modification over a range of periods, such as an extra payment every month for a year or once a year to the end of the loan.
* Project an investment's growth, and change any period's contribution, including withdrawals, one at a time or over a range of periods (web version).

This project uses the [VoidCore.Finance](https://github.com/void-type/VoidCore) library.

## Comments

This application has it's roots in Visual Basic class assignment I had in college. It was an amortization calculator written in VB.NET and WinForms.

I wanted to port that assignment to C#, but there wasn't a C# variant of the Microsoft.VisualBasic.Financial library, and .NET was not open source at the time.

So, I created this project. Within it, the beginnings of VoidCore.Financial took shape via reverse-engineering the financial functions in VB.NET and Excel. I ran into some errata in the VB implementation when I was first developing the library. I believe I worked around them by using decimal types and using some improved logic, so my implementation will not be a perfect emulation.

I can't guarantee it will be bug-free, but there are some unit tests for common use-cases.

## Developers

To work on Payment Calculator, you will need the [.NET SDK](https://dotnet.microsoft.com/download). The WPF app only builds on Windows.

See the /build folder for scripts used to test and build this project.

There are [VSCode](https://code.visualstudio.com/) tasks for each script. The build task (ctrl + shift + b) performs the standard production CI build.

Run build.ps1 to make a production build.

```powershell
./build/build.ps1
```

Restore fails on known vulnerabilities in any package, including transitive ones (NuGet Audit). Run `./build/updateDependencies.ps1` to update packages and tools within their current major version.

CI runs on [GitHub Actions](https://github.com/void-type/PaymentCalculator/actions/workflows/build.yml). To tag and create a GitHub release, run the Release workflow manually on main. The release notes list the commit subjects since the previous release tag (`build/releaseNotes.ps1`). Start a commit subject with `[skip notes]` to leave it out. The site is deployed from a local build with the deploy scripts.
