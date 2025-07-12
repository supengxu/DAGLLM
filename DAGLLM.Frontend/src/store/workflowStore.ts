import { create } from 'zustand';
import { devtools, persist } from 'zustand/middleware';
import type { Node, Edge } from '@xyflow/react';
import type { Workflow, ExecutionState, NodeStatus } from '../types/workflow';

interface WorkflowStore {
  // Current workflow
  currentWorkflow: Workflow | null;
  nodes: Node[];
  edges: Edge[];
  selectedNodes: string[];
  selectedEdges: string[];
  
  // Execution state
  executionState: ExecutionState | null;
  
  // UI state
  isPaletteOpen: boolean;
  isPropertiesPanelOpen: boolean;
  
  // Actions
  setCurrentWorkflow: (workflow: Workflow | null) => void;
  setNodes: (nodes: Node[] | ((prev: Node[]) => Node[])) => void;
  setEdges: (edges: Edge[] | ((prev: Edge[]) => Edge[])) => void;
  addNode: (node: Node) => void;
  updateNode: (id: string, data: Partial<Node>) => void;
  removeNode: (id: string) => void;
  addEdge: (edge: Edge) => void;
  removeEdge: (id: string) => void;
  setSelectedNodes: (ids: string[]) => void;
  setSelectedEdges: (ids: string[]) => void;
  clearSelection: () => void;
  
  // Execution actions
  setExecutionState: (state: ExecutionState | null) => void;
  updateNodeStatus: (nodeId: string, status: NodeStatus) => void;
  addExecutionLog: (message: string) => void;
  resetExecution: () => void;
  
  // UI actions
  togglePalette: () => void;
  togglePropertiesPanel: () => void;
  
  // Import/Export
  importWorkflow: (workflow: Workflow) => void;
  exportWorkflow: () => Workflow | null;
}

export const useWorkflowStore = create<WorkflowStore>()(
  devtools(
    persist(
      (set, get) => ({
        // Initial state
        currentWorkflow: null,
        nodes: [],
        edges: [],
        selectedNodes: [],
        selectedEdges: [],
        executionState: null,
        isPaletteOpen: true,
        isPropertiesPanelOpen: false,

        // Workflow actions
        setCurrentWorkflow: (workflow) => {
          set({ 
            currentWorkflow: workflow,
            nodes: workflow?.nodes.map(n => ({
              id: n.id,
              type: n.type,
              position: n.position || { x: 0, y: 0 },
              data: { 
                label: n.name, 
                type: n.type, 
                config: n.config,
                status: 'idle' as NodeStatus
              },
            })) || [],
            edges: workflow?.edges.map(e => ({
              id: e.id,
              source: e.sourceId,
              target: e.targetId,
              type: 'default',
              label: e.label,
            })) || [],
          });
        },

        setNodes: (nodes) => {
          set((state) => ({
            nodes: typeof nodes === 'function' ? nodes(state.nodes) : nodes,
          }));
        },

        setEdges: (edges) => {
          set((state) => ({
            edges: typeof edges === 'function' ? edges(state.edges) : edges,
          }));
        },

        addNode: (node) => {
          set((state) => ({
            nodes: [...state.nodes, node],
          }));
        },

        updateNode: (id, data) => {
          set((state) => ({
            nodes: state.nodes.map((n) =>
              n.id === id ? { ...n, ...data } : n
            ),
          }));
        },

        removeNode: (id) => {
          set((state) => ({
            nodes: state.nodes.filter((n) => n.id !== id),
            edges: state.edges.filter((e) => e.source !== id && e.target !== id),
            selectedNodes: state.selectedNodes.filter((sid) => sid !== id),
          }));
        },

        addEdge: (edge) => {
          set((state) => {
            // Prevent duplicate edges
            const exists = state.edges.some(
              (e) => e.source === edge.source && e.target === edge.target
            );
            if (exists) return state;
            return { edges: [...state.edges, edge] };
          });
        },

        removeEdge: (id) => {
          set((state) => ({
            edges: state.edges.filter((e) => e.id !== id),
            selectedEdges: state.selectedEdges.filter((sid) => sid !== id),
          }));
        },

        setSelectedNodes: (ids) => {
          set({ selectedNodes: ids });
        },

        setSelectedEdges: (ids) => {
          set({ selectedEdges: ids });
        },

        clearSelection: () => {
          set({ selectedNodes: [], selectedEdges: [] });
        },

        // Execution actions
        setExecutionState: (state) => {
          set({ executionState: state });
        },

        updateNodeStatus: (nodeId, status) => {
          set((state) => {
            const newNodes = state.nodes.map((n) =>
              n.id === nodeId 
                ? { ...n, data: { ...n.data, status } }
                : n
            );
            
            const newExecutionState = state.executionState
              ? {
                  ...state.executionState,
                  nodeStatuses: { ...state.executionState.nodeStatuses, [nodeId]: status },
                  currentNodeId: status === 'running' ? nodeId : state.executionState.currentNodeId,
                }
              : null;
            
            return { nodes: newNodes, executionState: newExecutionState };
          });
        },

        addExecutionLog: (message) => {
          set((state) => ({
            executionState: state.executionState
              ? { ...state.executionState, logs: [...state.executionState.logs, message] }
              : null,
          }));
        },

        resetExecution: () => {
          set((state) => ({
            executionState: null,
            nodes: state.nodes.map((n) => ({
              ...n,
              data: { ...n.data, status: 'idle' as NodeStatus },
            })),
          }));
        },

        // UI actions
        togglePalette: () => {
          set((state) => ({ isPaletteOpen: !state.isPaletteOpen }));
        },

        togglePropertiesPanel: () => {
          set((state) => ({ isPropertiesPanelOpen: !state.isPropertiesPanelOpen }));
        },

        // Import/Export
        importWorkflow: (workflow) => {
          get().setCurrentWorkflow(workflow);
        },

        exportWorkflow: (): Workflow | null => {
          const state = get();
          if (!state.currentWorkflow) return null;
          
          return {
            ...state.currentWorkflow,
            nodes: state.nodes.map(n => ({
              id: n.id,
              name: String(n.data?.label || n.id),
              type: (n.type || 'fallback') as 'llm' | 'skillmatch' | 'ragsearch' | 'websearch' | 'fallback',
              config: n.data?.config as Record<string, unknown> || {},
              position: n.position,
            })),
            edges: state.edges.map(e => ({
              id: e.id,
              sourceId: e.source,
              targetId: e.target,
              type: 'hard' as const,
              label: e.label ? String(e.label) : undefined,
            })),
          };
        },
      }),
      {
        name: 'workflow-storage',
        partialize: (state) => ({
          currentWorkflow: state.currentWorkflow,
          isPaletteOpen: state.isPaletteOpen,
        }),
      }
    )
  )
);

export default useWorkflowStore;
