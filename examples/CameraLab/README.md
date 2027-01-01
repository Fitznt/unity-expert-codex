# Camera Lab

[Unity Expert for Codex by Fitznt](https://github.com/Fitznt/unity-expert-codex) · [Deutsch](#deutsch) · [Download ZIP](https://github.com/Fitznt/unity-expert-codex/raw/refs/heads/main/examples/CameraLab.zip) · [Reference CSV](https://github.com/Fitznt/unity-expert-codex/blob/main/docs/media/camera-samples.csv)

**One road, two cameras, one setting to change.** Follow the white roadside posts. Can you tell when the physics simulation advances?

![Unity Game view at frame 143. The truck on the left advances 60 cm. Its counterpart on the right advances 20 cm.](preview.png)

## Run the experiment

1. Extract the ZIP. In Unity Hub, add the **CameraLab** folder containing `Assets`, `Packages` and `ProjectSettings`. Open it with **Unity 6.3 (6000.3.26f1)**. The project uses the built-in renderer and runs without Codex.
2. Open **Assets/CameraLab.unity**, press **Play** and switch to the **Game** tab. The scene creates the trucks, road and cameras when you press Play. A 16:9 Game view works best.
3. Wait for 451 samples. The replay starts at one-third speed. Drag the yellow timeline near frame **140**, then use **+1** three times. In the reference run, A travels **0, 0, 60 cm** while B travels **20, 20, 20 cm**. The bars show the last 30 distances, newest on the right. The first jump can shift by a frame depending on the starting physics tick.
4. Choose **1/3x** to switch to full speed, or **Export CSV** to save this run. Restart Play Mode to record a new run.

**Try removing the fix.** Stop Play Mode. Select **B - Solution** in the Hierarchy and set **Rigidbody → Interpolate** to **None**. Press Play again. Both sides should now jump together. Stop and restore **Interpolate** on B. Leave **A - Baseline** on **None**.

[FollowTest.cs](Assets/FollowTest.cs) moves both kinematic bodies at 12 m/s with `MovePosition` in `FixedUpdate`. It sets physics to 20 Hz and captures 60 simulated frames per second for this experiment. [Scenery.cs](Assets/Scenery.cs) places the cameras at identical offsets using the displayed Transform positions sampled in `LateUpdate`. Interpolation smooths the motion at the cost of one physics step of latency, **50 ms** here. The sample rate describes simulated time. It does not measure your GPU.

### Ask Codex

To try the optional skill, follow the [Quickstart](https://github.com/Fitznt/unity-expert-codex#quickstart) in the extracted CameraLab folder and open a new Codex chat there.

```text
$unity-expert Inspect Assets/CameraLab.unity and Assets/FollowTest.cs.
Why do the roadside posts jump in A but move smoothly in B?
Show the one Inspector setting I can change to reproduce the fix.
Predict the next three frame distances and the latency cost.
Keep the physics rate unchanged and leave the files untouched.
```

## Deutsch

1. Entpacke die ZIP. Füge in Unity Hub den Ordner **CameraLab** mit `Assets`, `Packages` und `ProjectSettings` hinzu. Öffne ihn mit **Unity 6.3 (6000.3.26f1)**. Du brauchst dafür nur Unity.
2. Öffne **Assets/CameraLab.unity** und drücke **Play**. Erst beim Start entstehen die Strecke, beide Wagen und die Kameras. Wechsle zur **Game**-Ansicht, am besten in 16:9.
3. Nach 451 Messpunkten startet die Zeitlupe. Ziehe die gelbe Leiste bis etwa Bild **140**. Gehe mit **+1** drei Bilder weiter und beobachte die weißen Leitpfosten. In der Referenz fährt A **0, 0, 60 cm** und B **20, 20, 20 cm**. Je nach Startzeitpunkt kann der erste Sprung leicht versetzt sein. Der neueste der 30 Balken steht rechts.
4. Mit **1/3x** wechselst du zur normalen Geschwindigkeit. **Export CSV** speichert deine Messwerte. Beim nächsten Start misst Unity erneut.

**Teste die Ursache selbst.** Beende den Play Mode. Wähle **B - Solution** in der Hierarchie und stelle im Rigidbody **Interpolate** auf **None**. Starte die Szene erneut. Jetzt sollten beide Seiten gleichzeitig springen. Stoppe die Szene und stelle B wieder auf **Interpolate**. **A - Baseline** bleibt auf **None**.

Beide Wagen fahren mit 12 m/s. [FollowTest.cs](Assets/FollowTest.cs) bewegt sie in `FixedUpdate` alle 50 ms um 60 cm. `LateUpdate` liest die angezeigten Positionen 60-mal pro simulierter Sekunde aus. B verteilt die Strecke auf drei Bilder und folgt der Bewegung dadurch einen Physikschritt später. Beide Kameras nutzen denselben Abstand. Die 60 Messungen pro Sekunde beziehen sich auf die simulierte Zeit.

### Mit Codex ausprobieren

Optional kannst du den Skill nach der [deutschen Anleitung](https://github.com/Fitznt/unity-expert-codex/blob/main/docs/README.de.md#quickstart) im entpackten CameraLab-Ordner installieren. Starte dort einen neuen Codex-Chat.

```text
$unity-expert Prüfe Assets/CameraLab.unity und Assets/FollowTest.cs.
Warum springen die Leitpfosten bei A, während sie bei B gleichmäßig vorbeiziehen?
Zeig mir die eine Einstellung im Inspector, mit der ich das beheben kann.
Wie weit fährt jeder Wagen in den nächsten drei Bildern und welche Verzögerung entsteht?
Lass die Physikrate und die Dateien unverändert.
```

## Verify a recording

With A set to None and B to Interpolate, export `camera.csv` to the project root. Run the optional check there with Python 3.8 or newer. It uses only the standard library.

```sh
python check_samples.py camera.csv
```

The check expects 451 samples spanning 7.5 simulated seconds. Across 450 intervals, A holds 300 times and jumps 60 cm 150 times. B advances 20 cm in all 450 intervals. The CSV stores distances in metres. The first 48 warm-up frames are excluded.

<details>
<summary>Run the same scene from PowerShell without opening the Editor window</summary>

Close the project first. Run these commands from the CameraLab folder, adjusting the path to your Unity installation. The batch check also verifies both camera offsets, single-frame seeking and playback. It saves the CSV in the project's generated `Library` folder and closes its own Editor process.

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.26f1\Editor\Unity.exe'
& $unity -batchmode -projectPath "$PWD" -executeMethod CameraLabCheck.Run -logFile "$PWD/CameraLab.log" | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'See CameraLab.log for details.' }
python check_samples.py Library/camera.csv
```

</details>

[License](https://github.com/Fitznt/unity-expert-codex/blob/main/LICENSE) · The ZIP includes a copy of the license.
