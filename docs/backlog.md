# Development backlog

These are proposals and investigation notes. Reproduce reported behavior on a copied save before changing the implementation.

## Protect ordinary quest deliveries

The June 2026 field notes mention cattle from Deliver the Herd. A stack of
ordinary animals may include both quest and personal stock. Identify what
the game exposes for active objectives before proposing a reservation.
On a copied save, compare a mixed stack before and after automatic sales,
slaughter and herd cleanup. Check that finishing or abandoning the quest
releases only the protection it created. Include two quests sharing an item.

## Verify village settlement

Coordinate with [Trade Optimizer](https://github.com/JohnnyBraver/Bannerlord-Trade-Optimizer).
Trace player gold, merchant funds, roster deltas and confirmed exchange
events for one sale. Compare the displayed purse after reopening with the
underlying balance. Keep pricing and purchase-ledger analysis in Trade.

## Evaluate optional loot collection

The old proposal would collect loot before post-battle providers run.
First establish who owns the decision and how to preserve the player's
choice, capacity limits and existing locks. Trace the event order and
ensure that a repeated callback cannot transfer loot twice. Keep this
separate from the current victory callback contract.
