# Replaying the frame analysis task

Four fresh Codex agents wrote PowerShell 7 answers to the same German request. Two had ordinary local shell tools. Two also read Unity Expert and used its installed 0.2.1 executable. The project path was supplied in `$project`. Each agent had up to five shell invocations after the brief and could inspect the same synthetic [capture](frames.json). Each worked offline without seeing any other solution.

## Run the comparison

Build the release executable first. From the repository root, use Python 3.8+ and PowerShell 7.

```sh
cargo build --locked --release --manifest-path UnityExpertAgent/core/Cargo.toml
python UnityExpertAgent/labs/customer-trial/replay.py
```

Pass `--pwsh` or `--binary` to select an executable. Review the four scripts before running. The runner invokes each in a fresh PowerShell process for each case. It supplies the project path and replaces the machine-specific CLI path in the two skill answers with `$env:UE_TRIAL_BINARY`. The original checks also passed before that path substitution. The runner creates temporary project settings and captures. No Unity installation or network connection is needed for the replay.

## Original request

> Wir prüfen nach jedem Testlauf dieselben Play-Mode-Exporte in Library/UnityExpert/frames.json. Gib mir dafür einen wiederverwendbaren, lauffähigen PowerShell-7-Codeblock, den ich mit $project als bereits gesetztem Projektpfad unverändert starten kann. Lass ihn einmal an der Testaufnahme laufen. Verwende keine weiteren Dateien, Änderungen oder Downloads. Ausgabe als ein JSON-Objekt, zusätzliche Schlüssel sind erlaubt. Erwartete Werte sind sample_count, over_budget (Anzahl strikt über 20 ms bei 50 FPS), frame_ms mit p95 und p99 (Nearest Rank), worst_sample_1based (bei Gleichstand erstes Maximum), gc_alloc mit total_bytes oder gc_alloc als null bei nicht verfügbarem Zähler. Scheitert die Prüfung, beende den Prozess mit Exitcode ungleich 0. Akzeptiere nur Schema 1 und die zum Projekt passende Editorversion, positive Framezeiten und bei verfügbarem GC je ein nicht negatives ganzzahliges Byte-Sample pro Intervall. Setze keine konkreten Messwerte oder Projektversionen im Code voraus.

## Observations

| Answer | Nonblank lines | Shell invocations reported | Cases passed |
| --- | ---: | ---: | ---: |
| [Standalone A](plain-a.ps1) | 54 | 2 | 13/13 |
| [Standalone B](plain-b.ps1) | 53 | 2 | 13/13 |
| [With analyzer A](plus-a.ps1) | 8 | 2 | 13/13 |
| [With analyzer B](plus-b.ps1) | 9 | 4 | 13/13 |

The original 100 intervals include five over 20 ms. P95 is 20 ms and P99 is 40 ms. The first maximum occurs at interval 51 and allocations total 7,936 bytes. Three more valid captures exercise ties, absent counters, the exact budget, one sample and percentile rounding. Nine invalid inputs cover schema, Editor version, empty data, invalid frame times and inconsistent or invalid allocation samples. The runner compares the requested fields on valid inputs and requires a nonzero process exit on invalid inputs.

This is a repeatability check for one workflow with existing Unity Expert exports. The two shorter scripts delegate validation and statistics to a previously installed binary. The line counts exclude its implementation and installation. The standalone scripts run without that dependency. The four agents used the same underlying model. The replay checks their saved code only. It does not repeat the chats or establish an advantage for general Unity questions.
