# Audio and localized content

Use the Unity 6000.3 Audio APIs and Localization 1.5 examples with their matching package versions. Test timing on the intended device and output route.

## A music transition drifts or clicks

Record source clip, channels, sample frames, frequency, pitch, scheduled start, actual mixer configuration and the next seam. With playback at its original sample rate and pitch 1, duration in seconds is `clip.samples / (double)clip.frequency`. The sample count already describes frames across channels. A clip with 96,000 sample frames at 48 kHz occupies two seconds whether mono or stereo.

Start from an absolute DSP timestamp sufficiently ahead of playback for the chosen IO route. Queue the next segment against the previous target end, rather than recalculating it from the frame when the scheduler wakes. Alternate two AudioSources so preparing the next segment cannot replace the playing one. Record missed scheduling deadlines. A fixed frame delay cannot ensure disk or decoder readiness. Handle pause, app suspension, device changes and late completion explicitly. Measure output latency separately from the DSP timeline.

If the seam is on time but clicks, inspect both waveform endpoints, compression padding and sample-rate conversion. Compare with a known continuous PCM source split at an exact sample. If a click persists at the same sample position, inspect edit boundaries. If it varies with streaming pressure, inspect decode load, buffer underruns and remaining scheduling lead. [PlayScheduled](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioSource.PlayScheduled.html) · [Clip import settings](https://docs.unity3d.com/6000.3/Documentation/Manual/class-AudioClip.html)

## Missing sounds and memory

| Symptom | Isolate the cause |
| --- | --- |
| Sound disappears after changing scene | Check the active listener, source enable state and lifetime, output group, mute state and snapshot gains. Test an unspatialized source routed to the same group. |
| Only distant sounds disappear | Hold listener orientation fixed and plot attenuation versus source distance. Check curves, spatial blend, mixer routing and the spatializer on the device. |
| Shots vanish in crowds | Count concurrent voices and inspect priorities, audibility and virtualization. Test the same sequence with a per-emitter cap and one reserved feedback path. |
| Initial playback stalls | Check load state and background loading. Compare preload against memory at the start of the actual level. Test first play and repeated play separately. |
| Memory spikes with clips | Estimate decoded samples × channels × bytes per sample for the actual format. Compare decompressed playback with compressed-in-memory decoder CPU and streaming buffer/IO costs. Inspect the platform import override. |

Keep user volume separate from temporary mixer transitions so a snapshot cannot accidentally reset the preference. Test silence, resume, a snapshot change during pause and a scene transition while a one-shot plays. [Audio Profiler](https://docs.unity3d.com/6000.3/Documentation/Manual/ProfilerAudio.html)

## A locale change updates text but leaves the wrong voice

Treat current locale, table, entry and binding generation as the identity of a request. Apply a completion only while all four match. When a list row is recycled or disabled, release owned requests and detach change listeners. A locale change can arrive while a first load is still in flight. Preload frequently used tables where cold access matters and measure startup cost.

Store a complete sentence with named parameters. Use locale-aware plural rules and number formatting. For a quantity, exercise zero, one, two, many and fractions, with a locale whose plural categories differ from the source language. When a value changes in place, trigger a refresh through the package's binding model. Check Smart String settings and the argument type before debugging translation content.

Run a rapid A → B → A switch with intentionally delayed voice and font loads. Verify final language, fallback, missing glyphs, shaping, bidi ordering, line wrapping, input focus, spoken text and narration language. Test a missing table entry separately from a missing font glyph. The first is a content lookup problem and the second is text rendering. [Localization scripting](https://docs.unity3d.com/Packages/com.unity.localization@1.5/manual/Scripting.html) · [Smart Strings](https://docs.unity3d.com/Packages/com.unity.localization@1.5/manual/Smart/SmartStrings.html)
