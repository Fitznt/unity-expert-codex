# Online progress, economy and purchase recovery

These are engineering checks for Unity Gaming Services and the order-based Unity IAP APIs. Service documentation can change independently of the Editor. Record the package versions, Unity project ID, selected environment, test account and store sandbox for each reproduction. Keep credentials and purchase tokens out of diagnostics.

## A save from an old device rolls back progress

Read both the item and its write lock, then submit that lock on the conditional update. A conflict means another writer advanced the version. Retrieve the new state, reconcile against a defined conflict policy and retry only a bounded number of times. Combining independent unlocked achievements by union can work. Adding two snapshots of the same balance double-counts the starting amount. Treat shared inventory and currency as authoritative transactions. Keep the local pending action until a durable acknowledgement can be matched to it. [Cloud Save write locks](https://docs.unity.com/en-us/cloud-save/concepts/write-locks)

Try a deterministic race. Devices A and B read ten coins from the same revision. A spends three. B spends four using its stale revision. On conflict the service handling the spend must re-evaluate affordability against seven. After both unique spends succeed, three should remain. Deliver B's request again and expect the original result. For two requests of seven, exactly one can succeed. A conditional write on one data item cannot make a multi-service sequence atomic. If the operation crosses services, persist its identity and progress and reconcile partial outcomes. [Server authority](https://docs.unity.com/en-us/cloud-code/server-authority)

## An event starts with the wrong reward

Check environment and authenticated identity first. Observe local defaults, cached values, fetched configuration and the instant a round snapshots its settings. Bind config handlers before requesting results. Validate the range and units of each value. Decide whether an event started offline can accept new tuning mid-round. Give scored runs an event version, start and end policy and authoritative clock. Route delayed scores to their original eligible period or reject them using the recorded rules. Test exactly at the boundary, with a stale cache, with a device clock change and with a delayed network response after sign-out. [Remote Config lifecycle](https://docs.unity.com/en-us/remote-config/code-integration)

## A paid item is granted twice or lost

For an order-based integration, model pending, validated, durably fulfilled and confirmed separately. Persist a unique store transaction identity together with the corresponding grant on a trusted backend, using an atomic operation where possible. If recovery receives the transaction again, return the recorded outcome. Confirm the pending purchase after durable fulfillment. A crash between grant and confirmation can replay the callback. A deferred order requires the eventual store outcome.

Use the store sandbox to test a restart at every transition. Repeat delivery before and after confirmation, two simultaneous callback paths and a switch to another player. Verify one grant, preserved account ownership and a recoverable pending order on temporary failure. Store history for an already consumed purchase cannot reconstruct a player's consumable balance. Test entitlement restoration and subscription expiry separately. [IAP orders and fulfillment](https://docs.unity.com/en-us/iap/purchases)

For rewarded ads, treat close and reward as independent callbacks. Count a grant only when the integration's reward signal arrives and deduplicate callbacks for the same attempt. Test both callback orders, no fill, an interrupted view, a capped placement and a recreated screen. Attach listeners once per owner, and ensure the owner can receive a late callback. [LevelPlay rewarded ads](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/rewarded-ad-integration-package)

For Analytics, match the SDK and Editor before selecting the consent API. In the Unity 6.2+ Developer Data flow, verify the state read at startup and after withdrawal, and inspect what is actually transmitted in a test environment. Test unknown, accepted and withdrawn states across restarts. Keep gameplay outcomes independent of analytics delivery. [Analytics startup and consent](https://docs.unity.com/en-us/analytics/get-started/get-started)
