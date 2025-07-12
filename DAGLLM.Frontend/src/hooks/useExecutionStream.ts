import { useCallback, useRef, useEffect, useState } from 'react';
import useWorkflowStore from '../store/workflowStore';
import type { WorkflowEvent } from '../types/workflow';

interface UseExecutionStreamReturn {
  isConnected: boolean;
  error: string | null;
  connect: (workflowId: string) => void;
  disconnect: () => void;
}

export function useExecutionStream(): UseExecutionStreamReturn {
  const [isConnected, setIsConnected] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const eventSourceRef = useRef<EventSource | null>(null);
  
  const setExecutionState = useWorkflowStore((state) => state.setExecutionState);
  const updateNodeStatus = useWorkflowStore((state) => state.updateNodeStatus);
  const addExecutionLog = useWorkflowStore((state) => state.addExecutionLog);

  const disconnect = useCallback(() => {
    if (eventSourceRef.current) {
      eventSourceRef.current.close();
      eventSourceRef.current = null;
      setIsConnected(false);
      setError(null);
    }
  }, []);

  const connect = useCallback(
    (workflowId: string) => {
      // Disconnect any existing connection
      disconnect();

      // Initialize execution state
      setExecutionState({
        workflowId,
        executionId: `exec-${Date.now()}`,
        status: 'running',
        nodeStatuses: {},
        logs: [],
      });

      // Create new EventSource
      const eventSource = new EventSource(`/workflows/${workflowId}/stream`);
      eventSourceRef.current = eventSource;

      eventSource.onopen = () => {
        setIsConnected(true);
        setError(null);
        addExecutionLog(`Connected to workflow: ${workflowId}`);
      };

      eventSource.onmessage = (event) => {
        try {
          const data: WorkflowEvent = JSON.parse(event.data);
          handleWorkflowEvent(data);
        } catch (err) {
          console.error('Failed to parse SSE message:', err);
        }
      };

      eventSource.onerror = (err) => {
        console.error('SSE error:', err);
        setError('Connection error');
        setIsConnected(false);
        addExecutionLog('Connection error occurred');
        
        // Close and clean up
        eventSource.close();
        eventSourceRef.current = null;
      };

      // Handle specific event types
      eventSource.addEventListener('node_start', (event) => {
        try {
          const data: WorkflowEvent = JSON.parse(event.data);
          if (data.nodeId) {
            updateNodeStatus(data.nodeId, 'running');
            const nodeName = (data.data?.node_name as string) || data.nodeId;
            addExecutionLog(`Node started: ${nodeName}`);
          }
        } catch (err) {
          console.error('Failed to parse node_start event:', err);
        }
      });

      eventSource.addEventListener('node_complete', (event) => {
        try {
          const data: WorkflowEvent = JSON.parse(event.data);
          if (data.nodeId) {
            const success = data.data?.success as boolean;
            updateNodeStatus(data.nodeId, success ? 'completed' : 'error');
            const nodeName = (data.data?.node_name as string) || data.nodeId;
            addExecutionLog(`Node completed: ${nodeName} (${success ? 'success' : 'failed'})`);
          }
        } catch (err) {
          console.error('Failed to parse node_complete event:', err);
        }
      });

      eventSource.addEventListener('state_update', (event) => {
        try {
          const data: WorkflowEvent = JSON.parse(event.data);
          if (data.data?.delta) {
            addExecutionLog(`Output: ${String(data.data.delta).substring(0, 100)}...`);
          }
        } catch (err) {
          console.error('Failed to parse state_update event:', err);
        }
      });

      eventSource.addEventListener('error', (event: MessageEvent) => {
        try {
          const data: WorkflowEvent = JSON.parse(event.data);
          const errorMsg = (data.data?.message as string) || 'Unknown error';
          setError(errorMsg);
          addExecutionLog(`Error: ${errorMsg}`);
          
          if (data.nodeId) {
            updateNodeStatus(data.nodeId, 'error');
          }
        } catch (err) {
          console.error('Failed to parse error event:', err);
        }
      });
    },
    [disconnect, setExecutionState, updateNodeStatus, addExecutionLog]
  );

  const handleWorkflowEvent = useCallback(
    (event: WorkflowEvent) => {
      switch (event.eventType) {
        case 'node_start':
          if (event.nodeId) {
            updateNodeStatus(event.nodeId, 'running');
          }
          break;
        case 'node_complete':
          if (event.nodeId) {
            const success = event.data?.success as boolean;
            updateNodeStatus(event.nodeId, success ? 'completed' : 'error');
          }
          break;
        case 'state_update':
          // State updates are handled via the event listener
          break;
        case 'error':
          if (event.nodeId) {
            updateNodeStatus(event.nodeId, 'error');
          }
          break;
        default:
          break;
      }
    },
    [updateNodeStatus]
  );

  // Cleanup on unmount
  useEffect(() => {
    return () => {
      disconnect();
    };
  }, [disconnect]);

  return {
    isConnected,
    error,
    connect,
    disconnect,
  };
}

export default useExecutionStream;
