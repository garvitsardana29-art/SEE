# SEE KI Team – AI Assistant: Project Context for Claude Code

> Put this file at `Assets/SEE/Tools/AIAssistant/AI-ASSISTANT-CONTEXT.md`.
> Start Claude Code in the SEE root folder and say:
> "Read Assets/SEE/Tools/AIAssistant/AI-ASSISTANT-CONTEXT.md, then read SEEToolLayer.cs in the same folder. Then continue with the next step."

Last updated: 27 Nov 2026

> ⚠️ **Status 27 Nov 2026: our A4/B work is PAUSED.** Rainer's branch `KI-Agent-Projekt-SEE` already contains a command server, an MCP server and an in-game chat window. See **section 9**. Next: ask Rainer/the team how to continue.

---

## 1. Who I am and how to work with me

- 7th-semester CS student, University of Bremen, Bachelor Project **SEE**, **KI team**. Supervisor: **Rainer** (Rainer Koschke).
- I know Java, Python, PHP, SQL, JS. I am **new to Unity, C#, MCP and LLM integration**.
- Explain in **simple English**. For each topic: what it is → why we need it → how it works (with a SEE example) → can we implement it → one next step.
- **One small step at a time.** Explain what you will change and why **before** editing.
- **Never invent** file names, classes or methods. Check them in the code first and say whether something is verified or an assumption.
- **Do not change working code** (`FindNodes`, `Highlight`, `Awake`/`DontDestroyOnLoad`) unless really necessary.
- Only touch files inside `Assets/SEE/Tools/AIAssistant/` (plus a new MCP folder later) unless I agree.
- **I test in Unity myself.** You cannot press Play. After each change, tell me exactly what to click and what result to expect.
- End each explanation with a short summary.

---

## 2. Goal of the KI team

Users ask SEE questions in natural language. An AI answers by **using tools inside SEE** (not by reading all the source code) and SEE **highlights** the result in the 3D code city.

```
User → Claude Code (chat) → MCP server → HTTP on localhost → SEE (Unity) → graph query + highlight → result → Claude explains
```

Decisions already made:
- **Not now:** AI node descriptions, AI code editor, voice, code smells, Neo4j.
- **First demo:** Claude Code is the chat interface (via MCP). No chat UI needed in Unity yet.
- **Later / privacy option:** a local model via Ollama, so no data leaves the machine.

---

## 3. Verified facts about SEE (main branch)

The data flow is: graph file (GXL etc.) → `Graph` in memory → 3D city.

| What | Where | Key members |
|---|---|---|
| Graph | `Assets/SEE/Graphs/Core/Graph.cs` (namespace `SEE.Graphs`) | `Nodes()`, `Edges()`, `GetNode(id)`, `TryGetNode(id, out node)` |
| Node | `Assets/SEE/Graphs/Core/Node.cs` | `ID`, `SourceName`, `Type`, `Parent`, `Children()`, `NumberOfChildren()`, `Incomings`, `Outgoings`, `IncomingsOfType(t)`, `OutgoingsOfType(t)`, `Edges` |
| Edge | `Assets/SEE/Graphs/Core/Edge.cs` | `Source`, `Target`, `Type`, constant `Edge.SourceDependency = "Source_Dependency"` |
| City | `Assets/SEE/Game/City/AbstractSEECity.cs` (namespace `SEE.Game.City`) | `LoadedGraph`, `HierarchicalEdges` |
| Find all cities | pattern used in `UI/DebugAdapterProtocol/DebugAdapterProtocolManager.cs` | `GameObject.FindGameObjectsWithTag(Tags.CodeCity)` + `GetComponent<AbstractSEECity>()` (`Tags` is in `SEE.Game`) |
| Highlight | `Assets/SEE/Game/Operator/GraphElementOperator.cs` | `node.Operator().Highlight(seconds, showNotification)`, `Blink(...)` |
| Node → GameObject | `Assets/SEE/Utils/GraphElementExtensions.cs` (namespace `SEE.Utils`) | `node.GameObject(mustFind)`, `node.HasGameObject()`, `node.Operator()` |
| Existing ChatGPT assistant | `Assets/SEE/Game/Avatars/PersonalAssistantSpeechInput.cs` | Uses OpenAI with a general prompt about SEE. **Cannot access the graph.** |

