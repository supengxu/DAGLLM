/* Workflow Types - Aligned with Backend Models */

export type NodeType = 'llm' | 'skillmatch' | 'ragsearch' | 'websearch' | 'fallback';
export type EdgeType = 'hard' | 'conditional';
export type NodeStatus = 'idle' | 'running' | 'completed' | 'error';

export interface NodeConfig {
  [key: string]: unknown;
}

export interface WorkflowNode {
  id: string;
  name: string;
  type: NodeType;
  config: NodeConfig;
  position?: { x: number; y: number };
}

export interface WorkflowEdge {
  id: string;
  sourceId: string;
  targetId: string;
  type: EdgeType;
  label?: string;
}

export interface Workflow {
  id: string;
  name: string;
  description?: string;
  nodes: WorkflowNode[];
  edges: WorkflowEdge[];
  entryNodeId?: string;
  createdAt?: string;
  updatedAt?: string;
}

export interface WorkflowEvent {
  eventType: string;
  nodeId?: string;
  timestamp: string;
  data: Record<string, unknown>;
}

export interface ExecutionState {
  workflowId: string;
  executionId: string;
  status: 'idle' | 'running' | 'completed' | 'error';
  currentNodeId?: string;
  nodeStatuses: Record<string, NodeStatus>;
  logs: string[];
}

export interface ExportModel {
  id: string;
  name: string;
  description?: string;
  nodes: Array<{
    id: string;
    type: string;
    data: string;
  }>;
  edges: Array<{
    id: string;
    source: string;
    target: string;
    type: string;
    label?: string;
  }>;
  entryNodeId?: string;
  version: string;
}

export interface NodePaletteItem {
  type: NodeType;
  name: string;
  description: string;
  icon: string;
  color: string;
  defaultConfig: NodeConfig;
}
