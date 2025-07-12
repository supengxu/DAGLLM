import { useCallback, useRef, useEffect, useState } from 'react';
import {
  ReactFlow,
  Background,
  Controls,
  MiniMap,
  useNodesState,
  useEdgesState,
  addEdge,
  ReactFlowProvider,
  type Connection,
  type Edge,
  type Node,
  type ReactFlowInstance,
  BackgroundVariant,
} from '@xyflow/react';
import '@xyflow/react/dist/style.css';

import useWorkflowStore from '../store/workflowStore';
import { nodeTypes } from './nodes';
import type { NodePaletteItem } from '../types/workflow';
import './WorkflowCanvas.css';

// Inner component that uses useReactFlow
function WorkflowCanvasInner() {
  const reactFlowWrapper = useRef<HTMLDivElement>(null);
  const [reactFlowInstance, setReactFlowInstance] = useState<ReactFlowInstance | null>(null);
  
  const screenToFlowPosition = useCallback((x: number, y: number) => {
    if (!reactFlowInstance) return { x, y };
    return reactFlowInstance.screenToFlowPosition({ x, y });
  }, [reactFlowInstance]);
  
  // Store selectors
  const storeNodes = useWorkflowStore((state) => state.nodes);
  const storeEdges = useWorkflowStore((state) => state.edges);
  const setStoreNodes = useWorkflowStore((state) => state.setNodes);
  const setStoreEdges = useWorkflowStore((state) => state.setEdges);
  const addStoreNode = useWorkflowStore((state) => state.addNode);
  const addStoreEdge = useWorkflowStore((state) => state.addEdge);
  const removeStoreEdge = useWorkflowStore((state) => state.removeEdge);
  const setSelectedNodes = useWorkflowStore((state) => state.setSelectedNodes);
  const setSelectedEdges = useWorkflowStore((state) => state.setSelectedEdges);
  const selectedEdges = useWorkflowStore((state) => state.selectedEdges);

  // Local state for React Flow
  const [nodes, setNodes, onNodesChange] = useNodesState(storeNodes);
  const [edges, setEdges, onEdgesChange] = useEdgesState(storeEdges);

  // Sync store with local state
  useEffect(() => {
    setNodes(storeNodes);
  }, [storeNodes, setNodes]);

  useEffect(() => {
    setEdges(storeEdges);
  }, [storeEdges, setEdges]);

  // Sync local changes back to store
  useEffect(() => {
    setStoreNodes(nodes);
  }, [nodes, setStoreNodes]);

  useEffect(() => {
    setStoreEdges(edges);
  }, [edges, setStoreEdges]);

  // Handle connections
  const onConnect = useCallback(
    (connection: Connection | Edge) => {
      const conn = connection as Connection;
      const newEdge: Edge = {
        id: `${conn.source}-${conn.target}-${Date.now()}`,
        source: conn.source,
        target: conn.target,
        sourceHandle: conn.sourceHandle,
        targetHandle: conn.targetHandle,
        type: 'default',
        animated: true,
      };
      setEdges((eds) => addEdge(newEdge, eds));
      addStoreEdge(newEdge);
    },
    [setEdges, addStoreEdge]
  );

  // Handle node selection
  const onSelectionChange = useCallback(
    ({ nodes: selectedNodes, edges: selectedEds }: { nodes: Node[]; edges: Edge[] }) => {
      setSelectedNodes(selectedNodes.map((n) => n.id));
      setSelectedEdges(selectedEds.map((e) => e.id));
    },
    [setSelectedNodes, setSelectedEdges]
  );

  // Handle keyboard events for deletion
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Backspace' || e.key === 'Delete') {
        // Delete selected edges
        selectedEdges.forEach((id) => {
          removeStoreEdge(id);
        });
      }
    };

    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [selectedEdges, removeStoreEdge]);

  // Handle drag over
  const onDragOver = useCallback((e: React.DragEvent) => {
    e.preventDefault();
    e.dataTransfer.dropEffect = 'copy';
  }, []);

  // Handle drop from palette
  const onDrop = useCallback(
    (e: React.DragEvent) => {
      e.preventDefault();

      const data = e.dataTransfer.getData('application/json');
      if (!data) return;

      const paletteItem: NodePaletteItem = JSON.parse(data);
      const reactFlowBounds = reactFlowWrapper.current?.getBoundingClientRect();
      
      if (!reactFlowBounds) return;

      const position = screenToFlowPosition(
        e.clientX - reactFlowBounds.left,
        e.clientY - reactFlowBounds.top
      );

      const newNode: Node = {
        id: `${paletteItem.type}-${Date.now()}`,
        type: paletteItem.type,
        position,
        data: {
          label: paletteItem.name,
          type: paletteItem.type,
          config: paletteItem.defaultConfig,
          status: 'idle',
        },
      };

      addStoreNode(newNode);
    },
    [screenToFlowPosition, addStoreNode]
  );

  // Validate connection (no self-loops)
  const isValidConnection = useCallback((connection: Connection | Edge) => {
    const conn = connection as Connection;
    return conn.source !== conn.target;
  }, []);

  return (
    <div ref={reactFlowWrapper} className="workflow-canvas">
      <ReactFlow
        nodes={nodes}
        edges={edges}
        onNodesChange={onNodesChange}
        onEdgesChange={onEdgesChange}
        onConnect={onConnect}
        onSelectionChange={onSelectionChange}
        onDragOver={onDragOver}
        onDrop={onDrop}
        onInit={setReactFlowInstance}
        nodeTypes={nodeTypes}
        isValidConnection={isValidConnection}
        fitView
        attributionPosition="bottom-right"
        minZoom={0.1}
        maxZoom={2}
        snapToGrid
        snapGrid={[10, 10]}
        deleteKeyCode={['Backspace', 'Delete']}
        selectionKeyCode={null}
        multiSelectionKeyCode={['Meta', 'Ctrl']}
      >
        <Background
          variant={BackgroundVariant.Dots}
          gap={20}
          size={1}
          color="var(--color-border-default)"
        />
        <Controls />
        <MiniMap
          nodeColor={(node) => {
            switch (node.type) {
              case 'llm':
                return '#00f0ff';
              case 'skillmatch':
                return '#ff006e';
              case 'ragsearch':
                return '#8338ec';
              case 'websearch':
                return '#06ffa5';
              case 'fallback':
                return '#ffb703';
              default:
                return '#606070';
            }
          }}
          maskColor="rgba(10, 10, 15, 0.8)"
        />
      </ReactFlow>
    </div>
  );
}

// Wrapper component with Provider
export function WorkflowCanvas() {
  return (
    <ReactFlowProvider>
      <WorkflowCanvasInner />
    </ReactFlowProvider>
  );
}

export default WorkflowCanvas;
