# Automation Requests

Bannerlord Automation Core owns market execution. Domain modules describe what they want, and Core decides whether the current settlement, budget, cargo space, and herding limits allow the purchase.

Start with the [provider example](../DEVELOPER.md) for registration and lifecycle guidance. See the [build instructions](../README.md#build-and-test) to run Core tests.

## Settlement phases

See [callback order](../DEVELOPER.md#when-callbacks-run) for the full cycle.
Preparation runs before the early reservation pass. Base item requests on
the inventory snapshots supplied after recruitment, donations and prisoner
handling. Reservations can be gathered again, so make repeated calls safe.

Core writes a one-time file-log warning when more than one provider registers for shared-pool interfaces with potential order conflicts. These include pre-sell trade, free trade, settlement cleanup, settlement recruitment, garrison donation, prisoner disposition, and fief automation. Request, reservation, report, and preparation providers are intentionally additive and do not warn.

EquipmentManager uses preparation for headless auto-equip. It tracks a virtual candidate pool during the single equip transaction, so gear freed by a combat upgrade can be handed down to civilian or stealth outfits before Core asks any provider what should be sold.

EquipmentManager does not change item lock icons for its own keep rules. It builds a sale-protection plan and only submits sell orders for quantities that are not manually locked and not protected by the current settings.

After battles, EquipmentManager does not equip immediately when the battle event ends. It waits for `ItemsLooted` to report equipment added to the main party, then runs headless auto-equip on the next campaign tick.

## Request Ordering

Requests are ordered by `RequestProfile`, then by `Priority` from 9 to 1.

- **`Critical`** — must-have survival purchases. No price cap.
- **`Essential`** — important party needs. Uses the Core essential price limit.
- **`Routine`** — normal maintenance. Uses the Core routine price limit.
- **`Opportunistic`** — cheap-only buys. Uses the Core opportunistic price limit.
- **`Luxury`** — wanted upgrades. No markup cap, but still constrained by reserve and budget.

Priority is only a tie-breaker inside the same profile. The default priority is 5. See [RequestPolicy](../SettlementAutomationCore/RequestPolicy.cs) for sorting, reservations and budget selection.

Changing a spend mode changes when the request runs and whether Core applies a price cap. The applicable gold reserve, cargo and herding limits, stock and exact-item checks still apply. An explicit reserve replaces the default, which is the larger of the minimum gold balance and the configured days of wages.

## Market price limits

Essential defaults to 1.50, Routine to 1.30 and Opportunistic to 0.75. Critical and Luxury have no price multiplier. Core computes its own request caps independently of Trade Optimizer's stance or resale estimates.

With only a neutral town tooltip, a 100d single-item purchase implies a reference between 100 / 1.30 and 100 / 0.80. Core uses the lower bound, so Routine at 1.25 verifies only 96.15d and declines. At 1.30 the opening quote qualifies. This holds across the entire neutral band, even if the hidden deviation is +24% or +26%. Subsequent units can cost more than the opening cap. Visible rumors, village rounding and category averages can change the result.

Core uses the vanilla quote for each purchased unit. For capped profiles it requires a player-visible market reference and applies the profile multiplier to the lowest reference consistent with that evidence. The Perk-Based setting uses visible tooltips and eligible buy rumors. Tooltip Only uses the tooltip comparison. For villages, Core applies the visible deviation from the bound town tooltip to the vanilla village buy quote. That keeps village penalties in the comparison and includes the uncertainty from rounding the quote up. If the available evidence cannot verify the cap, Core skips the candidate and logs the reason.

Party Manager retains the Mount Price Baseline dropdown. Exact Horse Market Reference uses the item's reference. Mount Category Market Average groups supported quotes for eligible breeds in each request's category and gives each observed breed equal weight. Riding and troop-upgrade requests keep separate spend modes.

## Export a settlement snapshot

After loading a campaign, run `settlement_automation.export_settlements` in the Bannerlord developer console. It writes one JSON file under `Documents/Mount and Blade II Bannerlord/Configs/SettlementAutomationCore/Diagnostics`. To export a smaller comparison, append one or more settlement IDs. For a village test, pass the village and trade-bound town IDs together.

The snapshot includes vanilla and Core unit quotes, stock, player-visible item price references, and Core's per-item cap checks. A cap check is a price-only result. It does not simulate request matching, category-wide caps, quantities, or transactions. The snapshot also records projects and their queue, recruitment slots and existing mercenaries, garrisons and prisons, and the player party's resources and rosters. Full-map market inputs are diagnostic data. The command only reads the loaded campaign and does not run providers or commit transfers.

Town records include `prosperity` at export time. Match their `id` to `town` in the Trade Optimizer `[Market]` log line, which rounds prosperity to a whole number. Older exports omit this field.

## Spend Mode Settings

Mods expose spend-mode settings only for the item requests they submit. Priorities remain code-owned tie-breakers.

| Module | Request family | Setting | Default |
| --- | --- | --- | --- |
| PartyManager | Critical food | `Critical Food Spend Mode` | `Critical` |
| PartyManager | Food variety | `Food Variety Spend Mode` | `Essential` |
| PartyManager | Total food buffer | `Food Buffer Spend Mode` | `Routine` |
| PartyManager | Riding mounts | `Riding Mount Spend Mode` | `Routine` |
| EquipmentManager | Armor upgrades | `Armor Upgrade Spend Mode` | `Luxury` |
| EquipmentManager | Hand-slot weapon upgrades | `Hand-Slot Weapon Upgrade Spend Mode` | `Luxury` |
| EquipmentManager | Stealth gear | `Stealth Gear Spend Mode` | `Luxury` |

## Quantity Modes

- **`DesiredInventoryCount`** — buy until player inventory contains the requested count.
- **`PurchaseCount`** — buy up to this many entries from an ordered merchant candidate list.

Recruitment is intentionally outside this item request pipeline. PartyManager submits ordered intent through `ISettlementRecruitmentProvider`. Core executes accepted notable-volunteer and tavern-mercenary orders before item purchases.

Prisoner handling is also outside the item request pipeline. PartyManager submits ordered ransom or dungeon-donation intent through `IPrisonerDispositionProvider`. Core executes accepted prisoner orders after recruitment and garrison donation so the prisoner limit reflects the final troop count.

## Inventory Visibility

`AutomationRequestContext` exposes categorized merchant and player inventory views. Current categories are food, mounts, pack animals, livestock, trade goods, armor, and weapons.

Use inventory visibility when the provider needs to pick exact visible items. EquipmentManager uses merchant armor visibility to submit ordered exact armor candidates. PartyManager food variety does not need visibility because it can request known food item ids from the loaded item catalog and let Core skip unavailable foods.

## PartyManager Food

PartyManager owns party needs. TradeOptimizer owns profit-making trade behavior.

Food targets share a reserve.

- Critical-food spend mode `Food` category request to `Critical Food Days`.
- Food-variety spend mode `SpecificItem` requests for every loaded food item in the game catalog.
- Food-buffer spend mode `Food` category request to `Party Food Days to Keep`.

Specific food requests do not require the food to be visible in the current merchant inventory. If olives are not in the shop, Core skips the olive request and later fills the routine food buffer with whatever food is available.

The default order prioritizes emergency supplies.

1. Critical category food for emergency days.
2. Specific food items for variety.
3. Routine category food for the full buffer.

This lets variety run before the broad buffer request without letting variety outrank emergency food.

## Market Candidates

Market candidate requests are for exact visible merchant inventory entries. Providers pass ordered `InventoryItemView` candidates from `AutomationRequestContext.MerchantInventory`. Core reopens fresh inventory logic, re-prices the item, matches by item id plus modifier id, and buys only if current budget rules still allow it.

Market candidate requests are advisory. If the item disappeared, changed modifier, became unaffordable, or would violate reserve/cargo/herding rules, Core skips it safely.

Market candidate providers should pass candidates from `context.MerchantInventory`. Core rejects non-merchant candidates during execution.

EquipmentManager owns equipment upgrade purchases, including stealth/blackened gear. TradeOptimizer does not buy equipment as a trade commodity.

EquipmentManager can also submit hand-slot weapon upgrade candidates when `Buy Hand-Slot Weapon Upgrades` is enabled. The master switch is off by default, while all weapon subcategory toggles are on by default so players can narrow the eligible categories explicitly. Hand-slot purchases have their own per-visit limit and use the `Hand-Slot Weapon Upgrade Spend Mode`.

Ammo and throwing weapons use projectile-specific comparison settings. Ammo and throwing weapon dropdowns can prefer count, damage, or both. Throwing weapons ignore melee-mode stats by default so javelin-style upgrades are not rejected or reported as drawbacks just because their melee handling is worse.

## Equipment Keep Rules

EquipmentManager keep rules protect items from automatic sale only. They do not toggle the game's lock icon.

- `Keep Positive Modifiers` is optional and off by default.
- Tier/quality alone does not protect equipment from sale.
- `Keep Donation Items` protects cheap perk-donation gear from sale without locking it.
- `Additional Armor Sets to Keep` can reserve the best spare armor pieces per enabled outfit type.
- Spare combat, civilian, and sneaking armor reserves are separate toggles and are off by default.

## Market Reporting

Core owns writing in-game automation messages. Domain modules can own the message content by implementing `IAutomationReportProvider`.

Reporting is per provider and per transaction phase. Core builds an `AutomationReportContext` for each provider/phase pair that produced completed market activity and calls the following method.

```csharp
IReadOnlyList<string> BuildAutomationReportLines(AutomationReportContext context)
```

The provider may return no lines, one line, or multiple lines. Core writes the returned lines in order, which avoids competing message writes between modules. Providers that do not implement `IAutomationReportProvider` still get a generic fallback line.

Reports are naturally ordered by the execution phase that produced them. Within a phase, provider activity follows that phase's registered provider order.

Core's in-game market reporting mode controls the core-authored summary at the end of the automation cycle.

- **`Off`** — write no in-game automation report lines. The file log is still written.
- **`Silent Mods`** — write module-owned report lines, then add core fallback summaries only for provider/phase activity that had no registered reporter or returned no lines.
- **`Full`** — write module-owned report lines, then add core summaries for every provider/phase that completed activity. This is the default.

Core groups completed activity by phase.

- **`PreSell`** — completed pre-sell orders from `IPreSellProvider`.
- **`PriorityRequest`** — completed item-request purchases from `IAutomationRequestProvider`.
- **`SettlementCleanup`** — completed corrective sell or slaughter actions from `ISettlementCleanupProvider`.
- **`FreeTrade`** — completed buy, sell, or slaughter actions from `IFreeTradeAnalyzer`.

The report context includes `ProviderName`, `Stage`, `BoughtItems`, `SoldItems`, `SlaughteredItems`, and `CargoStatus`. Item lists contain completed activity with the item name, inventory category, quantity, and gold total. Core still writes the detailed aggregate file log summary after in-game reporting.

Report providers can optionally implement `IAutomationReportStyleProvider` to supply a `ReportHeaderColor` as an RGBA `uint`. Core applies that color when it writes the provider's in-game report lines. Providers without a style hook get a deterministic color derived from the provider name. Core-authored summary and fallback lines stay uncolored so they remain visually quiet.

The core summary and generic fallback lines are written after module-owned report lines. They summarize completed activity by category totals, so equipment, food, mounts, livestock, and trade goods remain readable without repeating the full item list.

Detailed request gathering, skip reasons, price-cap decisions, cargo failures, reserve failures, and per-request purchase lines remain in the mod log files. The HUD message is intentionally compact so normal town visits do not become noisy.

Report providers run after execution. Describe completed activity without transferring items or querying new prices.

## Completion and Rejections

Mods currently get completed market activity through the reporting hook, grouped by provider and phase. They do not get a structured callback for every rejected order or skipped request.

Rejected or skipped item-request details are opt-in Core file-log diagnostics. `Log Rejected Order Details` is off by default because completed transactions are usually the important signal during normal play.

When enabled, Core writes one detailed file-log entry for item requests it could not fulfill, including a structured reason code and detail text. Use these codes to diagnose failures.

- **`InvalidQuantity`** — the request asked for zero or fewer items.
- **`GoldReserveReached`** — projected gold was already at or below the applicable reserve.
- **`UnsupportedQuantityMode`** — Core does not execute that quantity mode.
- **`NoMarketCandidates`** — a market purchase request did not include candidates.
- **`CandidateNotFromMerchantInventory`** — a market candidate did not come from the merchant side.
- **`MerchantStockMissing`** — a submitted market candidate no longer exists in merchant stock.
- **`NoMatchingMerchantStock`** — an inventory-category or specific-item request found no matching merchant stock.
- **`CandidateItemMissing`** — the candidate roster element no longer has an item.
- **`PricePolicyExceeded`** — the fresh price violates the request profile's price policy.
- **`GoldReserveBreach`** — buying the candidate would breach the applicable gold reserve.
- **`CargoCapacityExceeded`** — buying the candidate would exceed carry capacity while cargo protection is enabled.
- **`HerdingLimitExceeded`** — buying the candidate would exceed available animal/herding slots.
- **`NoAffordableMatchingStock`** — matching stock existed, but no candidate survived affordability and policy checks.

Use the file log to diagnose rejected requests. A provider snapshot can go stale before execution, so a missing purchase alone cannot identify the reason.

## Settings Ownership

- Core settings control global budget reserve, cargo enforcement, reserve carry capacity, price limits for Essential, Routine and Opportunistic requests, and in-game market report detail.
- Feature-mod master switches disable passive automation only. When disabled, that mod should not submit orders, make reservations, react to settlement entry or post-battle events, or format in-game automation reports. Explicit manual UI buttons remain available for mods that provide them.
- PartyManager settings control food, mounts, recruitment filters, recruitment size targets, and PartyManager request spend modes.
- EquipmentManager settings control armor upgrade selection, explicit armor reserves, and EquipmentManager request spend modes.
- TradeOptimizer settings control profit-focused buy/sell behavior.

TradeOptimizer does not expose gold reserve or carry-capacity settings. Core supplies those limits through `TradeContext` before any optimizer proposal is executed.

TradeOptimizer may trade food or mounts as commodities when its category trading policies allow it. PartyManager owns party restocking needs for food and riding mounts.
