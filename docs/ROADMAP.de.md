# Unity Expert for Codex · Roadmap

[Übersicht](README.de.md) · [English](../ROADMAP.md) · [Aktuelles Release](https://github.com/Fitznt/unity-expert-codex/releases/latest) · [Testergebnisse](https://github.com/Fitznt/unity-expert-codex/actions/workflows/ci.yml?query=branch%3Amain)

**[In Issue #2 mitreden](https://github.com/Fitznt/unity-expert-codex/issues/2)** · Schreib uns auf Deutsch oder Englisch, welche Aufgabe du als Nächstes in Unity ausprobieren möchtest.

## In Arbeit

**Camera Lab auf weiteren Systemen prüfen.** Die Referenzfahrt stammt aus Unity `6000.3.26f1`. Wir sammeln Beispiele, bei denen sich die Kamera anders verhält, und prüfen, welche Unity-Versionen und Einstellungen dabei eine Rolle spielen.

[![Zwei Wagen auf derselben Strecke. An den weißen Leitpfosten lässt sich die Kamerabewegung vergleichen.](media/camera-still.jpg)](../examples/CameraLab/README.md#deutsch)

[Starte Camera Lab](../examples/CameraLab/README.md#deutsch) und gehe ab etwa Bild 140 drei Bilder weiter. Links sollte die Kamera einmal um 60 cm springen. Rechts sollte sie sich pro Bild um 20 cm bewegen. Falls du etwas anderes siehst, [beschreibe deinen Testfall](https://github.com/Fitznt/unity-expert-codex/issues/new?template=unity-case.yml) mit der Unity-Version und den gemessenen Abständen.

## Als Nächstes

1. **Fragen und Beispiele.** Wir möchten GitHub Discussions für Fragen zur Einrichtung, Designideen und eigene Beispiele öffnen. Reproduzierbare Fehler bleiben in den Issues.
2. **Den Einstieg testen.** Wir wollen mit Unity-Entwicklern herausfinden, wo es vom Download bis zum ersten Kameravergleich hakt, und die Anleitung entsprechend verbessern.

## Später

| Idee | Ziel |
| --- | --- |
| Projektseite | Die Kamerafahrt im Browser vergleichen, auch auf dem Smartphone. |
| KI-Tools | Dieselbe Unity-Aufgabe testen und Einrichtung, Zugriffe und Ergebnisse vergleichen. |
| Sprachen | Schnellstart und Prompts übersetzen. [Welche Sprache fehlt dir?](https://github.com/Fitznt/unity-expert-codex/issues/2) |
| Maskottchen | Bergsteiger und Roboter als Icon und auf Release-Grafiken ausprobieren. |

## Schon verfügbar

- **[Windows-Release v0.3.1](https://github.com/Fitznt/unity-expert-codex/releases/tag/v0.3.1)** enthält den Skill, den Rust-Analyzer, zehn MCP-Werkzeuge mit Lesezugriff und das optionale Unity-Editor-Paket.
- **[Auf `main` seit v0.3.1](https://github.com/Fitznt/unity-expert-codex/compare/v0.3.1...main)** findest du zusätzlich den [PowerShell-Installer](README.de.md#quickstart), den [Kameravergleich](README.de.md#warum-ruckelt-meine-verfolgerkamera), das [spielbare Unity-Projekt](../examples/CameraLab/README.md#deutsch) und [automatische Tests](guide.md#reproduce-the-results).

Wähle **Watch → Custom → Releases** auf der [Projektseite](https://github.com/Fitznt/unity-expert-codex), um neue Versionen mitzubekommen. Eure Rückmeldungen können die Reihenfolge der geplanten Arbeiten verändern.