**Hierarchy is not stored as edges.** Edge types `Enclosing` and `Belongs_To` (list in `AbstractSEECity.cs`, around line 504) are converted into `Parent`/`Children()` when a graph is loaded. They do **not** appear in `Edges()`/`Incomings`/`Outgoings`.

Scenes: SEE starts in **`SEEStart`** and switches to **`SEENewWorld`**. Our `AI Tools` GameObject uses `DontDestroyOnLoad` to survive the switch.

---

## 4. Sarah's earlier work (branch `817-bachelor-thesis-conversational-interface`)

- Her commit is from January 2025. The branch is **not merged** and is far behind main, so we reuse ideas, not code.
- Uses **Whisper** (speech-to-text), **Rasa** (fixed intents, not an LLM) and **Neo4j** (a copy of the graph).
- `Tools/Chatbot/ChatbotActionHandler.cs`: an `HttpListener` on `http://localhost:5001/` with commands like `ShowInCity`, `CountIn` and `ToggleEdges`. Highlighting uses `Operator().Highlight(duration: 10)`, but **only the first result** is highlighted.
- `Tools/Chatbot/UnityDispatcher.cs`: runs code on Unity's **main thread**. We need the same idea for our HTTP server.
- **Our contribution compared to hers:** an LLM that uses SEE's live graph through tools (MCP), highlights all results, and needs no trained intents or Neo4j.

---

## 5. Current state of our code

File: `Assets/SEE/Tools/AIAssistant/SEEToolLayer.cs`, namespace `SEE.Tools.AIAssistant`, a `MonoBehaviour` on a GameObject called `AI Tools` (created in the `SEEStart` scene).
**Read the actual file first. It contains my own additions, not only the version below.**

| Member | Status |
|---|---|
| `SearchText` (Inspector field) | ✅ |
| `Awake()` with `DontDestroyOnLoad(gameObject)` | ✅ added by me |
| `FindNodes(string text)`: case-insensitive name search over all cities' `LoadedGraph` | ✅ tested: "Node" → 74 hits, "NodeFactory" → 2 |
| `Highlight(IEnumerable<Node>, float seconds = 10)`: skips nodes without a GameObject | ✅ tested visually |
| `[Button] TestFindAndHighlight` | ✅ |
| `GetDependencies(Node)` (`Outgoings` → `Target`) / `GetDependents(Node)` (`Incomings` → `Source`) | ✅ verified 19 Nov 2026 with `Architecture.gxl`: `Game` (ID `SEE.Game`) → uses 9, used by 1 (SEEEditor), exactly as expected |
| `PickOneNode(string)`: exact name match first, else first partial match | ✅ |
| `[Button] TestShowDependencies`: logs uses, used by, edge types, children | ✅ |
| `CheckGraphConnections()`: diagnosis of node and edge counts | ✅ added by me |
| `GetParent(Node)` (`node.Parent`, null for root) / `GetChildren(Node)` (`node.Children()`, one level) | ✅ tested 19 Nov 2026 with CodeFacts: `NodeFactory` → parent `NodeFactories`, path NodeFactories → Factories → GO → SEE (all Namespace), 0 children |
| `[Button] TestShowLocation`: logs parent, path to root, children (max 20). Since 19 Nov 2026 also highlights node + parent + children | ✅ log tested, ⏳ highlight not tested |

CodeFacts class IDs look like `T:SEE.GO.Factories.NodeFactories.NodeFactory@Temp/bin/Debug/SEE.dll`, so IDs are long but unique.

---

## 6. Data finding: why dependencies were 0

- The city loaded **`CodeFacts.gxl`**: 21,124 nodes and 21,123 edges, **all of type `Enclosing`**. That makes it a pure tree, so **0 dependency edges** after loading. Our code is correct; the data has no "uses" information.
- The city shows **1,401** nodes = Class 1,204 + Namespace 122 + Interface 29 + Class_Template 43 + Interface_Template 3. Methods and members are filtered out by node type.
- **`Architecture.gxl`** (`StreamingAssets/SEE/`): 87 components (type `Cluster`), hierarchy via `Belongs_To`, and **93 `Source_Dependency` edges**. These are real dependencies, at component level. This is the architecture model used for SEE's Reflexion Analysis.

