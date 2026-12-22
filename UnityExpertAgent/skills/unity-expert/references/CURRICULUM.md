# Themenregister für den Unity Expert Agent

Dieses Register beschreibt 500 Lernziele für die Referenzversion Unity 6.3 LTS. Die Nummer bleibt beim Überarbeiten erhalten. Das Skript `python scripts/topic.py 352` zeigt aus dem Skill-Ordner die zugehörige Entscheidung und den vorgeschlagenen Versuch. Die Suche versteht auch Begriffe aus den deutschen Titeln. Die drei Tabellen enthalten die Prüfideen zu den Themen [1 bis 160](checks-001-160.md), [161 bis 320](checks-161-320.md) und [321 bis 500](checks-321-500.md).

## Nachweise und Versionspflege

Alle Einträge beginnen als **geplant**. Ein Fachmodul kann eine einzelne Aussage mit einer Themen-ID verbinden und dafür den erreichten Stand dokumentieren. **Recherchiert** erfordert eine konkrete Fundstelle im versionsgebundenen Manual, in der Script Reference oder der Dokumentation des betreffenden Pakets. **Implementiert** erhält einen Link auf das Beispiel. **Praktisch geprüft** erhält einen reproduzierbaren Versuch mit erwartetem und beobachtetem Ergebnis. Performance-Befunde enthalten zusätzlich Zielhardware, Build-Konfiguration, Messverfahren und Streuung. Ein Prüfbericht für eine einzelne Eigenschaft gilt genau für diese Eigenschaft.

