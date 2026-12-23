"""Calculate combat breakpoints, loot odds or resource limits and print JSON."""

import argparse
from decimal import Decimal, InvalidOperation, localcontext
import json


def combat(hp, damage, interval, first_hit):
    if interval <= 0:
        raise ValueError("Use a positive interval in seconds.")
    hits = (hp + damage - 1) // damage
    elapsed = (hits - 1) * interval
    return {
        "hits": hits,
        "seconds_from_first_hit": float(elapsed),
        "seconds_from_start": float(first_hit + elapsed),
        "min_damage_for_same_hits": (hp + hits - 1) // hits,
        "max_damage_for_same_hits": (hp - 1) // (hits - 1) if hits > 1 else None,
    }


def loot(chance, attempts, guarantee):
    if not 0 <= chance <= 1:
        raise ValueError("Use a chance between 0 and 1.")
    miss = 1 - chance
    if chance and miss == 1:
        raise ValueError("Chance is too small to represent.")

    def quantile(percent):
        if not chance:
            return guarantee
        if chance == 1:
            return 1
        # Find the first attempt at which the remaining fraction is small enough.
        tail = Decimal(100 - percent) / 100
        low, high = 0, 1
        while miss ** high > tail:
            high *= 2
        while high - low > 1:
            mid = (low + high) // 2
            if miss ** mid > tail:
                low = mid
            else:
                high = mid
        return min(high, guarantee) if guarantee else high

    if guarantee and attempts >= guarantee:
        failure = 0
    else:
        failure = miss ** attempts if attempts else 1
    mean = guarantee
    if chance:
        mean = float((1 - miss ** guarantee) / chance if guarantee else 1 / chance)
    return {
        "no_drop_probability": float(failure),
        "mean_attempts": mean,
        "attempts_by_percentile": {str(p): quantile(p) for p in (50, 90, 95, 99)},
    }


def economy(stock, income, cost, cycles):
    net = income - cost
    if stock < cost:
        limit = 0
    elif net < 0:
        limit = 1 + (stock - cost) // -net
    else:
        limit = None
    completed = cycles if limit is None else min(limit, cycles)
    required = cost + (cycles - 1) * max(0, -net) if cycles else 0
    return {
        "net_per_cycle": net,
        "max_affordable_cycles": limit,
        "completed_cycles": completed,
        "stock_after": stock + completed * net,
        "extra_starting_stock_needed": max(0, required - stock),
    }


def nonnegative(text):
    value = int(text)
    if value < 0:
        raise argparse.ArgumentTypeError("Use a nonnegative integer.")
    return value


def positive(text):
    value = int(text)
    if value < 1:
        raise argparse.ArgumentTypeError("Use a positive integer.")
    return value


def decimal_value(text):
    try:
        value = Decimal(text)
    except InvalidOperation:
        raise argparse.ArgumentTypeError("Use a decimal number.")
    if not value.is_finite() or value < 0 or value.as_tuple().exponent < -15:
        raise argparse.ArgumentTypeError("Use a nonnegative number with up to 15 decimal places.")
    return value


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="model", required=True)
    fight = commands.add_parser("combat", help="Fixed integer damage on each hit.")
    fight.add_argument("--hp", type=positive, required=True)
    fight.add_argument("--damage", type=positive, required=True)
    fight.add_argument("--interval", type=decimal_value, required=True, help="Seconds between hits.")
    fight.add_argument("--first-hit", type=decimal_value, default=Decimal(0), help="Seconds until first hit.")
    drops = commands.add_parser("loot", help="Wait for the first drop.")
    drops.add_argument("--chance", type=decimal_value, required=True, help="Probability from 0 to 1.")
    drops.add_argument("--attempts", type=nonnegative, required=True)
    drops.add_argument("--guarantee", type=positive, help="Force a drop on this attempt if still waiting.")
    flow = commands.add_parser("economy", help="Pay the cost before collecting each reward.")
    for name in ("stock", "income", "cost", "cycles"):
        flow.add_argument("--" + name, type=nonnegative, required=True)

    inputs = vars(parser.parse_args())
    model = inputs.pop("model")
    calculate = {"combat": combat, "loot": loot, "economy": economy}[model]
    try:
        with localcontext() as context:
            context.prec = 48
            result = calculate(**inputs)
        print(json.dumps({"model": model, "inputs": inputs, **result}, default=float, allow_nan=False))
    except (ValueError, ArithmeticError) as error:
        parser.error(str(error))


if __name__ == "__main__":
    main()
