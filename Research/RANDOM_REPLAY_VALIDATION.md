# Random replay validation

Command: `dotnet run --project Tools/ReplayQueueChecks -- E:/FLow`

The harness compiles every runtime C# script against the installed Unity 6000.3.15f1 managed assemblies, then executes the actual FlowBoard, FlowQueue and FlowReplayQueue classes. It does not substitute board rules or use boosters.

Results: 600/600 generated layouts passed (40 replays of each of levels 1–5 in A, B and C).

- Each layout differs from the previous layout.
- Every replay has exactly the same multiset of blocks as its source level, including colour, unit count, mechanics data, and block multiplicity. Only grid positions/order change.
- Each level produced 9–25 distinct visible openings across its 40 trials.
- Full blocks have 10 units; each colour has at most one additional block containing its remainder. 76 points produce seven 10-unit blocks and one 6-unit block.
- Queue units match the board exactly for every colour.
- All queue positions are unique and within bounds.
- Every recorded solution clears the board and exhausts the queue within the existing tray capacity. A partially used block may wait while another colour opens its targets.
- The five-slot concurrent simulation also wins for all 600 layouts.
- Input level objects remain unchanged; replay variations do not rewrite JSON files.
- Level 6 is excluded from the introductory generator so authored special mechanics are retained.

Measured on this machine: 6,512 ms for the test run, worst generation 28 ms.

Runtime and Editor C# compilation check: `dotnet build Tools/ReplayQueueChecks -p:CheckEditor=true --no-restore` — zero warnings and errors.

The desktop UI connection was unavailable during this change, so replay button clicks were not reverified through the Unity window.
