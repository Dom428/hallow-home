# Hallow Home

**One private app for your smart-home and pet devices - with Home Assistant as the backend.**

Part of the Hallow family of Windows apps. Hallow Home shows your pet feeder and water fountain, your cameras and your door lock in
one window, sends smarter alerts than the vendor apps, and runs a few simple automations. Everything goes through **Home Assistant
(HA)** on your NAS - Hallow Home is only the PC side and never talks to Petlibro's or Wyze's cloud itself. Home Assistant is **not**
included: [NAS-SETUP.md](NAS-SETUP.md) shows the Docker setup, and since 1.2 the **Setup** page walks you through it.

![Dashboard (made-up devices)](docs/dashboard.png)

## Be honest first: what depends on what

- **Petlibro feeder and fountain** (Granary Smart Camera Feeder, Dockstream 2): through the **community Petlibro integration**
  (HACS, unofficial - not made or supported by Petlibro). It uses Petlibro's cloud API, which can change and break it for a while.
  Hallow Home can only show what it exposes.
- **Wyze cameras**: through the community **docker-wyze-bridge** (RTSP / WebRTC / HLS) added to HA as cameras; other Wyze devices
  through the community **Wyze integration** (HACS). Both need your Wyze API key from Wyze's developer console.
- **Wyze Lock Bolt: not controllable.** It's **Bluetooth-only** - no Wi-Fi, no hub, no Wyze cloud control. Wyze's API and the Wyze
  integration can't reach it, and no maintained Home Assistant integration for it could be verified (late 2026: one forum report of
  someone doing it with their own Bluetooth setup, nothing published). Hallow Home shows it as **"Bluetooth-only - use the Wyze app
  nearby"** and explains why. There is an extension point: if a `lock.*` entity for it ever appears in HA (for example a future
  community integration through an **ESPHome Bluetooth proxy**), map it on the Devices page and Hallow Home shows it - no promise.
- **Alerts and automations only run while Hallow Home runs** (it can start with Windows, in the tray). For anything that must work
  with the PC off, make an automation in Home Assistant itself.

## What's new in 1.6

- **A new look**: neutral black or clean white, rounder corners, the pages as icons in a slim bar on the left (hover for the name). Setup and
  Settings are at the bottom of the bar, Alerts shows how many need a look, and an update is offered at the bottom right.

## What's new in 1.5

- **Switches, tabs and option buttons work for screen readers and other accessibility tools** (before, they only looked switched: nothing was saved).

## What's new in 1.4

- **Camera timeline**: open a camera and see what happened - **today, the last 24 hours or 7 days**, newest first, by day:
  the time, what it was (**motion**, **person seen**, **doorbell rang**, **camera offline**) and **how long** ("1 min 35 s",
  "6 min so far" while it's still going). It reads Home Assistant's **history API** for the camera's own motion / person /
  doorbell sensors (found by name - `binary_sensor.front_door_motion` goes with `camera.front_door` - or picked with
  *Change…*) and the camera's own offline times. Fetched when the page opens, kept, and refreshed while it's open (every
  minute; every 5 minutes for 7 days; soon after one of its sensors changes; never more than every 15 s, never while the
  window is hidden or a game runs).
  **Pictures, honestly**: Home Assistant doesn't keep a picture per event, and a camera's picture can only be fetched for
  *now*, not for a past moment - so events have no picture and Hallow Home never makes one up. The one exception: if an
  integration keeps "the last event's picture" as an image entity named like the camera, that picture is shown on the event it
  belongs to (taken within 90 s of it).
- **"Away" from other Hallow apps**: the pipe's `away on|off|auto [from <app>]` lets Hallow Places (through Hub or Remote),
  Hub or Remote say whether anyone's home. Their word wins until they say `auto` (back to Home Assistant's person entities
  / "I'm away", exactly as before) or you flip "I'm away" yourself. The Alerts page says who decided it, with *Back to
  automatic*; status.json adds `awaySource`, `awayMode`, `awayBy` and `awaySince`. Nothing changes until an app uses it.

