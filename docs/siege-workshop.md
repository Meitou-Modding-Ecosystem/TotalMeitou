# Siege workshop

Engineers make a siege engine in parts at the Siege Workshop and carry the parts in backpacks to where the engine is built. Building an engine
from its parts is not in the mod yet.

## Building

- Build menu, category `SIEGE`. Outdoors only (`placement` in `TotalMeitou/Structures/siege-workshop.json`), 5 m tall, about 10.5 m wide and
  5 m deep. Known from the start of a game. Draws no power.
- Up to three people work at it at once, each at a spot of their own: in front, and at each open side (`SiegeWorkshop.Spots`, 0.6 m clear of
  the model; the engine's `FurnitureUse` gives each worker the nearest free one). One works as fast as at an ordinary bench, three work three
  times as fast.
- The work uses and trains Engineering. It has a crafting queue like the game's Engineering Bench.
- Build cost (draft): 10 Building Material, 10 Iron Plates.

## Parts

Each is drafted in one row of `TotalMeitou/Records/SiegeParts.cs`. **The amounts, hours and sizes are drafts.**

| Part | Made of | Hours | Squares | For |
| --- | --- | --- | --- | --- |
| Siege Frame | 2 Building Material, 2 Iron Plates | 4 | 6 x 4 | any engine's body |
| Siege Wheel | 2 Iron Plates, 1 Hinge | 4 | 4 x 4 | anything that rolls |
| Siege Plating | 2 Iron Plates, 1 Leather | 4 | 4 x 4 | armour panels |
| Siege Winch | 2 Gears, 2 Fabrics | 4 | 4 x 3 | a drawbridge |
| Siege Drive | 1 Generator Core, 2 Motors | 4 | 5 x 4 | a powered siege tower |
| Siege Ladder Section | 1 Building Material, 1 Steel Bars | 4 | 8 x 2 | siege ladders |

- A part has at most two kinds of ingredient: the game's crafting benches never charge for a third.
- A part fits the smallest backpack (8 x 8 squares), weighs what went into it, and is worth its ingredients plus 2% per hour of work.
- The workshop holds up to five finished parts of a kind.
- Each part borrows the model and icon of a game item until it has its own (`Look`).

## Records

Added in the data phase (`TotalMeitou.mod` holds only what the structure import writes). Ids in `TotalMeitou/Records/Ids.cs`; never reuse a number.

- 1-6: the parts. 101: the workshop. 102: its crafting. 900000: the imported model's own building, which nothing unlocks; the workshop copies
  its look.
- The game's start research (`_Default Start`) gains the workshop and the parts, so existing saves have them too.
