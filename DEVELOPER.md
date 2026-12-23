# Build a provider for Bannerlord Automation Core

Use Core when your single-player mod needs to participate in a shared
settlement visit or post-battle workflow. Your provider decides what the
player needs. Core schedules providers, checks constraints and executes
accepted orders. Installing Core alone supplies the infrastructure. A provider
supplies the policy, such as keeping five units of hardwood in stock.

## Connect your module

Install Core with its [manifest](SettlementAutomationCore/SubModule.xml)
at `Modules/SettlementAutomationCore/SubModule.xml` and its DLL under
`bin/Win64_Shipping_Client` in that module. Enable Native, SandBoxCore and
Mod Configuration Menu (Bannerlord.MBOptionScreen) before Core, and enable
your mod after Core. Native and SandBoxCore have no fixed version pins.
Core requires MCM 5.11.4 or newer.

This example targets Core 0.7.2. Set your own minimum to the earliest
release that supports all the contracts and behavior you use. In the
consumer manifest, add this under `DependedModules`.

```xml
<DependedModule Id="SettlementAutomationCore" DependentVersion="v0.7.2" Optional="false" />
```

For a sibling checkout in the shared environment, put this in the
consumer project, assuming its project file sits one folder below its
repository root. Keep one runtime copy of Core so every provider shares
the same registry.

```xml
<ItemGroup>
  <ProjectReference Include="../../Bannerlord-Automation-Core/SettlementAutomationCore/SettlementAutomationCore.csproj"
                    BannerlordModule="SettlementAutomationCore" Private="false" />
</ItemGroup>
```

When compiling directly against the installed DLL instead, use this
reference in a .NET Framework 4.7.2 project with TaleWorlds references
and `BannerlordModulesRoot` set to the game's Modules directory.

```xml
<ItemGroup>
  <Reference Include="SettlementAutomationCore">
    <HintPath>$(BannerlordModulesRoot)\SettlementAutomationCore\bin\Win64_Shipping_Client\SettlementAutomationCore.dll</HintPath>
    <Private>false</Private>
  </Reference>
</ItemGroup>
```

## First provider ג€” maintain a hardwood stock

This example can spend campaign gold. Try it on a test save. Use the class
below as your mod's entry point or merge the lifecycle methods into your
existing submodule. For a new entry point, set `SubModuleClassType` to
`HardwoodExample.SubModule` in your own module manifest.

```csharp
using SettlementAutomationCore;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace HardwoodExample
{
    public sealed class SubModule : MBSubModuleBase
    {
        private readonly HardwoodProvider provider = new HardwoodProvider();

        protected override void OnGameStart(Game game, IGameStarter starter)
        {
            base.OnGameStart(game, starter);
            if (game.GameType is Campaign)
                AutomationRegistry.RegisterRequestProvider(provider);
        }

        public override void OnGameEnd(Game game)
        {
            AutomationRegistry.UnregisterRequestProvider(provider);
            base.OnGameEnd(game);
        }
    }

    internal sealed class HardwoodProvider : IAutomationRequestProvider
    {
        public string ProviderName => "HardwoodExample";

        public void SubmitAutomationRequests(AutomationRequestContext context)
        {
            var request = AutomationRequest.ForInventoryTarget(
                ProviderName, RequestType.SpecificItem, "hardwood",
                desiredCount: 5, profile: RequestProfile.Routine);
            AutomationRegistry.RegisterRequest(request);
        }
    }
}
```

With two hardwood in the party, this request can buy up to three. With
five already held it buys zero. Stock, price, reserves and carrying capacity
can reduce the purchase. Check the actual result before acting on it.

Register the provider once per campaign. Submit fresh requests in the callback
on each eligible visit. Core clears requests and reservations during the cycle.
The static provider registry survives campaign boundaries, so unregister the
same instance for every interface and detach any event handlers at game end.
Use a distinct, stable provider name and reuse it as the requestor ID.
Market reports match the first reporter with that name, ignoring case.

## Pick a provider contract

