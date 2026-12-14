# Golem Dispatch / 03 — Cloud Roost

**Cloud Roost** is a small multiplayer sample game for [Golem Engine](https://github.com/demiurgos-hub/golem-engine). You run a mountaintop mail station with a brass-legged swift and a pack beetle carrying parcel D-07. Pull the lever to send them across the courtyard, then park a luggage trolley in their path and watch them find a new route.

![The swift and the porter carrying D-07 take different routes through Cloud Roost](docs/showcase.png)

Unity 6 is both the game client and the authoring tool. A Go server runs the simulation at 20 Hz and sends the results to each player over WebSocket. The sample shows how **one Unity-authored entity schema becomes two different couriers**, how to change their behavior through data, and how moving an obstacle affects a trip already in progress.

[Run the game](#run-the-game) · [Try two players](#try-two-players) · [Follow a lever pull](#follow-a-lever-pull) · [Change a courier](#change-a-courier) · [Golem documentation](https://golemengine.dev/docs/)

## Run the game

You'll need **Go 1.27.1 or later** on amd64, **Git** on your PATH, and a licensed **Unity 6000.3.13f1** Editor. The steps below use PowerShell on Windows x64. The repository includes the generated Go and C# code, Unity prefabs, and baked content. The first run downloads the pinned Go modules and [Unity packages](unity/Packages/manifest.json).

### 1. Start the server

```powershell
git clone https://github.com/demiurgos-hub/golem-sample-unity-cloud-roost.git
cd golem-sample-unity-cloud-roost
$env:GOWORK = 'off'
go mod download
go run ./cmd/server
```

Leave this terminal running. The server listens at `ws://127.0.0.1:8113/api/ws` and starts a fresh station on each launch.

### 2. Open the Unity client

1. In Unity Hub, choose **Add → Add project from disk** and select the **`unity/` subfolder**. The repository root contains the Go server.
2. Open [Assets/CloudRoost.unity](unity/Assets/CloudRoost.unity), set the Game view to **16:9**, and press **Play**.
3. Click the Game view. Look for **Connected / WebSocket** and a mint ring around your keeper beside the lever.

### 3. Try a delivery

1. Press **E**. The lever clicks into place. The swift takes the far lane and the porter carries D-07 along the near lane.
2. Press **I** to open **Inside Golem**, then **Tab** to compare the couriers. Watch the swift settle while the porter is still travelling.
3. Close the panel with **I**. Walk right along the front of the courtyard. Press **F** by the trolley and hold **W** until it meets the right planter. Press **F** again to park it.
4. Walk back to the lever. Once both couriers have landed, press **E** to call them back. The porter now takes the far lane. Roll the trolley back toward the foreground to reopen the shortcut.

| Park the trolley against the planter | Watch the porter take the long way back |
| --- | --- |
| ![A keeper holding the trolley in the near lane](docs/trolley.png) | ![Both couriers taking the far lane around the blocked path](docs/detour.png) |

### Controls

| Key | Action |
| --- | --- |
| **WASD** or **arrow keys** | Walk the courtyard or roll the trolley. Release to stop. |
| **E** | Pull the lever within 2.15 m to dispatch, recall, or retry a blocked trip. |
| **F** | Take the trolley within 1.78 m or park it. Park before using the lever. |
| **I** | Toggle Inside Golem. Use **Tab**, **1**, or **2** to select a courier. |
| **H** | Toggle the HUD. Critical errors stay visible. |
| **R** | Retry a disconnected session immediately. The client also retries automatically. |

## Try two players

Run a standalone player alongside the Editor on the same machine. With the Unity CLI and Windows build support installed, close the Editor and run these commands from the repository root in a second PowerShell window.

```powershell
unity build ./unity --target StandaloneWindows64 --output-path "$PWD/.work/windows/Roost.exe"
& "$PWD/.work/windows/Roost.exe"
```

Reopen the Editor and press **Play**. Each window marks its own keeper. Try these experiments on the same running server.

| Experiment | What to look for |
| --- | --- |
| One player takes the trolley. The other pulls the lever. Immediately roll the trolley up to the right planter. | Both players see the porter change course mid-trip. **Inside Golem** shows the driver and the new navigation surface revision. |
| Both players pull the lever together. | Each gets a private decision. The shared trip counter advances once. |
| Stop and restart Play during a trip. | The old keeper disappears. The new visitor sees the current trip and lever position without replaying the sound. |
| Disconnect while steering. | The trolley stays where it was and the other visitor can take it. |

**Using a different port?** Before starting the server, set `$env:GOLEM_ADDR = '127.0.0.1:18113'`. Set **Dispatch → Station Client → Endpoint** in the scene or launch the client with `$env:ROOST_URL = 'ws://127.0.0.1:18113/api/ws'`. The environment variable takes precedence.

## Follow a lever pull

Open **Inside Golem** to compare the last command and its private reply with the trip state every visitor receives.

![Inside Golem showing the porter's definition, prefab, server speed, destination, navigation revision, and accepted lever pull](docs/inside.png)

| Step | Where to look | What happens |
| --- | --- | --- |
| 1. Send intent | [StationClient.Pull](unity/Assets/Runtime/StationClient.cs) and [PullLever](schemas/commands/pull_lever.yaml) | The client targets its own keeper using the ID from [Welcome](schemas/events/welcome.yaml). It sends the lever ID and a request number, then marks the request pending. |
| 2. Validate | [Server entry point](cmd/server/main.go), [generated router](internal/generated/golem_helpers.go), and [Station.pull](internal/roost/station.go) | Golem runs the handler on the server tick. It checks ownership, request order, rate, distance, and station state. The first valid pull sets the trip active. |
| 3. Dispatch | [Station.depart](internal/roost/station.go) and [Decision](schemas/events/decision.yaml) | The server calls `SetNavigationDestination` for both couriers and replies to the caller. A failed route stops the pair so the same leg can be retried. |
| 4. Replicate | [Lever](schemas/entities/lever.yaml) and [Courier](schemas/entities/courier.yaml) | Everyone receives the trip number, lever state, and courier movement. Each courier sends its definition ID and speed once. |
| 5. Present | [DispatchLever](unity/Assets/Runtime/DispatchLever.cs), [Clockwork](unity/Assets/Runtime/Clockwork.cs), and [Postmark](unity/Assets/Runtime/Postmark.cs) | Unity animates the handle on a new trip, derives gait from actual displacement, and displays the server's reply alongside the shared state. |

## Change a courier

The [Courier prefab](unity/Assets/Authoring/Courier.prefab) declares a single [C# schema](unity/Assets/Authoring/CourierSchema.cs). A [Unity Editor adapter](unity/Assets/Editor/CourierSettings.cs) exports two definitions from the [Dispatch content set](unity/Assets/Editor/Dispatch.asset).

| Unity setting | Definition ID | Server speed | Client prefab |
| --- | --- | --- | --- |
| [swift.asset](unity/Assets/Editor/swift.asset) | `dispatch/Courier/swift` | 3.6 m/s | [Swift](unity/Assets/Workshop/Swift.prefab) |
| [porter.asset](unity/Assets/Editor/porter.asset) | `dispatch/Courier/porter` | 1.8 m/s | [Porter](unity/Assets/Workshop/Porter.prefab) |

Before connecting, [StationClient.Start](unity/Assets/Runtime/StationClient.cs) validates [Definitions.asset](unity/Assets/Authoring/Definitions.asset), calls `UseDefinitions<SyncedCourier>`, and binds the spawner to the [generated manager](unity/Assets/Generated/Client/EntityManager.cs). The definition ID selects a prefab. Both use the same [CourierView](unity/Assets/Generated/Views/CourierView.cs) and `GolemTransformBinding`.

### Make the swift faster

1. Stop Play and the Go server. Select **Assets/Editor/swift.asset**, set **Metres Per Second** to **4.2**, and save.
2. Select **Assets/Editor/Dispatch.asset** and choose **Cloud Roost → Export selected content set**. This exports and validates the two definitions.
3. Run the following in the repository root, then press **Play** and check the swift's speed in **Inside Golem**.

```powershell
go tool golem-bake
go tool golem-bake --check
go run ./cmd/server
```

4. Restore **3.6** and repeat the export, bake, and restart.

The edit changes [dispatch.bundle.json](content/dispatch.bundle.json), its hash in [scribe.golem.yaml](scribe.golem.yaml), and the baked [ContentDefinitions.json](internal/generated/ContentDefinitions.json). [LoadDefinitions](internal/generated/Definitions.go) reads that data when the server starts. Only a value changed, so the [content schema](content/dispatch.schema.json), network fields, and generated types stay the same.

For schema or geometry changes, choose **Cloud Roost → Export station** before baking. That command runs Scribe, exports the selected content set, and validates both. **Project Settings → Golem → Project Root** should be `..` relative to `unity/`. Automatic export and bake are off. Edit the authoring sources and regenerate [Go](internal/generated) and [C#](unity/Assets/Generated) with the pinned tool.

## How the trolley changes the route

- **Author the courtyard.** The [deck](unity/Assets/World/deck.prefab), [planter](unity/Assets/World/planter.prefab), [lever](unity/Assets/Authoring/Lever.prefab), and [trolley](unity/Assets/Authoring/Trolley.prefab) export local shapes using `GolemObjectTemplate` and `GolemNavigationSource`. Keep [station.json](content/station.json) beside [station.golemgeo](content/station.golemgeo).
- **Build the surface.** [Unity](unity/Assets/Runtime/TerraceLayout.cs) and [Go](internal/roost/surface.go) read the same [deck and garden placements](unity/Assets/World/placements.json). The server creates the navigation surface with navmesh-go. It supplies the couriers with destination pads and lets Golem calculate the paths.
- **Move a shared obstacle.** [HandleTrolley](schemas/commands/handle_trolley.yaml) requests a grip or release. The [server](internal/roost/trolley.go) validates the driver and moves the keeper and trolley together using [Walk](schemas/commands/walk.yaml) input. Movement expires without refresh. Releasing the controls or losing focus sends zero input.
- **Replan on a tick.** [World.Place](internal/roost/surface.go) updates the `luggage` placement. The server keeps the latest position while a rebuild runs. `World.Update` publishes the result on a tick and Golem replans affected routes to the same pads. The [trolley state](schemas/entities/trolley.yaml) includes the driver, rebuild flag, and surface revision. The [Unity view](unity/Assets/Runtime/LuggageTrolley.cs) uses replicated movement to turn the wheels.

## Verify the sample

Run the same Go checks as [GitHub Actions](.github/workflows/check.yml) from the repository root.

```powershell
$env:GOWORK = 'off'
go mod download
go mod verify
go mod tidy -diff
go tool golem-bake --check
go test -count=1 ./...
go build ./cmd/server
```

[Station tests](internal/roost/station_test.go) cover definition mapping, simultaneous pulls, keeper validation, navigation in both directions, and unreachable destinations. [Trolley tests](internal/roost/trolley_test.go) check courtyard movement, handoff, and the route before and after a lane is blocked.

For the Unity checks, close the Editor and run `./tools/check-unity.ps1` in PowerShell 7 with the Unity CLI installed. The [script](tools/check-unity.ps1) validates Scribe exports, runs [EditMode tests](unity/Assets/Tests/EditMode/RegistryTests.cs), and starts a temporary server for the [two-client PlayMode test](unity/Assets/Tests/PlayMode/CrossingTests.cs). It stops that server on exit. Reports go to `.work/unity-check/`.

<details>
<summary>Reproduce the screenshots</summary>

Start a fresh server and build the Windows player as described above. Run the [capture harness](unity/Assets/Runtime/CrossingCapture.cs) in the foreground. It uses the normal game client to dispatch the couriers, move the trolley, recall the pair, and save five frames. Omit the second variable for a single crossing.

```powershell
$env:ROOST_CAPTURE = "$PWD/.work/capture"
$env:ROOST_CAPTURE_TROLLEY = '1'
try {
    & "$PWD/.work/windows/Roost.exe" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 | Out-Null
} finally {
    Remove-Item Env:ROOST_CAPTURE
    Remove-Item Env:ROOST_CAPTURE_TROLLEY -ErrorAction SilentlyContinue
}
```

</details>

## Artwork, sound, and dependencies

The [Foundry recipes](unity/Assets/Editor/BuildStation.cs) generate the [couriers and D-07](unity/Assets/Editor/Couriers.cs), [lever and trolley](unity/Assets/Editor/Freight.cs), [terrace](unity/Assets/Editor/Terrace.cs), and [sky](unity/Assets/Editor/Horizon.cs) from [parametric meshes](unity/Assets/Editor/Foundry.cs). The [shaders](unity/Assets/World) animate fabric and cloud shadows.

- **Cloud Roost → Rebuild artwork and scene** replaces the saved scene and model artwork. Save custom work separately first.
- **Cloud Roost → Rebuild lever and trolley** regenerates those two models and exports the station. Run `node tools/lever.mjs` from the repository root to regenerate the [lever sound](tools/lever.mjs).
- [Barlow Bold](unity/Assets/Lettering/barlow-OFL.txt) by the Barlow Project Authors and [IBM Plex Mono Medium](unity/Assets/Lettering/ibmplexmono-OFL.txt) by IBM are bundled under the SIL Open Font License 1.1.
- The sample pins [Golem Engine](https://github.com/demiurgos-hub/golem-engine) v0.4.0 and [WebTransport C#](https://github.com/demiurgos-hub/webtransport-csharp) v0.3.1. The desktop client uses the built-in WebSocket transport.

Tested on Windows x64 with Unity 6000.3.13f1 and Go 1.27.1. This sample targets a local Editor and desktop players. WebGL, public server hosting, and persistent sessions are outside its scope.
