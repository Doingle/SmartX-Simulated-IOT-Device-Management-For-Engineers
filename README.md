# PROG7312_POE_Part1_Task2

**Author:** ST10434135 | Dylan Jurgens

---

## Table of Contents

* [Video Demonstration](#video-demonstration)
* [Project Description](#project-description)
* [System Architecture](#system-architecture)
* [Setup Instructions](#setup-instructions)
  * [1. Prerequisites](#1-prerequisites)
  * [2. Restoring Dependencies](#2-restoring-dependencies)
  * [3. Compiling the Project](#3-compiling-the-project)
  * [4. Setting up the Run Profile (API + Interface)](#4-setting-up-the-run-profile-api--interface)
* [References](#references)

---

## A note on Commit History

* The project was worked on over Tuesday September 8th to Monday September 14th, however, commits were only categorized and added today on September 14th, I'm writing this to express that the project was worked on in a timeously manner rather than rushed. The project was also developed and pushed to a personal repository first before classroom 50 and mirror pushed, to avoid losing the project once Emeris deletes the repository as this has happened to me in the past. 
  
---

## Video Demonstration

The video demonstration for this project can be found at the following link: [Video Demonstration]([https://youtube.com](https://youtu.be/x6RDbEus4CI))

---

## Project Description

SmartX is an IoT Telemetry & Asset Monitoring Platform built with C# and .NET 10. The platform simulates a high throughput industrial warehouse environment Warehouse East, staging real time sensor streams, monitoring facility environmental conditions, tracking motor power consumption.

---

## System Architecture

The solution ST10434135_PROG7312_POE.slnx is divided into three decoupled projects:

| Project | Role |
|---|---|
| `SmartX.Core` | Domain library. Contains domain models, custom generic collections RingBuffer<T>, telemetry packets, specialised reading structs, location tree validators |
| `SmartX.Api` | Minimal API backend. ASP.NET Core Minimal API hosting SQLite database persistence SmartXDbContext, an automated schema reconciler SchemaReconciler, a seeder, AES encryption services, and HTTP REST endpoints. |
| `SmartX.Interface` | Desktop GUI client. High-DPI Windows Forms application using design system tokens Theme, a strongly typed HTTP client SmartXApiClient, live ScottPlot charts, and interactive hover popups for progressive disclosure. |

---

## Setup Instructions

### 1. Prerequisites

Before setting up the project, ensure your development environment meets the following requirements:

* **Operating System:** Windows 10 / 11 (required for Windows Forms UI execution)
* **SDK Version:** [.NET 10 SDK](https://dotnet.microsoft.com/download)
* **IDE (Recommended):** Visual Studio 2026 / Visual Studio 2022 (version 17.10+) with the **.NET desktop development** and **ASP.NET and web development** workloads installed

---

### 2. Restoring Dependencies

To download and restore all required NuGet packages:

1. Open Visual Studio 2026.
2. Open the solution file ST10434135_PROG7312_POE.slnx. It Should appear at the bottom of the solution explorer, double click it first! (This is required later for running the project)
3. In **Solution Explorer**, right click the solution file (ST10434135_PROG7312_POE) and select **Restore NuGet Packages**.

---

### 3. Compiling the Project

To build all three solution projects (SmartX.Core, SmartX.Api, and SmartX.Interface):

**Via Visual Studio:**

1. Go to the top menu bar and select **Build** then **Build Solution** (or press Ctrl + Shift + B)
2. Verify the **Output** window displays: **Build: 3 succeeded, 0 failed**

---

### 4. Setting up the Run Profile (API + Interface)

The platform consists of a backend ASP.NET Core API (`SmartX.Api`) and a WinForms client (`SmartX.Interface`). Both must run at the same time for live telemetry simulated.

**Using Visual Studio Multiple Startup Projects:**

1. Open `ST10434135_PROG7312_POE.slnx` in Visual Studio.
2. In **Solution Explorer**, right click the solution root node and select **Configure Startup Projects...**
3. In the Properties dialog, select **Multiple startup projects**.
4. Set the Action dropdown for each project as follows:
   * `SmartX.Api` to **Start**
   * `SmartX.Interface` (or `ST10434135_PROG7312_POE`) to **Start**
   * `SmartX.Core` to **None**
5. Ensure `SmartX.Api` is listed **above** `SmartX.Interface` so the backend API initialises before the client GUI opens.
6. Click **Apply** and **OK**.
7. Press `F5` (Start Debugging) or `Ctrl` + `F5` (Start Without Debugging) to launch both applications together.
8. **On first launch, the project may take 10 - 20 seconds to successfully seed the simulated telemetry data, in which case, a user feedback warning will display that the API as unreachable, wait the 10 - 20 seconds and the application will successfully communicate with the API once telemetry data is fully seeded and tables have been constructed.**

---

**What happens on API boot:**

* Configures web host endpoint listening on `http://localhost:5219`.
* Runs `EnsureCreated()` to verify the SQLite database file `smartx.db`.
* Invokes `SchemaReconciler` to dynamically reconcile missing database columns.
* Seeds initial facility locations, 11 IoT sensors, and backfills 90 mins of telemetry ticks.
* Starts the `TelemetrySeederService` background process for live telemetry gen.

**What happens on Client boot:**

* Opens the desktop shell window.
* Connects to `http://localhost:5219` to fetch initial system locations and sensors.
* Displays the live telemetry dashboard, sensor registration form, attachment manager, and interactive detail hover popups.

---

## References

C# visual studio charts in .NET ScottPlot part 3. (2023). [Video] Directed by EETechStuff. YouTube. Available at: https://www.youtube.com/watch?v=hOvz3FCHGFY [Accessed 13 Sept. 2026].

Used for: Class: TelemetryDashboardView.cs Methods: UpdateSinglePlotAsync, ConfigurePlotStyle Lines: 157 - 200, 205 - 240

---

CoderPM2011, swharden (2026). GitHub - ScottPlot/ScottPlot: Interactive plotting library for .NET. [online] GitHub. Available at: https://github.com/ScottPlot/ScottPlot [Accessed 13 Sept. 2026].

Used for: ScattPlot integration, mainly aforementioned methods and classes. 

---

Jeow Li Huan (2025). Background tasks with hosted services in ASP.NET core. [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services?view=aspnetcore-10.0&tabs=visual-studio [Accessed 12 Sept. 2026].

Used for: Async and long running background worker processes which periodically execute background telemetry tick loops, independant of HTTP threads.
Classes: TelemetrySeederService : IHostedService, IDisposable Methods: StartAsync, ExecuteTickAsync Lines: 37 - 46, 52 - 72

---

Maze, C. (2021). Cancellation tokens with IAsyncEnumerable. [online] Code Maze. Available at: https://code-maze.com/csharp-cancellation-tokens-with-iasyncenumerable/ [Accessed 12 Sept. 2026].MicrosoftTeam (2026a). 

Used for: single shared http client instance, configured with global timeout. individual calls governed by per request CancellationTokenSource with 15 second timeouts for quick rests and 120 for larger file up/downloads
Classes: SmartXApiClient Methods: ExecuteWithTimeoutAsync<T>, UploadAttachmentAsync Lines: 146 - 167, 208 - 231

---

CryptoStream class (system.Security.Cryptography). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cryptostream?view=net-10.0 [Accessed 12 Sept. 2026].

Used for: disk chunked symmetric encryption using AES256, whole files not buffered into memory
Classes: AttachmentEndpoint.cs Lines: 83 - 98, 145 - 164

---

MicrosoftTeam (2026b). Encrypting data. [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/standard/security/encrypting-data [Accessed 12 Sept. 2026].

Used for: Same as above source: disk chunked symmetric encryption using AES256, whole files not buffered into memory
Classes: AttachmentEndpoint.cs Lines: 83 - 98, 145 - 164

---

MicrosoftTeam (2026c). IEnumerable interface (system.Collections.Generic). [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.ienumerable-1?view=net-10.0 [Accessed 9 Sept. 2026].

Used for: circular array implementation, data structure which overwrites oldest entries when full. Provides continuous memory use without reallocating arrays, drives the sliding window calculations for anomaly detections and progressive hover reveal anomaly reasons. 
Classes: RingBuffer.cs Methods: Add(T item), GetEnumerator() Lines: 70 - 81, 97 - 107

---

OpenAI (2025). ChatGPT. [online] ChatGPT. Available at: https://chatgpt.com/ [Accessed 11 Sept. 2026].

Used for: SmartX.Api, ISumulationClock.cs, SimulationClock.cs Lines 23 – 35, SeedNarrative.cs Lines 38 – 150, TelemetrySeederService.cs Lines 52 – 72, SensorEndpoint.cs
Used for: 

---

STOP using old data seeding methods - .NET 9 changes everything. (2025). [Video] Directed by DotNetMastery. YouTube. Available at: https://www.youtube.com/watch?v=pDq7XN-pPYM [Accessed 12 Sept. 2026].

Used for: scoping telemetry trajectories across the historical ticks of seeded data
Classes: SeedNarrative.cs, SimulationClock.cs Methods: SeedNarrative.GenerateTickBatches, SimulationClock.Advance Lines: 23 - 35, 38 - 150

---

## Declaration of AI Usage

Writing this project, I have utilized ChatGPT 5.0 LLM to assist with structuring and information gathering, as well as to provide me with instant feedback on my project to identify if I have missed nay vital information. Any work which is not my own has been, to the best of my abilities, correctly referenced and credited where it is due. Any AI outputs have been reworked to be made my own to the best of my abilities.

Background hosting, ticker intervals and scottplat WinForms integration guidence
https://chatgpt.com/share/6aa82b57-a3a4-83ea-a91f-e925ba60c236

Simulated time and seed scenarios
https://chatgpt.com/share/6aa824fd-2a0c-83ea-b151-3452c6d04206

---