**Expected test with `Architecture.gxl`** (computed from the file):
- `Game` → uses (9): Controls, DataModel, Evolution, GO, Layout, OdinSerializer, Runtime, Tools, Utils; used by (1): SEEEditor
- `Utils` (`SEE.Utils`) → used by (8): Controls, DataModel, Game, IDE, Layout, Net, SEEEditor, Tools
- ⚠️ Names are not unique: there are two `Utils` and several `IO`/`Runtime`. **Tools should accept and return node IDs.**

Open question for Rainer or the team: which graph file has **class-level** dependency edges (e.g. Call/Use)? SEE also has an `LSPGraphProvider` that might create them. Not investigated yet.

---

## 7. Roadmap (where we are)

- **A1** Find + Highlight: ✅ done
- **A2** GetDependencies/GetDependents: ✅ done (19 Nov 2026). How to test: in Play mode select the `CodeCity` in SEENewWorld, set Data → Data Provider → GXL → Path to `StreamingAssets/SEE/Architecture.gxl`, click **Reset Data** → **Load Data**. Result: 87 nodes, 93 edges, 61 connected nodes.
  - Changes made in Play mode are lost on Stop, and SEENewWorld's saved city still points to `CodeFacts.gxl.xz`.
  - ⚠️ **Draw Data** fails with `ArgumentException ... Key: App` in `GraphElementIDMap.Add` (`GraphElementIDMap.cs:155`). This is a global map keyed by node ID, so IDs must be unique across all cities. The cause is not found yet (the file has only one `App`). This is not our code. Ask the team how to show Architecture.gxl as a city.