Call the method shown on `AutomationRegistry`. Each has a matching
`Unregisterג€¦` method. One object can implement several interfaces.
See the [registry](SettlementAutomationCore/AutomationRegistry.cs) and
[Party Manager lifecycle](https://github.com/JohnnyBraver/Bannerlord-Party-Manager/blob/main/PartyManager/SubModule.cs) for examples.

| Goal | Interface | Register method |
| --- | --- | --- |
| Prepare party state before market planning | IAutomationPreparationProvider | RegisterPreparationProvider |
| Protect items from sale | IAutomationReservationProvider | RegisterReservationProvider |
| Offer early sell orders | IPreSellProvider | RegisterPreSellProvider |
| Select volunteers and mercenaries | ISettlementRecruitmentProvider | RegisterSettlementRecruitmentProvider |
| Donate troops | IGarrisonOrderProvider | RegisterGarrisonProvider |
| Decide prisoner disposition | IPrisonerDispositionProvider | RegisterPrisonerDispositionProvider |
| Request goods | IAutomationRequestProvider | RegisterRequestProvider |
| Propose cleanup before free trade | ISettlementCleanupProvider | RegisterSettlementCleanupProvider |
| Propose minimum or surplus fief orders | IFiefAutomationProvider | RegisterFiefProvider |
| Propose trades against current conditions | IFreeTradeAnalyzer | RegisterFreeTradeAnalyzer |
| Format completed market activity | IAutomationReportProvider | RegisterReportProvider |
| Process a player victory | IPostBattleAutomationProvider | RegisterPostBattleProvider |

## Plan a sequence of trades

Use `IFreeTradeAnalyzer.AnalyzeMarket` for a single proposal. When separate
exchange histories matter, implement [ITradeSequenceProvider](SettlementAutomationCore/TradeProposal.cs)
and register it once via `RegisterFreeTradeAnalyzer`. Keep both entry points
usable. If `PlanSequence` returns null or an empty batch list, Core uses
ordinary analysis.

For example, selling and repurchasing an item in one exchange can cancel
the transfers. Propose separate batches when the first exchange must settle
before the second. Set `TradeAction.ExpectedGold` when the exact total matters.
[Free trade execution](SettlementAutomationCore/FreeTrade.cs) resets rejected
staging attempts and tries a nonempty fallback at most once per provider.
It calls `Continue` with the final context for a retained plan. A failure after
an earlier confirmation can leave completed trades in place. Use
`OnConfirmationFailed` to invalidate assumptions and read actual inventory
again on the next visit.

## When callbacks run

Core queues entry by the main party into a town, village or castle for an
application tick. The first ten application ticks after campaign start and
the Disable Settlement Automation setting suppress queueing. Only one pending
settlement is retained. Providers normally rely on the built-in listener.

For eligible phases the [cycle](SettlementAutomationCore/SubModule.cs) runs
in this order.

1. Preparation can change party state, for example by equipping available gear.
   Core then collects early reservations and handles pre-sales.
2. Recruitment precedes garrison donations and prisoner disposition. Plan
   requests against the resulting party.
3. Core clears transient requests and reservations, builds player and merchant
   inventory views, calls request providers and gathers reservations again.
   Reservation callbacks should tolerate multiple calls without side effects.
4. Core sorts requests by profile from Critical through Essential, Routine,
   Opportunistic and Luxury. Higher numeric priority wins within a profile.
   Core executes eligible purchases and runs settlement cleanup.
5. Minimum fief orders precede free trade. Surplus fief orders follow it.
   Market reporting follows the transactions.

Market requests require an available market in a non-hostile town or village
that is neither raided nor under raid. Recruitment availability is separate. Castles skip the market. Keep donations
require a same-faction town or castle free of raids. Fief orders require a
non-hostile town or castle owned by the player's clan.

`SettlementAutomationCore.SubModule.OnAutomationCycleCompleted` signals
the end of an attempted cycle. It can fire after a caught exception and
early returns can skip it. Use provider reports for completed market activity.
With reporting off, Core writes a log summary and skips report formatting.

The separate [post-battle path](SettlementAutomationCore/PostBattleAutomation.cs)
runs on map-event end when the player participated and won. Core gathers
reservations with `AutomationReservationFlow.PostBattle` and calls
`ProcessPostBattle`. Check the flow before reading a nullable settlement
or map event. This path runs independently of the settlement disable switch.
Providers should check their own enable settings and report completed activities.

## Choose quantities and protect stock

- `ForInventoryTarget` specifies a final count for a category or exact item
  string ID. `ForRidingMountTarget` adds a maximum mount tier.
- `ForMarketItems` specifies how many units to buy from an ordered list of
  current merchant candidates. Select them from `context.MerchantInventory`.
  Core revalidates them at execution. Inventory views may be empty when market
  data is unavailable. Discard them after the callback.
- Inventory targets implicitly protect stock during later sell planning.
  Purchase-count requests do not. Use an explicit [reservation](SettlementAutomationCore/ItemReservation.cs)
  for existing items needed before requests run. Pre-sell providers must
  respect reservations when choosing orders. Core checks player inventory
  locks during pre-sale.
- Return orders or proposals to Core for market execution. Direct transfers
  in a planning callback can invalidate another provider's view or duplicate
  a purchase. Multiple providers competing for one pool can produce a warning.

See [Automation Requests](docs/automation-requests.md) for price caps, spend modes,
inventory matching and snapshot export.

## Verify the integration

1. Load a campaign, wait for normal play and visit a non-hostile town with
   hardwood in stock. Break in `SubmitAutomationRequests` and inspect
   `context.PlayerInventory` and `context.MerchantInventory`.
2. Check `Documents/Mount and Blade II Bannerlord/Configs/SettlementAutomationCore_Log.txt`
   for requests and provider exceptions. Enable `Log Rejected Order Details`
   in Core to capture skipped requests. If the
   callback never ran, check dependency order, registration, settlement type
   and the global disable switch before investigating price caps.
3. Revisit with five hardwood, then exit and load another campaign in the
   same process. Verify one callback per eligible visit and no repeat purchase
   at the target. Check the registry's `ActiveRequestProviders` for stale instances.
4. Run the [Core tests](README.md#build-and-test) and your provider tests.
   Check missing stock, an unaffordable quote and a locked stack separately.
   Record which outcomes you verified in a campaign.
