<a href="#quickstart"><img src="media/unity-expert.jpg" width="100%" alt="Unity Expert for Codex by Fitznt"></a>

<p align="center">
  <a href="https://github.com/Fitznt/unity-expert-codex/releases/latest"><img src="https://img.shields.io/github/v/release/Fitznt/unity-expert-codex?display_name=tag&amp;label=Version&amp;labelColor=192433&amp;color=ff995d" alt="Aktuelle Version"></a>&nbsp;
  <a href="https://github.com/Fitznt/unity-expert-codex/actions/workflows/ci.yml?query=branch%3Amain"><img src="https://github.com/Fitznt/unity-expert-codex/actions/workflows/ci.yml/badge.svg?branch=main&amp;event=push" alt="Teststatus auf main"></a>
</p>

<p align="center"><strong>Fehlersuche und Spieldesign mit Codex.</strong><br>
Finde Ruckler in deinem Unity-Projekt oder plane deinen nächsten Spieltest.</p>

<p align="center">
  <a href="https://github.com/Fitznt/unity-expert-codex/releases/latest/download/unity-expert-windows-x64.zip"><img src="media/windows.svg" height="39" alt="Aktuelle Windows-ZIP für x64 herunterladen"></a>&nbsp;
  <a href="#quickstart"><img src="media/setup.svg" height="39" alt="Quickstart"></a>
</p>

<p align="center"><a href="../README.md">English</a> &nbsp;·&nbsp; <a href="guide.md">Handbuch</a> &nbsp;·&nbsp; <a href="guide.md#connect-via-mcp">MCP</a> &nbsp;·&nbsp; <a href="ROADMAP.de.md">Roadmap</a></p>

## Warum ruckelt meine Verfolgerkamera?

<a href="media/camera-de.mp4?raw=true">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="media/camera-still.jpg">
    <img src="media/camera.webp" width="100%" alt="Unity im Play Mode bei einem Drittel der Geschwindigkeit. Links springen die Leitpfosten, rechts gleiten sie mit aktivierter Rigidbody-Interpolation gleichmäßig vorbei.">
  </picture>
</a>

