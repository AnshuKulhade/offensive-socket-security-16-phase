# Offensive Socket Security: 16-Phase Research & Exploitation Series (.NET C#)

> **⚠️ DISCLAIMER:** This repository contains active exploitation logic, deliberate state-contamination patterns, and vulnerability research. It is built strictly for system analysis, defensive engineering, and authorized security research. **Do not run these payloads against production systems.**

**Status:** Ongoing — Actively expanding with weekly phase releases.  


**Latest Release:** [Concurrency & Cross-Client Contamination](Phase-08-Concurrency-&-Cross-Client-Contamination/)


<img width="1842" height="875" alt="Phase08-POC" src="https://github.com/user-attachments/assets/14858034-2c2f-4130-ac6f-f228569e9124" />


>*(Phase 08: Concurrency & Cross-Client Contamination — Collapsing per-request isolation in async .NET socket servers across three core mechanics: holding per-request data in shared `static Dictionary` memory across an `await` boundary (Shared State Interleaving), splitting paired writes via ThreadPool preemption to fuse one client's identity with another's payload (Torn State / Split-Brain), and exploiting natural microsecond-scale async work (`SHA256`) with zero exceptions to silently leak victim secrets across sockets (Full Overwrite & CWE-362/CWE-200 Leakage).)*


## ⚡ Quick Start (Latest Phase)
```bash
git clone https://github.com/AnshuKulhade/offensive-socket-security-16-phase.git
cd offensive-socket-security-16-phase/tree/main/Phase-07-Connection-Reuse-%26-Identity-Bleed
# Follow the execution steps in the Phase 02 README
```

## What This Is
Most systems incorrectly treat a TCP connection as a trusted reliability and identity boundary. This repository is a system-level analysis exploring how raw socket behaviors break under real-world conditions in .NET (C#)—and how incorrect assumptions at the transport layer lead to systemic backend failures.

**The core thesis:**
* Connection `!=` Identity
* Processing Success `!=` Delivery Success
* Protocol assumptions break under adversarial conditions.

## Research Approach
Each phase is a self-contained lab that includes:
* **Vulnerable Target:** A custom .NET server implementation.
* **Attacker Simulation:** An exploit client triggering the failure state.
* **Root Cause Analysis:** Protocol-level breakdown of why the architecture failed.
* **Defensive Controls:** Enterprise-grade mitigations.

---


Research Scope (16 Phases)
Each phase represents a distinct failure pattern in socket-based systems.

## Structure — 16 Phases

| Phase | Title |
|------|------|
| 01 | Connection vs Request (State Contamination) |
| 02 | Lifecycle as Control Flow (FIN vs RST) |
| 03 | Blocking & Thread Starvation (Thread Pinning) |
| 04 | Time-of-Check vs Time-of-Use (TOCTOU) |
| 05 | Stream Desynchronization (Parser Desync, Request Smuggling, Response Queue Poisoning) |
| 06 | Framing & Boundary Failure (Active Boundary Exploitation) |
| 07 | Connection Reuse & Identity Bleed |
| 08 | Concurrency & Cross-Client Contamination |
| 09 | Protocol State Machines (Order Abuse) |
| 10 | Replay Attacks (Stateless Abuse) |
| 11 | Errors as State Transitions |
| 12 | Resource Pinning (Slowloris Pattern) |
| 13 | Socket vs Workflow (Partial Commit) |
| 14 | Buffer Handling & Bounds Failure |
| 15 | Monitoring, Detection & Evasion |
| 16 | Capstone: Adversary Simulation |
```

offensive-socket-security-16-phase/
│
├── README.md ← Series overview (this file)
│
├── Phase-01-Connection-State-Contamination/
│ ├── Server/
│ │ └── Program.cs ← Vulnerable server implementation
│ ├── Client/
│ │ └── Client.cs ← Exploit client
│ └── README.md ← Phase insight, exploit flow & analysis
│
├── Phase-02-Lifecycle-Control-Flow/
│ └── ...
│
└── Phase-NN-.../
└── ...
```


---

## Prerequisites

- .NET 8 SDK or later
- Visual Studio / VS Code
- Basic understanding of TCP/IP

---
## Execution Model

Each phase may include:

- A vulnerable server (target system)
- An exploit client (attacker simulation)

Some phases require running both server and client simultaneously
to reproduce real-world behavior and protocol-level issues.

Execution details are provided inside each phase directory.

---

## Key Principle

Connection reuse improves performance.  
Without request-level validation, it becomes a **security boundary failure**.

---

## Audience

- Security engineers (Red / Blue / Purple)
- Backend & distributed system engineers
- Protocol and infrastructure designers
- Automation engineers working on system behavior

---


## Note

This repository is built for system analysis and security research.
All implementations are intentionally vulnerable to demonstrate real-world failure patterns.

Not designed for production use.


---

## Research & Development

**Lead Researcher:** [Anshu Kulhade](https://github.com/AnshuKulhade)  
**Professional Profile:** [LinkedIn](https://www.linkedin.com/in/anshukulhade/)

> **Citation:** If you utilize this research, code patterns, or exploitation logic in professional audits, tools, or educational content, please provide attribution to this repository.

---



## License

This project is licensed under the MIT License.

See the [LICENSE](./LICENSE) file for details.
