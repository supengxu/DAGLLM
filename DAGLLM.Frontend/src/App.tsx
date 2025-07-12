import { useEffect } from 'react';
import { WorkflowCanvas } from './components/WorkflowCanvas';
import { NodePalette } from './components/NodePalette';
import { Toolbar } from './components/Toolbar';
import useWorkflowStore from './store/workflowStore';
import './styles/design-system.css';
import './App.css';

function App() {
  const currentWorkflow = useWorkflowStore((state) => state.currentWorkflow);
  const setCurrentWorkflow = useWorkflowStore((state) => state.setCurrentWorkflow);
  const isPaletteOpen = useWorkflowStore((state) => state.isPaletteOpen);

  // Initialize with a default workflow if none exists
  useEffect(() => {
    if (!currentWorkflow) {
      setCurrentWorkflow({
        id: `workflow-${Date.now()}`,
        name: 'New Workflow',
        description: 'A new DAG workflow',
        nodes: [],
        edges: [],
        entryNodeId: undefined,
      });
    }
  }, [currentWorkflow, setCurrentWorkflow]);

  return (
    <div className="app">
      <Toolbar 
        workflowId={currentWorkflow?.id} 
        workflowName={currentWorkflow?.name} 
      />
      <NodePalette />
      <main className={`app-main ${isPaletteOpen ? '' : 'expanded'}`}>
        <WorkflowCanvas />
      </main>
    </div>
  );
}

export default App;