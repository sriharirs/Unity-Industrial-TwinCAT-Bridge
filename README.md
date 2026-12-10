# Unity-Industrial-TwinCAT-Bridge

A real-time **industrial digital twin** in Unity, built to be driven by a **Beckhoff TwinCAT 3** PLC over **ADS**.
The PLC owns the machine logic (Stop / Run / Fault); Unity visualises it live and adds condition monitoring on top.

![Conveyor digital twin with telemetry and predictive maintenance](Docs/screenshot-health.png)

> Demo GIF coming soon (`Docs/demo.gif`)

## Architecture

```
TwinCAT 3 PLC --ADS--> C# ADS Client --> IPlcConnection --> Unity Digital Twin
 (state machine, I/O)  (Beckhoff.TwinCAT.Ads)  (interface)    (belt, motor, sensor, signal tower,
                                    ^                          telemetry, motor health)
                   SimulatedPlc (pure C#) - Desktop Mode fallback
```

The scene talks to the PLC only through the `IPlcConnection` interface, so the simulated PLC and the real TwinCAT connection are interchangeable.

## Fallback / Desktop Mode (no PLC, no headset)

The repo runs out of the box with a built-in **SimulatedPlc**: the same Stop/Run/Fault state machine, ramped speed and part counter, written in C#. No TwinCAT install, no hardware and no VR headset needed.

1. Open the project with **Unity 2021.3.45f1** (3D template).
2. Menu **Industrial > Build Base Scene** (only needed if `Assets/Scenes/IndustrialLine.unity` is missing).
3. Press **Play**.

| Key | Action |
|---|---|
| S / X | Start / Stop the line |
| F / R | Inject a Fault / Reset |
| D | Toggle bearing degradation on the motor |
| M | Service the motor (reset wear) |

## What's in the scene

- Conveyor belt with scrolling surface, spinning drums and motor shaft
- Boxes riding the belt, counted by a proximity sensor
- Three-colour signal tower: green = Run, yellow = Stop, blinking red = Fault
- **Telemetry panel:** state, speed, part count, sensor input and rolling graphs for speed, vibration and motor temperature, with warning and critical threshold lines

## Predictive maintenance demo

A simulated condition-monitoring model drives the motor's vibration and temperature. Press **D** to start a developing bearing fault:

1. Vibration and temperature climb while the line runs, and the motor housing shifts from blue to amber.
2. The panel raises **MAINTENANCE DUE** and shows a trend-based estimate of the time left until the critical level.
3. If nobody intervenes, the motor reaches **CRITICAL** and a protective trip sends a Fault to the PLC: the belt brakes and the tower blinks red.
4. Press **M** (service) and **R** (reset) to recover.

Thresholds are illustrative. The same signals can later be supplied by the PLC instead of the simulation.

## Roadmap

- [x] Base machine scene + simulated PLC
- [x] Live telemetry panel with rolling graphs
- [x] Simulated motor health with predictive-maintenance warning and protective trip
- [ ] TwinCAT 3 PLC state machine (Start / Stop / Fault / Speed) - in progress
- [ ] ADS bridge: `Beckhoff.TwinCAT.Ads` client behind `IPlcConnection`
- [ ] Demo GIF + architecture diagram

## Project layout

```
Assets/
  Editor/    IndustrialSceneBuilder.cs   scene generator
  Scripts/
    PLC/      IPlcConnection, SimulatedPlc
    Machines/ ConveyorBelt, ProximitySensor, StatusLight, MotorHealth,
              TelemetryPanel, MachineController
```
