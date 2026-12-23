# Running a design review

Use the smallest part of this guide that changes the recommendation. A quick question about a menu can end with one proposed interaction and its main risk. A request to diagnose a whole game may need several linked decisions. Keep theory in service of the player's next action.

## Start with the experience

The [MDA paper by Hunicke, LeBlanc and Zubek](https://users.cs.northwestern.edu/~hunicke/pubs/MDA.pdf) connects authored rules, behavior that emerges in play and the experience a player has. Work in both directions. Start with a desired feeling, predict a visible behavior and identify a rule that could produce it. Then run the rule forward through an impatient player, a cautious player and a returning expert. Look for an unexpected incentive.

Consider a quiet wildlife game. The intended feeling is curiosity mixed with responsibility. The player notices a bird changing its call, stops approaching and chooses a new vantage point. A proposed rule gives a clearer sketch for waiting out of sight than for getting closer. A likely exploit is standing still at spawn. Require evidence of observing the habitat before patience can pay off. A high count of motionless seconds cannot establish curiosity. Ask what the player was waiting to see.

For a new pitch, write one playable minute before planning the world. Identify the first action, first surprising response, first sacrifice, first chance to recover and first reason to repeat. If the second minute only raises a number, test whether the original action remains interesting without the reward. Decide which experience to protect when accessibility, budget and visual ambition compete.

## Diagnose the decision

Reconstruct what the player could reasonably know **before** the outcome. Include the current camera view, legal actions, reversible actions, time pressure and what cannot yet be known. Separate what the player tried from what the software accepted. Use a short recording or a trace when available. Choose the most consequential uncertainty to resolve.

| Observed behavior | Competing explanations | Smallest useful test |
| --- | --- | --- |
| Everyone hoards the strongest potion | Players expect a future boss, or they cannot tell if a charge replenishes | Keep encounter and stock fixed. Preview the next refill on one route. Ask when the player next expects a charge. |
| New players mash dodge on the first boss | They cannot read the target, or recovery denies the second press | Pause before the attack to test prediction. Log eligibility and rejected inputs on a separate uninterrupted run. |
| Nobody drafts a strong late card | It looks weak, or it enters the discard pile too late to be drawn | Record turns left and first possible draw before discussing damage. Move only the destination pile in a test. |
| A cozy town feels like a checklist | The schedule is tight, or every interaction has one obvious answer | Freeze the clock for a day in a test build. If the order stays mechanical, add a meaningful choice between two uses of one visit. |
| A mystery stalls until a hint reveals everything | A clue was unseen, or two observed facts never became connected | Ask for the last confident fact. Offer a location cue or a relationship cue separately. Test the same inference on fresh material. |
| A partner stays silent | They have no useful information, or no way to signal it | Give them a private clue, then try a nonverbal acknowledgement in a separate run. Look at decisions initiated by each role. |

Avoid changing the reward, camera and difficulty together. If players already predict the right outcome, better prompts may do nothing. If the observation comes only from a producer or a bug report, offer a hypothesis and a test. Never invent player quotes, sessions or data.

## Use two examples to make a decision

Choose one example for the immediate problem and one that would solve a different cause. For each, locate one supported fact, identify the part that could transfer and name a dependency that might not survive the move. Relevant dependencies include camera distance, the precision of available input, how much failure costs, the presence of a partner, the amount of authored content and existing color roles. Prefer the simpler fit when both solve the same issue.

### Two people sharing a mountain

The lead player in a quiet co-op survey game spends half the climb waiting. First locate the stall. If the leader is waiting for traversal, [PEAK](https://store.steampowered.com/app/3527290/PEAK/) offers a useful precedent for leaving climbing aids. If the leader already has a required sample and waits at a locked station, [Overcooked! 2](https://store.steampowered.com/app/728880/Overcooked_2/) offers a different idea through ingredient throws. A faster handoff does little for a difficult climb.

For a traversal problem, let the lead surveyor adjust a reflector at the summit. It reveals a sheltered approach below. The follower still decides between that path and a quicker exposed crossing. Use one persistent route flag per checkpoint, a distinct silhouette for the sheltered path and a solo fallback when the leader disconnects. Skip a new throwing system. Start with two ramps, a switch and the existing interaction input.

Measure idle time per role between finishing an action and having a useful next action. Compare the longer wait in each pair and ask the follower which route they chose and why. Abandon the reflector if it shortens waiting only by making the follower follow orders. A faster team is compatible with a worse individual experience.

### A fluorescent menu in a quiet game

Translate an influence into a visual rule. In a [Persona 5 team interview](https://personacentral.com/persona-5-interview-ui-design-sound-music/) the designers discuss the relation between theme color, legibility and elements that react to input. For a charcoal-and-copper workshop, if copper already means heat, preserve that meaning. Keep text on charcoal, put a pale notched tab beside the focused row and show the equipped tool with a stamped word. During preview change only the comparison number. Reduced motion can use the same positions throughout.

Read a real screenshot at the intended size. Test the cue on both the darkest and brightest frames with the longest translation. Check focus after sorting and cancellation. The [Xbox accessibility guideline on additional channels](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103) is useful when an essential cue relies on a single sense. A second cue must arrive while the player can still act.

### A weapon upgrade with no visible effect

With fixed integer damage, a 100-health target takes five hits at 20, 22 or 24 damage. At 25 it takes four. For impacts 0.4 seconds apart, the latter saves one interval. A perk that triggers on every fifth hit may disappear entirely on that enemy. Check both the survival time and the lost interaction before calling the upgrade better. Compare several common enemy health values and a boss with different phases. Use the [balance calculator](balance.md) for the constant-damage part only.

## Look across time scales

| Time scale | Decision to preserve | Evidence to collect |
| --- | --- | --- |
| One action | Can I tell what happened and whether I can act again? | Input received, eligibility, execution, visible result and first legal follow-up on one clock |
| One encounter | What changed my plan? | Target changes, tools available, warning understood, resources spent and recovery opportunities |
| One session | What can I finish and where can I stop? | Time to a meaningful choice, last reversible point, explicit save acknowledgement and time to resume |
| Across sessions | What did I learn or unlock that changes the next attempt? | New route or action used, dormant rewards, repeated busywork, lost context and reasons players choose to return |

Follow a proposed change one step beyond its immediate benefit. A stronger early tool can erase a learning encounter. A speed boost can shrink exposure to a landmark. A permanent shortcut can empty the market it bypasses. A hint that raises completion today can reduce independent inference tomorrow. Reserve one check for the experience that must survive the change.

## Scope the Unity prototype

Reuse the existing interaction, input stack and save boundary. Describe the minimum state and who can change it. Decide which state is tentative, which is committed and what survives a scene change, a retry, a reconnect and a reload. Start with paper, an existing scene variant or a graybox when it answers the question. Identify what art, animation, audio and network work can wait. If the user asked for a review, keep this as a proposal.

A prototype of inventory comparison might need just four item records, one list, a preview and a cancel action. Write down what happens when the focused item is removed, a filter empties the list, or the device changes while a button is held. A successful automated check can establish that cancellation left inventory unchanged. Only a player test can tell whether cancellation felt predictable.

## Make the playtest decisive

[Valve's design process presentation](https://cdn.akamai.steamstatic.com/apps/valve/2006/GDC2006_HL2DesignProcess.pdf) treats tests as a way to evaluate a design and emphasizes neutral questions. [The Level Design Book](https://book.leveldesignbook.com/process/blockout/playtesting) gives practical guidance for observing a blockout.

1. State the rival explanations and the decision the test will change. Pick an existing baseline and one variant. Keep device, build, seed, starting equipment and task comparable. Set acceptance and stop conditions before seeing the results.
2. Recruit for the relevant experience and access needs. For a first discovery, use fresh players per variant or equivalent unseen spaces. For repeatable actions, vary order between participants. Track pairs as pairs when testing co-op.
3. Give a goal without naming the intended solution. Observe the first attempt without coaching. After the decision ask “What did you expect there?” and “What told you that?” Keep observed behavior separate from interpretation.
4. Define the numerator, denominator and unit. Report wrong commits per opportunity, not just wrong commits per minute. Include abandonments and timeouts. Separate inability to act from a deliberate refusal. Count unique participants as well as attempts.
5. Review the primary outcome alongside one guardrail. Note raw counts, missing data and reversals by role or device. A handful of sessions can reveal a failure worth fixing. Avoid claiming population-wide effects from a small convenience sample.

For a concrete example, suppose a baseline shows 3 accidental confirmations in 12 opportunities and a variant shows 1 in 6. The variant also has 6 abandoned comparisons before confirmation. Those fractions alone cannot justify shipping. Review why users left and repeat with comparable exposure. These are illustrative numbers.

When making a recommendation, give the player-facing change first, the strongest evidence for it, the one cost that matters and the observation that would reverse your decision. A user who asked for a single idea rarely needs the full design review.
