# Multiplayer state, ownership and timing

These examples assume server-authoritative Netcode for GameObjects (NGO) 2.7. Check the installed package and topology. Distributed authority and Netcode for Entities have different ownership, prediction and replication contracts. A project with Multiplayer Center alone still needs a networking implementation.

## Why a late joiner sees a closed door

Trace a join from network connection through scene synchronization, object visibility, initial state and presentation. Observe a host and a separate client. On a host the client and server share a process and the local execution path can hide timing errors.

1. Reproduce with the door already open before a second client joins. On each peer record network object ID, current owner, spawn/despawn and the first visible state. If there is no corresponding object, inspect scene synchronization, prefab registration, visibility and spawn authority. Local instance IDs cannot identify peers' corresponding objects.
2. Represent the persistent fact with a replicated value. A client requests interaction through an RPC. On the authority, derive the sender from the actual message, validate proximity, access, object state and the action sequence. Decide whether repeated requests mean “open” or “toggle”. A replayed toggle reverses the intended state.
3. In the network spawn callback, bind change notifications and also apply the synchronized value immediately. A client that joined later has missed earlier one-shot events. Separate pose application from an opening sound or achievement. On network despawn remove the subscription, clear pool-local state and cancel work tied to this incarnation.
4. Test initial closed, initial open, open during join, two simultaneous requests, a rejected request, a recycled object, a remote reconnect and late scene loading. The final pose must match authority. Count one sound for each locally witnessed opening and zero for initial reconstruction.

[NetworkVariable synchronization](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/basics/networkvariable.html) · [RPC targets and permissions](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/advanced-topics/message-system/rpc.html)

## A remote avatar rubber-bands

Capture input sequence, local simulation tick, server tick, last acknowledged input, authoritative pose, displayed pose, interpolation age and corrections. Compare these on the same actor. Determine who writes its Transform during simulation, animation and presentation. Root motion, a non-authoritative Rigidbody and network smoothing can each overwrite a valid pose.

| Trace | Hypothesis and experiment |
| --- | --- |
| Server position jumps | Replay the same commands on the server without a camera. Check tick integration, multiple input consumption, teleport logic and collision correction. |
| Server samples are smooth but remote playback freezes then catches up | Plot arrival gaps and buffer occupancy. Apply controlled latency and jitter separately. Compare the interpolation delay, packet cadence and the maximum gap the buffer covers. |
| Local owner snaps back after collisions | Match predicted state to the server's acknowledgement at the same tick. Restore that state and replay only pending inputs if the architecture supports prediction. Deduplicate effects during replay. |
| Bandwidth spikes with crowds | Count relevant objects per peer, changed properties per tick, encoded bytes, overhead and retransmissions. Reduce one source at a time and verify motion quality at the original network conditions. |

Interpolation trades display latency for stable playback. Extrapolation needs a bounded horizon and a stop rule after discontinuities. For lag-compensated hits, decide which historical poses and map state the authority can reconstruct, bound the allowed rewind interval and reject future or expired requests. A server tick and a physics step can occur at different frequencies. Record their relationship before changing either one. [Network clocks and ticks](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.7/manual/advanced-topics/networktime-ticks.html)

## Connection succeeds, gameplay fails

Draw the sequence of authenticated identity, session selection, allocation, transport connection, game approval, scene readiness and spawn. A player can hold session membership before the scene is ready. Track a generation for each join attempt and release resources from abandoned attempts. Give each resource one owner when using the Multiplayer Services SDK, which can coordinate Lobby, Relay and Netcode. Verify whether an older integration also starts a transport or registers callbacks.

Simulate a timeout at each boundary, including interruption while changing scenes. Reconnect with the intended player identity, invalidate the old connection, reconcile its avatar and restore the authoritative snapshot. Verify a separate server process can run the same logic with no local player, camera or input. Record the player's last completed boundary and the matching server reason on a failed join. [Multiplayer Services sessions](https://docs.unity.com/en-us/mps-sdk/sessions)
