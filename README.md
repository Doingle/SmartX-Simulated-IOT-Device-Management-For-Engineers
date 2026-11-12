# PROG7312_POE_Part3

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
  * [4. Setting up the Run Profile (API, Simulator and Interface)](#4-setting-up-the-run-profile-api-simulator-and-interface)
* [Using the Device Simulator](#using-the-device-simulator)
* [Configuration](#configuration)
* [Command Stream Page](#command-stream-page)
* [Network Topology Page](#network-topology-page)
* [Data Structures in Part 2](#data-structures-in-part-2)
* [Data Structures in Part 3](#data-structures-in-part-3)
* [How to Test Part 2](#how-to-test-part-2)
* [How to Test Part 3](#how-to-test-part-3)
* [Troubleshooting](#troubleshooting)
* [References](#references)
* [Declaration of AI Usage](#declaration-of-ai-usage)

---

## Video Demonstration

**Part 3 Video Demonstration:**: To be added

---

## Project Description

SmartX is an IoT Telemetry & Asset Monitoring Platform built with C# and .NET 10. The platform simulates a high throughput industrial warehouse environment Warehouse East, staging real time sensor streams, monitoring facility environmental conditions, tracking motor power consumption.

Part 2 adds the Real Time Command Stream. Simulated ESP32 devices post telemetry to the API over HTTP. The API places each packet in a standard first in first out queue or, for critical readings, a priority queue that is always processed first. Live device state is held in memory for constant time lookup. The second pillar of the client shows the live stream, lets an operator override actuators with undo, and suggests actions learned from previous operator behaviour.

Part 3 adds the Warehouse East wireless mesh topology, an AVL tree history index, and real time SignalR push alerts. The API models the facility as a 20 node mesh graph priced with a first order radio energy model, computes reachability, articulation points, minimum spanning trees, and shortest paths, and pushes live changes over `/hubs/live`. The third pillar of the client visualises the mesh on an interactive floor plan, tracks routes per device, and queries unbounded sensor history.

---

## System Architecture

The solution `ST10434135_PROG7312_POE.slnx` is divided into four decoupled projects:

| Project | Role |
|---|---|
| `SmartX.Core` | Domain library. Contains domain models, custom generic collections `RingBuffer<T>`, telemetry packets, specialised reading structs, location tree validators. Part 2 adds the ingestion queue (`Queue` and `PriorityQueue`), the device registry (`Dictionary`), the alert tracker (`HashSet`), the sensor timeline (`SortedDictionary`), the command history (`Stack`) and the pattern analyser. Part 3 adds `AvlTree<TKey, TValue>`, `TelemetryHistoryIndex`, `MeshGraph`, `MeshAlgorithms`, `IndexedMinHeap<TItem, TPriority>`, `DisjointSet<T>`, `RadioModel`, `EnergyCost`, and `RelayBatteryProfile`. |
| `SmartX.Api` | Minimal API backend. ASP.NET Core Minimal API hosting SQLite database persistence `SmartXDbContext`, an automated schema reconciler `SchemaReconciler`, a seeder, AES encryption services, and HTTP REST endpoints. Part 2 adds a background ingestion worker, a disconnect monitor, override commands with undo, and the suggestion engine. Part 3 adds `TopologyService`, `MeshLayout`, `TopologyEndpoints`, `LiveHub`, `LiveNotifier`, and `LiveRecheckService`. |
| `SmartX.DeviceSimulator` | Console application that plays the part of the Warehouse East devices. It posts one reading per device to the API every two seconds, obeys operator overrides, simulates six ESP NOW relays and relay outages, and provides keyboard triggers for the demonstration scenarios. |
| `SmartX.Interface` | Desktop GUI client. High DPI Windows Forms application using design system tokens `Theme`, a strongly typed HTTP client `SmartXApiClient`, live ScottPlot charts, and interactive hover popups for progressive disclosure. Part 2 enables the Command Stream page. Part 3 adds `NetworkTopologyView`, `MeshCanvasControl`, `RouteTrackerControl`, `HistoryLogControl`, `LiveUpdatesClient`, and `ToastNotifier`. |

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
2. Open the solution file ST10434135_PROG7312_POE.slnx. It should appear at the bottom of the solution explorer, double click it first. (This is required later for running the project)
3. In **Solution Explorer**, right click the solution file (ST10434135_PROG7312_POE) and select **Restore NuGet Packages**.

---

### 3. Compiling the Project

To build all four projects (`SmartX.Core`, `SmartX.Api`, `SmartX.DeviceSimulator` and `SmartX.Interface`):

**Via Visual Studio:**

1. Go to the top menu bar and select **Build** then **Build Solution** (or press Ctrl + Shift + B)
2. Verify the **Output** window displays: **Build: 4 succeeded, 0 failed**

**Via .NET CLI:**

```
dotnet build ST10434135_PROG7312_POE.slnx
```

---

### 4. Setting up the Run Profile (API, Simulator and Interface)

The platform consists of a backend ASP.NET Core API (`SmartX.Api`), a console device simulator (`SmartX.DeviceSimulator`), and a WinForms client (`SmartX.Interface`). All three must run at the same time for live simulated telemetry.

**Using Visual Studio Multiple Startup Projects:**

1. Open `ST10434135_PROG7312_POE.slnx` in Visual Studio.
2. In **Solution Explorer**, right click the solution root node and select **Configure Startup Projects...**
3. Select **Multiple startup projects**.
4. Set the Action for each project:
   * `SmartX.Api` to **Start**
   * `SmartX.DeviceSimulator` to **Start**
   * `SmartX.Interface` (or `ST10434135_PROG7312_POE`) to **Start**
   * `SmartX.Core` to **None**
5. Use the arrows to move `SmartX.Api` to the top of the list.
6. Click **Apply** and **OK**.
7. Press `F5` (Start Debugging) or `Ctrl` + `F5` (Start Without Debugging). Three windows open: the API console, the simulator console and the SmartX client.
8. **On first launch, the project may take 10 to 20 seconds to successfully seed the simulated telemetry data, in which case, a user feedback warning will display that the API as unreachable, wait the 10 - 20 seconds and the application will successfully communicate with the API once telemetry data is fully seeded and tables have been constructed. During this time the simulator console prints `waiting for the api` and retries on its own. Once it prints `connected to http://localhost:5219`, tick lines appear every two seconds and the client shows live data.**

**Running without Visual Studio:**

Open three terminals in the solution folder and run, in this order:

```
dotnet run --project SmartX.Api
dotnet run --project SmartX.DeviceSimulator
dotnet run --project ST10434135_PROG7312_POE
```

Start the API first and wait for it to finish seeding before starting the client.

---

**What happens on API boot:**

* Listens on the configured URL (default `http://localhost:5219`).
* Runs `EnsureCreated()` to verify the SQLite database file `smartx.db`.
* Invokes `SchemaReconciler` to dynamically reconcile missing database columns and create missing tables.
* Seeds initial facility locations and 19 IoT devices, comprising 13 sensors and actuators plus 6 ESP NOW relays, without duplicating existing rows.
* Fills the device registry from the database for constant time lookup.
* Backfills 90 minutes of history only when the database has no telemetry, and populates both `TimelineStore` and `TelemetryHistoryIndex`.
* Restores override states and the undo stack.
* Seeds the operator action history used by the suggestion engine.
* Maps the SignalR hub at `/hubs/live` and starts `IngestionWorker`, `DisconnectMonitorService`, and `LiveRecheckService`.

**What happens on Simulator boot:**

* Reads the configured API address (default `http://localhost:5219`).
* Synchronises with the API simulated clock.
* Every two seconds polls the operator overrides and posts one reading per device, identified by MAC address.
* Prints one status line per tick.

**What happens on Client boot:**

* Opens the desktop shell window on Pillar 1. Pillars 2 and 3 are available from the left menu.
* Connects to `http://localhost:5219` to fetch initial system locations, registered sensors, live stream state, and mesh topology.
* Connects to `/hubs/live` via `LiveUpdatesClient` for real time push updates and falls back to polling if the hub is unreachable.
* Displays the live telemetry dashboard, sensor registration form, attachment manager, interactive detail hover popups, the Command Stream page, and the Network Topology page.

---

## Using the Device Simulator

The simulator window is a console application. Click inside the simulator console to give it focus before pressing a key. Each tick line reads like `[tick 37 | 14:22] sent 13 critical 0 | fan off relay on valve auto arm auto`. The `tick 37` entry shows the storyline tick index from 0 to 89. The `14:22` entry displays current simulated warehouse time. The `sent 13` value is the number of device packets posted during the tick. The `critical 0` value counts how many packets were routed to the critical priority queue lane. The trailing status values report actuator override states, where `auto` means no operator override is active.

| Key | What it simulates | What to look for |
|---|---|---|
| **C** | A critical power spike on the Segment B conveyor motor | console: `critical spike sent: lane Critical severity 3 with ... standard packets waiting`; client: a red CRITICAL row at the top of the packet feed |
| **B** | A burst of 300 standard packets followed by one critical spike | console: `burst sent 300 standard packets` and how many standard packets were still waiting; client: the CRITICAL row appears while standard rows are still arriving |
| **D** | The Pack Station 3 power meter going offline (press again to restore) | console: `Station Power - Pack Station 3 is now offline` or online; client: the row turns red and appears once under the **Disconnected** filter |
| **M** | The packing floor dock door opening, which lifts humidity out of its safe range | console: `dock door opened on the packing floor so humidity will climb for the next few minutes`; client: Humidity: Packing Floor turns amber, then clears after three normal readings |
| **R** | First press: Relay: Packing East fails. Second press: it returns and Relay, Receiving Door fails. Third press: all relays restored. | Network Topology page: the route moves around Packing East; with Receiving Door down, the six Receiving devices turn isolated and then down |
| **H** | Shows the key list | console: displays the simulator key command list |
| **Q** | Stops the simulator | console: `stopping` and exits the simulator process |

**Storyline events:**

The simulator runs a 90 tick loop (about three minutes) containing scripted warehouse events that occur without any key press:

* **Pack Station 3 heat rise:** Between ticks 30 and 45, Ambient Temperature 3 rises from 21.0 to 29.5 degrees Celsius, peaks between ticks 45 and 60, and gradually cools across ticks 67 to 89.
* **Dock door humidity episode:** At tick 40, the packing floor dock door opens, causing humidity to climb for up to 10 ticks before the door closes and humidity normalises.
* **Segment B conveyor motor power spike:** At ticks 60 to 61, conveyor motor power spikes to 1450 W, followed by power loss across ticks 62 to 66 (0 W), before returning to normal levels (820 to 880 W).
* **Segment B gate valve dropout:** At tick 70, the gate valve drops to closed (0) for 10 ticks.
* **Relay: Packing East:** Packing East drains below 25 percent from tick 47 and its battery is swapped at tick 75. While it is low it raises "relay battery low" and routing avoids it.

**Command line arguments:**

| Argument | Default | Purpose |
|---|---|---|
| `--api` | `http://localhost:5219` | Base URL of the SmartX gateway API |
| `--start-tick` | `0` | Initial tick index in the storyline from 0 to 89 |
| `--interval-ms` | `2000` | Delay between simulator tick cycles in milliseconds |
| `--burst` | `300` | Number of standard packets generated during a burst trigger |
| `--actions` | none | Scheduled actions formatted as `tick:action` pairs |

Example: `dotnet run --project SmartX.DeviceSimulator -- --start-tick 30` starts close to the heat rise.

In Visual Studio, arguments can be configured by right clicking `SmartX.DeviceSimulator` in **Solution Explorer**, selecting **Properties**, opening the **Debug** tab, clicking **Open debug launch profiles UI**, and entering arguments under **Command line arguments**.

---

## Configuration

| Setting | Default | Purpose |
|---|---|---|
| `SmartX:ListenUrl` | `http://localhost:5219` | HTTP endpoint URL that the API listens on |
| `ConnectionStrings:SmartX` | `Data Source=smartx.db` | SQLite database connection string |
| `Ingestion:SimulatedProcessingDelayMs` | `5` | Artificial delay per queued packet in milliseconds to simulate gateway processing budget |
| `Ingestion:CriticalTemperatureCelsius` | `28.5` | Temperature threshold above which readings are triaged into the critical queue |
| `AnomalyThresholds:MinHumidityPercent` | `35` | Lower threshold for safe facility relative humidity |
| `AnomalyThresholds:MaxHumidityPercent` | `60` | Upper threshold for safe facility relative humidity |
| `SMARTX_API_URL` | `http://localhost:5219` | Environment variable configuring the target API URL for the simulator |

Settings can be overridden via environment variables using a double underscore, for example `AnomalyThresholds__MaxHumidityPercent=65`.
Every setting has a default, so none is needed for a normal run.

---

## Command Stream Page

The Command Stream page consists of seven integrated panels:

The status strip at the top displays stream throughput and queue health across eight metric tiles: **Standard queue** depth, **Critical queue** depth, **Processed** counts (standard / critical), **Last critical wait** latency, **Active alerts** count, **Duplicates suppressed** count, **Device traffic** status (`live` or `no traffic`), and current **Simulated time**.

The device list in the upper left displays facility equipment with real time status indicators, categorized by type with search and alert filtering (**All devices**, **Any alert**, **Disconnected**, **Anomaly**, **Healthy**). A row tints red when offline, amber when an anomaly occurs, and blue when an actuator override is active.

The live packet feed in the lower left displays incoming telemetry packets in reverse chronological order. Critical packets appear in bold red at the top of the feed, displaying arrival lane, device name, reading value, queue wait latency, and anomaly notes.

The Suggested Actions control in the upper right displays recommendations generated by the pattern analyser. Confidence is the share of past occurrences of the trigger that operators followed with this action within ten minutes.

The Automated Insights control below suggested actions lists active facility issues ranked by severity, highlighting problem equipment with double click shortcuts to filter the device list.

The override commands panel provides manual control over warehouse actuators through dedicated action buttons, the high visibility **EMERGENCY STOP  |  Segment B relay off and valve closed** button, an **Undo** button to revert the latest action, and a rolling log of recent command history.

The timeline in the lower right renders timestamp ordered sensor readings using ScottPlot. Hovering over a point displays an interactive detail popup with contextual reading data. The chart automatically snaps back after a zoom or pan interaction.

---

## Network Topology Page

The **Network Topology** page presents the live Warehouse East wireless mesh and its history index across four areas:

* **Status strip:** Shows reachable nodes, isolated nodes, single points of failure, total routing tree energy in microjoules, and whether Prim and Kruskal agree (`match`).
* **Mesh canvas (`MeshCanvasControl`):** Draws the 120 by 60 metre Warehouse East floor plan with zones, the gateway in the shipping office, six ESP NOW relays, and 13 sensors and actuators. Active MST routing links, articulation point rings, low battery warnings, and isolated or down states update live.
* **Track a route (`RouteTrackerControl`):** Type a MAC address (for example `AA:BB:CC:00:00:08`), a sensor id or part of a name into the **Route Tracker**, or click a node on the canvas. The tracker lists every hop to the gateway with its distance, link quality and energy, and draws the route in amber. When Dijkstra's shortest path differs from the routing tree route, it is drawn dashed in violet and the energy difference is explained.
* **Query history (`HistoryLogControl`):** Pick a sensor, choose a from and to time (or a preset such as **All** or **1h**) and press **Query**. The readings come from the sensor's AVL tree on the API (`GET /api/telemetry/{sensorId}/range`). The statistics line shows how many readings came back and how many tree nodes were visited to find them, showing the logarithmic saving in action: a one hour window in a history of thousands of readings visits only a few dozen nodes.

---

## Data Structures in Part 2

| Structure | Collection | Class | Purpose |
|---|---|---|---|
| Standard lane | `Queue<T>` | `IngestionQueue` | Normal packets keep their arrival order |
| Critical lane | `PriorityQueue<TElement, TPriority>` | `IngestionQueue` | Critical packets skip the backlog and the most severe leaves first |
| Device registry | `Dictionary<TKey, TValue>` keyed by MAC | `DeviceRegistry` | Constant time lookup when a packet arrives |
| Active alerts | `HashSet<T>` of `AlertKey` | `AlertStateTracker` | An active alert cannot be raised twice |
| Sensor timeline | `SortedDictionary<TKey, TValue>` keyed by timestamp | `SensorTimeline` | Points are always in time order |
| Undo history | `Stack<T>` | `CommandHistory` | The newest command is undone first |
| Suggestion ranking | `PriorityQueue` capped at five | `PatternAnalyser` | Keeps the best suggestions without sorting every candidate |
| Learning window | `Queue<T>` and `HashSet<T>` | `PatternAnalyser` | Only the last ten minutes count and each occurrence counts once |

---

## Data Structures in Part 3

### History Index (AVL Tree)

Part 2 held at most 500 recent points per sensor in `SensorTimeline` (`SortedDictionary`). Part 3 adds `AvlTree<TKey, TValue>` (`SmartX.Core/Collections/AvlTree.cs`) and `TelemetryHistoryIndex` (`SmartX.Core/Telemetry/TelemetryHistoryIndex.cs`) so every sensor keeps an unbounded, self balancing binary search tree keyed by UTC timestamp. A height balance check runs after every insert or update (`Rebalance`, lines 240 to 269), performing single or double rotations to keep tree height bounded at $O(\log n)$ even when readings arrive in strictly ascending timestamp order.

```csharp
// SmartX.Core/Collections/AvlTree.cs (lines 243 to 255)
UpdateHeight(node);
int balance = BalanceOf(node);

// this if statement fixes a left heavy node, rotating child first for the left right case
if (balance > 1)
{
    if (BalanceOf(node.Left!) < 0)
    {
        node.Left = this.RotateLeft(node.Left!);
    }

    return this.RotateRight(node);
}
```

Range queries use `CollectRange` (lines 306 to 336) to prune subtrees outside the requested `[from, to]` window, visiting only $O(\log n + k)$ nodes where $k$ is the number of matching points. `TelemetryHistoryIndex.Query` (lines 122 to 159) wraps the lookup under a `ReaderWriterLockSlim` read lock and records `NodesVisited`, `TreeHeight`, `Rotations`, and elapsed microseconds.

```csharp
// SmartX.Core/Collections/AvlTree.cs (lines 318 to 334)
if (compareFrom > 0)
{
    this.CollectRange(node.Left, from, to, items, ref visited);
}

if (compareFrom >= 0 && compareTo <= 0)
{
    items.Add(new KeyValuePair<TKey, TValue>(node.Key, node.Value));
}

if (compareTo < 0)
{
    this.CollectRange(node.Right, from, to, items, ref visited);
}
```

### Mesh Graph

The mesh is an undirected graph stored as an adjacency list (`MeshGraph`). Each vertex is a node placed on the Warehouse East floor plan in metres. Each edge is a wireless link between two nodes within 30 metres of each other. An adjacency list suits a mesh because each node only has a handful of neighbours, so memory grows with the number of links, $O(V + E)$, instead of $V^2$ for a matrix.

**Edge weights are energy, not distance.** Each link is priced with the first order radio model (`RadioModel.LinkCost`, `SmartX.Core/Mesh/RadioModel.cs`, lines 28 to 48): sending one 250 byte packet costs electronics energy plus amplifier energy that grows with distance squared, and receiving costs electronics energy. The cost is divided by the link quality because a link that drops half its packets needs two attempts on average, and links touching a relay below 25 percent battery cost 1.5 times more so routing spares it.

```csharp
// SmartX.Core/Mesh/RadioModel.cs (lines 31 to 44)
double electronics = ElectronicsNanojoulesPerBit * PacketBits / 1000.0;
double amplifier = AmplifierPicojoulesPerBitSquareMetre * PacketBits * distanceMetres * distanceMetres / 1000000.0;
double transmit = electronics + amplifier;
double receive = electronics;

double quality = Math.Clamp(linkQuality, 0.05, 1.0);
double microjoules = (transmit + receive) / quality;

if (weakestBatteryPercent.HasValue && weakestBatteryPercent.Value < LowBatteryPercent)
{
    microjoules *= LowBatteryPenalty;
}
```

### Reachability and Weak Points (BFS and DFS)

Breadth first search from the gateway (`MeshAlgorithms.BreadthFirst`, `SmartX.Core/Mesh/MeshAlgorithms.cs`, lines 15 to 60) visits nodes in order of hop count, so every node it reaches is still connected and every node it misses is cut off. A depth first search (`MeshAlgorithms.FindArticulationPoints`, lines 65 to 84, Tarjan's algorithm) finds articulation points: nodes whose loss would split the mesh. Both run in $O(V + E)$.

```csharp
// SmartX.Core/Mesh/MeshAlgorithms.cs (lines 38 to 45)
if (result.HopCount.ContainsKey(next))
{
    continue;
}

result.HopCount[next] = result.HopCount[current] + 1;
result.Parent[next] = current;
frontier.Enqueue(next);
```

### Routing Tree (Prim's Minimum Spanning Tree)

Prim's algorithm (`MeshAlgorithms.Prim`, `SmartX.Core/Mesh/MeshAlgorithms.cs`, lines 89 to 149) grows a tree from the gateway, always adding the node that is cheapest to connect. The result is the set of links that connects every reachable node for the least total energy, and each node's route to the gateway is its path up this tree. It runs on our own `IndexedMinHeap<TItem, TPriority>` (`SmartX.Core/Collections/IndexedMinHeap.cs`), which keeps a position index for every node so a cheaper link can lower a node's priority in $O(\log V)$ via `TryDecreasePriority` (lines 76 to 89) instead of adding a duplicate entry. Prim's therefore runs in $O(E \log V)$.

```csharp
// SmartX.Core/Collections/IndexedMinHeap.cs (lines 79 to 87)
if (!this.Positions.TryGetValue(item, out int index) || priority.CompareTo(this.Priorities[index]) >= 0)
{
    return false;
}

this.Priorities[index] = priority;
this.SiftUp(index);
return true;
```

Kruskal's algorithm (`MeshAlgorithms.Kruskal`, lines 154 to 180, sorting the links and joining pieces with `DisjointSet<T>`) builds the same tree independently, and the two totals are compared as a correctness check.

**MST route versus shortest path.** The MST minimises the energy of the whole network, which is what keeps every relay's battery alive longest. It does not promise that each single node's route is the cheapest possible. Dijkstra's algorithm (`MeshAlgorithms.Dijkstra`, lines 185 to 237), on the same heap, gives the cheapest route for one node, and the Network Topology page shows both so the trade off is visible.

### Warehouse East Mesh

The mesh has 20 vertices: the gateway in the shipping office, the 13 warehouse devices and six ESP NOW relays (`TopologyService.Build`, `SmartX.Api/Topology/TopologyService.cs`, lines 196 to 313). Each node sits at a position on a 120 by 60 metre floor plan, and two nodes are linked when they are within 30 metres. Link quality is lower between zones because shelving can block signal. The Receiving Door relay is the one bridge between receiving and the rest of the warehouse, so the articulation point search flags it as the single point of failure.

A node with an active Disconnected alert in the Part 2 HashSet is removed before routing runs. Breadth first search from the gateway then shows which nodes are still reachable. A node that is up but unreachable is shown as isolated, together with the down node that is blocking it.

The topology is cached. It is only rebuilt when the set of down nodes, low battery relays or devices changes, so page refreshes cost very little.

### Real Time Push (SignalR)

Part 2 polled the API every 1.5 seconds. Part 3 adds a SignalR hub at `/hubs/live` (`SmartX.Api/Program.cs`, line 80) and dispatches live updates through `LiveNotifier` (`SmartX.Api/Realtime/LiveNotifier.cs`, `PublishAlertAsync`, lines 55 to 79). The API pushes:

| Event | When |
|---|---|
| `AlertChanged` | the alert HashSet accepts or clears an alert |
| `CommandsChanged` | an override command is issued or undone |
| `SuggestionsChanged` | the suggested actions or insights change |
| `TopologyChanged` | a mesh node goes down or comes back, or a reroute happens |

The client shows a toast (`ToastNotifier`) for each new disconnect, anomaly or mesh outage without stealing focus, and the Command Stream and Network Topology pages refresh the moment an event arrives. The header shows whether push is connected. Polling remains as a safety net: every 5 seconds while push is connected and every 1.5 seconds while it is not.

### Part 3 Complexity and Scaling

| Structure or Algorithm | Class | Purpose | Time Complexity | Space Complexity |
|---|---|---|---|---|
| AVL tree | `AvlTree<TKey, TValue>` | Timestamp ordered history and range queries | $O(\log n)$ insert, $O(\log n + k)$ range | $O(n)$ |
| Adjacency list | `MeshGraph` | Sparse warehouse mesh links | $O(1)$ add link, $O(\deg(v))$ neighbours | $O(V + E)$ |
| Indexed min heap | `IndexedMinHeap<TItem, TPriority>` | Priority queue with $O(\log V)$ key decrease | $O(\log V)$ insert, extract, decrease | $O(V)$ |
| Disjoint set | `DisjointSet<T>` | Cycle detection for Kruskal's MST | $O(\alpha(V))$ union and find | $O(V)$ |
| BFS | `MeshAlgorithms.BreadthFirst` | Reachable nodes and hop counts | $O(V + E)$ | $O(V)$ |
| DFS (Tarjan) | `MeshAlgorithms.FindArticulationPoints` | Articulation points (single points of failure) | $O(V + E)$ | $O(V)$ |
| Prim with indexed heap | `MeshAlgorithms.Prim` | Routing tree and total network energy | $O(E \log V)$ | $O(V)$ |
| Kruskal with disjoint set | `MeshAlgorithms.Kruskal` | Independent cross check of tree total | $O(E \log E)$ | $O(V + E)$ |
| Dijkstra with indexed heap | `MeshAlgorithms.Dijkstra` | Cheapest single route per node | $O(E \log V)$ | $O(V)$ |

---

## How to Test Part 2

Start all three projects before running the tests.

1. **Simulate a high priority alert (Queue and PriorityQueue).**
   * **Steps:** In the simulator console, press **B** to send a burst of 300 standard packets followed by one critical power spike. Alternatively, run this manual PowerShell command:
     ```powershell
     $clock = Invoke-RestMethod http://localhost:5219/api/simulation/clock
     $stamp = ([DateTime]$clock.currentUtc).ToUniversalTime().AddSeconds(30).ToString("o")
     $body = '{"macAddress":"AA:BB:CC:00:00:05","valueKind":1,"batches":[[1650]],"startedUtc":"' + $stamp + '","intervalSeconds":60,"priority":1}'
     Invoke-RestMethod -Method Post -Uri http://localhost:5219/api/telemetry -ContentType application/json -Body $body
     ```
     The 30 second offset ensures the timestamp is newer than the current clock time.
   * **Expected result:** The API response shows `lane` as `Critical`. In the client, the red CRITICAL row appears at the top of the live packet feed while standard rows are still arriving. The status strip shows the last critical wait latency. Note: during the storyline motor spike the severity can show as 1 instead of 3 because the jump from the previous reading is small; the packet still uses the critical lane.

2. **Device lookup (Dictionary).**
   * **Steps:** In the client search box on the Command Stream page, search for `AA:BB:CC:00:00:05`. Alternatively, execute this query via PowerShell:
     ```powershell
     Invoke-RestMethod "http://localhost:5219/api/stream/devices?q=AA:BB:CC:00:00:05"
     ```
   * **Expected result:** The device list filters immediately to Conveyor Motor - Segment B. An unknown MAC address is refused with HTTP 404 before it reaches a queue.

3. **Unique alerts (HashSet).**
   * **Steps:** In the simulator console, press **D** to drop the Pack Station 3 power meter. In the client, choose **Disconnected** in the alert filter dropdown. Watch the **Duplicates suppressed** tile on the status strip over several ticks. Press **D** again in the simulator. Next, press **M** in the simulator console and choose **Anomaly** in the client alert filter.
   * **Expected result:** The disconnected meter appears once in the device list and does not duplicate. The **Duplicates suppressed** count rises on each tick while the meter remains offline. Pressing **D** again clears the alert. Pressing **M** turns the Humidity - Packing Floor row amber and lists it under anomalies, then clears after three normal readings.

4. **Sorted timeline (SortedDictionary).**
   * **Steps:** Select any device in the device list on the Command Stream page. Hover over a point on the timeline chart in the lower right. Zoom with the mouse wheel.
   * **Expected result:** Points render strictly in time order. Hovering over a point opens the detail hover popup showing timestamp and reading details. After zooming or panning, the chart snaps back to the full timeline on the next poll cycle once the mouse button is released.

5. **Undo (Stack).**
   * **Steps:** Select Gate Valve - Segment B in the device list. In the command panel, click **Set closed**. Next, click the red button **EMERGENCY STOP  |  Segment B relay off and valve closed**. Click **Undo**. Click **Undo** a second time. Click **Undo** a third time on the empty stack.
   * **Expected result:** Setting closed overrides the gate valve. Pressing emergency stop overrides the Segment B relay off and gate valve closed, pushing the combined action onto the stack. The first undo restores the gate valve to closed. The second undo restores both actuators to automatic mode. The third undo on the empty stack displays a status message stating there is no command to undo.

6. **Suggested actions.**
   * **Steps:** Start the simulator with `--start-tick 30` via `dotnet run --project SmartX.DeviceSimulator -- --start-tick 30`. Wait for ticks 37 to 40 for the heat alert. In the client **Suggested Actions** panel, click the cooling fan suggestion. In a browser or terminal, inspect `http://localhost:5219/api/insights/patterns`.
   * **Expected result:** The system displays a suggestion to turn on the cooling fan based on learned operator transitions. Applying the suggestion issues the command and turns on the fan. In subsequent ticks, the temperature falls. The patterns endpoint displays the learned transition patterns and support counts.

---

## How to Test Part 3

Start all three projects before running the tests.

1. **Range query (AVL tree).**
   * **Steps:** Open the **Network Topology** page and look at the **History Log** panel. Pick **Ambient Temp - Pack Station 3**, press **All**, and note the statistics line. Next, pick a one hour window and press **Query**. You can also query the API directly with PowerShell:
     ```powershell
     $to = (Get-Date).ToUniversalTime().ToString("o")
     $from = (Get-Date).ToUniversalTime().AddHours(-1).ToString("o")
     Invoke-RestMethod "http://localhost:5219/api/telemetry/00000000-0000-0000-0000-000000000001/range?from=$from&to=$to"
     ```
   * **Expected result:** The **All** query returns the full stored history in ascending UTC time order. The one hour query visits only a small fraction of the tree nodes (`NodesVisited` in the statistics line and API response) because `AvlTree.CollectRange` prunes subtrees outside the window.

2. **Reachability and single points of failure (BFS and DFS).**
   * **Steps:** Check the status strip at the top of the **Network Topology** page. Then run the reachability simulation endpoint in PowerShell without `Relay - Receiving Door` (`AA:BB:CC:00:01:04`):
     ```powershell
     Invoke-RestMethod "http://localhost:5219/api/topology/reachability?without=AA:BB:CC:00:01:04"
     ```
   * **Expected result:** The status strip shows 1 single point of failure (`Relay - Receiving Door`). The API response lists six unreachable nodes in Receiving because that relay is the sole bridge between Receiving and the rest of the warehouse.

3. **Routing tree (Prim with the Kruskal check).**
   * **Steps:** Verify that the status strip displays `match` between Prim and Kruskal. Enter `AA:BB:CC:00:00:08` in the **Route Tracker** and read the hop table. You can also query the route endpoint:
     ```powershell
     Invoke-RestMethod http://localhost:5219/api/topology/route/AA:BB:CC:00:00:08
     ```
   * **Expected result:** The status strip confirms `match` for total tree energy. The **Route Tracker** draws the routing tree path to the gateway in amber and lists each hop with distance, link quality, and energy cost. When Dijkstra's shortest path differs, it is drawn dashed in violet with the energy difference shown.

4. **Self healing.**
   * **Steps:** Click inside the simulator console and press **R** once. Watch the **Network Topology** canvas. Press **R** a second time. Press **R** a third time.
   * **Expected result:** First press takes `Relay - Packing East` offline and traffic reroutes around it. Second press restores `Relay - Packing East` and takes `Relay - Receiving Door` offline, partitioning the mesh so the six Receiving devices turn isolated and then down. Third press restores all relays and routes return to normal.

5. **Push alerts.**
   * **Steps:** With the client open on any page, press **D** in the simulator console to drop `Station Power - Pack Station 3`. Next, stop the API process and watch the client header.
   * **Expected result:** A toast notification appears without a page refresh and without stealing focus, and the active view updates immediately over `/hubs/live`. When the API stops, the header switches to `push offline, polling` and the client continues operating via its polling fallback.

---

## Troubleshooting

* **"API unreachable" in the client on first launch:** Wait 10 to 20 seconds. The API automatically creates tables, reconciles schema and seeds initial telemetry data on first boot. The client connects once seeding finishes.
* **Simulator prints `waiting for the api`:** The API is not running yet or uses another URL; it retries by itself until the API responds.
* **Device traffic shows `no traffic`:** The simulator is not running or has stopped. Start `SmartX.DeviceSimulator` to stream live telemetry.
* **A key does nothing:** Click inside the simulator console window first to give it input focus.
* **Port 5219 already in use:** Stop the conflicting process, or change `SmartX:ListenUrl` in `SmartX.Api/appsettings.json` and pass `--api` to the simulator.
* **Starting from a clean database:** Stop all three projects and delete `SmartX.Api/smartx.db` (this removes all stored telemetry, commands and attachments records). The next API start seeds it again.
* **Header shows `push offline, polling`:** The API is not running or the SignalR hub at `/hubs/live` cannot be reached. The client keeps working by polling on its fallback interval.
* **Relays show as disconnected:** The simulator is older than the relay branch or is not running. Start the current `SmartX.DeviceSimulator` project.
* **The topology page says it is loading:** The API is still seeding initial telemetry and building the first topology snapshot. Wait a few seconds for seeding to finish.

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

MicrosoftTeam (2026d). Configuration in ASP.NET Core. [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-10.0 [Accessed 17 Oct. 2026].

Used for: configurable listen url, connection string, ingestion options and humidity thresholds read from appsettings with environment variable overrides
Classes: Program.cs, IngestionOptions.cs, AnomalyDetector.cs

---

MicrosoftTeam (2026e). Console.KeyAvailable property (System). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.console.keyavailable?view=net-10.0 [Accessed 18 Oct. 2026].

Used for: non blocking keyboard triggers in the device simulator console used to simulate critical spikes, bursts, disconnects and humidity errors
Classes: SimulatorRunner.cs Methods: ReadKeys

---

MicrosoftTeam (2026f). Dictionary<TKey,TValue> class (System.Collections.Generic). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.dictionary-2?view=net-10.0 [Accessed 17 Oct. 2026].

Used for: live device registry keyed by MAC address for constant time lookup of every incoming packet
Classes: DeviceRegistry.cs, TelemetryEndpoints.cs Methods: TryRead, NormaliseMac, POST /api/telemetry

---

MicrosoftTeam (2026g). HashSet<T> class (System.Collections.Generic). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.hashset-1?view=net-10.0 [Accessed 17 Oct. 2026].

Used for: set of currently active unique alerts so a disconnected or out of range device is only reported once, duplicates are counted as suppressed
Classes: AlertStateTracker.cs Methods: TryRaise Lines: 56 - 75

---

MicrosoftTeam (2026h). Make HTTP requests with the HttpClient class. [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient [Accessed 18 Oct. 2026].

Used for: device simulator posting telemetry to the API over http the way a device would, and polling operator overrides before each tick
Classes: GatewayApiClient.cs Methods: PostTelemetryAsync, GetOverridesAsync Lines: 73 - 87

---

MicrosoftTeam (2026i). PriorityQueue<TElement,TPriority> class (System.Collections.Generic). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.priorityqueue-2?view=net-10.0 [Accessed 17 Oct. 2026].

Used for: critical ingestion lane ordered by severity then arrival so critical packets bypass the standard backlog
Classes: IngestionQueue.cs Methods: TryDequeue, CompareCritical Lines: 101 - 129, 135 - 149

---

MicrosoftTeam (2026j). Queue<T> class (System.Collections.Generic). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.queue-1?view=net-10.0 [Accessed 17 Oct. 2026].

Used for: first in first out standard ingestion lane for routine telemetry packets
Classes: IngestionQueue.cs Methods: EnqueueStandard, TryDequeue Lines: TBC, 101 - 129

---

MicrosoftTeam (2026k). SemaphoreSlim class (System.Threading). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.threading.semaphoreslim?view=net-10.0 [Accessed 17 Oct. 2026].

Used for: signalling the background ingestion worker when packets are queued, and serialising override commands so the undo stack and device states never disagree
Classes: IngestionQueue.cs, CommandService.cs Methods: WaitForItemAsync, IssueAsync, UndoAsync

---

MicrosoftTeam (2026l). SortedDictionary<TKey,TValue> class (System.Collections.Generic). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.sorteddictionary-2?view=net-10.0 [Accessed 17 Oct. 2026].

Used for: per sensor historical timeline keyed by timestamp so readings are always in time order, with delta reads of newer points only
Classes: SensorTimeline.cs Methods: Record, GetAfter Lines: TBC, 64 - 100

---

MicrosoftTeam (2026m). Stack<T> class (System.Collections.Generic). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.stack-1?view=net-10.0 [Accessed 17 Oct. 2026].

Used for: history of manual override commands where undo always reverses the newest command first
Classes: CommandHistory.cs, CommandService.cs Methods: TryPop, UndoAsync Lines: 74 - 92

---

MicrosoftTeam (2026n). TableLayoutPanel class (System.Windows.Forms). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.tablelayoutpanel?view=windowsdesktop-10.0 [Accessed 19 Oct. 2026].

Used for: resizable command stream page layout, status strip tiles and suggested action rows that scale from the default window size to fullscreen
Classes: CommandStreamView.cs, SuggestedActionsControl.cs, CommandPanelControl.cs

---

MicrosoftTeam (2026o). Timer class (System.Windows.Forms). [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.timer?view=windowsdesktop-10.0 [Accessed 19 Oct. 2026].

Used for: guarded polling of the stream endpoints that skips overlapping calls and pauses while a pillar is hidden
Classes: CommandStreamView.cs, TelemetryDashboardView.cs Methods: PollAsync, PollTelemetryDataAsync, OnActivated, OnDeactivated

---

MicrosoftTeam (2026p). Transactions. [online] MicrosoftLearn. Available at: https://learn.microsoft.com/en-us/ef/core/saving/transactions [Accessed 18 Oct. 2026].

Used for: saving override commands and sensor override states together so a command and its undo are never half applied
Classes: CommandService.cs Methods: IssueAsync, UndoAsync

---

STOP using old data seeding methods - .NET 9 changes everything. (2025). [Video] Directed by DotNetMastery. YouTube. Available at: https://www.youtube.com/watch?v=pDq7XN-pPYM [Accessed 12 Sept. 2026].

Used for: scoping telemetry trajectories across the historical ticks of seeded data
Classes: SeedNarrative.cs, SimulationClock.cs Methods: SeedNarrative.GenerateTickBatches, SimulationClock.Advance Lines: 23 - 35, 38 - 150

---

FlipperBizkut (2015). Compare very large lists of database objects in c#. [online] Stack Overflow. Available at: https://stackoverflow.com/questions/32595625/compare-very-large-lists-of-database-objects-in-c-sharp [Accessed 19 Oct. 2026].

Used for: support and confidence scoring of learned operator patterns, confidence is how often an action followed a trigger divided by how often the trigger occurred
Classes: PatternAnalyser.cs, InsightsEngine.cs Methods: Suggest, BuildInsights

---

## Declaration of AI Usage

Writing this project, I have utilized ChatGPT 5.0 LLM to assist with structuring and information gathering, as well as to provide me with instant feedback on my project to identify if I have missed nay vital information. Any work which is not my own has been, to the best of my abilities, correctly referenced and credited where it is due. Any AI outputs have been reworked to be made my own to the best of my abilities.

Background hosting, ticker intervals and scottplat WinForms integration guidence
https://chatgpt.com/share/6aa82b57-a3a4-83ea-a91f-e925ba60c236

Simulated time and seed scenarios
https://chatgpt.com/share/6aa824fd-2a0c-83ea-b151-3452c6d04206

---