**[Camera Lab für Unity herunterladen (ZIP)](https://github.com/Fitznt/unity-expert-codex/releases/download/v0.3.1/CameraLab-6000.3.26f1.zip)** · [Quellcode und Anleitung](../examples/CameraLab/README.md#deutsch) · [24-Sekunden-Video](media/camera-de.mp4?raw=true) · [Messwerte](media/camera-samples.csv)

Achte in der Zeitlupe auf die Leitpfosten. Beide Wagen fahren mit 12 m/s. Damit der Unterschied sichtbar wird, läuft die Physik in diesem Unity-6.3-Test mit 20 Hz und die Aufnahme mit 60 Bildern pro Sekunde. Links bleibt die Kamera zweimal stehen und springt dann 60 cm. Rechts bewegt sie sich mit **Interpolate** am Rigidbody um 20 cm pro Bild. Dafür folgt sie einen Physikschritt später, hier 50 ms.

**Selbst ausprobieren mit Unity 6000.3.26f1.** Entpacke die ZIP, füge den Ordner `CameraLab` in Unity Hub hinzu und öffne `Assets/CameraLab.unity`. Drücke **Play**. Halte die Zeitlupe bei Bild 140 an und gehe mit **+1** drei Bilder weiter. [Lass dir den Unterschied von Codex erklären](../examples/CameraLab/README.md#mit-codex-ausprobieren).

**Springt die linke Kamera bei dir auch nur einmal?** [Vergleiche deine drei Werte mit der Referenz](https://github.com/Fitznt/unity-expert-codex/discussions/3) und nenne deine Unity-Version.

<details>
<summary><strong>Im eigenen Projekt ausprobieren</strong></summary>

```text
$unity-expert Meine Verfolgerkamera ruckelt. Wo bewegt sich das Ziel und
wann liest die Kamera seine Position? Wie kann ich die Interpolation auf
derselben Strecke testen, ohne die Physikrate zu ändern?
```

In der Aufnahme bewegen sich zwei kinematische Rigidbodys mit `MovePosition` in `FixedUpdate`. Die Kamera liest in `LateUpdate` die angezeigte Position mit demselben Versatz aus. Vergleiche aufeinanderfolgende Werte in den CSV-Spalten `off_x` und `on_x`. Alle Positionen sind in Metern angegeben. [Leitfaden](../UnityExpertAgent/skills/unity-expert/references/simulation.md#worked-experiment-the-platform-judders-under-a-following-camera)

</details>

## Warum ruckelt das Spiel bei 72,7 FPS?

> $unity-expert Unser Ziel sind 50 FPS. Welche Frames dauern zu lange und wo soll ich zuerst nachsehen?

<p>
<picture>
  <source media="(max-width: 640px)" srcset="media/frame-times-mobile.svg">
  <img src="media/frame-times.svg" width="100%" alt="Fünf der 100 simulierten Messwerte liegen über 20 ms. Messung 51 dauert mit 65 ms am längsten.">
</picture>
</p>

Bei 50 FPS bleiben **20 ms** pro Bild. Fünf Messungen liegen darüber. Messung **51** dauert **65 ms**, mehr als dreimal so lange wie vorgesehen. Stell den Moment im Unity Profiler nach, um herauszufinden, was die Zeit beansprucht.

Die Grafik zeigt [synthetische Testdaten](../UnityExpertAgent/labs/customer-trial/frames.json). Der Analyzer berechnet die Werte aus einer exportierten Datei. Du kannst [das Beispiel nachrechnen](guide.md#replay-the-frame-chart) oder [eine eigene Szene aufnehmen](guide.md#capture-a-hierarchy-and-play-mode-frames).

## Quickstart

**Windows x64 · Ein PowerShell-Befehl**

Öffne PowerShell im Unity-Projektordner, in dem `Assets`, `Packages` und `ProjectSettings` liegen. Kopiere den ganzen Block und füge ihn auf einmal ein.

```powershell
& {
    $repo = 'https://raw.githubusercontent.com/Fitznt/unity-expert-codex'
    $commit = 'd0a368279d8badfc98b0df930bfc5c958e50bdd8'
    $sha256 = 'B1A67B54551E4EB215C346195314B8969024C121212C938B42C4DBC32248C3C1'
    $url = "$repo/$commit/install.ps1"
    $script = (Invoke-WebRequest -UseBasicParsing -ErrorAction Stop -Uri $url).RawContentStream
    $script.Position = 0
    if ((Get-FileHash -InputStream $script -Algorithm SHA256).Hash -ne $sha256) {
        throw 'Installer checksum mismatch'
    }
    & ([scriptblock]::Create([Text.Encoding]::UTF8.GetString($script.ToArray())))
}
```

Der Befehl prüft den [Installer](https://github.com/Fitznt/unity-expert-codex/blob/d0a368279d8badfc98b0df930bfc5c958e50bdd8/install.ps1) und das festgelegte Paket **v0.3.1** mit SHA-256. Er legt den Skill samt Rust-Analyzer unter `.agents/skills/unity-expert/` ab und lässt vorhandene Installationen unverändert. Der [Windows-Button](https://github.com/Fitznt/unity-expert-codex/releases/latest/download/unity-expert-windows-x64.zip) lädt immer das aktuelle stabile Release. [Updates und Offline-Installation](guide.md#use-in-a-unity-project)

<details>
<summary><strong>Manuell aus der ZIP oder dem Quellcode installieren</strong></summary>

1. Entpacke die [Windows-ZIP](https://github.com/Fitznt/unity-expert-codex/releases/latest/download/unity-expert-windows-x64.zip) mit dem fertigen Analyzer oder nimm den [Skill-Ordner](../UnityExpertAgent/skills/unity-expert) aus dem Quellcode.
2. Lege im Projektordner neben `Assets` den Pfad `.agents/skills/` an. Kopiere den ganzen Ordner `unity-expert` hinein. Prüfe, ob `.agents/skills/unity-expert/SKILL.md` vorhanden ist.

</details>

**Starte einen neuen Codex-Chat** in diesem Projekt und probiere diese Frage aus.

```text
$unity-expert Welche Unity-Version und welche Version des Input Systems
nutzt mein Projekt? Zeige mir die geprüften Dateien. Ändere nichts.
```

Im Beispielprojekt stehen Unity `6000.3.26f1` in `ProjectSettings/ProjectVersion.txt` und das Input System `1.20.0` in `Packages/packages-lock.json`. Dein Projekt kann andere Versionen verwenden.

<details>
<summary><strong>Brauche ich Rust, Python oder ein Editor-Paket?</strong></summary>

Die Windows-ZIP enthält das fertige Rust-Programm. Die optionalen [Python-Skripte](guide.md#offline-lookup) helfen bei der lokalen Suche, beim Farbkontrast und beim Balancing. Das [Editor-Paket](../UnityExpertAgent/editor-package/package.json) exportiert die Hierarchie und die Zeitabstände im Play Mode. Der [MCP-Server](guide.md#connect-via-mcp) stellt zehn Werkzeuge bereit, die ein einzelnes Projekt auslesen.

</details>

## Was kann der schnellere Spieler tun, während er wartet?

[![Ein Kletterer bietet ein Seil an. Seine Partnerin kann auch den längeren Weg durch das Tal nehmen.](media/climbers.png)](../UnityExpertAgent/skills/unity-expert/references/design-studio.md)

> $unity-expert Mein Koop-Partner ist immer zuerst oben. Wie können wir zusammen klettern, wenn ich meinen Weg trotzdem selbst wählen will?

**Probiert ein Seil aus.** Wer oben ankommt, kann eine Abkürzung einrichten. Der zweite Spieler entscheidet, ob er das Seil nutzt oder selbst weiterklettert. Tauscht vorher auf derselben Strecke die Rollen. Wartet immer dieselbe Rolle, prüft zuerst, von welcher Aktion die andere Person abhängt.

**Beim Spieltest** vergleicht ihr die längste Wartezeit pro Durchgang. Fragt den zweiten Spieler, warum er seinen Weg gewählt hat. Wenn eine Person alle Entscheidungen trifft, hilft die gesparte Zeit wenig.

[Zum Beispiel](../UnityExpertAgent/skills/unity-expert/references/design-cases.json#L110-L118) · [84 Spielanalysen](../UnityExpertAgent/skills/unity-expert/references/games) · [Eigenes Spielprofil](guide.md#what-the-skill-knows)

## Weitere Fragen für dein Projekt

<details>
<summary><strong>Wo sind 2.000 meiner 8.000 NPCs geblieben?</strong></summary>

Deaktiviere bei jedem vierten NPC die Komponente `Moving`. Wie viele findet eine Abfrage, die nur prüft, ob die Komponente vorhanden ist?

| Abfrage | Ergebnis im Unity-Test |
| --- | ---: |
| `WithAll<Moving>()` | 6.000 aktiv |
| `WithDisabled<Moving>()` | 2.000 pausiert |
| `WithPresent<Moving>()` | 8.000 vorhanden |

Die pausierten NPCs haben ihre Komponente behalten. Schau dir den [Testcode](../UnityExpertAgent/labs/archetypes/Assets/Editor/ArchetypeLab.cs#L67-L87) und die [Messungen](../UnityExpertAgent/skills/unity-expert/references/observations.md) an.

</details>

<details>
<summary><strong>Warum zittert die Kamera bei gleichmäßiger Bewegung?</strong></summary>

> $unity-expert Die Figur bewegt sich pro Physikschritt gleich weit. Zeig mir, wann das Spiel ihre Position ändert und wann die Kamera sie liest.

Vergleiche bei identischem Bewegungsablauf die feste mit der mitlaufenden Kamera. Der [Leitfaden](../UnityExpertAgent/skills/unity-expert/references/simulation.md) zeigt, wie du Physikschritte mit der Bildausgabe abgleichst.

</details>

<details>
<summary><strong>Warum spart ein Schadenspunkt einen ganzen Treffer?</strong></summary>

Gegen 100 Lebenspunkte brauchst du bei 24 Schaden fünf Treffer, bei 25 Schaden vier. Prüfe mit dem [Balancing-Rechner](../UnityExpertAgent/skills/unity-expert/references/balance.md), bei welchen Werten sich die Zahl der nötigen Treffer ändert.

</details>

Im Projekt findest du [500 Unity-Prüfpunkte](../UnityExpertAgent/skills/unity-expert/references/CURRICULUM.md), [30 Designfälle](../UnityExpertAgent/skills/unity-expert/references/design-studio.md) und [Versuchsprotokolle](guide.md#reproduce-the-results). Die wichtigste Referenzversion ist Unity 6.3 LTS.

## Austausch und Updates

[Fragen stellen](https://github.com/Fitznt/unity-expert-codex/discussions/categories/q-a) · [Ideen vorschlagen](https://github.com/Fitznt/unity-expert-codex/discussions/categories/ideas) · [Eigene Beispiele zeigen](https://github.com/Fitznt/unity-expert-codex/discussions/categories/show-and-tell)

Schreib auf Deutsch oder Englisch. Auf der [Roadmap](ROADMAP.de.md) findest du die nächsten Schritte. Wähle **Watch → Custom → Releases** auf der [Projektseite](https://github.com/Fitznt/unity-expert-codex), um neue Versionen mitzubekommen.

[Beschreibe einen reproduzierbaren Unity-Fehler](https://github.com/Fitznt/unity-expert-codex/issues/new?template=unity-case.yml) mit Unity-Version, Erwartung und tatsächlichem Ergebnis. Lass private Inhalte weg.

---

**Unity Expert for Codex by [Fitznt](https://github.com/Fitznt/unity-expert-codex)** · Auch für kommerzielle Spiele kostenlos. Für die Weitergabe gelten die [Lizenzbedingungen](../LICENSE).
