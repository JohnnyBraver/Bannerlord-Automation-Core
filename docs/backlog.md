# Development backlog

These are proposals and investigation notes. Reproduce reported behavior on a copied save before changing the implementation.

## Protect ordinary quest deliveries

A stack of ordinary animals or trade goods may include both quest-issued
deliveries and personal stock. Identify what the game exposes for active
objectives before proposing a reservation. On a copied save, compare a mixed
stack before and after automatic sales, slaughter and herd cleanup. Check that
finishing or abandoning the quest releases only the protection it created.
Include two active quests sharing the same item type.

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

## Clarify settlement-wide priority and spending

Request profiles and numeric priority only order requests within the purchase
phase. Recruitment runs before those requests, minimum fief orders run after
them, and free-trade providers run later still. Explain this scope wherever
the profiles are described, including that equal-profile, equal-priority
requests follow submission order. Review whether providers need a shared
budget or gold-reserve contract across recruitment, requests, fief orders and
free trade. Keep Critical requests from implying a cycle-wide guarantee unless
Core can enforce one.

Trace a low-gold settlement with recruitment, a Critical purchase, a minimum
fief deposit and free trade enabled. Verify the actual order, remaining gold,
provider context and report, then decide whether the current phase policy is
adequate or needs explicit cross-phase budgets.

## Make reservation guarantees explicit for pre-sales

Core gathers early reservations before pre-sale, but pre-sale execution
currently checks inventory locks and does not automatically subtract active
reservations. Document that providers must honor reservations when selecting
pre-sale orders, or change Core to apply them centrally. Check multiple
reservations for the same item, partial stacks, locked stacks, and two
providers proposing overlapping sales. Avoid applying reservations twice if a
provider has already reduced its proposed quantity. Central or explicit
pre-sale reservation enforcement is also the prerequisite for
[Smithing Optimizer](https://github.com/JohnnyBraver/Bannerlord-Smithing-Optimizer)
to reserve post-equip smelt targets (for Smithing XP, part research, or refined
metals) before [Equipment Manager](https://github.com/JohnnyBraver/Bannerlord-Equipment-Manager)
submits spare-weapon pre-sale orders.

## Evaluate optional cross-module smithing and equipment demand contracts

Keep [Equipment Manager](https://github.com/JohnnyBraver/Bannerlord-Equipment-Manager)
and [Smithing Optimizer](https://github.com/JohnnyBraver/Bannerlord-Smithing-Optimizer)
decoupled at the assembly level while evaluating whether Core needs any new
advisory contract beyond existing reservations and market-candidate requests:

- **Smelt retention and donor purchases:** Verify whether existing
  `IAutomationReservationProvider` (after Preparation auto-equip and before
  Pre-Sell) plus `IAutomationRequestProvider` (`ForMarketItems` against
  `MerchantInventory.Weapons`) already suffice once pre-sale reservations are
  enforced. Ensure reservation matching preserves `EquipmentElement` modifier
  identity so worst-modifier stacks can be reserved for smelting while leaving
  higher-value modifiers free for sale.
- **Party weapon-preference queries:** Evaluate a lightweight, optional read-only
  callback allowing Equipment Manager to score a candidate crafted `ItemObject`
  (or `EquipmentElement`) against active party hero weapon slots so Smithing
  Optimizer can target crafts that qualify as party upgrades without duplicating
  Equipment Manager's role and comparison rules. Keep reusable read-only item,
  modifier, and usage inspection in
  [Bannerlord Data Library](https://github.com/JohnnyBraver/Bannerlord-Data-Library)
  while Core owns runtime coordination and reservations.

## Evaluate provider and phase ordering contracts

Investigate whether a more dynamic execution order would help providers that
share troops, inventory or gold. Current implementations rely on meaningful
phase order: Equipment Manager prepares gear before pre-sale; Party Manager
recruits before garrison donation and submits requests after party changes;
cleanup runs before free trade; Fief Manager distinguishes minimum orders
before trade from surplus orders after trade; and trade analyzers receive a
context updated by earlier analyzers. A global reorder could break these
assumptions even if each provider remains individually valid.

Before changing execution order, inventory each consumer's assumptions and
decide whether ordering should remain a fixed phase graph, gain explicit
provider priority within selected shared-pool phases, or support declared
before/after dependencies. If dependencies are introduced, define cycle and
missing-provider behavior and preserve existing order as the compatibility
default. Compare a deterministic dependency model with simpler phase-local
priorities; do not infer correctness from registration order alone.

## Define multiple-provider behavior for every interface

Document whether each interface combines outputs, allocates a shared pool,
executes providers sequentially, or selects one provider. Cover the context
each provider sees, how partial fulfillment works, whether duplicates combine
by sum or maximum, how provider identity affects reports, and which phases
currently emit conflict warnings. Include preparation, requests,
reservations, reports and post-battle callbacks as well as the shared-pool
interfaces already covered by warnings.

Trace the current sibling implementations for overlapping requests, sale
orders, recruitment candidates, garrison capacity, prisoner dispositions,
cleanup trades, free-trade proposals, fief orders and post-battle actions.
For each case, record whether registration order changes the result and
whether Core clamps, rejects, merges or silently accepts the overlap. Decide
which semantics belong in documentation, which need conflict diagnostics,
and which require API or execution changes. Preserve sensible behavior for
existing single-provider integrations and specify migration behavior before
changing a published contract.
