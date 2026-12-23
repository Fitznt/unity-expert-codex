"""Verify the balance calculator offline with the Python standard library."""

from decimal import Decimal
import json
from pathlib import Path
import subprocess
import sys

SCRIPTS = Path(__file__).resolve().parents[1] / "skills/unity-expert/scripts"
sys.dont_write_bytecode = True
sys.path.insert(0, str(SCRIPTS))
import balance


def check(condition, message):
    if not condition:
        raise ValueError(message)


def run(command, valid=True):
    process = subprocess.run([sys.executable, "-B", str(SCRIPTS / "balance.py"), *command.split()],
                             capture_output=True, text=True, timeout=10)
    if valid:
        check(process.returncode == 0, process.stderr)
        return json.loads(process.stdout)
    check(process.returncode == 2 and not process.stdout and "Traceback" not in process.stderr, command)


def verify_combat():
    sample = run("combat --hp 100 --damage 24 --interval 0.4 --first-hit 0.2")
    check((sample["hits"], sample["seconds_from_first_hit"], sample["seconds_from_start"]) ==
          (5, 1.6, 1.8), "Five hits take four intervals after first contact.")
    for hp in range(1, 41):
        for damage in range(1, hp + 2):
            result = balance.combat(hp, damage, 1, 0)
            hits = result["hits"]
            low, high = result["min_damage_for_same_hits"], result["max_damage_for_same_hits"]
            check((hits - 1) * damage < hp <= hits * damage, (hp, damage))
            check((low - 1) * hits < hp <= low * hits, (hp, damage, low))
            if hits == 1:
                check(high is None and result["seconds_from_start"] == 0, "One hit")
            else:
                check(high * (hits - 1) < hp <= (high + 1) * (hits - 1), (hp, damage, high))


def verify_loot():
    sample = run("loot --chance 0.1 --attempts 20")
    check(abs(sample["no_drop_probability"] - 0.9 ** 20) < 1e-14, "Failure after 20 attempts")
    check(sample["mean_attempts"] == 10 and sample["attempts_by_percentile"] ==
          {"50": 7, "90": 22, "95": 29, "99": 44}, "Uncapped loot")
    capped = run("loot --chance 0.1 --attempts 20 --guarantee 20")
    check(abs(capped["mean_attempts"] - sum(0.9 ** i for i in range(20))) < 1e-12, "Capped mean")
    check(capped["no_drop_probability"] == 0 and capped["attempts_by_percentile"]["95"] == 20,
          "Guarantee includes its stated attempt.")
    check(balance.loot(Decimal("0.1"), 19, 20)["no_drop_probability"] > 0, "Before guarantee")
    check(balance.loot(Decimal("0.9"), 2, None)["attempts_by_percentile"]["99"] == 2, "Exact 99%")
    check(balance.loot(0, 5, None)["mean_attempts"] is None, "Impossible drop")
    check(balance.loot(0, 5, 4)["attempts_by_percentile"]["50"] == 4, "Guarantee only")
    check(balance.loot(1, 0, None)["no_drop_probability"] == 1, "Zero attempts")
    check(balance.loot(1, 1, None)["no_drop_probability"] == 0, "Certain drop")


def verify_economy():
    sample = run("economy --stock 10 --income 3 --cost 5 --cycles 6")
    check((sample["max_affordable_cycles"], sample["stock_after"],
           sample["extra_starting_stock_needed"]) == (3, 4, 5), "Pay before earning")
    for income in range(5):
        for cost in range(5):
            for cycles in range(8):
                def simulate(stock):
                    for completed in range(cycles):
                        if stock < cost:
                            return completed, stock
                        stock += income - cost
                    return cycles, stock

                minimum = next(i for i in range(cost * cycles + 1) if simulate(i)[0] == cycles)
                for stock in range(10):
                    result = balance.economy(stock, income, cost, cycles)
                    check((result["completed_cycles"], result["stock_after"]) == simulate(stock), result)
                    check(result["extra_starting_stock_needed"] == max(0, minimum - stock), result)
                    unlimited = stock >= cost and income >= cost
                    check((result["max_affordable_cycles"] is None) == unlimited, result)


def verify():
    verify_combat()
    verify_loot()
    verify_economy()
    for command in ("combat --hp 0 --damage 1 --interval 1", "combat --hp 1 --damage 1 --interval 0",
                    "loot --chance NaN --attempts 2", "loot --chance 10 --attempts 2",
                    "loot --chance 0.1 --attempts 1 --guarantee 0",
                    "economy --stock -1 --income 3 --cost 5 --cycles 6"):
        run(command, valid=False)
    print("Balance checks passed for combat, loot and economy.")


if __name__ == "__main__":
    verify()
