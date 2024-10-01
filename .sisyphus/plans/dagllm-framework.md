# DAGLLM Framework - LLM DAG Workflow Engine

## TL;DR

> **Quick Summary**: Build a LangGraph-like workflow framework for .NET with React visualization. Core: Node/Edge/Graph/Executor pattern with checkpointing and SSE streaming. Includes preset workflow: SkillMatch → RAG → WebSearch → Fallback.

> **Deliverables**:
> - DAGLLM.Core (.NET 8 Class Library)
> - DAGLLM.Api (ASP.NET Core Web API)
> - DAGLLM.Frontend (React + React Flow)
> - Preset workflow nodes (SkillMatch, RAG, WebSearch, LLM, Fallback)
> - JSON export/import compatible with React Flow

> **Estimated Effort**: Large
> **Parallel Execution**: YES - 3 waves (Core → API → Frontend)
> **Critical Path**: Core abstractions → Executor → API → React Editor

---

## Context

### Original Request
Build an LLM DAG workflow framework (like LangGraph) that:
1. Supports workflow definition with nodes and edges
2. Provides React frontend for visualization
3. Supports export/import of workflows as JSON
4. Integrates with existing CodeAgentDemo project

### Interview Summary

**Key Discussions**:
- Core concepts: Node, Edge, Graph, Executor, State, Checkpointer
- Preset workflow: SkillMatch → RAG → WebSearch → Fallback
- Integration: Use IChatProvider pattern from CodeAgentDemo
- Frontend: React Flow for visualization, SSE for real-time streaming
- Export/Import: JSON format compatible with React Flow

**Research Findings**:
- LangGraph uses Pregel execution model with super-steps
- State is immutable, nodes return partial updates with reducers
- Conditional edges enable dynamic routing
- React Flow + Zustand is standard for node-based editors

### Metis Review

**Identified Gaps** (addressed):
- .NET version: Use .NET 8 for CodeAgentDemo compatibility
- Execution model: Sequential only for MVP (no parallel)
- Checkpoint: Latest only, no time-travel
- Node editors: JSON textarea only (no custom editors)
- Streaming: 4 event types (node_start, node_complete, state_update, error)

---

## Work Objectives