Bei jeder untersuchten Version Editor-Patch, aufgelöste Paketversionen und Zielplattform aus dem Projekt übernehmen. Für neue Releases die Inhaltsverzeichnisse von Manual, öffentlicher API und Paketdokumentation mit den bestehenden IDs abgleichen. Ergänzungen als neue IDs oder Unterthemen erfassen, entfernte Schnittstellen mit ihrer letzten belegten Version kennzeichnen und betroffene Versuche erneut ausführen. Die Liste bildet den vereinbarten Startumfang ab. [Unity 6.3 Manual](https://docs.unity.com/en-us/engine/6000.3/manual) · [Unity 6.3 Script Reference](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/index.html) · [Editor-Archiv](https://unity.com/releases/editor/archive)

## 1–20 · Editor, Projekte und Versionen

1. Unity Hub und Editor-Installation
2. Editor-Versionen und Release-Zweige
3. Projektvorlagen
4. Projektverzeichnis und Dateistruktur
5. Project Settings
6. Editor Preferences
7. Hierarchy und GameObject-Auswahl
8. Inspector und Debug Inspector
9. Project Browser und Asset-Suche
10. Scene View und Navigationswerkzeuge
11. Game View und Auflösungen
12. Console, Stacktraces und Logdateien
13. Shortcuts und Werkzeugkonfiguration
14. Overlays und Editor-Layouts
15. Play Mode und Pause
16. Domain Reload und Scene Reload
17. Projekt-Upgrades
18. API-Updater und veraltete APIs
19. Package Manager und Paketauflösung
20. Projektanalyse vor Änderungen

## 21–40 · GameObjects, Komponenten und Lebenszyklus

21. GameObject-Erzeugung
22. Komponenten hinzufügen und finden
23. Komponentenabhängigkeiten
24. Aktivierungszustände
25. Transform-Hierarchien
26. Lokale und globale Transformationen
27. Parenting und Reparenting
28. Skalierung und nicht uniforme Skalierung
29. Tags
30. Layers und LayerMasks
31. Statische GameObject-Einstellungen
32. Awake und OnEnable
33. Start und Initialisierungsreihenfolge
34. Update, LateUpdate und FixedUpdate
35. OnDisable und OnDestroy
36. Script Execution Order
37. Instantiate und Destroy
38. UnityEngine.Object und Null-Semantik
39. DontDestroyOnLoad
40. Editor-Ausführung und OnValidate

## 41–60 · C#, Laufzeit und asynchrone Arbeit

41. Unterstützte C#-Sprachfunktionen
42. Managed Runtime und Unity-Profil
43. Assembly Definitions
44. Assembly References und Abhängigkeiten
45. Bedingte Kompilierung
46. Felder, Properties und Serialisierung
47. Delegates und Events
48. UnityEvents
49. Generics und AOT-Anforderungen
50. Reflection und Code Stripping
51. Exceptions und Fehlerbehandlung
52. Coroutines
53. Yield-Anweisungen
54. Async und Await
55. Unity Awaitable
56. Cancellation und Objektlebensdauer
57. Hauptthread und Thread-Sicherheit
58. Hintergrundarbeit und Ergebnistransfer
59. PlayerLoop
60. Zeitmessung, TimeScale und Zeitquellen

## 61–80 · Mathematik und räumliche Berechnungen

61. Vector2, Vector3 und Vector4
62. Normalisierung und Distanz
63. Skalarprodukt
64. Kreuzprodukt
65. Winkelberechnungen
66. Quaternionen
67. Euler-Winkel und Rotationsreihenfolge
68. LookRotation und FromToRotation
69. Quaternion-Interpolation
70. Matrizen und Transformationsketten
71. Punkt-, Richtungs- und Normalentransformation
72. World-, Local-, View- und Screen-Space
73. Perspektivische und orthografische Projektion
74. Rays und Planes
75. Bounds und Bounding Volumes
76. Lineare und geglättete Interpolation
77. Numerische Stabilität und Toleranzen
78. Zufall, Seeds und reproduzierbare Abläufe
79. Kurven und Splines
80. Große Welten und Floating Origin

## 81–100 · Szenen, Prefabs und Daten

81. Szenenerstellung und Speicherung
82. Szenen synchron laden
83. Szenen asynchron laden
84. Additives Szenenladen
85. Aktive Szene und Objektzuordnung
86. Szenen entladen und Ressourcen freigeben
87. Szenenübergreifende Referenzen
88. Bootstrap-Szenen
89. Prefab Assets und Instanzen
90. Prefab Overrides
91. Prefab Variants
92. Verschachtelte Prefabs
93. Prefab Mode
94. Prefabs zur Laufzeit erzeugen
95. ScriptableObjects
96. Unity-Serialisierungsregeln
97. SerializeReference und polymorphe Daten
98. Serialisierungs-Callbacks
99. GUIDs, FileIDs und Meta-Dateien
100. Datenmigration und Referenzerhalt

## 101–120 · Assets und Content-Verwaltung

101. Asset-Import-Pipeline
102. AssetDatabase
103. AssetPostprocessor
104. ScriptedImporter
105. Texturimport
106. Modellimport und Achsenkonventionen
107. Mesh-Import und Kompression
108. Rig- und Animationsimport
109. Audioimport
110. Materialimport
111. Plattformabhängige Import-Einstellungen
112. Resources
113. StreamingAssets
114. PersistentDataPath
115. AssetBundles
116. Addressables-Gruppen und Adressen
117. Addressables-Handles und Referenzzählung
118. Addressables-Kataloge und Content Updates
119. Remote Content und Caching
120. Content-Abhängigkeiten und Build-Größe

## 121–140 · Physik in 3D

121. Physiksimulation und Zeitschritte
122. Rigidbody
123. Kinematische Körper
124. Masse und Schwerpunkt
125. Trägheitstensor
126. Kräfte und Drehmomente
127. Geschwindigkeit und Dämpfung
128. Rigidbody-Bewegung und Teleportation
129. Primitive Collider
130. MeshCollider und konvexe Geometrie
131. Compound Collider
132. Trigger und Kollisionsereignisse
133. Kollisionsmatrix
134. Physics Materials
135. Continuous Collision Detection
136. Rigidbody-Interpolation
137. Sleeping und Solver-Einstellungen
138. Joints und Constraints
139. Articulation Bodies
140. CharacterController

## 141–160 · Physikabfragen und Bewegung

141. Raycasts
142. Sphere-, Capsule- und Boxcasts
143. Overlap-Abfragen
144. Check-Abfragen
145. Mehrfachtreffer und Trefferreihenfolge
146. Allokationsarme Physikabfragen
147. Layer- und Triggerfilter
148. Startpunkte innerhalb von Collidern
149. ClosestPoint und ComputePenetration
150. Transform-Synchronisierung mit Physik
151. Manuelle Physiksimulation
152. Lokale PhysicsScenes
153. Batched Raycasts und Jobs
154. Ground Detection
155. Steigungen und Stufen
156. Bewegliche Plattformen
157. Rigidbody-Charaktersteuerung
158. Projektilbewegung und Ballistik
159. Fahrzeuge und WheelCollider
160. Ragdolls und Physikstabilität

## 161–180 · 2D-Systeme

161. Sprite-Import und Pixels Per Unit
162. Sprite Editor und Slicing
163. SpriteRenderer
164. Sprite Atlases
165. Sorting Layers und Sorting Groups
166. Pixel Perfect Camera
167. 9-Slicing
168. Grid und Tilemap
169. Rule Tiles
170. Isometrische und hexagonale Tilemaps
171. Tilemap Collider
172. CompositeCollider2D
173. Rigidbody2D
174. Collider2D und PhysicsMaterial2D
175. 2D-Kollisionen und Trigger
176. 2D-Physikabfragen
177. 2D-Joints und Effectors
178. 2D Animation und Sprite Skin
179. Sprite Shape
180. 2D-Lichter und Schatten

## 181–200 · Rendering-Grundlagen

181. Render-Pipeline-Auswahl
182. Built-in Render Pipeline
183. Scriptable Render Pipeline
184. Kamerakonfiguration
185. Camera Stacking
186. Culling Masks
187. Frustum Culling
188. Occlusion Culling
189. Render Queues und Sortierung
190. Depth Buffer und Depth Testing
191. Stencil Buffer
192. Blending und Transparenz
193. Linearer und Gamma-Farbraum
194. HDR-Farben und Tonemapping
195. RenderTextures
196. Graphics Formats
197. Multisampling und Antialiasing
198. Dynamic Resolution und Upscaling
199. LODGroups und LOD-Übergänge
200. Grafik-APIs und Plattformunterschiede

## 201–220 · URP und HDRP

201. URP Assets und Renderer-Konfiguration
202. URP Forward Rendering
203. URP Forward+ Rendering
204. URP Deferred Rendering
205. URP Renderer Features
206. ScriptableRenderPass
207. Render Graph und Ressourcenlebensdauer
208. Fullscreen-Passes
209. Depth- und Opaque-Textures
210. Decals
211. Rendering Layers
212. URP Quality-Tuning
213. HDRP Assets und Frame Settings
214. HDRP Lighting und Exposure
215. HDRP-Materialmodelle
216. HDRP Custom Passes
217. HDRP Volumetrics
218. HDRP-Wasser
219. Raytracing und Pathtracing
220. Pipeline-Migration und Shader-Kompatibilität

## 221–240 · Shader, Materialien und GPU-Arbeit

221. Materialien und Shader-Zuordnung
222. Materialinstanzen und Shared Materials
223. MaterialPropertyBlock
224. Shader Graph
225. Shader-Graph-Subgraphs
226. Shader-Graph-Custom-Functions
227. HLSL-Grundlagen
228. Vertex- und Fragmentshader
229. Shader-Passes und Tags
230. Shader Keywords und Varianten
231. Shader Variant Stripping
232. Shader Warmup
233. Textursampling und Sampler
234. UV-Koordinaten und Tiling
235. Normal Maps und Tangent Space
236. PBR und BRDF-Grundlagen
237. GPU Instancing
238. Compute Shader
239. GraphicsBuffer und ComputeBuffer
240. Async GPU Readback und GPU-Synchronisierung

## 241–260 · Licht und visuelle Effekte

241. Directional, Point, Spot und Area Lights
242. Realtime-, Mixed- und Baked-Lighting
243. Lightmapping
244. Lightmap-UVs
245. Progressive Lightmapper
246. Light Probes
247. Adaptive Probe Volumes
248. Reflection Probes
249. Shadow Maps und Cascades
250. Shadow Bias und Schattenartefakte
251. Ambient Lighting und Sky
252. Fog und volumetrische Beleuchtung
253. Post-Processing Volumes
254. Bloom und Color Grading
255. Depth of Field und Motion Blur
256. Screen-Space-Effekte
257. Particle System
258. Particle-Kollisionen, Trails und Sub-Emitter
259. Visual Effect Graph
260. VFX-Budgets, Culling und Overdraw

## 261–280 · Animation und Cinematics

261. AnimationClips und Kurven
262. Animator Controllers
263. Animator States und Transitions
264. Animator Parameters
265. Blend Trees
266. Animator Layers und Avatar Masks
267. Humanoid Avatars und Retargeting
268. Generic Rigs
269. Root Motion
270. Animation Events
271. StateMachineBehaviour
272. Inverse Kinematics
273. Animation Rigging
274. Constraints und Rig-Reihenfolge
275. Playables API
276. Timeline
277. Timeline Signals und Bindings
278. Cinemachine-Kameras und Blends
279. Cinemachine Tracking, Impulse und Hindernisse
280. VideoPlayer und audiovisuelle Synchronisierung

## 281–300 · Benutzeroberflächen und Barrierefreiheit

281. UI-Systemauswahl
282. Canvas und Render Modes
283. RectTransform und Anchors
284. Canvas Scaler
285. Layout Groups und Content Size
286. EventSystem und UI-Raycasts
287. UI-Navigation und Fokus
288. TextMeshPro
289. Font Assets und Fallbacks
290. UI Toolkit Visual Tree
291. UXML
292. USS und Styling
293. Flexbox-Layout
294. UI Toolkit Events
295. UI Toolkit Data Binding
296. Virtualisierte Listen und TreeViews
297. Eigene UI-Elemente und Zeichnung
298. UI Toolkit in World Space nach Version
299. Safe Areas und anpassbare Oberflächen
300. Screenreader, Kontrast und zugängliche Bedienung

## 301–320 · Input, Audio und Lokalisierung

301. Input Actions und Action Maps
302. Bindings und Composite Bindings
303. Control Schemes und Gerätezuordnung
304. PlayerInput und lokaler Multiplayer
305. Interactions und Processors
306. Rebinding und Speicherung
307. Touch und EnhancedTouch
308. Maus, Gamepad und Haptik
309. Input Update Modes und UI-Integration
310. Legacy Input und Migration
311. AudioSource und AudioListener
312. Audio Mixer und Routing
313. Mixer Snapshots und Übergänge
314. Räumliches Audio und Spatializer
315. Audio-Prioritäten und Voice-Limits
316. DSP-Zeit und geplante Wiedergabe
317. Audio-Streaming, Dekompression und Speicher
318. Localization Tables und Locales
319. Smart Strings und Pluralisierung
320. Lokalisierte Assets, Fonts und Schreibrichtungen

## 321–340 · Gameplay-Architektur und KI

321. Zuständigkeiten und Komponentenentwurf
322. Datenorientierter Gameplay-Entwurf
323. Dependency Injection und Service-Verwaltung
324. Event-basierte Kommunikation
325. Zustandsautomaten und hierarchische Zustände
326. Behavior Trees
327. Utility AI
328. Wahrnehmung, Sicht und Gehör
329. NavMesh Baking und NavMeshSurface
330. NavMeshAgent
331. NavMeshLinks
332. Dynamische Hindernisse und Carving
333. Laufzeit-Navigation und Pfadaktualisierung
334. Steering und Crowd-Verhalten
335. Inventar-, Item- und Ausrüstungssysteme
336. Fähigkeiten, Cooldowns und Statuseffekte
337. Quests, Dialoge und Fortschritt
338. Speichersysteme und Datenmigration
339. Prozedurale Generierung und reproduzierbare Seeds
340. Modellinferenz mit versionsgerechten Unity-Paketen

## 341–360 · DOTS und ECS-Grundlagen

341. Datenorientierter Entwurf und Speicherlokalität
342. Entity Component System
343. Entities und Entity-Identität
344. Worlds und World-Lebensdauer
345. Unmanaged Components
346. Managed Components
347. Shared Components
348. Enableable Components
349. Dynamic Buffers
350. Tag Components
351. Chunk Components
352. Archetypes
353. Chunks und Speicherlayout
354. Chunk-Auslastung und Fragmentierung
355. Structural Changes
356. EntityManager
357. EntityQueries
358. Query-Filter und Change Filters
359. ISystem und SystemBase
360. Systemgruppen und Update-Reihenfolge

## 361–380 · DOTS in der Praxis

361. SystemAPI
362. ComponentLookup und BufferLookup
363. IJobEntity
364. IJobChunk
365. EntityCommandBuffer
366. Parallele Command-Buffer-Aufzeichnung
367. Playback und Synchronisationspunkte
368. Baking und Bakers
369. Baking-Abhängigkeiten
370. Baking Systems
371. SubScenes
372. Entity Scene Streaming
373. Entity Prefabs und Instanziierung
374. Blob Assets
375. Transform-Systeme in Entities
376. Entities Graphics
377. Unity Physics
378. Havok Physics für Unity
379. Netcode for Entities
380. GameObject-ECS-Integration und Migrationsentscheidungen

## 381–400 · Jobs, Burst und Native Collections

381. C# Job System
382. IJob
383. IJobParallelFor
384. Job-Abhängigkeiten und JobHandle
385. Scheduling und Batch-Größen
386. Complete und Main-Thread-Stalls
387. NativeArray
388. NativeList
389. Native HashMaps und HashSets
390. Native Queues und Streams
391. Allocator-Lebensdauer
392. Disposal und verzögerte Freigabe
393. Safety Checks und Race Conditions
394. ReadOnly-Zugriffe und paralleles Schreiben
395. Burst-Kompilierung
396. Burst-kompatibler Code
397. Unity.Mathematics und SIMD
398. Burst Inspector und Codeanalyse
399. Floating-Point-Modi und Determinismusgrenzen
400. False Sharing, Cache-Verhalten und Job-Granularität

## 401–420 · Performance und Diagnose

401. CPU- und GPU-Frame-Budgets
402. Unity Profiler
403. Timeline-Analyse
404. Profile Analyzer
405. Eigene ProfilerMarker
406. Development Builds und Geräteprofiling
407. Deep Profiling und Messverzerrung
408. Memory Profiler
409. Managed und Native Memory
410. Garbage Collection und inkrementelle GC
411. Allokationen, Boxing und Closures
412. Speicherlecks und gehaltene Referenzen
413. Object Pooling
414. Draw Calls und Batching
415. SRP Batcher
416. GPU Resident Drawer und versionsabhängige Voraussetzungen
417. Frame Debugger und GPU-Captures
418. Bandbreite, Overdraw und Fill Rate
419. Thermik, Energieverbrauch und Frame Pacing
420. Reproduzierbare Benchmarks und Performance-Regressionen

## 421–440 · Multiplayer und Online-Systeme

421. Client-Server-Architektur
422. Autorität und Ownership
423. Netcode for GameObjects
424. NetworkObject und Spawn-Lebenszyklus
425. RPCs und Zustandsreplikation
426. NetworkVariables
427. Netzwerksynchronisierte Transformationen
428. Ticks und Zeitabgleich
429. Interpolation und Extrapolation
430. Prediction und Reconciliation
431. Lag Compensation
432. Netzwerkszenen und Late Join
433. Disconnects und Wiederverbindung
434. Unity Transport
435. Relay und Verbindungsaufbau
436. Lobby, Sessions und Matchmaking
437. Authentifizierung und Spieleridentität
438. Dedicated Server Builds
439. Bandbreitenoptimierung und Netzwerksimulation
440. Eingabevalidierung und serverseitige Spielregeln

## 441–460 · Plattformen, Builds und Veröffentlichung

441. Build Profiles
442. Player Settings
443. Mono und IL2CPP
444. Managed Stripping und link.xml
445. AOT und native Plug-ins
446. Windows Builds
447. macOS Builds
448. Linux Builds
449. Android Builds und Gradle
450. Android-Lebenszyklus und Berechtigungen
451. iOS Builds und Xcode-Anbindung
452. iOS-Lebenszyklus und native Integration
453. Web Builds und Browsergrenzen
454. Web-Speicher, Threads und Kompression
455. Konsolenentwicklung anhand zugänglicher Dokumentation
456. Headless und Dedicated Server
457. Asset-Kompression und Distribution
458. Build-Fehler, Symbole und Crash-Diagnose
459. Continuous Integration und Build Automation
460. Patch-, Content- und Versionsstrategien

## 461–480 · XR, AR, Welten und Geometrie

461. XR Plug-in Management
462. OpenXR und Features
463. XR Origin und Tracking Spaces
464. XR Interaction Toolkit
465. Controller- und Handinteraktion
466. XR Locomotion und Komfort
467. Stereo Rendering und Single-Pass Instancing
468. Foveated Rendering und XR-Performance
469. AR Foundation Session-Lebenszyklus
470. AR Planes, Raycasts und Anchors
471. AR Image- und Object-Tracking
472. AR Occlusion, Meshing und Light Estimation
473. Terrain Heightmaps
474. Terrain Layers und Texturierung
475. Terrain Trees und Details
476. Terrain-Nachbarschaften und Streaming
477. Laufzeit-Mesh-Erzeugung
478. MeshData API, Indizes und Vertex-Layouts
479. Skinned Meshes und Blend Shapes
480. Splines, ProBuilder und prozedurale Weltwerkzeuge

## 481–500 · Editor-Werkzeuge, Tests und Dienste

481. Custom Inspectors
482. PropertyDrawer und DecoratorDrawer
483. EditorWindow
484. SerializedObject und SerializedProperty
485. Undo, Dirty State und Asset-Speicherung
486. Handles, Gizmos und Scene-Werkzeuge
487. Editor-Callbacks und Assembly Reload
488. Eigene Unity Packages und Samples
489. Unity Test Framework
490. Edit-Mode- und Play-Mode-Tests
491. Performance- und Grafiktests
492. Batchmode und automatisierte Prüfungen
493. Unity CLI und Editor-Anbindung des Agenten
494. Versionsverwaltung, YAML-Merges und große Assets
495. Cloud Save und Cloud Code
496. Remote Config und Economy
497. Leaderboards und zeitbasierte Events
498. Analytics und Einwilligungsintegration
499. In-App Purchases und Kaufvalidierung
500. Werbung, Mediation und SDK-Lebenszyklen