![A camera's timeline (made-up events)](docs/camera-timeline.png)

## What's new in 1.3.2

- Update prompts show the full version number (e.g. v1.4.1).

## What's new in 1.3.1

- Cleaner wording: Hallow's own names on everyday screens; the parts that power it are listed under Settings > About

## What's new in 1.3

- A cleaner, calmer look matching Hallow Hub 2.28: page tabs on top instead of the side list (Setup and Settings are the
  two icons on the right), device cards without frames and with their state as a clear pill, rounded camera tiles, quiet
  buttons, one accent button per page, slim scroll bars - in light and dark. Nothing else changed.

## What's new in 1.2

- **Guided setup** (the new Setup page): three steps, each can be skipped, and the list always shows what's still missing.
  1. **Home Assistant**: paste the address and *Test connection* (no token needed - it looks for Home Assistant's web app), the
     exact clicks to make a long-lived token, then paste it and *Test again* (it says what it found: feeder, fountain, cameras).
  2. **Cameras**: a ready-to-paste **docker-compose snippet for docker-wyze-bridge** on a Synology NAS (Container Manager >
     Project), with clearly marked `<REPLACE...>` placeholders for the Wyze API ID / key, e-mail and password. **Hallow Home never
     asks for your Wyze password or keys** - you type them on the NAS only. Then the Generic Camera clicks and *Test the bridge*.
  3. **Petlibro**: the HACS custom-repository steps for the community integration (and the second-account tip).
- **Demo mode**: explore the app now with made-up devices - a stand-in Home Assistant runs inside Hallow Home on localhost.
  Nothing reaches your Home Assistant, cameras, feeder or accounts, and no alerts are sent.
- **Cameras**: a **2×2 / 3×3 grid** (with pages), **full screen** per camera, snapshot to Pictures\Hallow Home, and a
  **mute toggle (muted every time it opens)**. It uses what the bridge offers - **WebRTC or HLS** (docker-wyze-bridge's players,
  in WebView2) or Home Assistant's **MJPEG** - and *Auto* keeps the grid on light MJPEG pictures. Streams and players **pause when
  the window is hidden or minimised** and **reconnect with a growing pause** (2, 4, 8, 16, then 30 s).
- **Feeder schedule**: the feeder's own plan, read from the integration's *Feeding schedule* sensor. Edit, add, turn off or delete
  a meal through the integration's documented services (`petlibro.edit_feeding_plan` / `add_feeding_plan` /
  `toggle_feeding_plan` / `delete_feeding_plan`) - **each only after a confirm** that says exactly what changes. If your
  integration version doesn't offer those services, the schedule is shown **read-only, and it says so**. **Fed today** now
  compares with the plan ("2 meals · 20 g of 30 g planned").
- **Fountain reminders**: filter and cleaning from the integration's days-left entities, or **your own interval** ("every 30
  days", restarted with *Changed the filter today*), next to the low-water alert.

![Setup, not set up yet (made-up state)](docs/setup-new.png)

![Pets with the feeder's schedule (made-up devices)](docs/pets-tall.png)

## What it does

- **Dashboard**: what needs a look, the feeder, the fountain, the lock and the first cameras.
- **Pets**
  - Feeder: **next meal** and its grams, **today's meals and grams**, **food level**, desiccant, backup battery, Wi-Fi and the
    muted icon, the feeder's camera, and **Feed now** - you pick 1-6 portions (about 10 g each, set in Settings) and confirm; only
    then does it set the portions and press the feeder's manual-feed button in HA.
  - Fountain: **water level**, **today's intake vs the 7-day average** (a small 8-day chart), **filter** and **cleaning** days,
    **pump status**, and the **irregularities explained in plain words** ("the pump isn't running - check the tank sits on the dock...").

  ![Pets with problems (made-up devices)](docs/pets-trouble.png)
- **Cameras**: a live 2×2 / 3×3 grid from Home Assistant's camera proxy (MJPEG; the token stays in a header, never in a URL) or
  docker-wyze-bridge's WebRTC / HLS players, only while the page is open and visible, never while you play. Click one for the big
  view, **full screen**, a **snapshot** (saved to Pictures\Hallow Home) and **sound** (muted until you unmute it). **Recordings**: set the folder where the bridge
  or HA records on the NAS and the newest files are listed (Hallow Home never records or deletes anything). **Timeline** (1.4): each
  camera's motion, people, doorbell rings and offline times for today / 24 h / 7 days, from Home Assistant's history.

  ![Cameras (made-up pictures)](docs/cameras.png)
- **Smart alerts**, to this PC (Hallow Hub's notification or the tray), a **Discord webhook** and/or an **ntfy** topic you set
  (both kept encrypted, never logged; only the alert's title and text are sent):
  - **No meal dispensed when scheduled** (a jam): the meal time passed and, 10 minutes later, the feeder's last-feed time didn't move
    and today's meal count didn't go up - or its own dispenser-problem sensor is on. **Food low.**
  - **Fountain water low**, **pump stopped** (for 30 minutes - an intermittent mode doesn't count), **filter or cleaning due**,
    **water intake unusually low today** compared with your cat's own last 7 days for this time of day (a health hint - **not medical
    advice**; call your vet if you're worried).
  - **Camera offline** (for 5 minutes), **motion while away** (off by default; "away" = everyone's HA person entity is away, or
    "I'm away" in the app - or, since 1.4, what Hallow Places / Hub / Remote said over the pipe).
  - **De-duplicated** (one message when it starts, not every check; it can come back only after being fixed for 10 minutes),
    **quiet hours** (held, sent when they end if still true), **pause for 1 hour**, and **quiet during games**: the PC never pops
    anything up while Delta Force, Discovery or a game Hallow Hub sees is running; your phone still gets alerts unless you choose
    "hold everything".

  ![Alerts (made-up devices)](docs/alerts-trouble.png)
- **Automations (simple)**: "when X then Y", e.g. *fountain water low -> remind me twice a day until it's fixed* (on by default) or
  *everyone's away -> turn the cameras on* (pick the Wyze integration's camera power switches). They may only send reminders or turn
  switches / lights / cameras on or off - **never unlock a door, never feed**.
- **Devices (the mapping layer)**: the community integrations name their entities differently from version to version, so Hallow
  Home recognises each role (feeder food level, manual-feed button, fountain pump...) by **domain, device class and name patterns**
  within that device's own entities. Every guess is shown and can be changed - "this entity is the feeder's food level", or "none".

  ![Devices (made-up entities)](docs/devices.png)
- **Lock**: the honest card above.
- **Light and dark** (follows Hallow Toolkit's switch or its own Look), the Hallow accent, Hub's one Hallow icon, crash reports kept
  on this PC, updates from GitHub with the checksum checked.

## Install

Download `Hallow.Home.zip` from the [latest release](https://github.com/Dom428/hallow-home/releases/latest), right-click it >
Properties > **Unblock**, Extract All, double-click **INSTALL.bat** (no admin). Or install it from **Hallow Setup**.
Then open the **Setup** page: it walks through Home Assistant, the cameras and Petlibro (details in [NAS-SETUP.md](NAS-SETUP.md))
- or try **Demo mode** first.

Needs Windows 10/11 x64 and .NET Framework 4.8 (built in). The bridge's WebRTC / HLS players use the Microsoft Edge WebView2 Runtime (built into
Windows 11; Hallow Home never downloads it).

## Privacy and safety

- The HA token, the Discord webhook and the ntfy topic (+ token) are stored in `%APPDATA%\HallowHome\secrets.dat`, encrypted with
  **Windows DPAPI for your Windows user**; never logged, never in settings.json, status, the family pipe or crash reports.
- Hallow Home talks only to your Home Assistant, plus Discord / ntfy if you set them, plus GitHub for updates.
- It warns when the HA address is plain `http` over the internet. See NAS-SETUP.md's warning before publishing HA (Cloudflare Access
  or HA's login with MFA in front; never the cameras unauthenticated).
- Feeding always needs a confirm (the dialog, or `confirm` over the family pipe). Unlocking (if a lock ever works) always asks and is
  never offered over the pipe or to automations.
- Every change to the feeder's schedule needs a confirm too, and is never offered over the pipe or to automations.
- Demo mode runs on localhost only, with made-up data; its token lives in memory. Every camera player starts muted.

## Hallow family link

- Pipe `HallowFamily.Home.<user>` / `HallowHome.exe --cmd <line>`: `ping`, `status` (counts and alert flags only - no camera URLs,
  addresses or tokens), `feed <portions> confirm` (without `confirm` nothing is dispensed), `away on|off|auto [from <app>]`,
  `open [page]`, `menu`, `invoke <id>`, `quit`.
- Since 1.4 `away on|off [from Places]` is another app's word on who's home: it wins over Home Assistant's person entities and
  "I'm away" until that app sends `away auto` (or you use "I'm away" in Hallow Home). It's remembered across restarts. The
  reply is what it is now (`ok away` / `ok home`). status.json: `away` (true / false, as before), `awaySource` (`pipe`,
  `switch`, `people` or `none` - what decided it), `awayMode` (`on`, `off` or `auto`), `awayBy` (the name after `from`, or
  null) and `awaySince`.
- `%APPDATA%\HallowHome\status.json` for apps that only read; Hallow Hub's tray lists it (generic host), Hallow Remote shows it on
  the phone.
- Since 1.1 the `feeder` block also carries the **Feed now range**: `minPortions`, `maxPortions`, `gramsPerPortion` and
  `portionSetting` (whether a portion entity is mapped). `maxPortions` is Settings' "at most" limit narrowed to what the feeder's own
  portion entity accepts (a number's min / max, a select's numeric options); without a portion entity it's 1. The PC's Feed now
  dialog and `feed <n> confirm` use the same range, so the phone can offer exactly the choice the PC would.

## Building and testing

`.\build.ps1 -Tests` builds `HallowHome.exe` and `tests\HomeTests.exe` with the C# compiler that ships with Windows. The tests run
against a **stand-in Home Assistant** (`src\DemoHa.cs` - Demo mode uses it too): REST, the WebSocket API with `state_changed`, service calls with the effects
a feeder would have, an MJPEG camera made of generated frames, and made-up entities modelled on the community Petlibro and Wyze
integrations (feeder, fountain, cameras, an unavailable Lock Bolt). They cover the mapping and overrides, Feed now only after a
confirm and its portion range, every alert rule (the jam and the low-intake check on synthetic data), de-duplication and quiet hours, the camera grid
loading the fake stream, token encryption and the pipe. Since 1.2 also: the setup wizard against the stand-in, the compose
snippet, the grid / paging / pause when hidden / reconnect with back-off, the bridge's WebRTC / HLS player stand-ins in WebView2
(off-screen and **muted** - `--mute-audio` and `IsMuted` before navigating), full screen, the schedule through its Petlibro services
with the confirm (and the read-only case), the reminders, Demo mode and "45%" in every text. Since 1.4: the camera timeline on
made-up history JSON (sensor matching, on / off / unavailable / still going, doorbell presses, the kept picture only on its own
event, the cache and refresh limits) and the camera page against the stand-in's history API, and `away on|off|auto` over the
pipe of a test copy. The suite has a 5-minute kill
timeout. `HallowHome.exe --snap <folder>` renders every page in light
and dark with made-up devices. Icons: Font Awesome Free (CC BY 4.0). WebView2 SDK: Microsoft (see WebView2-LICENSE.txt).
