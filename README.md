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

The video demonstration for this project can be found at the following link: [Video Demonstration](https://youtube.com)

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
2. Open the solution file ST10434135_PROG7312_POE.slnx.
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



---