- **A3** Hierarchy tools `GetParent` / `GetChildren` (work with CodeFacts: "where is X located?") ⏳ **NEXT**
- **A4** Local HTTP server inside SEE so outside programs can call the tools: ⏸️ **PAUSED 27 Nov 2026**. Already exists as `AgentCommandServer.cs` on `KI-Agent-Projekt-SEE` (section 9).
  - **A4.1** `SEEToolServer.cs` (new `MonoBehaviour`, add it to `AI Tools`): `HttpListener` on `http://127.0.0.1:8765/`, only `GET /ping` → `{"ok": true}`, stops in `OnDestroy`/`OnApplicationQuit`. Written 19 Nov 2026, ⏳ not tested. Test: `curl.exe http://127.0.0.1:8765/ping` (use `curl.exe`, because in Windows PowerShell `curl` is an alias for `Invoke-WebRequest`).
  - **A4.2** main-thread queue + `find_nodes` as JSON. **A4.3** the other tools, all by node ID.
  - `HttpListener` bound to **`http://127.0.0.1:<port>/` only** (not public). Use a port other than 5001/5005 (Sarah/Rasa), e.g. 8765.
  - One endpoint, e.g. `POST /tool` with body `{"name": "find_nodes", "args": {"text": "Game"}}` → JSON reply with node IDs, names and types.
  - Requests arrive on a background thread. **Unity objects and the graph may only be touched on the main thread.** Queue the work and run it in `Update()` (see Sarah's `UnityDispatcher.cs`).
  - Stop the listener in `OnDestroy`/`OnApplicationQuit`.
  - Test with `curl` from PowerShell **before** any AI is involved.
- **B** ⏸️ **PAUSED**: already exists as `Tools/SeeMcp/see_mcp_server.py` on `KI-Agent-Projekt-SEE` (section 9). Original plan: MCP server, a small separate program (Python or TypeScript, official MCP SDK, stdio transport) that defines the tools (`find_nodes`, `get_dependencies`, `get_dependents`, `highlight`, later `get_children`/`get_parent`) and forwards each call to the A4 HTTP endpoint. Register it in Claude Code with `claude mcp add …` (check `claude mcp --help` for the exact syntax).
- **Demo:** in Claude Code, ask "Which components depend on Utils?" → the buildings blink in SEE → Claude explains.
- **Later:** Ollama/local-model option, a chat panel inside SEE, edge highlighting, distinguishing "uses" and "used by" visually.

---

## 8. Privacy and permissions (open)

- Not confirmed yet: Datenschutz approval for external LLMs (Claude), and university AI access. Ask Rainer.
- With this design, only node **names, types, IDs and dependency lists** go to the AI, not source code. SEE itself is open source on GitHub.
- A Claude chat subscription and API access are separate. Don't assume free API credits.
- Ollama is the fallback if external services are not allowed.

---

## 9. Rainer's branch `KI-Agent-Projekt-SEE` (found 27 Nov 2026)

**Git setup (done 27 Nov 2026):**
- `origin` = my fork `garvitsardana29-art/SEE`.
- `upstream` = `https://github.com/uni-bremen-agst/SEE.git` (the university repo).
- Local `master` was fast-forwarded to `upstream/master` (`73f128804b`, PR #1043, 404 new commits).
- **Not done:** merging master into my branch `479-onboarding-garvit-sardana`. `SEEStart.unity` changed on both sides, so I should commit my work first and close Unity before merging.
- 27 Nov 2026: **switched to local branch `KI-Agent-Projekt-SEE`** (tracks upstream, at `4c2faddc13`). Before that, `SEEStart.unity` (with the AI Tools GameObject), `MarkAction.cs` and `TestMarkAction.cs` were stashed as `stash@{0}` "onboarding-479 + AI Tools scene (before switching to KI branch)". To get them back: `git switch 479-onboarding-garvit-sardana`, then `git stash pop`. The `AIAssistant` folder came along to the KI branch (SEEToolLayer.cs is staged, the others untracked).

**The branch:** by Rainer Koschke, last commit 26 Nov 2026. It is 7 commits ahead of master and 0 behind, and adds 22 files with about 4,100 lines. Verified with `git diff --stat master...upstream/KI-Agent-Projekt-SEE`.

| File on the KI branch | Matches our step | What it does (from its doc comments) |
|---|---|---|
| `Assets/SEE/Tools/AI/AgentCommandServer.cs` | A4 | HTTP server on `127.0.0.1:8765`, `POST /command`, body `{"tool": ..., "args": {...}}`. Needs header `X-SEE-Agent: 1` (blocks browser pages). Runs commands on the main thread with a timeout. Retries when the port is busy. **Creates itself when the game starts; no scene edit needed.** Editor and development builds only. |
| `Tools/SeeMcp/see_mcp_server.py` + `.mcp.json` | B | MCP server for Claude Code. Port from env var `SEE_AGENT_PORT` (default 8765). Tools: `status`, `find_symbol`, `neighbors`, `focus`, `focus_camera`, `highlight`, `show_path`, `show_neighbors`, `search_trail`, `open_code`, `reset`. |
| `Assets/SEE/Tools/AI/AskSeeWindow.cs` | "Later: chat panel" | Press **J** in SEE, type a question. It runs Claude Code headless (`claude -p`) in the repo with the `see` MCP server. Claude may only Read/Grep/Glob and use SEE tools (no edits, no commands). Needs the `claude` CLI, logged in once. |
| `Assets/SEE/Tools/AI/AgentCityEffects.cs` | Highlight | Visual effects in the city (about 1,400 lines). |
| `Assets/SEE/Tools/AI/ExecutableLocator.cs` (+ test) | – | Finds the `claude` executable. |
| Also changed | – | `KeyBindings`/`SEEInput` (new key), `DesktopPlayerMovement`, `AbstractSEECity`, `Raycasting`, `ShowEdges`, `.gitignore` |

**Consequences for us:**
- ⚠️ **Same port 8765** as our `SEEToolServer.cs`. Never run both together. Our server must not go into the same build; if we ever need it, change our port.
- Our `SEEToolServer.cs` (A4.1, untested) is probably no longer needed.
- ⚠️ **Privacy (section 8) changes:** with this design Claude **reads source code** (Read/Grep), not only names and IDs. That matters for the Datenschutz question.
- Still useful from our work: understanding of `Graph`/`Node`/edges/hierarchy/main thread; `GetParent`/`GetChildren`; the finding that CodeFacts has no dependency edges and Architecture.gxl has 93 (sections 6, 7). Check whether their `neighbors` tool already covers dependencies.

**Open questions for Rainer / the team:**
1. Should the KI team now work on `KI-Agent-Projekt-SEE`? Which part is mine?
2. Is our `AIAssistant` folder still wanted, or should useful parts (e.g. parent/children tools) move into their code?
3. Datenschutz: is it OK that Claude reads SEE's source code (it is open source)?
4. Which graph has class-level dependency edges (Call/Use)? (still open from section 6)

**Next step:** ask Rainer (questions above). Until then, don't build A4.2/B. To try his version: commit or stash my work, then `git switch -c KI-Agent-Projekt-SEE upstream/KI-Agent-Projekt-SEE`.
