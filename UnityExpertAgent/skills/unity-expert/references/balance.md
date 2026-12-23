# Check a balance change

Run the [calculator](../scripts/balance.py) from the skill folder with Python 3.8 or newer. It reads only command arguments and prints JSON. Use whole numbers for counts and resources. Seconds and probabilities accept up to 15 decimal places. JSON rounds fractional results, so an extremely small probability may display as zero.

## Will one extra damage point save a hit?

```sh
python scripts/balance.py combat --hp 100 --damage 24 --interval 0.4 --first-hit 0.2
```

For positive integer health `H` and damage `D` after mitigation, `k = ceil(H / D)` hits are lethal. The first hit lands at `--first-hit` seconds (default 0). Add `(k - 1) * interval` seconds to reach the killing blow. Use a positive interval.

Damage from `ceil(H / k)` through `floor((H - 1) / (k - 1))` takes exactly `k` hits. A one-hit kill has no upper bound (`null`).

Here 20 through 24 damage takes five hits, or 1.6 seconds from the first hit and 1.8 from the start. At 25 damage it takes four hits and 1.4 seconds from the start. Try both against the same target. Check the actual impact times if reloads, misses, healing or animation delays matter.

## How many players could still be waiting?

```sh
python scripts/balance.py loot --chance 0.1 --attempts 20
python scripts/balance.py loot --chance 0.1 --attempts 20 --guarantee 20
```

Start with a fresh counter. Each independent attempt succeeds with probability `p` from 0 to 1. With `q = 1 - p`, the probability of no drop in the first `n` attempts is `q^n`. A guarantee on attempt `G` makes this zero for `n >= G`. Zero attempts always leave the player waiting.

The mean wait is `1 / p`, or `(1 - q^G) / p` with a guarantee. For percentile `r`, find the smallest positive integer `n` with `q^n <= 1 - r / 100`, then cap it at `G` if present. At `p = 0` the mean and percentiles equal `G` or return `null` without a guarantee.

At 10% per attempt the mean is 10 attempts, yet about 12.16% of players still lack a drop after 20. The guarantee moves the 95th percentile from 29 to 20 and the mean to about 8.78. Check how that changes reward supply. Rising odds, shared counters and the longest streak across many drops need a different model.

## Can the player afford another run?

```sh
python scripts/balance.py economy --stock 10 --income 3 --cost 5 --cycles 6
```

Pay `C` before earning `I` each cycle. Start with `S` and set `d = I - C`. The limit is zero when `S < C`. Otherwise it is unlimited (`null`) when `d >= 0`, or `1 + floor((S - C) / (-d))` when stock falls. Stop at this limit or the requested cycle count, whichever comes first.

After `m` completed cycles the stock is `S + m * d`. For `N > 0` cycles the minimum starting stock is `C + (N - 1) * max(0, -d)`. The extra stock needed is the positive shortfall, or zero for an affordable plan or zero cycles.

Here the player completes three runs, has four units left and needs five extra units at the start to finish all six. Try a failed run with lower income separately. Random payouts, inventory caps and alternative purchases can change when a player gets stuck.
