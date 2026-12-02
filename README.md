# Prahelika.Calculators

[![CI](https://github.com/PD0704/Prahelika.Calculators/actions/workflows/ci.yml/badge.svg)](https://github.com/PD0704/Prahelika.Calculators/actions/workflows/ci.yml)

[![codecov](https://codecov.io/github/PD0704/Prahelika.Calculators/graph/badge.svg?token=17T79DPBE4)](https://codecov.io/github/PD0704/Prahelika.Calculators)

[![NuGet](https://img.shields.io/nuget/vpre/Prahelika.Calculators)](https://www.nuget.org/packages/Prahelika.Calculators)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A tested .NET library with basic, scientific, finance, India finance, loan, statistics, unit, date and programmer calculators, plus a REST API and a website that use it.

![Finance calculator showing a loan EMI](docs/images/finance.png)

## Live demo

**[prahelika-calculators.onrender.com](https://prahelika-calculators.onrender.com)**

The API, with Swagger documentation you can try in the browser: **[prahelika-calculators-api.onrender.com](https://prahelika-calculators-api.onrender.com)**

Both run on a free plan, so they sleep when nobody is using them. The first visit after a quiet spell can take about a minute to wake up.

## What's inside

| Part | What it is |
|---|---|
| **Core library** (NuGet: `Prahelika.Calculators`) | The calculators. Results come back as a `CalcResult<T>` object instead of exceptions for bad input. |
| **API** (ASP.NET Core 10 Minimal API) | Every calculator as an endpoint, with Swagger documentation at `/swagger`, rate limiting and a health check. |
| **Web** (Razor Pages) | A website with every calculator, dark mode, a history of your last results, copy buttons and an on-screen keypad. |
| **Tests** (xUnit, Playwright) | Over 1,100 automated tests: unit tests for the library, integration tests for the API and pages, and real-browser tests. They run on every pull request, with code coverage for the library. |

## Calculators

- **Basic:** add, subtract, multiply, divide, remainder and percentage, using exact `decimal` arithmetic.
- **Scientific:** power, roots, logarithms, trigonometry in degrees or radians, and factorial, using `double`.
- **Finance:** simple and compound interest, loan EMI and amortisation schedule, SIP, ROI and GST, with rounding to 2 decimal places.
- **India Finance:** Fixed Deposit (FD), Recurring Deposit (RD), Public Provident Fund (PPF), GST split into CGST and SGST, and an income-tax estimate under the new regime (FY 2026-27, surcharge not included).
- **Loan tools:** what a prepayment saves, comparing two loans, and how much you can borrow.
- **Statistics:** mean, median, mode, and population and sample standard deviation.
- **Units:** length, weight, temperature, area and volume.
- **Dates:** age in years, months and days, days between two dates, and adding or subtracting months or days.
- **Programmer:** binary, octal, decimal and hexadecimal conversion, and AND, OR, XOR, NOT and bit shifts.

## Use the library

```
dotnet add package Prahelika.Calculators
```

```csharp
using Prahelika.Calculators.Core.Basic;

var calculator = new BasicCalculator();
var result = calculator.Divide(10m, 4m);

Console.WriteLine(result.IsSuccess ? result.Value : result.Message); // 2.5
```

More examples are on the [NuGet page](https://www.nuget.org/packages/Prahelika.Calculators).

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
git clone https://github.com/PD0704/Prahelika.Calculators.git
cd Prahelika.Calculators
dotnet run --project Prahelika.Calculators/src/Prahelika.Calculators.Web
```

To run the API with Swagger instead, use the `Prahelika.Calculators.Api` project in the same way and open `/swagger`.

To run all the tests:

```
dotnet test Prahelika.Calculators/Prahelika.Calculators.slnx
```

## API example

```
GET /api/scientific/sin?angle=90&unit=degrees
```

The response contains the result and the unit that was used. Errors use the standard problem-details format (RFC 9457), with an extra `code` field.

The API limits each client to 60 requests per minute (`429` with a `Retry-After` header above that), and `GET /health` answers `Healthy` for uptime checks.

## Roadmap

- [x] Basic, scientific and finance calculators
- [x] REST API with Swagger
- [x] Website
- [x] Automated tests and CI with code coverage
- [x] Automatic NuGet publishing from version tags
- [x] Live demo
- [x] Version 1.0.0
- [x] India finance: FD, RD, PPF, GST split into CGST and SGST, and an income-tax estimate
- [x] Loan tools: prepayment, comparing loans, and a repayment chart
- [x] More calculators: statistics, unit converter, dates and programmer
- [x] Dark mode, calculation history, copy button and an on-screen keypad
- [x] Accessibility and browser tests
- [x] API hardening: health check, rate limiting and request logging

## Contributing

Contributions and ideas are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) for how to get started.

## Licence

MIT. See [LICENSE](LICENSE).
