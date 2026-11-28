# Product

<!-- impeccable:product-schema 1 -->

## Platform

Windows desktop, native WPF. This is the confirmed platform; the web/mobile platform choices do not apply.

## Stack

C# / .NET 10 / WPF, already agreed and implemented for the backend. No web wrapper or browser runtime.

## Users

The user builds multiple simulation models in FlexSim and wants a reusable alternative beyond its
30-object Express limit. Spanish is the interface language requested throughout the conversation.

## Product Purpose

Build and run discrete-event simulations by placing and connecting sources, queues, machines and
sinks on a 2D plant. Correct results, clear architecture, measured resource use and maintainability
take priority over new features and 3D. The user explicitly chose the plant editor over a process-flow editor.

## Operating Context

Windows 11; local, offline projects; keyboard and mouse. The approved editor has a library, central
canvas, property inspector, execution controls and results. JSON project persistence already exists.

## Capabilities and Constraints

Existing engine supports bounded queues, FIFO/priorities, blocking, four routing rules, seeded runs
and event-based statistics. Projects preserve definitions/settings and create fresh runs. A graphical
editor is the next increment. Entity animation, process flow, transport, experiments and 3D are later work.
No commercial object limit; practical size depends on resources. Do not claim parity with FlexSim.

## Evidence on Hand

120 verified tests before the editor increment; reference model yields four outputs, 4 s mean
residence and 40% utilization at 40 s. Repository documentation and measured benchmarks provide evidence.

## Product Principles

- Keep model definition, run state, file I/O and presentation separate.
- Test numerical behavior before adding features.
- Render objects and aggregate counts rather than a widget for every entity.
- Preserve project data and provide actionable errors.
- Build step by step; avoid speculative abstraction and unnecessary dependencies.

## Open Decisions

No brand identity was requested. Simulador remains the working name. Native Windows controls,
restrained colors and a readable dense workspace are implementation choices for this first editor.
