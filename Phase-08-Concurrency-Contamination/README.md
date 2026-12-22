# Phase 08 — Concurrency & Cross-Client Contamination

**Parent Repository:** ⬅️ [Back to Main 16-Phase Series](../README.md)  
**TL;DR:** An async race condition (`CWE-362`) leading to cross-client secret exposure (`CWE-200`). When per-request data is stored in shared mutable memory (`static Dictionary`) across an `await` boundary, concurrent clients overwrite each other's state—producing both **Torn States** and **Full Overwrites** with zero server exceptions.

> **Disclaimer:** Educational security research lab bound strictly to `127.0.0.1:9007`. Do not deploy vulnerable patterns in production or test against systems you do not own.

---

## Overview

- **Category:** Concurrency Flaw / Race Condition / State Contamination
- **Pattern:** Shared Mutable State + `await` Yield → Torn State / Full Overwrite
- **Port:** `127.0.0.1:9007` (Loopback only)
- **Target Framework:** `.NET 9.0` (C#)

This phase demonstrates how concurrent `async`/`await` socket handlers silently bleed identity and secret payloads between clients when per-request values live in shared static memory.

**The server assumes:**
```text
Each HandleClientAsync() call owns its sessionData keys from write to read.
```

**The runtime reality:**
```text
static Dictionary is process-wide → await yields the thread → another socket overwrites the same keys.
```

---

## Environment Note

No `Task.Delay()`, `Task.Yield()`, or client-side timing offsets are used in the race path. The server performs real lightweight async work (`SHA256.HashData` via `Task.Run`), creating a natural **microsecond-scale race window**.

In real systems:
- Database / Redis / HTTP round-trips widen the window far beyond microseconds
- ThreadPool scheduling and CPU load vary hit rates (e.g., `2/5`, `3/5`, or `0/5`)
- Single-user QA and manual testing almost always miss it

---

## Running the Project

### Phase-08-POC
![Phase 08 POC](POC.png)

### Option A: .NET CLI
Open two terminals inside the `Phase08_ConcurrencyContamination` solution directory.

**Terminal 1 (Vulnerable Server):**
```bash
cd Phase08_ConcurrencyContamination
dotnet run
```

**Terminal 2 (Attacker Client Harness):**
```bash
cd Attacker
dotnet run
```

### Option B: Visual Studio
1. Right-click the solution → **Configure Startup Projects...**
2. Select **Multiple startup projects**.
3. Set both `Phase08_ConcurrencyContamination` and `Attacker` to **Start**.
4. Press **F5**.

---

## Core Concepts

### Async State Machine
The C# compiler splits an `async` method at `await`. Local variables stay private to that request's state-machine instance; `static` fields remain shared across the entire process.

### Shared Mutable State
```csharp
static readonly Dictionary<string, string> sessionData = new();
```
Every accepted socket writes and reads the exact same `"last_user"` and `"last_msg"` keys.

### Torn State vs. Full Overwrite
- **Torn State (Split-Brain):** Thread interleaving between writing `last_user` and `last_msg` → hybrid record (`ClientB: SECRET_PAYLOAD_CLIENTA`).
- **Full Overwrite (Last-Writer-Wins):** One client replaces both keys while the other is suspended at `await` → attacker steals victim's full identity and secret silently.

### System Terms & What Causes Them
- **Race Condition (`CWE-362`):** Output depends on which thread wins timing — caused by unsynchronized concurrent access to shared mutable state.
- **Cross-Client Contamination (`CWE-200`):** One socket reads another socket's identity or secret payload — caused by writing per-request data to static process-wide storage.
- **TOCTOU:** Write occurs before `await`; blind read occurs after `await`.
- **Preemption / Thread Interleaving:** OS scheduler switches ThreadPool workers mid-execution.
- **Hash-Bucket Corruption:** Concurrent unlocked writes mutating a `Dictionary<TKey, TValue>`.
- **Non-Determinism:** Natural OS/CPU scheduling jitter makes hits unpredictable across runs.

---

## Core Vulnerability — Shared State Across `await`

```text
All Sockets → same static Dictionary keys ("last_user", "last_msg")
```

Instead of isolating data per request.

---

## Result (`2/5` Verified Natural Capture)

```text
Attacker Client Started (Concurrent Harness)...

[+] Running 5 iterations against 127.0.0.1:9007...

[Run #1] [VULN | CWE-362] Race condition detected!
  ClientA: Echo for ClientB: SECRET_PAYLOAD_CLIENTA   (Torn State)
  ClientB: Echo for ClientB: SECRET_PAYLOAD_CLIENTA   (Torn State — secret leaked!)

[Run #2] [VULN | CWE-362] Race condition detected!
  ClientA: Echo for ClientA: SECRET_PAYLOAD_CLIENTA   (Victim sees OK!)
  ClientB: Echo for ClientA: SECRET_PAYLOAD_CLIENTA   (Full Overwrite — secret leaked!)

[Run #3] OK
  ClientA: Echo for ClientA: SECRET_PAYLOAD_CLIENTA
  ClientB: Echo for ClientB: INNOCENT_PAYLOAD_CLIENTB

[Run #4] OK
  ClientA: Echo for ClientA: SECRET_PAYLOAD_CLIENTA
  ClientB: Echo for ClientB: INNOCENT_PAYLOAD_CLIENTB

[Run #5] OK
  ClientA: Echo for ClientA: SECRET_PAYLOAD_CLIENTA
  ClientB: Echo for ClientB: INNOCENT_PAYLOAD_CLIENTB

[+] Finished: 2/5 runs vulnerable.
```

---

## Protocol / Execution Flow

```text
ClientA & ClientB connect concurrently
→ Task.Run() dispatches both handlers
→ write sessionData["last_user"] & ["last_msg"] (no lock)
→ await Task.Run(SHA256.HashData) yields thread
→ other client overwrites one or both keys
→ resume and read contaminated values
→ echo ClientA's secret directly to ClientB
```

---

## Code Insight (Precise — 1–2 Lines)

```csharp
static readonly Dictionary<string, string> sessionData = new();
```
Single heap instance shared by every connected socket.

```csharp
string fallbackId = $"Client-{Interlocked.Increment(ref clientCounter)}";
```
Atomic CPU increment — prevents lost updates on the shared counter.

```csharp
sessionData["last_user"] = clientId;
sessionData["last_msg"] = msg;
```
Two non-atomic writes — interleaving in between creates Torn State.

```csharp
_ = await Task.Run(() => SHA256.HashData(Encoding.UTF8.GetBytes(msg)));
```
Real microsecond async yield — releases worker thread, opens race window naturally.

```csharp
string user = sessionData["last_user"];
string data = sessionData["last_msg"];
```
Blind post-await read — trusts overwritten shared memory as own data.

```csharp
lock (consoleLock) { /* Console.ForegroundColor ... */ }
```
Guards console color only — does **not** synchronize `sessionData`.

---

## ⚠️ Important Clarification

❌ **This is NOT:**
- SQL injection or authentication bypass
- A bug fixed by `ConcurrentDictionary` alone (shared keys still overwrite!)
- A staged `Task.Delay` trick (real microsecond `SHA256` async work)

✅ **This IS:**
- Race condition (`CWE-362`)
- Cross-client secret exposure (`CWE-200`)
- Torn State + TOCTOU across an `await` boundary

---

## Critical Observation

`ConcurrentDictionary` **does NOT fix this vulnerability**. Replacing `Dictionary` while keeping shared keys (`"last_user"`, `"last_msg"`) only prevents internal bucket corruption crashes—cross-client overwrites still happen.

---

## Found in the Wild

- ASP.NET Core `Singleton` services holding per-request user/tenant fields
- Static `Dictionary` / `List` caches storing active request context
- Shared mutable DTOs or `StringBuilder` buffers reused across `async` handlers
- Mis-scoped `DbContext` / `HttpContext` shared across background tasks

---

## CWE & OWASP Mapping

- **CWE-362:** Concurrent Execution using Shared Resource with Improper Synchronization ('Race Condition')
- **CWE-200:** Exposure of Sensitive Information to an Unauthorized Actor
- **CWE-366:** Race Condition within a Thread
- **OWASP A01:2021** – Broken Access Control
- **OWASP A04:2021** – Insecure Design

---

## 🛡️ Fix — Local Per-Request State (Recommended)

```csharp
string user = clientId;
string data = msg;
_ = await Task.Run(() => SHA256.HashData(Encoding.UTF8.GetBytes(data)));
string response = $"Echo for {user}: {data}\n";
```

### Alternate Model — Isolated Key + Immutable Record

```csharp
record SessionSnapshot(string User, string Message);
sessions[reqId] = new SessionSnapshot(clientId, msg);
// Read by reqId after await, then sessions.TryRemove(reqId, out _) in finally
```

No shared keys → no overwrite. Immutable record → no Torn State.

---

## Detection & Observability

- Canary mismatch: response owner ID != requesting socket/token ID
- Concurrent load tests (`Task.WhenAll`) asserting per-client response equality
- Intermittent `InvalidOperationException` on non-concurrent collections

**Threshold Example:** `> 0` cross-client canary mismatches across 100 parallel burst iterations = release blocker.

---

## 🔥 One-Line Summary

> `async`/`await` scales your sockets—but shared static state across `await` collapses client isolation and leaks secrets silently.

## POC
<img width="1842" height="875" alt="Phase08-POC" src="https://github.com/user-attachments/assets/14858034-2c2f-4130-ac6f-f228569e9124" />