### Core Objective
Build a production-ready LLM workflow framework that enables:
1. Defining DAG workflows programmatically (C# builder API)
2. Executing workflows with checkpointing and recovery
3. Visualizing and editing workflows in React
4. Exporting/importing workflows as JSON

### Concrete Deliverables
- `DAGLLM.Core.dll` - Core framework library
- `DAGLLM.Api` - ASP.NET Core Web API on port 5000
- `DAGLLM.Frontend` - React app served from API
- 5 preset node types: SkillMatch, RAG, WebSearch, LLM, Fallback
- SSE streaming endpoint for real-time execution visualization

### Definition of Done
- [ ] All unit tests pass (`dotnet test`)
- [ ] API starts and responds to health check (`curl http://localhost:5000/health`)
- [ ] React app renders workflow canvas (`npx playwright test`)
- [ ] JSON export/import roundtrips correctly

### Must Have
- Core: INode, IEdge, IGraph, IExecutor, ICheckpointer interfaces
- State: Immutable record types with reducer support
- Conditional edges: Router function determines next node
- Checkpoint: File-based JSON persistence
- SSE: Real-time execution events
- API: CRUD + Execute + Stream + Export/Import endpoints
- React: Canvas, node palette, export/import buttons

### Must NOT Have (Guardrails)
- NO distributed execution (single-process only)
- NO parallel execution optimization (sequential is acceptable)
- NO time-travel debugging (latest checkpoint only)
- NO custom node editors (JSON textarea for all config)
- NO workflow versioning (fixed schema)
- NO multi-tenant isolation (single tenant)
- NO user authentication (out of scope)
- NO retry logic in MVP (fail fast, manual retry)

---

## Verification Strategy

### Test Decision
- **Infrastructure exists**: NO (new project)
- **Automated tests**: YES (TDD)
- **Framework**: xUnit for .NET, Vitest for React, Playwright for E2E
- **TDD**: Each task follows RED → GREEN → REFACTOR

### QA Policy
Every task includes agent-executed QA scenarios:
- **Backend**: `dotnet test`, `curl` commands
- **Frontend**: Playwright browser automation
- **Integration**: API + React together

---

## Execution Strategy

### Parallel Execution Waves

```
Wave 1 (Core Framework - Foundation):
├── Task 1: Project scaffolding [quick]
├── Task 2: Core interfaces (IState, INode, IEdge, IGraph) [quick]
├── Task 3: State implementation with reducers [quick]
├── Task 4: Graph builder with validation [quick]
├── Task 5: Executor (sequential) [deep]
├── Task 6: Checkpointer (file-based) [quick]
└── Task 7: Event stream (SSE) [quick]

Wave 2 (Provider Nodes + API):
├── Task 8: LLM node adapter [quick]
├── Task 9: SkillMatch node [quick]
├── Task 10: RAG search node [quick]
├── Task 11: WebSearch node [quick]
├── Task 12: Fallback node [quick]
├── Task 13: ASP.NET Core API setup [quick]
├── Task 14: Workflow controller (CRUD) [unspecified-high]
├── Task 15: Execute + Stream endpoints [unspecified-high]
└── Task 16: Export/Import endpoints [quick]

Wave 3 (React Frontend):
├── Task 17: React + Vite setup [quick]
├── Task 18: React Flow canvas [visual-engineering]
├── Task 19: Custom node components [visual-engineering]
├── Task 20: Node palette + drag-drop [visual-engineering]
├── Task 21: Edge connection UI [visual-engineering]
├── Task 22: SSE execution visualization [visual-engineering]
├── Task 23: Export/Import UI [quick]
└── Task 24: E2E tests with Playwright [unspecified-high]

Wave FINAL (Integration + Verification):
├── Task F1: Plan compliance audit (oracle)
├── Task F2: Code quality review (unspecified-high)
├── Task F3: Real manual QA (unspecified-high)
└── Task F4: Scope fidelity check (deep)
```

### Dependency Matrix

| Task | Depends On | Blocks |
|------|-----------|--------|
| 1 | - | 2-7 |
| 2 | 1 | 3-5 |
| 3 | 2 | 5 |
| 4 | 2 | 5, 14 |
| 5 | 3, 4 | 6, 8-12, 15 |
| 6 | 5 | 15 |
| 7 | - | 15, 22 |
| 8-12 | 5 | 15 |
| 13 | - | 14-16 |
| 14 | 4, 13 | 15, 16 |
| 15 | 5, 6, 7, 8-12, 14 | 22 |
| 16 | 14 | 23 |
| 17 | - | 18-23 |
| 18 | 17 | 19-21 |
| 19 | 18 | 22 |
| 20 | 18 | - |
| 21 | 18 | - |
| 22 | 7, 15, 19 | - |
| 23 | 16, 18 | - |
| 24 | 18-23 | F1-F4 |

---

## TODOs

- [ ] 1. **Project Scaffolding**

  **What to do**:
  - Create solution structure: DAGLLM.sln with 4 projects
  - DAGLLM.Core (Class Library, .NET 8)
  - DAGLLM.Core.Tests (xUnit)
  - DAGLLM.Api (ASP.NET Core Web API)
  - DAGLLM.Frontend (React + Vite, in separate folder)
  - Configure nullable, TreatWarningsAsErrors
  - Add .editorconfig for code style

  **Must NOT do**:
  - NO DAGLLM.Providers project (providers go in Core)
  - NO complex solution folders (flat structure)

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Project setup is straightforward, follows standard patterns
  - **Skills**: []
    - No specific skills needed

  **Parallelization**:
  - **Can Run In Parallel**: NO (foundation for all other tasks)
  - **Parallel Group**: Wave 1 (Sequential, must complete first)
  - **Blocks**: Tasks 2-24
  - **Blocked By**: None

  **References**:
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/CodeAgentDemo.csproj` - Target framework, nullable settings
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/Program.cs` - DI pattern, service registration

  **Acceptance Criteria**:
  - [ ] `dotnet build` succeeds with 0 warnings
  - [ ] `dotnet test` runs (0 tests is OK)
  - [ ] Solution file exists at `/Users/xsp/RiderProjects/DAGLLM/DAGLLM.sln`

  **QA Scenarios**:
  ```
  Scenario: Solution builds successfully
    Tool: Bash (dotnet)
    Steps:
      1. cd /Users/xsp/RiderProjects/DAGLLM
      2. dotnet build
    Expected Result: Build succeeded. 0 Warning(s). 0 Error(s).
    Evidence: .sisyphus/evidence/task-01-build.txt

  Scenario: Projects have correct target framework
    Tool: Bash (grep)
    Steps:
      1. grep -r "TargetFramework" **/*.csproj
    Expected Result: All projects show <TargetFramework>net8.0</TargetFramework>
    Evidence: .sisyphus/evidence/task-01-framework.txt
  ```

  **Commit**: YES
  - Message: `chore: initialize solution structure`
  - Files: DAGLLM.sln, **/*.csproj, .editorconfig

- [ ] 2. **Core Interfaces Definition**

  **What to do**:
  - Define `IState` interface with state properties
  - Define `INode` interface: Id, Name, ExecuteAsync(State) → NodeResult
  - Define `IEdge` interface: SourceId, TargetId, Type
  - Define `IGraph` interface: Nodes, Edges, EntryNode
  - Define `IExecutor` interface: ExecuteAsync(graph, state) → State
  - Define `ICheckpointer` interface: SaveAsync, LoadAsync, DeleteAsync
  - Define `IEventStream` interface: EmitAsync(event)
  - All methods use CancellationToken

  **Must NOT do**:
  - NO generic `INode<TInput, TOutput>` - keep simple
  - NO complex inheritance hierarchies

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Interface definitions are straightforward
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Task 1)
  - **Parallel Group**: Wave 1 (after Task 1)
  - **Blocks**: Tasks 3-5
  - **Blocked By**: Task 1

  **References**:
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/Providers/IChatProvider.cs` - Interface pattern
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/Tools/ITool.cs` - Interface with ExecuteAsync

  **Acceptance Criteria**:
  - [ ] All interfaces defined in `DAGLLM.Core/Interfaces/`
  - [ ] `dotnet build` succeeds
  - [ ] XML documentation on all public members

  **QA Scenarios**:
  ```
  Scenario: All interfaces compile
    Tool: Bash (dotnet)
    Steps:
      1. dotnet build DAGLLM.Core
    Expected Result: Build succeeded
    Evidence: .sisyphus/evidence/task-02-interfaces.txt

  Scenario: Interfaces have XML docs
    Tool: Bash (grep)
    Steps:
      1. grep -c "/// <summary>" DAGLLM.Core/Interfaces/*.cs
    Expected Result: Count >= 7 (one per interface)
    Evidence: .sisyphus/evidence/task-02-xmldocs.txt
  ```

  **Commit**: YES
  - Message: `feat(core): define core interfaces`
  - Files: DAGLLM.Core/Interfaces/*.cs

- [ ] 3. **State Implementation with Reducers**

  **What to do**:
  - Create `WorkflowState` record with common fields: Input, Messages, Context, Status, Error
  - Implement `IStateReducer<T>` interface for merging updates
  - Create built-in reducers: `ReplaceReducer<T>`, `AppendReducer<T>`, `MergeDictionaryReducer`
  - Create `StateReducerRegistry` to manage field-level reducers
  - Implement state update logic: `state.Apply(nodeResult.Outputs, registry)`
  - Write unit tests for all reducers

  **Must NOT do**:
  - NO mutable state (use `with` expressions)
  - NO reflection-based reducers

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Record types and simple interfaces
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Task 2)
  - **Parallel Group**: Wave 1
  - **Blocks**: Task 5
  - **Blocked By**: Task 2

  **References**:
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/Models/ChatMessage.cs` - Record pattern
  - LangGraph reducer pattern: `Annotated[list, add_messages]`

  **Acceptance Criteria**:
  - [ ] `WorkflowState` is immutable record
  - [ ] `dotnet test --filter "StateReducer"` passes
  - [ ] State.Apply returns new state (not mutation)

  **QA Scenarios**:
  ```
  Scenario: ReplaceReducer works correctly
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "ReplaceReducer_Tests"
    Expected Result: Passed: 3, Failed: 0
    Evidence: .sisyphus/evidence/task-03-replace-reducer.txt

  Scenario: AppendReducer merges lists
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "AppendReducer_Tests"
    Expected Result: Passed: 2, Failed: 0
    Evidence: .sisyphus/evidence/task-03-append-reducer.txt

  Scenario: State is immutable
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "StateImmutability_Tests"
    Expected Result: Passed: 2, Failed: 0
    Evidence: .sisyphus/evidence/task-03-immutability.txt
  ```

  **Commit**: YES
  - Message: `feat(core): implement state with reducers`
  - Files: DAGLLM.Core/State/*.cs, DAGLLM.Core.Tests/State/*.cs

- [ ] 4. **Graph Builder with Validation**

  **What to do**:
  - Implement `GraphBuilder` fluent API: AddNode(), AddEdge(), SetEntry(), Build()
  - Implement `GraphValidator` with checks: entry point exists, no cycles, all nodes reachable
  - Define `NodeDefinition` and `EdgeDefinition` records
  - Implement `ConditionalEdge` with router function: `Func<State, string> Router`
  - Implement `HardEdge` for static connections
  - Write unit tests for validation scenarios

  **Must NOT do**:
  - NO runtime graph modification (build once, execute)
  - NO complex topological sort (simple DFS for cycle detection)

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Builder pattern is straightforward
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Task 2)
  - **Parallel Group**: Wave 1 (can run with Task 3 in parallel after Task 2)
  - **Blocks**: Task 5, 14
  - **Blocked By**: Task 2

  **References**:
  - LangGraph: `StateGraph.add_node()`, `add_edge()`, `add_conditional_edges()`
  - Cycle detection: DFS with recursion stack

  **Acceptance Criteria**:
  - [ ] `GraphBuilder.Build()` returns `IGraph`
  - [ ] Validation throws `CycleDetectedException` on cycle
  - [ ] Validation throws `MissingEntryPointException` if no entry
  - [ ] `dotnet test --filter "GraphBuilder"` passes

  **QA Scenarios**:
  ```
  Scenario: Graph builds with valid structure
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "GraphBuilder_Tests.BuildsValidGraph"
    Expected Result: Passed: 1, Failed: 0
    Evidence: .sisyphus/evidence/task-04-build-graph.txt

  Scenario: Cycle detection works
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "GraphBuilder_Tests.DetectsCycle"
    Expected Result: Passed: 1, Failed: 0, throws CycleDetectedException
    Evidence: .sisyphus/evidence/task-04-cycle-detection.txt

  Scenario: Missing entry point detected
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "GraphBuilder_Tests.DetectsMissingEntry"
    Expected Result: Passed: 1, Failed: 0, throws MissingEntryPointException
    Evidence: .sisyphus/evidence/task-04-missing-entry.txt
  ```

  **Commit**: YES
  - Message: `feat(core): implement graph builder with validation`
  - Files: DAGLLM.Core/Graph/*.cs, DAGLLM.Core.Tests/Graph/*.cs

- [ ] 5. **Sequential Executor**

  **What to do**:
  - Implement `WorkflowExecutor` with sequential execution
  - Execute nodes one at a time, following edges
  - Handle conditional edges: call router function, get next node ID
  - Integrate with `ICheckpointer`: save state after each node
  - Integrate with `IEventStream`: emit node_start, node_complete events
  - Support cancellation via CancellationToken
  - Write comprehensive unit tests

  **Must NOT do**:
  - NO parallel execution
  - NO super-step batching
  - NO complex error recovery (fail fast)

  **Recommended Agent Profile**:
  - **Category**: `deep`
    - Reason: Core execution logic, needs careful design
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Tasks 3, 4)
  - **Parallel Group**: Wave 1 (final task in wave)
  - **Blocks**: Tasks 6, 8-12, 15
  - **Blocked By**: Tasks 3, 4

  **References**:
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/Core/AgentLoop.cs` - Loop pattern with tools
  - LangGraph Pregel: Plan → Execute → Update cycle

  **Acceptance Criteria**:
  - [ ] Executor runs nodes in correct order
  - [ ] Conditional edges route correctly
  - [ ] State is checkpointed after each node
  - [ ] Events are emitted for each node
  - [ ] `dotnet test --filter "WorkflowExecutor"` passes

  **QA Scenarios**:
  ```
  Scenario: Sequential execution order
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "WorkflowExecutor_Tests.ExecutesInOrder"
    Expected Result: Passed: 1, logs show A → B → C
    Evidence: .sisyphus/evidence/task-05-sequential.txt

  Scenario: Conditional edge routing
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "WorkflowExecutor_Tests.ConditionalRouting"
    Expected Result: Passed: 1, routes to correct node based on state
    Evidence: .sisyphus/evidence/task-05-conditional.txt

  Scenario: Checkpoint saved after each node
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "WorkflowExecutor_Tests.CheckpointsAfterNode"
    Expected Result: Passed: 1, checkpoint contains state after each step
    Evidence: .sisyphus/evidence/task-05-checkpoint.txt
  ```

  **Commit**: YES
  - Message: `feat(core): implement sequential executor`
  - Files: DAGLLM.Core/Executor/*.cs, DAGLLM.Core.Tests/Executor/*.cs

- [ ] 6. **Checkpointer (File-Based JSON)**

  **What to do**:
  - Implement `JsonCheckpointer` using file system
  - Directory structure: `{checkpointsDir}/{workflowId}/{step}.json`
  - Save: Serialize state to JSON, write to file
  - Load: Read JSON, deserialize to state
  - List: Return all checkpoint files for a workflow
  - Delete: Remove checkpoint directory
  - Thread-safe file operations
  - Write unit tests

  **Must NOT do**:
  - NO database storage (file-based only)
  - NO time-travel (latest only for now)

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: File I/O is straightforward
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Task 5)
  - **Parallel Group**: Wave 1
  - **Blocks**: Task 15
  - **Blocked By**: Task 5

  **References**:
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/Core/SessionPersistence.cs` - JSONL pattern

  **Acceptance Criteria**:
  - [ ] Checkpoints saved to disk
  - [ ] Checkpoints can be loaded
  - [ ] `dotnet test --filter "JsonCheckpointer"` passes

  **QA Scenarios**:
  ```
  Scenario: Save and load checkpoint
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "JsonCheckpointer_Tests.SaveAndLoad"
    Expected Result: Passed: 1, loaded state equals saved state
    Evidence: .sisyphus/evidence/task-06-checkpoint-io.txt

  Scenario: Latest checkpoint retrieved
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "JsonCheckpointer_Tests.GetLatest"
    Expected Result: Passed: 1, highest step number returned
    Evidence: .sisyphus/evidence/task-06-latest.txt
  ```

  **Commit**: YES
  - Message: `feat(core): implement file-based checkpointer`
  - Files: DAGLLM.Core/Checkpoint/*.cs, DAGLLM.Core.Tests/Checkpoint/*.cs

- [ ] 7. **Event Stream (SSE)**

  **What to do**:
  - Define `WorkflowEvent` record: Type, NodeId, Timestamp, Data
  - Define event types: `node_start`, `node_complete`, `state_update`, `error`
  - Implement `ServerSentEventStream` class
  - Method: `AddSubscriber(executionId, HttpResponse)`
  - Method: `EmitAsync(executionId, event)`
  - Use `Channel<T>` for async event buffering
  - Write unit tests with mocked HttpResponse

  **Must NOT do**:
  - NO WebSocket (SSE is simpler)
  - NO complex event filtering (all subscribers get all events)

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: SSE pattern is well-documented
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: YES (with Tasks 5, 6)
  - **Parallel Group**: Wave 1
  - **Blocks**: Task 15, 22
  - **Blocked By**: Task 1

  **References**:
  - ASP.NET Core SSE: `Response.WriteAsync($"data: {json}\n\n")`
  - LangGraph streaming modes

  **Acceptance Criteria**:
  - [ ] Events are emitted correctly
  - [ ] Multiple subscribers can connect
  - [ ] `dotnet test --filter "EventStream"` passes

  **QA Scenarios**:
  ```
  Scenario: Event emitted to subscriber
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "EventStream_Tests.EmitToSubscriber"
    Expected Result: Passed: 1, subscriber received event
    Evidence: .sisyphus/evidence/task-07-emit.txt

  Scenario: Multiple subscribers
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "EventStream_Tests.MultipleSubscribers"
    Expected Result: Passed: 1, both subscribers received event
    Evidence: .sisyphus/evidence/task-07-multi.txt
  ```

  **Commit**: YES
  - Message: `feat(core): implement SSE event stream`
  - Files: DAGLLM.Core/Events/*.cs, DAGLLM.Core.Tests/Events/*.cs

---

- [ ] 8. **LLM Node Adapter**

  **What to do**:
  - Define `LlmNodeConfig`: SystemPrompt, Model, Temperature
  - Implement `LlmNode : INode` using `IChatProvider`
  - Execute: Build messages from state, call LLM, return response
  - Return output: `{ Messages: [response] }` with append reducer
  - Support streaming: emit `state_update` events during generation
  - Write unit tests with mocked `IChatProvider`

  **Must NOT do**:
  - NO provider-specific code (use interface only)
  - NO complex prompt templating (simple string format)

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Node implementation follows established pattern
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: YES (with Tasks 9-12)
  - **Parallel Group**: Wave 2
  - **Blocks**: Task 15
  - **Blocked By**: Task 5

  **References**:
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/Providers/OpenAIProvider.cs` - Provider implementation
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/Providers/IChatProvider.cs` - Interface

  **Acceptance Criteria**:
  - [ ] LlmNode calls IChatProvider with state messages
  - [ ] Response added to state with append reducer
  - [ ] `dotnet test --filter "LlmNode"` passes

  **QA Scenarios**:
  ```
  Scenario: LLM node generates response
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "LlmNode_Tests.GeneratesResponse"
    Expected Result: Passed: 1, state.Messages contains new message
    Evidence: .sisyphus/evidence/task-08-llm-response.txt

  Scenario: Streaming emits events
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "LlmNode_Tests.StreamingEvents"
    Expected Result: Passed: 1, events emitted during generation
    Evidence: .sisyphus/evidence/task-08-streaming.txt
  ```

  **Commit**: YES
  - Message: `feat(providers): add LLM node`
  - Files: DAGLLM.Core/Nodes/LlmNode.cs, DAGLLM.Core.Tests/Nodes/LlmNode_Tests.cs

- [ ] 9. **SkillMatch Node**

  **What to do**:
  - Define `ISkillRegistry` interface: `MatchSkills(query) → List<SkillMatch>`
  - Implement `SkillMatchNode : INode`
  - Execute: Call registry with state.Input
  - Return output: `{ matched_skill: skill_id, all_matches: [...] }`
  - Router: If matched_skill exists → skill handler, else → RAG
  - Write unit tests

  **Must NOT do**:
  - NO actual skill execution (just matching)

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Simple lookup and routing
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: YES (with Tasks 8, 10-12)
  - **Parallel Group**: Wave 2
  - **Blocks**: Task 15
  - **Blocked By**: Task 5

  **References**:
  - Skill matching pattern: keyword/embedding similarity

  **Acceptance Criteria**:
  - [ ] Node matches skills from registry
  - [ ] Output contains matched skill ID
  - [ ] `dotnet test --filter "SkillMatchNode"` passes

  **QA Scenarios**:
  ```
  Scenario: Skill match found
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "SkillMatchNode_Tests.MatchFound"
    Expected Result: Passed: 1, matched_skill is not null
    Evidence: .sisyphus/evidence/task-09-skill-match.txt

  Scenario: No skill match
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "SkillMatchNode_Tests.NoMatch"
    Expected Result: Passed: 1, matched_skill is null
    Evidence: .sisyphus/evidence/task-09-no-match.txt
  ```

  **Commit**: YES
  - Message: `feat(providers): add SkillMatch node`
  - Files: DAGLLM.Core/Nodes/SkillMatchNode.cs, DAGLLM.Core/Services/ISkillRegistry.cs

- [ ] 10. **RAG Search Node**

  **What to do**:
  - Define `IRagService` interface: `SearchAsync(query, topK) → List<RagResult>`
  - Implement `RagSearchNode : INode`
  - Execute: Call service with state.Input
  - Return output: `{ rag_results: [...], rag_sources: [...] }`
  - Router: If results.Count > 0 → generate, else → web_search
  - Write unit tests

  **Must NOT do**:
  - NO actual vector DB (mock for now)
  - NO embedding generation (assume pre-embedded)

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Interface definition and simple node
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: YES (with Tasks 8-9, 11-12)
  - **Parallel Group**: Wave 2
  - **Blocks**: Task 15
  - **Blocked By**: Task 5

  **References**:
  - RAG pattern: query → embedding → vector search → results

  **Acceptance Criteria**:
  - [ ] Node calls IRagService
  - [ ] Results added to state
  - [ ] `dotnet test --filter "RagSearchNode"` passes

  **QA Scenarios**:
  ```
  Scenario: RAG returns results
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "RagSearchNode_Tests.ReturnsResults"
    Expected Result: Passed: 1, rag_results.Count > 0
    Evidence: .sisyphus/evidence/task-10-rag-results.txt

  Scenario: RAG no results
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "RagSearchNode_Tests.NoResults"
    Expected Result: Passed: 1, rag_results is empty
    Evidence: .sisyphus/evidence/task-10-rag-empty.txt
  ```

  **Commit**: YES
  - Message: `feat(providers): add RAG search node`
  - Files: DAGLLM.Core/Nodes/RagSearchNode.cs, DAGLLM.Core/Services/IRagService.cs

- [ ] 11. **WebSearch Node**

  **What to do**:
  - Define `IWebSearchService` interface
  - Implement `WebSearchNode : INode`
  - Execute: Call service with state.Input
  - Return output: `{ web_search_results: "..." }`
  - Router: If results exist → generate, else → fallback
  - Write unit tests

  **Must NOT do**:
  - NO actual API calls in tests (mock)

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Interface and simple node
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: YES (with Tasks 8-10, 12)
  - **Parallel Group**: Wave 2
  - **Blocks**: Task 15
  - **Blocked By**: Task 5

  **References**:
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/Tools/WebSearchTool.cs` - Exa AI pattern

  **Acceptance Criteria**:
  - [ ] Node calls IWebSearchService
  - [ ] Results added to state
  - [ ] `dotnet test --filter "WebSearchNode"` passes

  **QA Scenarios**:
  ```
  Scenario: Web search returns results
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "WebSearchNode_Tests.ReturnsResults"
    Expected Result: Passed: 1, web_search_results is not empty
    Evidence: .sisyphus/evidence/task-11-web-results.txt

  Scenario: Web search fails gracefully
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "WebSearchNode_Tests.HandlesError"
    Expected Result: Passed: 1, error in state, continues to fallback
    Evidence: .sisyphus/evidence/task-11-web-error.txt
  ```

  **Commit**: YES
  - Message: `feat(providers): add WebSearch node`
  - Files: DAGLLM.Core/Nodes/WebSearchNode.cs, DAGLLM.Core/Services/IWebSearchService.cs

- [ ] 12. **Fallback Node**

  **What to do**:
  - Implement `FallbackNode : INode`
  - Execute: Return predefined fallback response
  - Return output: `{ final_response: "I'm sorry, I couldn't find..." }`
  - Router: null (end of workflow)
  - Write unit tests

  **Must NOT do**:
  - NO LLM call (static response)

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Simplest node
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: YES (with Tasks 8-11)
  - **Parallel Group**: Wave 2
  - **Blocks**: Task 15
  - **Blocked By**: Task 5

  **References**:
  - None needed

  **Acceptance Criteria**:
  - [ ] Node returns fallback response
  - [ ] Workflow ends after this node
  - [ ] `dotnet test --filter "FallbackNode"` passes

  **QA Scenarios**:
  ```
  Scenario: Fallback returns response
    Tool: Bash (dotnet test)
    Steps:
      1. dotnet test DAGLLM.Core.Tests --filter "FallbackNode_Tests.ReturnsFallback"
    Expected Result: Passed: 1, final_response contains fallback text
    Evidence: .sisyphus/evidence/task-12-fallback.txt
  ```

  **Commit**: YES
  - Message: `feat(providers): add Fallback node`
  - Files: DAGLLM.Core/Nodes/FallbackNode.cs, DAGLLM.Core.Tests/Nodes/FallbackNode_Tests.cs

- [ ] 13. **ASP.NET Core API Setup**

  **What to do**:
  - Create DAGLLM.Api project (ASP.NET Core 8)
  - Configure services: AddCoreServices(), AddProviders()
  - Configure middleware: ExceptionHandler, Swagger
  - Add health check endpoint: `/health`
  - Configure CORS for React frontend
  - Configure static files for React build
  - Write integration test base class

  **Must NOT do**:
  - NO authentication (out of scope)
  - NO complex middleware pipeline

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Standard ASP.NET Core setup
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: YES (with Tasks 8-12)
  - **Parallel Group**: Wave 2
  - **Blocks**: Tasks 14-16
  - **Blocked By**: Task 1

  **References**:
  - `/Users/xsp/RiderProjects/CodeAgent/CodeAgentDemo/Program.cs` - DI pattern

  **Acceptance Criteria**:
  - [ ] `dotnet run` starts API on port 5000
  - [ ] `/health` returns 200 OK
  - [ ] Swagger UI accessible at `/swagger`

  **QA Scenarios**:
  ```
  Scenario: API starts and responds to health check
    Tool: Bash (curl)
    Preconditions: API running on port 5000
    Steps:
      1. curl http://localhost:5000/health
    Expected Result: {"status":"healthy"}
    Evidence: .sisyphus/evidence/task-13-health.txt

  Scenario: Swagger UI accessible
    Tool: Bash (curl)
    Steps:
      1. curl http://localhost:5000/swagger/index.html
    Expected Result: HTTP 200, HTML content
    Evidence: .sisyphus/evidence/task-13-swagger.txt
  ```

  **Commit**: YES
  - Message: `feat(api): create ASP.NET Core API`
  - Files: DAGLLM.Api/Program.cs, DAGLLM.Api/Startup.cs, DAGLLM.Api/appsettings.json

- [ ] 14. **Workflow Controller (CRUD)**

  **What to do**:
  - Create `WorkflowController` with REST endpoints
  - POST `/workflows` - Create workflow from JSON
  - GET `/workflows/{id}` - Get workflow by ID
  - PUT `/workflows/{id}` - Update workflow
  - DELETE `/workflows/{id}` - Delete workflow
  - GET `/workflows` - List all workflows
  - Implement in-memory storage (Dictionary for MVP)
  - Write integration tests with WebApplicationFactory

  **Must NOT do**:
  - NO database (in-memory only)
  - NO pagination (list all)

  **Recommended Agent Profile**:
  - **Category**: `unspecified-high`
    - Reason: CRUD is straightforward but needs proper REST patterns
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Tasks 4, 13)
  - **Parallel Group**: Wave 2
  - **Blocks**: Tasks 15, 16
  - **Blocked By**: Tasks 4, 13

  **References**:
  - ASP.NET Core REST pattern

  **Acceptance Criteria**:
  - [ ] All CRUD endpoints work
  - [ ] Returns proper HTTP status codes
  - [ ] Integration tests pass

  **QA Scenarios**:
  ```
  Scenario: Create workflow
    Tool: Bash (curl)
    Steps:
      1. curl -X POST http://localhost:5000/workflows -H "Content-Type: application/json" -d '{"name":"test","nodes":[],"edges":[]}'
    Expected Result: HTTP 201, {"id":"...","name":"test"}
    Evidence: .sisyphus/evidence/task-14-create.txt

  Scenario: Get workflow
    Tool: Bash (curl)
    Preconditions: Workflow exists with ID "test-id"
    Steps:
      1. curl http://localhost:5000/workflows/test-id
    Expected Result: HTTP 200, workflow JSON
    Evidence: .sisyphus/evidence/task-14-get.txt

  Scenario: Delete workflow
    Tool: Bash (curl)
    Steps:
      1. curl -X DELETE http://localhost:5000/workflows/test-id
    Expected Result: HTTP 204
    Evidence: .sisyphus/evidence/task-14-delete.txt
  ```

  **Commit**: YES
  - Message: `feat(api): add workflow controller`
  - Files: DAGLLM.Api/Controllers/WorkflowController.cs, DAGLLM.Api.Tests/WorkflowController_Tests.cs

- [ ] 15. **Execute + Stream Endpoints**

  **What to do**:
  - POST `/workflows/{id}/execute` - Start execution
  - Returns execution ID immediately (async)
  - GET `/workflows/{id}/stream` - SSE endpoint for events
  - Connect executor event stream to SSE response
  - Handle multiple concurrent executions
  - Write integration tests

  **Must NOT do**:
  - NO blocking on execute (fire and forget)
  - NO polling (SSE only)

  **Recommended Agent Profile**:
  - **Category**: `unspecified-high`
    - Reason: SSE integration needs careful async handling
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Tasks 5-14)
  - **Parallel Group**: Wave 2 (final task)
  - **Blocks**: Task 22
  - **Blocked By**: Tasks 5-14

  **References**:
  - SSE in ASP.NET Core

  **Acceptance Criteria**:
  - [ ] Execute returns execution ID
  - [ ] Stream emits events in real-time
  - [ ] Multiple clients can connect to same stream

  **QA Scenarios**:
  ```
  Scenario: Execute returns execution ID
    Tool: Bash (curl)
    Preconditions: Workflow exists
    Steps:
      1. curl -X POST http://localhost:5000/workflows/test-id/execute -d '{"query":"hello"}'
    Expected Result: HTTP 202, {"executionId":"...","status":"running"}
    Evidence: .sisyphus/evidence/task-15-execute.txt

  Scenario: Stream emits events
    Tool: Bash (curl)
    Steps:
      1. curl -N http://localhost:5000/workflows/test-id/stream
    Expected Result: SSE events: node_start, node_complete, etc.
    Evidence: .sisyphus/evidence/task-15-stream.txt
  ```

  **Commit**: YES
  - Message: `feat(api): add execute and stream endpoints`
  - Files: DAGLLM.Api/Endpoints/ExecuteEndpoint.cs, DAGLLM.Api/Endpoints/StreamEndpoint.cs

- [ ] 16. **Export/Import Endpoints**

  **What to do**:
  - GET `/workflows/{id}/export` - Export as React Flow JSON
  - POST `/workflows/import` - Import React Flow JSON
  - Convert between DAGLLM format and React Flow format
  - Validate imported JSON
  - Write integration tests

  **Must NOT do**:
  - NO complex schema transformation (direct mapping)
  - NO version migration

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: JSON transformation is straightforward
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Task 14)
  - **Parallel Group**: Wave 2
  - **Blocks**: Task 23
  - **Blocked By**: Task 14

  **References**:
  - React Flow JSON schema: `{ nodes: Node[], edges: Edge[] }`

  **Acceptance Criteria**:
  - [ ] Export produces React Flow compatible JSON
  - [ ] Import creates workflow from React Flow JSON
  - [ ] Roundtrip preserves workflow structure

  **QA Scenarios**:
  ```
  Scenario: Export produces valid React Flow JSON
    Tool: Bash (curl)
    Steps:
      1. curl http://localhost:5000/workflows/test-id/export > exported.json
      2. cat exported.json | jq '.nodes' 
    Expected Result: JSON with nodes array
    Evidence: .sisyphus/evidence/task-16-export.txt

  Scenario: Import creates workflow
    Tool: Bash (curl)
    Steps:
      1. curl -X POST http://localhost:5000/workflows/import -d @exported.json
    Expected Result: HTTP 201, new workflow ID
    Evidence: .sisyphus/evidence/task-16-import.txt

  Scenario: Roundtrip preserves structure
    Tool: Bash (curl)
    Steps:
      1. Export workflow A
      2. Import as workflow B
      3. Export workflow B
      4. Compare A and B exports
    Expected Result: JSON structures match
    Evidence: .sisyphus/evidence/task-16-roundtrip.txt
  ```

  **Commit**: YES
  - Message: `feat(api): add export/import endpoints`
  - Files: DAGLLM.Api/Endpoints/ExportEndpoint.cs, DAGLLM.Api/Endpoints/ImportEndpoint.cs, DAGLLM.Api/Services/ReactFlowConverter.cs

---

- [ ] 17. **React + Vite Setup**

  **What to do**:
  - Create DAGLLM.Frontend directory
  - Initialize Vite + React + TypeScript project
  - Install dependencies: react, react-dom, @xyflow/react, zustand
  - Configure TypeScript strict mode
  - Configure Vite proxy for API
  - Add basic App.tsx with "Hello DAGLLM"
  - Write package.json scripts

  **Must NOT do**:
  - NO complex build configuration
  - NO testing framework setup yet (Task 24)

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: Standard Vite setup
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: YES (with Tasks 14-16, after Core complete)
  - **Parallel Group**: Wave 3
  - **Blocks**: Tasks 18-23
  - **Blocked By**: Task 1

  **References**:
  - Vite React TypeScript template

  **Acceptance Criteria**:
  - [ ] `npm run dev` starts dev server
  - [ ] App displays "Hello DAGLLM"
  - [ ] TypeScript compiles without errors

  **QA Scenarios**:
  ```
  Scenario: Dev server starts
    Tool: Bash (npm)
    Steps:
      1. cd DAGLLM.Frontend && npm run dev
    Expected Result: Server running on http://localhost:5173
    Evidence: .sisyphus/evidence/task-17-dev-server.txt

  Scenario: TypeScript compiles
    Tool: Bash (npm)
    Steps:
      1. cd DAGLLM.Frontend && npm run build
    Expected Result: Build succeeds, dist/ folder created
    Evidence: .sisyphus/evidence/task-17-build.txt
  ```

  **Commit**: YES
  - Message: `feat(react): initialize React app`
  - Files: DAGLLM.Frontend/package.json, DAGLLM.Frontend/src/App.tsx, DAGLLM.Frontend/vite.config.ts

- [ ] 18. **React Flow Canvas**

  **What to do**:
  - Install @xyflow/react
  - Create WorkflowCanvas component
  - Render nodes and edges from Zustand store
  - Add zoom, pan, minimap controls
  - Add background pattern
  - Support node selection

  **Must NOT do**:
  - NO custom node types yet (Task 19)
  - NO drag-drop yet (Task 20)

  **Recommended Agent Profile**:
  - **Category**: `visual-engineering`
    - Reason: React Flow requires UI component design
  - **Skills**: [`frontend-design`]
    - frontend-design: For production-grade UI quality

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Task 17)
  - **Parallel Group**: Wave 3
  - **Blocks**: Tasks 19-21
  - **Blocked By**: Task 17

  **References**:
  - React Flow docs: https://reactflow.dev/
  - React Flow examples: basic setup

  **Acceptance Criteria**:
  - [ ] Canvas renders with zoom/pan
  - [ ] Nodes displayed at correct positions
  - [ ] Edges connect nodes

  **QA Scenarios**:
  ```
  Scenario: Canvas renders workflow
    Tool: Playwright
    Steps:
      1. Navigate to http://localhost:5173
      2. Wait for canvas to load
      3. Screenshot
    Expected Result: Canvas visible with nodes and edges
    Evidence: .sisyphus/evidence/task-18-canvas.png

  Scenario: Zoom and pan work
    Tool: Playwright
    Steps:
      1. Scroll mouse wheel (zoom)
      2. Drag canvas (pan)
    Expected Result: Canvas transforms correctly
    Evidence: .sisyphus/evidence/task-18-zoom-pan.png
  ```

  **Commit**: YES
  - Message: `feat(react): add workflow canvas`
  - Files: DAGLLM.Frontend/src/components/WorkflowCanvas.tsx, DAGLLM.Frontend/src/store/workflowStore.ts

- [ ] 19. **Custom Node Components**

  **What to do**:
  - Create base node component: NodeCard
  - Create LlmNode: displays prompt config
  - Create SkillMatchNode: displays matched skills
  - Create RagSearchNode: displays search config
  - Create WebSearchNode: displays search query
  - Create FallbackNode: displays fallback message
  - All nodes have status indicator (idle/running/completed/error)
  - All nodes have config editor (JSON textarea for MVP)

  **Must NOT do**:
  - NO complex form editors (textarea only)
  - NO validation on config

  **Recommended Agent Profile**:
  - **Category**: `visual-engineering`
    - Reason: Multiple UI components with styling
  - **Skills**: [`frontend-design`]

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Task 18)
  - **Parallel Group**: Wave 3
  - **Blocks**: Task 22
  - **Blocked By**: Task 18

  **References**:
  - React Flow custom nodes: https://reactflow.dev/examples/nodes/custom-node

  **Acceptance Criteria**:
  - [ ] All 5 node types render correctly
  - [ ] Status indicators work (color changes)
  - [ ] Config textarea shows JSON

  **QA Scenarios**:
  ```
  Scenario: LlmNode renders with status
    Tool: Playwright
    Steps:
      1. Create LlmNode on canvas
      2. Set status to "running"
    Expected Result: Node shows spinning indicator
    Evidence: .sisyphus/evidence/task-19-llm-node.png

  Scenario: All node types available
    Tool: Playwright
    Steps:
      1. Create each node type
      2. Verify renders without error
    Expected Result: All 5 node types visible on canvas
    Evidence: .sisyphus/evidence/task-19-all-nodes.png
  ```

  **Commit**: YES
  - Message: `feat(react): add custom nodes`
  - Files: DAGLLM.Frontend/src/components/nodes/*.tsx

- [ ] 20. **Node Palette + Drag-Drop**

  **What to do**:
  - Create NodePalette component (sidebar)
  - List all node types with icons
  - Support drag from palette to canvas
  - On drop: create node at position
  - Auto-generate node ID
  - Update Zustand store

  **Must NOT do**:
  - NO complex DnD library (React Flow has built-in)
  - NO node search/filter

  **Recommended Agent Profile**:
  - **Category**: `visual-engineering`
    - Reason: Drag-drop UI interaction
  - **Skills**: [`frontend-design`]

  **Parallelization**:
  - **Can Run In Parallel**: YES (with Task 21, after Task 18)
  - **Parallel Group**: Wave 3
  - **Blocks**: None
  - **Blocked By**: Task 18

  **References**:
  - React Flow drag from sidebar: https://reactflow.dev/examples/interaction/drag-and-drop

  **Acceptance Criteria**:
  - [ ] Palette displays all node types
  - [ ] Drag to canvas creates node
  - [ ] Node ID auto-generated

  **QA Scenarios**:
  ```
  Scenario: Drag node from palette
    Tool: Playwright
    Steps:
      1. Drag LlmNode from palette to canvas
      2. Release at position (300, 200)
    Expected Result: New node appears at (300, 200)
    Evidence: .sisyphus/evidence/task-20-drag-drop.png

  Scenario: Palette shows all node types
    Tool: Playwright
    Steps:
      1. Count nodes in palette
    Expected Result: 5 node types listed
    Evidence: .sisyphus/evidence/task-20-palette.png
  ```

  **Commit**: YES
  - Message: `feat(react): add node palette`
  - Files: DAGLLM.Frontend/src/components/NodePalette.tsx

- [ ] 21. **Edge Connection UI**

  **What to do**:
  - Enable edge drawing between nodes
  - Click source handle → drag → release on target handle
  - Validate connection (no self-loops, correct types)
  - Delete edge on selection + backspace
  - Update Zustand store
  - Display edge labels (conditional/hard)

  **Must NOT do**:
  - NO animated edges (MVP)
  - NO custom edge types

  **Recommended Agent Profile**:
  - **Category**: `visual-engineering`
    - Reason: Interactive edge drawing
  - **Skills**: [`frontend-design`]

  **Parallelization**:
  - **Can Run In Parallel**: YES (with Task 20, after Task 18)
  - **Parallel Group**: Wave 3
  - **Blocks**: None
  - **Blocked By**: Task 18

  **References**:
  - React Flow edges: https://reactflow.dev/examples/edges/custom-edge

  **Acceptance Criteria**:
  - [ ] Can draw edges between nodes
  - [ ] Invalid connections rejected
  - [ ] Edges can be deleted

  **QA Scenarios**:
  ```
  Scenario: Draw edge between nodes
    Tool: Playwright
    Steps:
      1. Click source node output handle
      2. Drag to target node input handle
      3. Release
    Expected Result: Edge appears connecting nodes
    Evidence: .sisyphus/evidence/task-21-draw-edge.png

  Scenario: Delete edge
    Tool: Playwright
    Steps:
      1. Click on edge
      2. Press Backspace
    Expected Result: Edge removed
    Evidence: .sisyphus/evidence/task-21-delete-edge.png
  ```

  **Commit**: YES
  - Message: `feat(react): add edge connection UI`
  - Files: DAGLLM.Frontend/src/components/EdgeConnection.tsx

- [ ] 22. **SSE Execution Visualization**

  **What to do**:
  - Create useExecutionStream hook
  - Connect to `/workflows/{id}/stream` SSE endpoint
  - Parse events: node_start, node_complete, state_update, error
  - Update node statuses in Zustand store
  - Display execution progress bar
  - Show logs panel with event stream

  **Must NOT do**:
  - NO token-level streaming (node-level only)
  - NO reconnection logic (manual refresh)

  **Recommended Agent Profile**:
  - **Category**: `visual-engineering`
    - Reason: Real-time UI updates
  - **Skills**: [`frontend-design`]

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Tasks 7, 15, 19)
  - **Parallel Group**: Wave 3
  - **Blocks**: None
  - **Blocked By**: Tasks 7, 15, 19

  **References**:
  - EventSource API: browser native SSE

  **Acceptance Criteria**:
  - [ ] SSE connection established
  - [ ] Node status updates in real-time
  - [ ] Logs panel shows events

  **QA Scenarios**:
  ```
  Scenario: Node status updates during execution
    Tool: Playwright
    Steps:
      1. Create workflow with 3 nodes
      2. Click Execute
      3. Watch node status change
    Expected Result: Nodes turn yellow (running) then green (completed) in sequence
    Evidence: .sisyphus/evidence/task-22-execution-status.png

  Scenario: Logs show events
    Tool: Playwright
    Steps:
      1. Execute workflow
      2. Check logs panel
    Expected Result: Events logged with timestamps
    Evidence: .sisyphus/evidence/task-22-logs.png
  ```

  **Commit**: YES
  - Message: `feat(react): add execution visualization`
  - Files: DAGLLM.Frontend/src/hooks/useExecutionStream.ts, DAGLLM.Frontend/src/components/ExecutionMonitor.tsx

- [ ] 23. **Export/Import UI**

  **What to do**:
  - Add Export button to toolbar
  - On click: download workflow as JSON file
  - Add Import button to toolbar
  - On click: open file dialog, parse JSON, create workflow
  - Validate imported JSON
  - Show success/error toast

  **Must NOT do**:
  - NO cloud storage (local files only)
  - NO auto-save

  **Recommended Agent Profile**:
  - **Category**: `quick`
    - Reason: File download/upload is straightforward
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on Tasks 16, 18)
  - **Parallel Group**: Wave 3
  - **Blocks**: Task 24
  - **Blocked By**: Tasks 16, 18

  **References**:
  - File API: download, upload

  **Acceptance Criteria**:
  - [ ] Export downloads JSON file
  - [ ] Import creates workflow from file
  - [ ] Roundtrip preserves workflow

  **QA Scenarios**:
  ```
  Scenario: Export downloads JSON
    Tool: Playwright
    Steps:
      1. Create workflow with 2 nodes
      2. Click Export button
    Expected Result: JSON file downloaded, valid React Flow format
    Evidence: .sisyphus/evidence/task-23-export.png

  Scenario: Import creates workflow
    Tool: Playwright
    Steps:
      1. Click Import button
      2. Select exported JSON file
    Expected Result: Workflow appears on canvas
    Evidence: .sisyphus/evidence/task-23-import.png
  ```

  **Commit**: YES
  - Message: `feat(react): add export/import UI`
  - Files: DAGLLM.Frontend/src/components/ExportImport.tsx

- [ ] 24. **E2E Tests with Playwright**

  **What to do**:
  - Install Playwright
  - Configure to test against running API
  - Write E2E tests:
    - Create workflow
    - Execute workflow
    - Export/Import workflow
    - Real-time visualization
  - Run in CI mode
  - Generate test report

  **Must NOT do**:
  - NO visual regression tests
  - NO performance tests

  **Recommended Agent Profile**:
  - **Category**: `unspecified-high`
    - Reason: E2E tests need comprehensive scenarios
  - **Skills**: []

  **Parallelization**:
  - **Can Run In Parallel**: NO (depends on all frontend tasks)
  - **Parallel Group**: Wave 3 (final task)
  - **Blocks**: F1-F4
  - **Blocked By**: Tasks 18-23

  **References**:
  - Playwright docs

  **Acceptance Criteria**:
  - [ ] All E2E tests pass
  - [ ] Tests cover main user flows
  - [ ] Test report generated

  **QA Scenarios**:
  ```
  Scenario: Full E2E suite passes
    Tool: Bash (npx playwright test)
    Steps:
      1. Start API
      2. Start React dev server
      3. npx playwright test
    Expected Result: All tests pass
    Evidence: .sisyphus/evidence/task-24-e2e-report.html
  ```

  **Commit**: YES
  - Message: `test(react): add E2E tests`
  - Files: DAGLLM.Frontend/playwright.config.ts, DAGLLM.Frontend/tests/*.spec.ts

---

## Final Verification Wave

4 review agents run in PARALLEL. ALL must APPROVE. Present consolidated results to user and get explicit "okay" before completing.

- [ ] F1. **Plan Compliance Audit** — `oracle`
- [ ] F2. **Code Quality Review** — `unspecified-high`
- [ ] F3. **Real Manual QA** — `unspecified-high`
- [ ] F4. **Scope Fidelity Check** — `deep`

---

## Commit Strategy

Atomic commits with tests included:

| Commit | Message | Files |
|--------|---------|-------|
| 1 | `feat(core): define core abstractions` | IState.cs, INode.cs, IEdge.cs, IGraph.cs |
| 2 | `feat(core): implement state with reducers` | WorkflowState.cs, StateReducer.cs |
| 3 | `feat(core): implement graph builder` | GraphBuilder.cs, GraphValidator.cs |
| 4 | `feat(core): implement sequential executor` | WorkflowExecutor.cs |
| 5 | `feat(core): implement checkpointer` | JsonCheckpointer.cs |
| 6 | `feat(core): implement SSE event stream` | ServerSentEvents.cs |
| 7 | `feat(providers): add LLM node` | LlmNode.cs |
| 8 | `feat(providers): add SkillMatch node` | SkillMatchNode.cs |
| 9 | `feat(providers): add RAG node` | RagSearchNode.cs |
| 10 | `feat(providers): add WebSearch node` | WebSearchNode.cs |
| 11 | `feat(providers): add Fallback node` | FallbackNode.cs |
| 12 | `feat(api): create ASP.NET Core API` | Program.cs, Startup.cs |
| 13 | `feat(api): add workflow controller` | WorkflowController.cs |
| 14 | `feat(api): add execute and stream endpoints` | ExecuteEndpoint.cs, StreamEndpoint.cs |
| 15 | `feat(api): add export/import endpoints` | ExportEndpoint.cs, ImportEndpoint.cs |
| 16 | `feat(react): initialize React app` | package.json, App.tsx |
| 17 | `feat(react): add workflow canvas` | WorkflowCanvas.tsx |
| 18 | `feat(react): add custom nodes` | LlmNode.tsx, SkillNode.tsx, etc. |
| 19 | `feat(react): add node palette` | NodePalette.tsx |
| 20 | `feat(react): add execution visualization` | ExecutionMonitor.tsx |
| 21 | `feat(react): add export/import UI` | ExportImport.tsx |

---

## Success Criteria

### Verification Commands

```bash
# Core tests
dotnet test DAGLLM.Core.Tests --filter "FullyQualifiedName~WorkflowExecutor"

# API health
curl http://localhost:5000/health
# Expected: {"status":"healthy"}

# Create workflow
curl -X POST http://localhost:5000/workflows -d '{"name":"test","nodes":[],"edges":[]}'
# Expected: {"id":"...","name":"test"}

# Execute workflow
curl -X POST http://localhost:5000/workflows/{id}/execute -d '{"query":"test"}'
# Expected: {"executionId":"...","status":"running"}

# Stream events
curl -N http://localhost:5000/workflows/{id}/stream
# Expected: SSE events

# Export workflow
curl http://localhost:5000/workflows/{id}/export > workflow.json
# Expected: React Flow compatible JSON

# React E2E
npx playwright test
# Expected: All tests pass
```

### Final Checklist
- [ ] All "Must Have" present
- [ ] All "Must NOT Have" absent
- [ ] All tests pass
- [ ] API documentation complete
- [ ] React app builds and runs