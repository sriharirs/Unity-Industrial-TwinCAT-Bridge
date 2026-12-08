# Unity-Industrial-TwinCAT-Bridge

A real-time **industrial digital twin** in Unity, driven by a **Beckhoff TwinCAT 3** virtual PLC over **ADS**.
The PLC owns the machine logic (Stop / Run / Fault); Unity visualises it live.

![Conveyor digital twin](Docs/screenshot.png)

> Demo GIF coming soon (`Docs/demo.gif`)

## Architecture

```
TwinCAT 3 Virtual PLC --ADS--> C# ADS Client --> IPlcConnection --> Unity Digital Twin
 (state machine, I/O)        (Beckhoff.TwinCAT.Ads)  (interface)    (belt, motor, sensor, signal tower)
                                      ^
                     SimulatedPlc (pure C#) - Desktop Mode fallback
```

## Fallback / Desktop Mode (no PLC, no headset)

The repo runs out of the box with a built-in **SimulatedPlc**: the same Stop/Run/Fault state machine, ramped speed and part counter, written in C#. No TwinCAT install, no hardware and no VR headset needed.

1. Open the project with **Unity 2021.3.45f1** (3D template).
2. Menu **Industrial > Build Base Scene** (only needed if `Assets/Scenes/IndustrialLine.unity` is missing).
3. Press **Play**. Keys: **S** Start, **X** Stop, **F** inject Fault, **R** Reset.

## What's in the scene

- Conveyor belt with scrolling surface, spinning drums and motor shaft
- Boxes riding the belt, counted by a proximity sensor
- Three-colour signal tower: green = Run, yellow = Stop, blinking red = Fault
- On-screen HUD: state, speed %, part count, sensor input

## Roadmap

- [x] Base machine scene + simulated PLC
- [ ] TwinCAT 3 PLC state machine (Start / Stop / Fault / Speed)
- [ ] ADS bridge: `Beckhoff.TwinCAT.Ads` client behind `IPlcConnection`
- [ ] Live telemetry overlay + fault-injection / predictive-maintenance trigger
- [ ] Demo GIF + architecture diagram

## Project layout

```
Assets/
  Editor/    IndustrialSceneBuilder.cs   scene generator
  Scripts/
    PLC/     IPlcConnection, SimulatedPlc
    Machine/ ConveyorBelt, ProximitySensor, StatusLight, MachineController
```
