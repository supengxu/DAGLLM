import { useRef, useCallback } from 'react';
import useWorkflowStore from '../store/workflowStore';
import { useExecutionStream } from '../hooks/useExecutionStream';
import './Toolbar.css';

interface ToolbarProps {
  workflowId?: string;
  workflowName?: string;
}

export function Toolbar({ workflowId, workflowName }: ToolbarProps) {
  const fileInputRef = useRef<HTMLInputElement>(null);
  const isPaletteOpen = useWorkflowStore((state) => state.isPaletteOpen);
  const currentWorkflow = useWorkflowStore((state) => state.currentWorkflow);
  const nodes = useWorkflowStore((state) => state.nodes);
  const edges = useWorkflowStore((state) => state.edges);
  const importWorkflow = useWorkflowStore((state) => state.importWorkflow);
  const exportWorkflow = useWorkflowStore((state) => state.exportWorkflow);
  const resetExecution = useWorkflowStore((state) => state.resetExecution);
  const executionState = useWorkflowStore((state) => state.executionState);
  
  const { isConnected, connect, disconnect } = useExecutionStream();

  // Handle Export
  const handleExport = useCallback(() => {
    const workflow = exportWorkflow();
    if (!workflow) {
      alert('No workflow to export');
      return;
    }

    const exportData = {
      id: workflow.id,
      name: workflow.name,
      description: workflow.description,
      nodes: nodes.map(n => ({
        id: n.id,
        type: n.type || 'fallback',
        data: JSON.stringify(n.data?.config || {}),
      })),
      edges: edges.map(e => ({
        id: e.id,
        source: e.source,
        target: e.target,
        type: 'hard',
        label: e.label,
      })),
      entryNodeId: workflow.entryNodeId,
      version: '1.0',
    };

    const blob = new Blob([JSON.stringify(exportData, null, 2)], { type: 'application/json' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `${workflow.name || 'workflow'}.json`;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
  }, [exportWorkflow, nodes, edges]);

  // Handle Import click
  const handleImportClick = useCallback(() => {
    fileInputRef.current?.click();
  }, []);

  // Handle file selection
  const handleFileSelect = useCallback(
    (e: React.ChangeEvent<HTMLInputElement>) => {
      const file = e.target.files?.[0];
      if (!file) return;

      const reader = new FileReader();
      reader.onload = (event) => {
        try {
          const content = event.target?.result as string;
          const data = JSON.parse(content);
          
          // Validate the imported data
          if (!data.id || !data.name || !Array.isArray(data.nodes) || !Array.isArray(data.edges)) {
            alert('Invalid workflow file format');
            return;
          }

          // Import the workflow
          importWorkflow({
            id: data.id,
            name: data.name,
            description: data.description,
            nodes: data.nodes.map((n: { id: string; type: string; data: string }) => ({
              id: n.id,
              name: n.id,
              type: n.type,
              config: JSON.parse(n.data || '{}'),
            })),
            edges: data.edges.map((e: { id: string; source: string; target: string; type: string; label?: string }) => ({
              id: e.id,
              sourceId: e.source,
              targetId: e.target,
              type: e.type,
              label: e.label,
            })),
            entryNodeId: data.entryNodeId,
          });
        } catch (err) {
          alert('Failed to parse workflow file');
          console.error('Import error:', err);
        }
      };
      reader.readAsText(file);

      // Reset the input
      e.target.value = '';
    },
    [importWorkflow]
  );

  // Handle Execute
  const handleExecute = useCallback(() => {
    if (!workflowId) {
      alert('No workflow to execute');
      return;
    }

    if (executionState?.status === 'running') {
      // Stop execution
      disconnect();
      resetExecution();
    } else {
      // Start execution
      resetExecution();
      connect(workflowId);
    }
  }, [workflowId, executionState?.status, connect, disconnect, resetExecution]);

  const isRunning = executionState?.status === 'running';
  const displayName = workflowName || currentWorkflow?.name || 'Untitled Workflow';

  return (
    <div className={`toolbar ${isPaletteOpen ? '' : 'collapsed'}`}>
      <div className="toolbar-left">
        <div className="toolbar-title">DAGLLM</div>
        <div className="toolbar-workflow-name">{displayName}</div>
      </div>

      <div className="toolbar-center">
        <button
          className="toolbar-btn"
          onClick={handleExport}
          disabled={nodes.length === 0}
          title="Export workflow as JSON"
        >
          <span className="toolbar-btn-icon">📥</span>
          <span>Export</span>
        </button>

        <button
          className="toolbar-btn"
          onClick={handleImportClick}
          title="Import workflow from JSON"
        >
          <span className="toolbar-btn-icon">📤</span>
          <span>Import</span>
        </button>

        <input
          ref={fileInputRef}
          type="file"
          accept=".json"
          className="toolbar-file-input"
          onChange={handleFileSelect}
        />
      </div>

      <div className="toolbar-right">
        <div className="toolbar-status">
          <div
            className={`toolbar-status-dot ${
              isConnected ? 'connected' : isRunning ? 'error' : 'disconnected'
            }`}
          />
          <span>{isConnected ? 'Live' : isRunning ? 'Running' : 'Ready'}</span>
        </div>

        <div className="toolbar-divider" />

        <button
          className={`toolbar-execute ${isRunning ? 'running' : ''}`}
          onClick={handleExecute}
          disabled={!workflowId && !currentWorkflow}
        >
          <span className="toolbar-btn-icon">
            {isRunning ? '⏹' : '▶'}
          </span>
          <span>{isRunning ? 'Stop' : 'Execute'}</span>
        </button>
      </div>
    </div>
  );
}

export default Toolbar;
